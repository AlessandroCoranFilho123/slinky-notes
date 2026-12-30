<#
.SYNOPSIS
  Registra o Slinky Notes (Avalonia, exe nao empacotado) como associacao de
  arquivos de texto no Windows: icone do arquivo, opener padrao, item do menu
  "Novo" e presenca na lista "Abrir com". Escopo: HKCU (por usuario, sem admin).

.DESCRIPTION
  O exe Avalonia nao e empacotado (MSIX), entao o Windows nao cria associacoes
  sozinho. Este script:
    1. Cria o ProgId SlinkyNotes<ext> (ex. SlinkyNotes.txt) com DefaultIcon
       apontando para o icone do exe, shell\open\command abrindo o Slinky e
       ShellNew (NullFile + ItemName) para o menu "Novo".
    2. Aponta a extensao (ex. .txt) para esse ProgId em HKCU\Software\Classes,
       sobrescrevendo o txtfile do sistema (icone + opener ficam do Slinky).
    3. Registra HKCU\Software\Classes\Applications\SlinkyNotes.exe com
       SupportedTypes, para o Slinky aparecer como recomendado em "Abrir com".
    4. Acrescenta o ProgId em FileExts\<ext>\OpenWithProgids e remove ProgIds
       orfaos conhecidos (ex. "ZCode Text").
    5. Remove o UserChoice orfao da extensao (aponta para pacote AppX
       desinstalado), para que a associacao por ProgId governe o padrao.

  Antes de aplicar, exporta os valores alterados para
  %TEMP%\opencode\slinky-assoc-backup-<timestamp>\. A reversao esta em -Uninstall.

.PARAMETER Uninstall
  Reverte: remove o ProgId, o valor padrao da extensao, a entrada em
  OpenWithProgids e o UserChoice, devolvendo a extensao ao padrao do sistema.

.PARAMETER Extensions
  Extensoes a registrar. Padrao: .txt. Ex.: -Extensions .txt,.md,.log

.PARAMETER ExePath
  Caminho do SlinkyNotes.exe. Padrao:
  %LOCALAPPDATA%\Programs\SlinkyNotes\SlinkyNotes.exe

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File scripts\install-file-associations.ps1
  powershell -ExecutionPolicy Bypass -File scripts\install-file-associations.ps1 -Uninstall
#>
param(
    [switch]$Uninstall,
    [string[]]$Extensions = @('.txt'),
    [string]$ExePath,
    [string]$ProgIdPrefix = 'SlinkyNotes',
    [string]$DisplayName = 'Slinky Notes'
)

$ErrorActionPreference = 'Stop'

if (-not $ExePath) {
    $ExePath = Join-Path $env:LOCALAPPDATA 'Programs\SlinkyNotes\SlinkyNotes.exe'
}
if (-not (Test-Path -LiteralPath $ExePath)) {
    throw "Executable nao encontrado: $ExePath (informe com -ExePath)."
}

$regRoot   = 'Software\Classes'
$feRoot    = 'Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts'
$appKey    = "$regRoot\Applications\SlinkyNotes.exe"
$backupDir = Join-Path $env:TEMP 'opencode'
$stamp     = Get-Date -Format 'yyyyMMdd-HHmmss'
$bkpRoot   = Join-Path $backupDir "slinky-assoc-backup-$stamp"

$reg = [Microsoft.Win32.Registry]
$hkcu = $reg::CurrentUser

function Get-ProgId([string]$ext) { return $ProgIdPrefix + $ext }

# ---------- REVERSAO ----------
if ($Uninstall) {
    foreach ($ext in $Extensions) {
        $progId = Get-ProgId $ext

        $progPath = "$regRoot\$progId"
        if ($hkcu.OpenSubKey($progPath)) {
            $hkcu.DeleteSubKeyTree($progPath, $false)
            Write-Host "Removido ProgId: $progPath"
        }

        $extKey = $hkcu.OpenSubKey("$regRoot\$ext", $true)
        if ($extKey) {
            $extKey.DeleteValue('', $false)   # volta a herdar o ProgId do sistema (HKLM)
            $extKey.Close()
        }

        $owp = $hkcu.OpenSubKey("$feRoot\$ext\OpenWithProgids", $true)
        if ($owp) {
            $owp.DeleteValue($progId, $false)
            $owp.Close()
        }

        # O UserChoice nao e tocado na reversao: ele e pre-existente e protegido
        # pelo Windows (ACE Deny SetValue), entao nao da para remover por script e
        # Ele tambem nao fazia parte do estado anterior a esta associacao.

        $app = $hkcu.OpenSubKey($appKey, $true)
        if ($app) {
            $st = $app.GetValue('SupportedTypes')
            if ($st -is [string[]]) {
                $rest = @($st | Where-Object { $_ -ne $ext })
                if ($rest.Count -eq 0) {
                    $app.DeleteValue('SupportedTypes', $false)
                } else {
                    $app.SetValue('SupportedTypes', $rest, [Microsoft.Win32.RegistryValueKind]::MultiString)
                }
            }
            $app.Close()
        }
        Write-Host "Revertido: $ext"
    }
    & ie4uinit.exe -show 2>$null | Out-Null
    Write-Host 'Reversao concluida.'
    exit 0
}

# ---------- INSTALACAO ----------
New-Item -ItemType Directory -Path $bkpRoot -Force | Out-Null

