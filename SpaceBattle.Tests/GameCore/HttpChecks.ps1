function Invoke-BattleRequest($Port, $Path, $Body, $Token, $Method, $Admin, $WebSession, [int]$Expected = 200, [switch]$RetryTick) {
    $headers = @{}
    if ($Token) { $headers.Authorization = "Bearer $Token" }
    if ($Admin) { $headers['X-Admin-Key'] = $Admin }
    if (!$Method) { $Method = if ($null -eq $Body) { 'GET' } else { 'POST' } }
    $options = @{
        Uri = "http://127.0.0.1:$Port$Path"; Method = $Method; Headers = $headers
        SkipHttpErrorCheck = $true; TimeoutSec = 10
    }
    if ($WebSession) { $options.WebSession = $WebSession }
    if ($null -ne $Body) {
        $options.Body = ConvertTo-Json -InputObject $Body -Compress
        $options.ContentType = 'application/json'
    }
    for ($attempt = 0; $attempt -lt 8; $attempt++) {
        $response = Invoke-WebRequest @options
        if (!$RetryTick -or $response.StatusCode -ne 409) { break }
        Start-Sleep -Milliseconds 40
    }
    if ($response.StatusCode -ne $Expected) {
        throw "$Method $Path returned $($response.StatusCode), expected $Expected"
    }
    $data = $null
    if ($response.Content -and $response.Headers['Content-Type'] -like '*json*') {
        $data = ConvertFrom-Json -InputObject $response.Content
    }
    @{ Upstream = [string]($response.Headers['X-Battle-Upstream'] | Select-Object -First 1); Data = $data }
}

function Assert-Battle($Condition, $Message) {
    if (!$Condition) { throw $Message }
}
