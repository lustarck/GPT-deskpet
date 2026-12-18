[CmdletBinding(SupportsShouldProcess)]
param([switch]$Uninstall)
$ErrorActionPreference = 'Stop'
$tag = 'GPTFocusPet - Codex'
$dir = Join-Path ([Environment]::GetFolderPath('LocalApplicationData')) 'GPTFocusPet'
$dest = Join-Path $dir 'GPTFocusPet.exe'
$source = Join-Path $PSScriptRoot 'bin\GPTFocusPet.exe'
$service = New-Object -ComObject Schedule.Service
$service.Connect()
$root = $service.GetFolder('\')
$existing = $root.GetTasks(1) | Where-Object { $_.Name -eq $tag }
$sid = [Security.Principal.WindowsIdentity]::GetCurrent().User.Value

if ($Uninstall) {
    if (!$existing) { throw 'No installed GPTFocusPet task found.' }
    $def = $existing.Definition
    if ($def.Actions.Count -ne 1 -or $def.Actions.Item(1).Path -ne $dest -or
        $def.Actions.Item(1).Arguments -ne '--codex $(CodexPid)') {
        throw 'Unexpected task action. Nothing removed.'
    }
    if ($PSCmdlet.ShouldProcess($dest, "Remove task '$tag' and its executable")) {
        if (Get-Process -Name GPTFocusPet -ErrorAction SilentlyContinue | Where-Object { $_.Path -eq $dest }) {
            throw 'Exit GPTFocusPet from the tray before uninstalling.'
        }
        $root.DeleteTask($tag, 0)
        if (Test-Path -LiteralPath $dest) { Remove-Item -LiteralPath $dest }
    }
    return
}

if (!(Test-Path -LiteralPath $source -PathType Leaf)) { throw 'Run build.ps1 first.' }
$def = $service.NewTask(0)
$def.RegistrationInfo.Description = 'Show GPT-deskpet while Codex is running.'
$def.Principal.UserId = $sid
$def.Principal.LogonType = 3  # Interactive token
$def.Principal.RunLevel = 0
$def.Settings.DisallowStartIfOnBatteries = $false
$def.Settings.StopIfGoingOnBatteries = $false
$def.Settings.ExecutionTimeLimit = 'PT0S'
$def.Settings.MultipleInstances = 0  # The app keeps one instance per host PID.
$def.Settings.StartWhenAvailable = $false
$def.Settings.WakeToRun = $false
$trigger = $def.Triggers.Create(0)
$trigger.Subscription = @'
<QueryList>
  <Query Id="0" Path="Microsoft-Windows-AppModel-Runtime/Admin">
    <Select Path="Microsoft-Windows-AppModel-Runtime/Admin">*[System[Provider[@Name="Microsoft-Windows-AppModel-Runtime"] and (EventID=201)] and EventData[Data[@Name="ApplicationName"]="OpenAI.Codex_2p2nqsd0c76g0!App"]]</Select>
  </Query>
</QueryList>
'@
$trigger.ValueQueries.Create('CodexPid', "Event/EventData/Data[@Name='ProcessID']") | Out-Null
$action = $def.Actions.Create(0)
$action.Path = $dest
$action.WorkingDirectory = $dir
$action.Arguments = '--codex $(CodexPid)'
if (!$PSCmdlet.ShouldProcess($dest, "Install and register task '$tag'")) { return }
if ($existing -or (Test-Path -LiteralPath $dest)) { throw 'Existing install detected. Uninstall before upgrading.' }
[void][IO.Directory]::CreateDirectory($dir)
[IO.File]::Copy($source, $dest, $false)
try {
    $null = $root.RegisterTaskDefinition($tag, $def, 2, $sid, $null, 3)
} catch {
    Remove-Item -LiteralPath $dest
    throw
}
Write-Host 'Installed. GPT-deskpet will start with the next Codex launch.'
