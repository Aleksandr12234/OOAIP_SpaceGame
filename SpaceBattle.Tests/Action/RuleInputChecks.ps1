param([string]$Configuration = "Debug")
$ErrorActionPreference = "Stop"
$generator = "SpaceBattle.Lib/Command/CodeGen/bin/$Configuration/net8.0/Battle.CodeGen.dll"
$rules = [IO.Path]::GetTempFileName()
$output = [IO.Path]::GetTempFileName()
$OutputEncoding = [Text.UTF8Encoding]::new($false)
try {
    @(
        "Если у корабля меньше двух единиц здоровья, он не может стрелять."
        "Стрелять нельзя, когда здоровье меньше 2."
        "IF Health > 0 THEN Move"
        "Поворот разрешён, если X >= -2,5 или курс не больше 90."
        ""
    ) | dotnet $generator input $rules | Out-Null
    if ($LASTEXITCODE) { throw "Input failed" }
    dotnet $generator rules $rules $output
    if ($LASTEXITCODE) { throw "Generation failed" }
    $code = Get-Content -Raw $output
    foreach ($expected in @("!(ship.Health < 2) && !(ship.Health < 2)", "ship.Health > 0", "ship.X >= -2.5 || ship.Heading <= 90")) {
        if (!$code.Contains($expected)) { throw "Missing $expected" }
    }
    $old = Get-Content -Raw $rules
    foreach ($bad in @("Если скорость > 3, запретить движение", "IF X > 0 THEN Fire; injected()", "Если X > 1, телепортироваться")) {
        $message = $bad | dotnet $generator input $rules 2>&1
        if (!$LASTEXITCODE -or "$message" -notlike "*(5)*" -or $old -cne (Get-Content -Raw $rules)) {
            throw "Invalid rule was not rejected safely: $bad"
        }
    }
    "PASS input, aliases, line numbers and rejection without changing the rules"
}
finally {
    [IO.File]::Delete($rules)
    [IO.File]::Delete($output)
}
