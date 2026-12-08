
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^\d{4}-(0[1-9]|1[0-2])$')]
    [string]$Month
)

$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent $PSScriptRoot

$PreviousEnvironment = $env:ASPNETCORE_ENVIRONMENT

Push-Location $Root

try {
    $env:ASPNETCORE_ENVIRONMENT = "Development"

    Write-Host "Generating bills for $Month" `
        -ForegroundColor Cyan

    dotnet run `
        --project src/MDMS.Api/MDMS.Api.csproj `
        --no-launch-profile `
        -- --generate-bills $Month

    $Code = $LASTEXITCODE

    if ($Code -eq 2) {
        Write-Warning `
            "Generation completed with failed meters."

        exit 2
    }

    if ($Code -ne 0) {
        throw "Bill generation failed. Exit code: $Code"
    }

    Write-Host "Bill generation completed." `
        -ForegroundColor Green
}
finally {
    $env:ASPNETCORE_ENVIRONMENT = $PreviousEnvironment

    Pop-Location
}

param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^\d{4}-(0[1-9]|1[0-2])$')]
    [string]$Month
)

$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent $PSScriptRoot

$PreviousEnvironment = $env:ASPNETCORE_ENVIRONMENT

Push-Location $Root

try {
    $env:ASPNETCORE_ENVIRONMENT = "Development"

    Write-Host "Generating bills for $Month" `
        -ForegroundColor Cyan

    dotnet run `
        --project src/MDMS.Api/MDMS.Api.csproj `
        --no-launch-profile `
        -- --generate-bills $Month

    $Code = $LASTEXITCODE

    if ($Code -eq 2) {
        Write-Warning `
            "Generation completed with failed meters."

        exit 2
    }

    if ($Code -ne 0) {
        throw "Bill generation failed. Exit code: $Code"
    }

    Write-Host "Bill generation completed." `
        -ForegroundColor Green
}
finally {
    $env:ASPNETCORE_ENVIRONMENT = $PreviousEnvironment

    Pop-Location
}
