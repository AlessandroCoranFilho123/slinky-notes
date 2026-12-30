# Roda todas as suites automatizaveis em um comando so (lacuna 7 da auditoria de
# testes): Windows roda 3 suites (Core, UI headless Avalonia, IntegrationTests
# WinRT); Linux roda 2 com -SkipIntegration. UITests WinUI foram aposentadas em
# 28/12/2026 (.test-audit/decisoes.md) e os E2E UIA de Tests/automation/*.ps1
# sao legado WinUI (sem alvo desde a desinstalacao do MSIX em 29/12/2026).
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
    dotnet test $suite -c Release --nologo --logger "console;verbosity=minimal"
    if ($LASTEXITCODE -ne 0) {
        Write-Host "FALHOU: $suite"
        exit $LASTEXITCODE
    }
}

Write-Host 'Todas as suítes verdes.'