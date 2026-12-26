param([ValidateSet('Debug', 'Release')][string]$Configuration = 'Debug')
$ErrorActionPreference = 'Stop'
. "$PSScriptRoot/../../deploy/ClusterTools.ps1"
. "$PSScriptRoot/HttpChecks.ps1"

$dir = [IO.Directory]::CreateTempSubdirectory('battle-cluster-')
$previousKey = $env:Battle__AdminKey
$key = [guid]::NewGuid().ToString('N')
$env:Battle__AdminKey = $key
try {
    Invoke-WithBattleCluster $dir.FullName $Configuration {
        param($nodes)
        $session = [Microsoft.PowerShell.Commands.WebRequestSession]::new()
        $credentials = @{name = 'test-player'; password = 'test-player-password'}
        $null = Invoke-BattleRequest 5080 '/api/accounts' $credentials -Expected 201
        $null = Invoke-BattleRequest 5080 '/api/login' $credentials -WebSession $session -Expected 204
        $games = @(1..4 | ForEach-Object { Invoke-BattleRequest 5080 '/games' @{turbo = $false} -WebSession $session })
        Assert-Battle (($games.Upstream -join ',') -eq '127.0.0.1:5081,127.0.0.1:5082,127.0.0.1:5081,127.0.0.1:5082') 'Round robin failed'
        for ($i = 0; $i -lt 2; $i++) {
            $game = $games[$i]
            $path = "/games/$($game.Data.gameId)"
            $guest = Invoke-BattleRequest 5080 "$path/join" @{}
            $move = Invoke-BattleRequest 5080 "$path/commands" @{token = $guest.Data.token; action = 'Move'; commandId = 1} -RetryTick
            Assert-Battle ($move.Upstream -eq $game.Upstream -and $move.Data.second.x -eq 7) 'Guest reached the wrong node'
            $move = Invoke-BattleRequest 5080 '/api/gateway' @{gameId = $game.Data.gameId; action = 'Move'; commandId = 1} -WebSession $session -RetryTick
            Assert-Battle ($move.Upstream -eq $game.Upstream -and $move.Data.first.x -eq 1 -and $move.Data.sequence -eq 2) 'JSON route or account cookie failed'
            $history = Invoke-BattleRequest 5080 "$path/history" -WebSession $session
            Assert-Battle ($history.Upstream -eq $game.Upstream) 'History reached the wrong node'
        }
        'PASS round robin, both command routes, cookies and history'

        Stop-BattleProcess $nodes['a-0']
        Wait-BattleReady 5081 $nodes['a-250']
        foreach ($game in $games[0..1]) {
            $path = "/games/$($game.Data.gameId)"
            $move = Invoke-BattleRequest 5080 "$path/commands" @{token = $game.Data.token; action = 'Move'; commandId = 2} -RetryTick
            Assert-Battle ($move.Upstream -eq $game.Upstream -and $move.Data.first.x -eq 2 -and $move.Data.sequence -eq 3) 'Node failed to continue'
        }
        'PASS A recovered, B continued'

        $seat = $games[1].Data
        $path = "/games/$($seat.gameId)"
        $adminPath = "/admin/games/$($seat.gameId)/transfer"
        $null = Invoke-BattleRequest 5082 $adminPath @{} -Expected 401
        $null = Invoke-BattleRequest 5080 $adminPath @{} -Admin $key -Expected 404
        $transfer = Invoke-BattleRequest 5082 $adminPath @{} -Admin $key -RetryTick
        $state = Invoke-BattleRequest 5080 "$path/commands" @{token = $seat.token; action = 'State'}
        Assert-Battle ($state.Upstream.EndsWith(':5081') -and $state.Data.tick -ge $transfer.Data.tick -and $state.Data.first.x -eq 2) 'Migration to A failed'
        $null = Invoke-BattleRequest 5080 "$path/commands" @{token = $seat.token; action = 'Move'; commandId = 2} -Expected 409
        $move = Invoke-BattleRequest 5080 '/api/gateway' @{gameId = $seat.gameId; action = 'Move'; commandId = 3} -WebSession $session -RetryTick
        Assert-Battle ($move.Upstream.EndsWith(':5081') -and $move.Data.first.x -eq 3) 'JSON command missed migrated match'
        $null = Invoke-BattleRequest 5081 $adminPath @{} -Admin $key -RetryTick
        Stop-BattleProcess $nodes['b-0']
        Wait-BattleReady 5082 $nodes['b-250']
        $move = Invoke-BattleRequest 5080 "$path/commands" @{token = $seat.token; action = 'Move'; commandId = 4} -RetryTick
        Assert-Battle ($move.Upstream.EndsWith(':5082') -and $move.Data.first.x -eq 4 -and $move.Data.sequence -eq 5) 'Migrated match failed after B takeover'
        $null = Invoke-BattleRequest 5080 $path -Token $seat.token -Method DELETE -Expected 204
        'PASS transfers both ways, unchanged token, replay protection and destination failover'

        if (Test-Path (Join-Path $BattleRepo 'SpaceBattle.Api/wwwroot/play.html')) {
            $page = Invoke-WebRequest 'http://127.0.0.1:5080/play.html'
            Assert-Battle ($page.Content -match 'play.js') 'Gateway did not serve the browser client'
        }
    } 200 1
}
finally {
    $env:Battle__AdminKey = $previousKey
    $dir.Delete($true)
}
