[CmdletBinding()]
param(
    [ValidateLength(1, 64)]
    [ValidatePattern('^[^\x00-\x1f]+$')]
    [string]$PetName = 'GPT',
    [switch]$Test
)
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $framework 'csc.exe'
if (!(Test-Path -LiteralPath $csc)) { throw 'Requires 64-bit Windows with .NET Framework 4.8.' }
$refs = @('/r:System.Drawing.dll', '/r:System.Windows.Forms.dll')
foreach ($assembly in 'WindowsBase','UIAutomationTypes','UIAutomationClient') {
    $refs += "/r:$framework\WPF\$assembly.dll"
}
function Invoke-DeskpetCompiler([string[]]$Options) {
    & $csc /nologo /platform:x64 /optimize+ /codepage:65001 @refs @Options
    if ($LASTEXITCODE) { throw 'Compilation failed.' }
}
Push-Location -LiteralPath $PSScriptRoot
try {
    [void][IO.Directory]::CreateDirectory((Join-Path $PSScriptRoot 'bin'))
    if (!$PetName.Trim()) { throw 'PetName cannot be empty.' }
    $escaped = $PetName.Trim().Replace('"', '""')
    $byName = $PSBoundParameters.ContainsKey('PetName').ToString().ToLowerInvariant()
    $profile = 'static class PetProfile { public const string Name = @"' + $escaped +
        '"; public static readonly bool MatchByName = ' + $byName + '; }'
    Set-Content -LiteralPath bin\PetProfile.cs -Value $profile -Encoding UTF8
    $common = @('/resource:assets\Typing.png,Typing.png','/resource:assets\Groom.png,Groom.png',
        'src\Art.cs','src\Motion.cs','src\DragGate.cs','src\NativeMask.cs','src\FocusPet.cs','src\CodexHost.cs')
    Invoke-DeskpetCompiler (@('/target:winexe','/out:bin\GPTFocusPet.exe') + $common + @('bin\PetProfile.cs','src\Activity.cs'))
    if ($Test) {
        Invoke-DeskpetCompiler @('/out:bin\DragTests.exe','src\DragGate.cs','src\Motion.cs','tests\DragTests.cs')
        & .\bin\DragTests.exe
        if ($LASTEXITCODE) { throw 'DragTests failed.' }
        Invoke-DeskpetCompiler @('/out:bin\StartupTests.exe','tests\StartupTests.cs')
        & .\bin\StartupTests.exe .\bin\GPTFocusPet.exe
        if ($LASTEXITCODE) { throw 'StartupTests failed.' }
        foreach ($name in 'Transitions','HostExitTest') {
            Invoke-DeskpetCompiler (@("/main:$name","/out:bin\$name.exe") + $common + @('tests\Transitions.cs','tests\HostExitTest.cs'))
            & ".\bin\$name.exe"
            if ($LASTEXITCODE) { throw "$name failed." }
        }
        Invoke-DeskpetCompiler @('/out:bin\ActivityTest.exe','src\Activity.cs','bin\PetProfile.cs','tests\ActivityTest.cs')
        & '.\bin\ActivityTest.exe'
        if ($LASTEXITCODE) { throw 'ActivityTest failed.' }
    }
    Write-Host "Built bin\GPTFocusPet.exe for $PetName"
} finally {
    Pop-Location
}
