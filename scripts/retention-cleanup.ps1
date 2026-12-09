param(
    [switch]$Apply
)

$ErrorActionPreference = "Stop"

$Root = Split-Path $PSScriptRoot -Parent

$Project = Join-Path `
    $Root "src/MDMS.Api/MDMS.Api.csproj"

$OldEnvironment = $env:ASPNETCORE_ENVIRONMENT
$OldDryRun = $env:Retention__DryRun

try {
    $env:ASPNETCORE_ENVIRONMENT = "Development"

    $env:Retention__DryRun = "true"

    if ($Apply) {
        Write-Warning "This operation permanently deletes eligible records."

        $Confirmation = Read-Host "Type DELETE to continue"

        if ($Confirmation -cne "DELETE") {
            Write-Host "Cleanup cancelled."
            return
        }

        $env:Retention__DryRun = "false"
    }

    dotnet run `
        --project $Project `
        --no-launch-profile `
        -- --retention-cleanup

    if ($LASTEXITCODE -ne 0) {
        throw "Retention command failed."
    }
}
finally {
    $env:ASPNETCORE_ENVIRONMENT = $OldEnvironment
    $env:Retention__DryRun = $OldDryRun
}