
param(
    [switch]$CheckDatabase,
    [switch]$RunArchitectureChecks
)

$ErrorActionPreference = "Stop"

$Root = Split-Path $PSScriptRoot -Parent

$Project = Join-Path `
    $Root `
    "src/MDMS.Api/MDMS.Api.csproj"

$Solution = Join-Path `
    $Root `
    "MDMS.slnx"

$PreviousEnvironment = $env:ASPNETCORE_ENVIRONMENT

function Assert-ExitCode {
    param(
        [string]$Step
    )

    if ($LASTEXITCODE -ne 0) {
        throw "$Step failed with exit code $LASTEXITCODE."
    }

    Write-Host "$Step passed." -ForegroundColor Green
}

Push-Location $Root

try {
    $env:ASPNETCORE_ENVIRONMENT = "Development"

    Write-Host "`nChecking .NET SDK..." -ForegroundColor Cyan

    dotnet --version

    Assert-ExitCode "SDK check"

    Write-Host "`nRestoring dependencies..." -ForegroundColor Cyan

    dotnet restore $Solution

    Assert-ExitCode "Restore"

    Write-Host "`nBuilding backend..." -ForegroundColor Cyan

    dotnet build $Solution --no-restore

    Assert-ExitCode "Backend build"

    Write-Host "`nRunning automated tests..." `
    -ForegroundColor Cyan

    dotnet test $Solution --no-build

    Assert-ExitCode "Automated tests"

    if ($CheckDatabase) {
        Write-Host "`nChecking migrations..." -ForegroundColor Cyan

        dotnet ef migrations list `
            --project $Project `
            --startup-project $Project

        Assert-ExitCode "Migration check"

        dotnet ef migrations has-pending-model-changes `
            --project $Project `
            --startup-project $Project

        Assert-ExitCode "Model snapshot check"
    }

    if ($RunArchitectureChecks) {
        Write-Host "`nRunning architecture verification..." `
            -ForegroundColor Cyan

        dotnet run `
            --project $Project `
            --no-build `
            --launch-profile http `
            -- --verify-architecture

        Assert-ExitCode "Architecture verification"
    }

    Write-Host "`nBackend verification completed." `
        -ForegroundColor Green
}
finally {
    $env:ASPNETCORE_ENVIRONMENT = $PreviousEnvironment

    Pop-Location
}
