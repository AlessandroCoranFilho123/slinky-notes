# Roda todas as suítes automatizáveis em um comando só (lacuna 7 da auditoria de
# testes). UITests WinUI foram aposentadas em 28/12/2026 (.test-audit/decisoes.md):
# o testhost não empacotado não ativa a projeção WinRT; a cobertura equivalente
# vive em IntegrationTests (WinRT real), no espelho Avalonia headless e nos E2E
# manuais de Tests/automation/*.ps1.
param(
    [switch]$SkipIntegration
)

$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')

$suites = @(
    'Tests/SlinkyNotes.Tests.csproj',
    'Tests/SlinkyNotes.Avalonia.Tests/SlinkyNotes.Avalonia.Tests.csproj'
)
if (-not $SkipIntegration) {
    $suites += 'Tests/SlinkyNotes.IntegrationTests/SlinkyNotes.IntegrationTests.csproj'
}

foreach ($suite in $suites) {
    Write-Host "== $suite"
    dotnet test $suite -c Release --nologo -v q
    if ($LASTEXITCODE -ne 0) {
        Write-Host "FALHOU: $suite"
        exit $LASTEXITCODE
    }
}

Write-Host 'Todas as suítes verdes.'