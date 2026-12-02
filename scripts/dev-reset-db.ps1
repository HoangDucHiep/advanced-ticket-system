param(
    [switch]$Force
)
$ErrorActionPreference = 'Stop'

$repositoryRoot = Split-Path -Parent $PSScriptRoot
Set-Location $repositoryRoot

Write-Host 'About to drop and recreate the application database in the running postgres container.'
if (-not $Force) {
    $confirmation = Read-Host 'This permanently deletes all data in that database. Type yes to continue'
    if ($confirmation -ine 'yes') {
        Write-Host 'Cancelled; the database was not changed.'
        exit 0
    }
}

$postgresUserOutput = & docker compose exec -T postgres printenv POSTGRES_USER
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}
$postgresUser = ($postgresUserOutput -join "`n").Trim()
$postgresDatabaseOutput = & docker compose exec -T postgres printenv POSTGRES_DB
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}
$postgresDatabase = ($postgresDatabaseOutput -join "`n").Trim()
if ([string]::IsNullOrWhiteSpace($postgresUser) -or [string]::IsNullOrWhiteSpace($postgresDatabase)) {
    [Console]::Error.WriteLine('Could not read POSTGRES_USER and POSTGRES_DB from the running postgres container.')
    exit 1
}
if ($postgresDatabase -in @('postgres', 'template0', 'template1')) {
    [Console]::Error.WriteLine("Refusing to reset system database '$postgresDatabase'. Set POSTGRES_DB to the application database.")
    exit 1
}

Write-Host "About to terminate connections to '$postgresDatabase', then drop and recreate it."
# psql does not expand :variables inside --command, only in text read from stdin, so the SQL goes through a pipe.
function Invoke-DatabaseCommand([string]$Sql) {
    $Sql | & docker compose exec -T postgres psql `
        --username $postgresUser `
        --dbname template1 `
        --set ON_ERROR_STOP=1 `
        --set "target_db=$postgresDatabase"
    if ($LASTEXITCODE -ne 0) {
        exit $LASTEXITCODE
    }
}

Invoke-DatabaseCommand "SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE datname = :'target_db' AND pid <> pg_backend_pid();"
Invoke-DatabaseCommand 'DROP DATABASE IF EXISTS :"target_db";'
Invoke-DatabaseCommand 'CREATE DATABASE :"target_db";'

Write-Host ''
Write-Host '== apply migrations =='
Write-Host 'About to run: dotnet run --project backend/src/Host/TicketSystem.Api -- migrate'
& dotnet run --project backend/src/Host/TicketSystem.Api -- migrate
exit $LASTEXITCODE
