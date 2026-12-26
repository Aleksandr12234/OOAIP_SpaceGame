$BattleRepo = Split-Path -Parent $PSScriptRoot

function Start-BattleProcess($Executable, [string[]]$Arguments, $Directory, $Environment = @{}) {
    $info = [Diagnostics.ProcessStartInfo]::new($Executable)
    $info.UseShellExecute = $false
    $info.CreateNoWindow = $true
    $info.WorkingDirectory = $Directory
    foreach ($argument in $Arguments) { $info.ArgumentList.Add($argument) }
    foreach ($key in $Environment.Keys) { $info.Environment[$key] = $Environment[$key] }
    [Diagnostics.Process]::Start($info)
}

function Stop-BattleProcess($Process) {
    if (!$Process.HasExited) { $Process.Kill($true) }
    $Process.WaitForExit()
}

function Wait-BattleReady($Port, $Process) {
    for ($attempt = 0; $attempt -lt 150; $attempt++) {
        if ($Process.HasExited) { throw "Process on port $Port exited with code $($Process.ExitCode)" }
        try {
            $null = Invoke-WebRequest "http://127.0.0.1:$Port/" -TimeoutSec 1 -ErrorAction Stop
            return
        } catch { Start-Sleep -Milliseconds 100 }
    }
    throw "Port $Port did not become ready"
}

function Start-BattleNode($Port, $Data, $Configuration, $RetryMs, $Settings = @{}) {
    $api = Join-Path $BattleRepo 'SpaceBattle.Api'
    $dll = Join-Path $api "bin/$Configuration/net8.0/SpaceBattle.Api.dll"
    if (!(Test-Path -LiteralPath $dll)) { throw "Build Project.sln with -c $Configuration first" }
    $environment = @{
        Battle__DataDirectory = $Data
        Logging__LogLevel__Default = 'Warning'
    }
    foreach ($key in $Settings.Keys) { $environment[$key] = $Settings[$key] }
    Start-BattleProcess dotnet @($dll, '--urls', "http://127.0.0.1:$Port", '--standbyRetryMs', "$RetryMs") $api $environment
}

function Invoke-WithBattleCluster($Directory, $Configuration, $Run, $TickMs = 1000, $ReconnectSeconds = 15) {
    $dir = [IO.Path]::GetFullPath($Directory)
    $null = [IO.Directory]::CreateDirectory((Join-Path $dir 'keys'))
    $api = Join-Path $BattleRepo 'SpaceBattle.Api'
    $dll = Join-Path $api "bin/$Configuration/net8.0/SpaceBattle.Api.dll"
    $nodes = @{}
    $proxy = $null
    try {
        foreach ($retry in 0, 250) {
            foreach ($node in 'a', 'b') {
                $port = @{ a = 5081; b = 5082 }[$node]
                $settings = @{
                    Battle__Node = $node
                    Battle__ClusterDirectory = $dir
                    Battle__KeysDirectory = (Join-Path $dir 'keys')
                    Battle__TickMilliseconds = "$TickMs"
                    Battle__ReconnectSeconds = "$ReconnectSeconds"
                }
                $nodes["$node-$retry"] = Start-BattleNode $port (Join-Path $dir $node) $Configuration $retry $settings
                if (!$retry) { Wait-BattleReady $port $nodes["$node-$retry"] }
            }
        }
        $proxy = Start-BattleProcess dotnet @($dll, '--urls', 'http://127.0.0.1:5080') $api @{
            Battle__Gateway = 'true'
            Battle__ClusterDirectory = $dir
            Logging__LogLevel__Default = 'Warning'
        }
        Wait-BattleReady 5080 $proxy
        & $Run $nodes $proxy
    }
    finally {
        if ($proxy) { Stop-BattleProcess $proxy }
        foreach ($key in 'a-250', 'b-250', 'a-0', 'b-0') {
            if ($nodes[$key]) { Stop-BattleProcess $nodes[$key] }
        }
    }
}
