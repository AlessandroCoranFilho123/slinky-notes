<#
.SYNOPSIS
Empacota o Slinky Notes (Avalonia) para Windows: publica self-contained e gera um zip.
.DESCRIPTION
Uso: powershell -File scripts\build-windows-package.ps1 [-Rid win-x64] [-OutputDir dist] [-Version 0.0.0-dev]
Saída: dist\SlinkyNotes-<versao>-<rid>.zip
#>
param(
    [string]$Rid = 'win-x64',
    [string]$OutputDir = 'dist',
    [string]$Version = '0.0.0-dev'
)

$ErrorActionPreference = 'Stop'
# A release do GitHub passa a tag completa ("v1.0.24"); os artefatos usam a
# versão numérica ("1.0.24"), igual ao instalador e aos pacotes Linux/deb.
$Version = $Version -replace '^v', ''
$root = Split-Path -Parent $PSScriptRoot
$stage = Join-Path ([IO.Path]::GetTempPath()) ("slinky-pkg-" + [Guid]::NewGuid().ToString('N'))
$publish = Join-Path $stage 'publish'
New-Item -ItemType Directory -Path $publish -Force | Out-Null

try {
    dotnet publish (Join-Path $root 'SlinkyNotes.Avalonia\SlinkyNotes.Avalonia.csproj') `
        --configuration Release `
        --runtime $Rid `
        --self-contained true `
        --property:PublishReadyToRun=false `
        --property:PublishTrimmed=false `
        --output $publish `
        --nologo
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish falhou ($LASTEXITCODE)." }

    New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
    $zip = Join-Path $OutputDir "SlinkyNotes-$Version-$Rid.zip"
    if (Test-Path $zip) { Remove-Item $zip -Force }
    Compress-Archive -Path (Join-Path $publish '*') -DestinationPath $zip -CompressionLevel Optimal
    Write-Host "Pacote: $zip"
}
finally {
    if (Test-Path $stage) { Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue }
}
