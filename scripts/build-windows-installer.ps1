<#
.SYNOPSIS
Gera o instalador Windows (.exe, Inno Setup) do Slinky Notes (Avalonia).

.DESCRIPTION
Publica o app self-contained (win-x64 por padrão) e compila
scripts/installer/slinkynotes.iss com o Inno Setup 6, produzindo
dist\SlinkyNotes-Setup-<versão>.exe — instalador por usuário (sem UAC), com
atalho no menu Iniciar, atalho opcional na área de trabalho e tarefa opcional
de associação de .txt (reaproveita scripts/install-file-associations.ps1).

O zip portable (SlinkyNotes-<versão>-win-x64.zip) continua sendo gerado por
scripts/build-windows-package.ps1; os dois podem ser publicados juntos.

Requer o Inno Setup (ISCC.exe). Se não houver, o script tenta instalá-lo via
Chocolatey (choco install innosetup -y); sem choco, indica o manual.

.PARAMETER Rid
Runtime identifier do publish (padrão win-x64).

.PARAMETER OutputDir
Pasta de saída do instalador (padrão dist).

.PARAMETER Version
Versão gravada no instalador (padrão 0.0.0-dev).

.PARAMETER PublishDir
Pasta de publish já existente (self-contained) para reaproveitar em vez de
publicar de novo.

.EXAMPLE
powershell -ExecutionPolicy Bypass -File scripts\build-windows-installer.ps1 -Version 1.0.24
#>
param(
    [string]$Rid = 'win-x64',
    [string]$OutputDir = 'dist',
    [string]$Version = '0.0.0-dev',
    [string]$PublishDir
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$iss = Join-Path $PSScriptRoot 'installer\slinkynotes.iss'
if (-not (Test-Path -LiteralPath $iss)) { throw "Script Inno Setup não encontrado: $iss" }

function Find-Iscc {
    $cmd = Get-Command iscc.exe -ErrorAction SilentlyContinue
    if ($cmd) { return $cmd.Source }
    $candidates = @(
        'C:\Program Files (x86)\Inno Setup 6\ISCC.exe',
        'C:\Program Files\Inno Setup 6\ISCC.exe',
        (Join-Path $env:LOCALAPPDATA 'Programs\Inno Setup 6\ISCC.exe')
    )
    foreach ($c in $candidates) { if (Test-Path -LiteralPath $c) { return $c } }
    return $null
}

$stage = $null
try {
    if (-not $PublishDir) {
        $stage = Join-Path ([IO.Path]::GetTempPath()) ("slinky-inst-" + [Guid]::NewGuid().ToString('N'))
        $PublishDir = Join-Path $stage 'publish'
        New-Item -ItemType Directory -Path $PublishDir -Force | Out-Null
        dotnet publish (Join-Path $root 'SlinkyNotes.Avalonia\SlinkyNotes.Avalonia.csproj') `
            --configuration Release `
            --runtime $Rid `
            --self-contained true `
            --property:PublishReadyToRun=false `
            --property:PublishTrimmed=false `
            --output $PublishDir `
            --nologo
        if ($LASTEXITCODE -ne 0) { throw "dotnet publish falhou ($LASTEXITCODE)." }
    }
    if (-not (Test-Path -LiteralPath (Join-Path $PublishDir 'SlinkyNotes.exe'))) {
        throw "Publish sem SlinkyNotes.exe em $PublishDir"
    }

    $iscc = Find-Iscc
    if (-not $iscc) {
        $choco = Get-Command choco.exe -ErrorAction SilentlyContinue
        if ($choco) {
            Write-Host 'Inno Setup ausente; instalando via Chocolatey...'
            & $choco.Source install innosetup -y
            if ($LASTEXITCODE -ne 0) { throw "choco install innosetup falhou ($LASTEXITCODE)." }
            $iscc = Find-Iscc
        }
        if (-not $iscc) {
            throw @"
Inno Setup 6 não encontrado (ISCC.exe). Instale em:
  https://jrsoftware.org/ishelp/index.php?topic=setupcmdline
ou rode: choco install innosetup -y
"@
        }
    }

    New-Item -ItemType Directory -Path $OutputDir -Force | Out-Null
    $OutputDir = (Resolve-Path -LiteralPath $OutputDir).Path
    # A tag do release vem como "v1.0.24"; AppVersion/VersionInfoVersion do
    # Inno e o nome do instalador usam a versão numérica ("1.0.24").
    $VerNum = $Version -replace '^v', ''
    $outFile = Join-Path $OutputDir "SlinkyNotes-Setup-$VerNum.exe"

    Write-Host "Compilando instalador: $outFile"
    # /O define o diretório de saída e /F o NOME BASE do artefato (sem caminho
    # e sem .exe — o ISCC acrescenta a extensão). Passar o caminho completo
    # com .exe em /F faz o compilador rejeitar OutputBaseFilename (caracteres
    # de caminho no nome base).
    & $iscc `
        "/DSourceDir=$PublishDir" `
        "/DVersion=$VerNum" `
        "/O$OutputDir" `
        "/FSlinkyNotes-Setup-$VerNum" `
        $iss
    if ($LASTEXITCODE -ne 0) { throw "ISCC falhou ($LASTEXITCODE)." }

    if (-not (Test-Path -LiteralPath $outFile)) {
        # Alguns builds do Inno gravam em OutputDir do script; procura e move.
        $found = Get-ChildItem -Path (Join-Path $root 'dist') -Filter "SlinkyNotes-Setup-$VerNum.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
        if (-not $found) {
            $found = Get-ChildItem -Path $OutputDir -Filter "SlinkyNotes-Setup-*.exe" -ErrorAction SilentlyContinue | Select-Object -First 1
        }
        if ($found) {
            Move-Item -LiteralPath $found.FullName -Destination $outFile -Force
        } else {
            throw "Instalador não gerado (esperado em $outFile)."
        }
    }

    Write-Host "Instalador: $outFile"
}
finally {
    if ($stage -and (Test-Path -LiteralPath $stage)) { Remove-Item -Recurse -Force -LiteralPath $stage -ErrorAction SilentlyContinue }
}
