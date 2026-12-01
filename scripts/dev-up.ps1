$ErrorActionPreference = 'Stop'

$scriptDirectory = $PSScriptRoot
$repositoryRoot = Split-Path -Parent $scriptDirectory
Set-Location $repositoryRoot

Write-Host "Preparing local development services from $repositoryRoot"
if (-not (Test-Path -LiteralPath '.env' -PathType Leaf)) {
    if (Test-Path -LiteralPath '.env.example' -PathType Leaf) {
        Write-Host 'About to copy .env.example to .env'
        Copy-Item -LiteralPath '.env.example' -Destination '.env'
    }
    else {
        [Console]::Error.WriteLine('Cannot start Compose: .env is missing and .env.example is unavailable.')
        [Console]::Error.WriteLine('Create .env with the required variables: POSTGRES_PASSWORD, PGADMIN_DEFAULT_EMAIL, PGADMIN_DEFAULT_PASSWORD.')
        exit 1
    }
}

Write-Host 'About to run: docker compose up -d --wait'
& docker compose up -d --wait
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

$services = @(& docker compose config --services)
if ($LASTEXITCODE -ne 0) {
    exit $LASTEXITCODE
}

Write-Host ''
Write-Host 'Development service endpoints:'
Write-Host '  Postgres:  localhost:5432'
Write-Host '  Redis:     localhost:6379'
Write-Host '  pgAdmin:   http://localhost:5050'
Write-Host '  Mailpit SMTP: localhost:1025'
Write-Host '  Mailpit UI:   http://localhost:8025'
if ($services -notcontains 'mailpit') {
    [Console]::Error.WriteLine('Note: mailpit is not defined in the current docker-compose.yml; its endpoints are not running.')
}
