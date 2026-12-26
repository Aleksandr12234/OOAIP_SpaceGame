param([ValidateSet('Debug', 'Release')][string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/ClusterTools.ps1"
Invoke-WithBattleCluster (Join-Path $BattleRepo 'server-data/cluster') $Configuration {
    param($Nodes, $Proxy)
    Write-Host 'http://127.0.0.1:5080 вЂ” Ctrl+C to stop'
    while (!$Proxy.HasExited) { Start-Sleep -Seconds 1 }
    throw "Gateway exited with code $($Proxy.ExitCode)"
}
