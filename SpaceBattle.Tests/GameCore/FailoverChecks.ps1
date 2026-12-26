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
    $settings = @{ Battle__TickMilliseconds = '300'; Battle__ReconnectSeconds = '2' }
    $primary = Start-BattleNode $port $dir.FullName $Configuration 0 $settings
    Wait-BattleReady $port $primary
    $standby = Start-BattleNode $port $dir.FullName $Configuration 50 $settings
    & "$PSScriptRoot/GatewayChecks.ps1" "http://127.0.0.1:$port"
    Assert-Battle (!$standby.HasExited) 'Standby stopped before takeover'

    $page = Invoke-WebRequest "http://127.0.0.1:$port/play.html"
    Assert-Battle ($page.Content -match 'play.js') 'Browser page missing'
    $seat = (Invoke-BattleRequest $port '/games' @{turbo = $false}).Data
    $path = "/games/$($seat.gameId)"
    $null = Invoke-BattleRequest $port "$path/join" @{}
    $route = "$path/commands"
    $order = @{ token = $seat.token; action = 'Move'; commandId = 1 }
    $saved = (Invoke-BattleRequest $port $route $order -RetryTick).Data
    $saved = (Invoke-BattleRequest $port $route @{token = $seat.token; action = 'Fire'; commandId = 2} -RetryTick).Data
    Assert-Battle ($saved.shots.Count -gt 0 -and $saved.first.ammo -eq 7) 'Projectile was not launched'
    Stop-BattleProcess $primary
    Wait-BattleReady $port $standby
    $state = (Invoke-BattleRequest $port $route @{token = $seat.token; action = 'State'}).Data
    Assert-Battle ($state.tick -ge $saved.tick -and $state.first.x -eq $saved.first.x -and $state.sequence -eq 2 -and $state.first.ammo -eq 7) 'Standby did not restore the match'
    $null = Invoke-BattleRequest $port $route $order -Expected 409
    $order.commandId = 3
    $after = (Invoke-BattleRequest $port $route $order -RetryTick).Data
    Assert-Battle ($after.tick -gt $state.tick -and $after.first.x -eq 2) 'Next order failed after takeover'
    for ($attempt = 0; $attempt -lt 20 -and $after.second.health -ne 2; $attempt++) {
        Start-Sleep -Milliseconds 100
        $after = (Invoke-BattleRequest $port $route @{token = $seat.token; action = 'State'}).Data
    }
    Assert-Battle ($after.second.health -eq 2) 'The recovered projectile did not hit'
    'PASS automatic takeover, replay protection and next tick'
}
finally {
    if ($standby) { Stop-BattleProcess $standby }
    if ($primary) { Stop-BattleProcess $primary }
    $dir.Delete($true)
}
