# Roda todas as suites automatizaveis em um comando so: Core (SlinkyNotes.Tests)
# e UI headless do Avalonia (SlinkyNotes.Avalonia.Tests). O legado WinUI 3 (projeto,
# IntegrationTests WinRT e E2E UIA de Tests/automation) foi removido do repo em
# 01/01/2027 — o produto e o app Avalonia, coberto por estas duas suites no CI
# (Windows e Linux).
$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')

$suites = @(
    'Tests/SlinkyNotes.Tests.csproj',
    'Tests/SlinkyNotes.Avalonia.Tests/SlinkyNotes.Avalonia.Tests.csproj'
)

foreach ($suite in $suites) {
    Write-Host "== $suite"
    dotnet test $suite -c Release --nologo --logger "console;verbosity=minimal"
    if ($LASTEXITCODE -ne 0) {
        Write-Host "FALHOU: $suite"
        exit $LASTEXITCODE
    }
}

Write-Host 'Todas as suítes verdes.'