function Export-IfPresent([string]$regPath, [string]$file) {
    # reg.exe export falha (e quebra o pipeline) se a chave nao existir; so exporta se houver.
    $netPath = $regPath -replace '^HKCU\\', 'Software\'
    if ($hkcu.OpenSubKey($netPath)) {
        & reg.exe export $regPath $file /y 2>$null | Out-Null
    }
}

foreach ($ext in $Extensions) {
    $progId = Get-ProgId $ext
    Export-IfPresent "HKCU\$regRoot\$ext"           (Join-Path $bkpRoot "classes$ext.reg")
    Export-IfPresent "HKCU\$regRoot\$progId"        (Join-Path $bkpRoot "progid$ext.reg")
    Export-IfPresent "HKCU\$feRoot\$ext\UserChoice" (Join-Path $bkpRoot "userchoice$ext.reg")
}
Write-Host "Backup gravado em: $bkpRoot"

foreach ($ext in $Extensions) {
    $progId = Get-ProgId $ext

    # 1. ProgId (icone + opener + ShellNew)
    $p = $hkcu.CreateSubKey("$regRoot\$progId")
    $p.SetValue('', 'Texto do Slinky Notes', [Microsoft.Win32.RegistryValueKind]::String)
    $p.SetValue('FriendlyTypeName', 'Texto do Slinky Notes', [Microsoft.Win32.RegistryValueKind]::String)

    $di = $p.CreateSubKey('DefaultIcon')
    $di.SetValue('', "`"$ExePath`",0", [Microsoft.Win32.RegistryValueKind]::String)
    $di.Close()

    $open = $p.CreateSubKey('shell\open')
    $open.SetValue('', 'Abrir', [Microsoft.Win32.RegistryValueKind]::String)
    $cmd = $open.CreateSubKey('command')
    $cmd.SetValue('', "`"$ExePath`" ""%1""", [Microsoft.Win32.RegistryValueKind]::String)
    $cmd.Close(); $open.Close()

    $sn = $p.CreateSubKey('ShellNew')
    $sn.SetValue('NullFile', [string]::Empty, [Microsoft.Win32.RegistryValueKind]::String)
    $sn.SetValue('ItemName', 'Documento de texto', [Microsoft.Win32.RegistryValueKind]::String)
    $sn.Close()
    $p.Close()

    # 2. Extensao -> ProgId (HKCU sobrescreve o txtfile do sistema)
    $ek = $hkcu.CreateSubKey("$regRoot\$ext")
    $ek.SetValue('', $progId, [Microsoft.Win32.RegistryValueKind]::String)
    $ek.Close()

    # 3. Applications\SlinkyNotes.exe (recomendacao "Abrir com")
    $app = $hkcu.CreateSubKey($appKey)
    $app.SetValue('', $DisplayName, [Microsoft.Win32.RegistryValueKind]::String)
    $app.SetValue('FriendlyAppName', $DisplayName, [Microsoft.Win32.RegistryValueKind]::String)
    $acmd = $app.CreateSubKey('shell\open\command')
    $acmd.SetValue('', "`"$ExePath`" ""%1""", [Microsoft.Win32.RegistryValueKind]::String)
    $acmd.Close()
    $st = @($app.GetValue('SupportedTypes')) | Where-Object { $_ }
    if ($st -notcontains $ext) {
        $st = @($st) + [string[]]@($ext)
    }
    $app.SetValue('SupportedTypes', [string[]]$st, [Microsoft.Win32.RegistryValueKind]::MultiString)
    $app.Close()

    # 4. OpenWithProgids: acrescenta o ProgId e limpa orfaos conhecidos
    $owpPath = "$feRoot\$ext\OpenWithProgids"
    if (-not $hkcu.OpenSubKey($owpPath)) { $hkcu.CreateSubKey($owpPath).Close() }
    & reg.exe add "HKCU\$owpPath" /v $progId /t REG_NONE /f | Out-Null
    foreach ($orphan in @('ZCode Text')) {
        if ($hkcu.OpenSubKey($owpPath).GetValueNames() -contains $orphan) {
            & reg.exe delete "HKCU\$owpPath" /v $orphan /f 2>$null | Out-Null
        }
    }

    # 5. UserChoice: o Windows PROTEGE esta chave (gravacao/exclusao negadas por
    #    script - OpenSubKey(write) retorna "Acesso nao permitido"). Se restar um
    #    UserChoice orfao (aponta para ProgId de pacote desinstalado), o app
    #    padrao precisa ser confirmado UMA vez pelo usuario. Tentamos remover e
    #    verificamos; se continuar, orientamos o passo manual.
    $ucPath = "$feRoot\$ext\UserChoice"
    if ($hkcu.OpenSubKey($ucPath)) {
        try { $hkcu.DeleteSubKeyTree($ucPath, $false) } catch { }
        if ($hkcu.OpenSubKey($ucPath)) {
            Write-Host "Aviso: o UserChoice de $ext e protegido pelo Windows (nao da para remover por script)."
            Write-Host "      Defina o padrao uma vez: botao direito em um $ext > Abrir com > Escolher outro aplicativo > $DisplayName > Sempre."
        } else {
            Write-Host "UserChoice orfao removido: $ext"
        }
    }

    Write-Host "Registrado: $ext -> $progId (opener + icone + Novo + Abrir com)"
}

& ie4uinit.exe -show 2>$null | Out-Null
Write-Host 'Concluido. Se o icone nao atualizar de imediato, de F5 no Explorer ou reinicie o Explorer.'
Write-Host "Para reverter: powershell -ExecutionPolicy Bypass -File scripts\install-file-associations.ps1 -Uninstall"