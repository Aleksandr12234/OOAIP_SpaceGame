param([string]$BaseUrl = "http://127.0.0.1:5080")
$ErrorActionPreference = "Stop"
$account = @{name = "pilot-" + [guid]::NewGuid().ToString("N"); password = [guid]::NewGuid().ToString()}
Import-Module Microsoft.PowerShell.Utility
$session = [Microsoft.PowerShell.Commands.WebRequestSession]::new()

function Send($path, $body, $expected, $webSession = $null, $headers = @{}, [switch]$RetryTickConflict) {
    $options = @{
        Uri = "$BaseUrl$path"; Method = "Post"; ContentType = "application/json"
        Body = ConvertTo-Json $body -Compress; Headers = $headers; SkipHttpErrorCheck = $true
    }
    if ($webSession) { $options.WebSession = $webSession }
    for ($attempt = 0; $attempt -lt 6; $attempt++) {
        $response = Invoke-WebRequest @options
        if (!$RetryTickConflict -or $response.StatusCode -ne 409) { break }
        Start-Sleep -Milliseconds 40
    }
    if ($response.StatusCode -ne $expected) { throw "$path returned $($response.StatusCode), expected $expected" }
    if ($response.Content) { return $response.Content | ConvertFrom-Json }
}

Send "/api/accounts" $account 201
Send "/api/login" @{name=$account.name; password="invalid-password"} 401
Send "/api/login" $account 204 $session
$hostSeat = Send "/games" @{turbo=$false} 200 $session
try {
    $command = @{gameId=$hostSeat.gameId; action="Move"}
    Send "/api/gateway" $command 401
    Send "/api/gateway" $command 409 $session
    $route = "/games/$($hostSeat.gameId)/commands"
    $null = Send $route @{token=$hostSeat.token; action="State"} 200
    $null = Send $route @{token=$hostSeat.token; action="Move"} 409
    $null = Send $route @{token=$hostSeat.token; action="Rotate"; angle=181} 400
    $guest = Send "/games/$($hostSeat.gameId)/join" @{} 200
    $command.commandId = 1
    $result = Send "/api/gateway" $command 200 $session -RetryTickConflict
    if ($result.first.x -ne 1 -or $result.sequence -ne 1) { throw "Host command was not delivered" }
    $command.action = "State"
    $state = Send "/api/gateway" $command 200 $null @{Authorization="Bearer $($guest.token)"}
    if ($state.sequence -ne 1) { throw "Guest received a different match state" }
    $historyUrl = "$BaseUrl/games/$($hostSeat.gameId)/history"
    $history = @(Invoke-RestMethod $historyUrl -WebSession $session | ForEach-Object { $_ })
    if ($history.Count -ne 1 -or $history[0].sequence -ne 1) { throw "Expected one move in game history" }
    if ((Invoke-WebRequest $historyUrl -SkipHttpErrorCheck).StatusCode -ne 401) { throw "History requires a player" }
    foreach ($turn in 1..3) {
        $launch = Send $route @{token=$hostSeat.token; action="Fire"; commandId=$turn + 1} 200 -RetryTickConflict
        do {
            Start-Sleep -Milliseconds 100
            $victory = Send $route @{token=$hostSeat.token; action="State"} 200
        } while (!$victory.winner -and $victory.tick -lt ($launch.tick + 2))
    }
    $command.action = "Move"
    $final = Send "/api/gateway" $command 200 $session
    if ($victory.winner -ne 1 -or $final.sequence -ne 4 -or $final.first.x -ne 1) {
        throw "The two command routes disagree about the finished match"
    }
    Send "/api/logout" @{} 204 $session
    Send "/api/gateway" $command 401 $session
    "PASS account login, seat membership, command delivery, bearer access and logout"
}
finally {
    Invoke-RestMethod "$BaseUrl/games/$($hostSeat.gameId)" -Method Delete -Headers @{Authorization="Bearer $($hostSeat.token)"}
}
