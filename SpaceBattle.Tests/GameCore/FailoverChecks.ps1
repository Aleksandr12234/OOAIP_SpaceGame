param([ValidateSet('Debug', 'Release')][string]$Configuration = 'Debug')
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/../../deploy/ClusterTools.ps1"
. "$PSScriptRoot/HttpChecks.ps1"

$socket = [Net.Sockets.TcpListener]::new([Net.IPAddress]::Loopback, 0)
$socket.Start()
$port = $socket.LocalEndpoint.Port
$socket.Stop()
$dir = [IO.Directory]::CreateTempSubdirectory('battle-failover-')
$primary = $standby = $null
try {
    $settings = @{ Battle__TickMilliseconds = '150'; Battle__ReconnectSeconds = '2' }
    $primary = Start-BattleNode $port $dir.FullName $Configuration 0 $settings
    Wait-BattleReady $port $primary
    $standby = Start-BattleNode $port $dir.FullName $Configuration 50 $settings
    & "$PSScriptRoot/GatewayChecks.ps1" "http://127.0.0.1:$port"
    Assert-Battle (!$standby.HasExited) 'Standby stopped before takeover'

    $seat = (Invoke-BattleRequest $port '/games' @{turbo = $false}).Data
    $path = "/games/$($seat.gameId)"
    $null = Invoke-BattleRequest $port "$path/join" @{}
    $route = "$path/commands"
    $order = @{ token = $seat.token; action = 'Move'; commandId = 1 }
    $saved = (Invoke-BattleRequest $port $route $order -RetryTick).Data
    Stop-BattleProcess $primary
    Wait-BattleReady $port $standby
    $state = (Invoke-BattleRequest $port $route @{token = $seat.token; action = 'State'}).Data
    Assert-Battle ($state.tick -ge $saved.tick -and $state.first.x -eq $saved.first.x -and $state.sequence -eq 1) 'Standby did not restore the match'
    $null = Invoke-BattleRequest $port $route $order -Expected 409
    $order.commandId = 2
    $after = (Invoke-BattleRequest $port $route $order -RetryTick).Data
    Assert-Battle ($after.tick -gt $state.tick -and $after.first.x -eq 2) 'Next order failed after takeover'
    'PASS automatic takeover, replay protection and next tick'
}
finally {
    if ($standby) { Stop-BattleProcess $standby }
    if ($primary) { Stop-BattleProcess $primary }
    $dir.Delete($true)
}
