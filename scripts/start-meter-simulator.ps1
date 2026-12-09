param(
    [ValidateRange(10, 30)]
    [int]$IntervalSeconds = 15,

    [ValidateRange(1, 1000)]
    [int]$MaxMeters = 100
)

$ErrorActionPreference = "Stop"

$BackendRoot = Split-Path -Parent $PSScriptRoot

$Project = Join-Path `
    $BackendRoot `
    "src/MDMS.Api/MDMS.Api.csproj"

if (-not (Test-Path $Project)) {
    throw "MDMS.Api project was not found."
}

$env:ASPNETCORE_ENVIRONMENT = "Development"

$env:MeterSimulator__Enabled = "true"

$env:MeterSimulator__IntervalSeconds = `
    $IntervalSeconds.ToString()

$env:MeterSimulator__MaxMetersPerTick = `
    $MaxMeters.ToString()

$env:MeterSimulator__SpikeProbability = "0.02"

$env:MeterSimulator__GapProbability = "0.03"

Write-Host ""
Write-Host "Starting MDMS API with meter simulator" `
    -ForegroundColor Green

Write-Host "Synthetic demo readings will be persisted."

Write-Host "Interval: $IntervalSeconds seconds"

Write-Host "Maximum meters per tick: $MaxMeters"

Write-Host "Press Ctrl+C to stop."
Write-Host ""

dotnet run --project $Project --launch-profile http

if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}