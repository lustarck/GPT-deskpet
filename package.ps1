[CmdletBinding()]
param([switch]$Test)
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    & .\build.ps1 -PetName GPT -Test:$Test
    $csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
    $refs = @('/nologo','/codepage:65001','/platform:x64','/optimize+','/r:System.Drawing.dll',
        '/r:System.Windows.Forms.dll','/r:Microsoft.CSharp.dll','/resource:LICENSE,LICENSE',
        '/resource:bin\GPTFocusPet.exe,GPTFocusPet.exe','/resource:assets\Preview.png,Preview.png')
    $setup = 'GPT-deskpet-Setup-x64.exe'
    $portable = 'GPT-deskpet-Portable-x64.zip'
    $dragon = 'GPT-deskpet-Dragon.zip'
    $release = Join-Path $PSScriptRoot 'bin\release'
    [void][IO.Directory]::CreateDirectory($release)
    & $csc @refs /target:winexe "/out:$release\$setup" setup\Setup.cs src\CodexHost.cs
    if ($LASTEXITCODE) { throw 'Installer build failed.' }
    $stage = Join-Path $PSScriptRoot 'bin\portable'
    [void][IO.Directory]::CreateDirectory($stage)
    Copy-Item -LiteralPath 'bin\GPTFocusPet.exe','LICENSE' -Destination $stage -Force
    Copy-Item -LiteralPath 'setup\Portable.txt' -Destination "$stage\README.txt" -Force
    Set-Content -LiteralPath "$stage\pet-name.txt" -Encoding UTF8 -Value 'GPT'
    $files = @('README.txt','pet-name.txt','GPTFocusPet.exe','LICENSE') | ForEach-Object { Join-Path $stage $_ }
    Compress-Archive -LiteralPath $files -DestinationPath "$release\$portable" -Force
    Compress-Archive -LiteralPath 'assets\gpt-dragon' -DestinationPath "$release\$dragon" -Force
    $hashes = foreach ($name in $setup,$portable,$dragon) {
        (Get-FileHash -LiteralPath "$release\$name" -Algorithm SHA256).Hash.ToLowerInvariant() + '  ' + $name
    }
    Set-Content -LiteralPath "$release\SHA256SUMS.txt" -Value $hashes -Encoding ASCII
    if ($Test) {
        & $csc @refs /main:SetupTest /out:bin\SetupTest.exe setup\Setup.cs src\CodexHost.cs tests\SetupTest.cs
        if ($LASTEXITCODE) { throw 'Installer test build failed.' }
        & .\bin\SetupTest.exe
        if ($LASTEXITCODE) { throw 'Installer test failed.' }
    }
    Write-Host "Packages in $release"
} finally {
    Pop-Location
}
