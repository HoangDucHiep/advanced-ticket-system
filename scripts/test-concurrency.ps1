$ErrorActionPreference = 'Stop'

$repositoryRoot = Split-Path -Parent $PSScriptRoot
$backendDirectory = Join-Path $repositoryRoot 'backend'
$solutionPath = Join-Path $backendDirectory 'TicketSystem.sln'

Write-Host 'About to run dotnet test backend/TicketSystem.sln --filter "Category=Concurrency" and forward extra arguments.'
Push-Location $backendDirectory
try {
    & dotnet test $solutionPath --filter 'Category=Concurrency' @args
    $exitCode = $LASTEXITCODE
}
finally {
    Pop-Location
}
exit $exitCode
