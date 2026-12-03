# Creates the development accounts (one per role). Needs the dev database running (scripts/dev-up.ps1) and the
# secret Seed:Password (Seed__Password in the .env at the root of the repository, or the environment; at least 10 characters).
$ErrorActionPreference = 'Stop'

$repositoryRoot = Split-Path -Parent $PSScriptRoot
Set-Location $repositoryRoot

$api = 'backend/src/Host/TicketSystem.Api'

Write-Host "About to run: dotnet run --project $api -- migrate"
& dotnet run --project $api -- migrate
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

Write-Host "About to run: dotnet run --project $api -- seed"
& dotnet run --project $api -- seed
exit $LASTEXITCODE
