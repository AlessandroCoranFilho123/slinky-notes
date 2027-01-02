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
  Extensoes de texto/codigo para associar POR COMPLETO (ProgId, icone, abrir,
  Editar, Abrir-com). Padrao: a lista canonica herdada do manifesto MSIX (72
  tipos). Aceita lista do PowerShell ou string separada por virgula/ponto-e-virgula.

.PARAMETER EditOnlyExtensions
  Extensoes que NAO devem ter o abrir padrao alterado (duplo clique continua
  executando): apenas o verbo Editar do ProgId do sistema e redirecionado.
  Padrao: .bat e .cmd (batfile/cmdfile).

.PARAMETER NewMenuExtensions
  Extensoes que ganham a chave ShellNew (menu Novo). Padrao: apenas .txt, para
  nao poluir o menu Novo com dezenas de tipos de codigo.

.PARAMETER ExePath
  Caminho do SlinkyNotes.exe. Padrao:
  %LOCALAPPDATA%\Programs\SlinkyNotes\SlinkyNotes.exe

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File scripts\install-file-associations.ps1
  powershell -ExecutionPolicy Bypass -File scripts\install-file-associations.ps1 -Uninstall
  powershell -ExecutionPolicy Bypass -File scripts\install-file-associations.ps1 -Extensions .txt,.md,.log
#>
param(
    [switch]$Uninstall,
    [string[]]$Extensions = @(
        '.txt', '.text', '.md', '.markdown', '.log', '.nfo', '.ini', '.cfg', '.conf', '.config', '.properties', '.props', '.toml',
        '.json', '.jsonc', '.xml', '.xsd', '.xsl', '.xslt', '.yaml', '.yml', '.csv', '.tsv',
        '.html', '.htm', '.css', '.scss', '.less', '.js', '.mjs', '.cjs', '.jsx', '.ts', '.tsx', '.vue', '.svelte',
        '.cs', '.csproj', '.sln', '.targets', '.java', '.kt', '.kts', '.gradle', '.groovy',
        '.c', '.h', '.cpp', '.hpp', '.cc', '.cxx', '.go', '.rs', '.rb', '.php', '.pl', '.py', '.lua', '.r',
        '.sh', '.bash', '.zsh', '.ps1', '.psm1', '.sql', '.tex', '.rst', '.patch', '.diff',
        '.srt', '.vtt', '.env', '.gitignore', '.gitattributes', '.editorconfig'
    ),
    [string[]]$EditOnlyExtensions = @('.bat', '.cmd'),
    [string[]]$NewMenuExtensions = @('.txt'),
    [string]$ExePath,
    [string]$ProgIdPrefix = 'SlinkyNotes',
    [string]$DisplayName = 'Slinky Notes'
)

$ErrorActionPreference = 'Stop'

# Aceita tanto arrays reais quanto uma unica string " .txt,.md " (o .iss e a
# linha de comando podem passar a lista como um so argumento).
function Normalize-ExtList {
    param([string[]]$List)
    @($List |
        ForEach-Object { $_ -split '[;,]' } |
        ForEach-Object {
            $e = $_.Trim().ToLowerInvariant()
            if ($e -and -not $e.StartsWith('.')) { $e = '.' + $e }
            $e
        } |
        Where-Object { $_ } |
        Select-Object -Unique)
}

$Extensions         = Normalize-ExtList $Extensions
$EditOnlyExtensions = Normalize-ExtList $EditOnlyExtensions
$NewMenuExtensions  = Normalize-ExtList $NewMenuExtensions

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

    # Reverte o override do verbo Editar de .bat/.cmd (o ProgId do sistema
    # (batfile/cmdfile) em HKLM nao e tocado; removemos so a arvore HKCU).
    foreach ($ext in $EditOnlyExtensions) {
        $systemProgId = switch ($ext) {
            '.bat' { 'batfile' }
            '.cmd' { 'cmdfile' }
            default { $null }
        }

        if ($systemProgId) {
            $editPath = "$regRoot\$systemProgId\shell\edit"
            if ($hkcu.OpenSubKey($editPath)) {
                $hkcu.DeleteSubKeyTree($editPath, $false)
                Write-Host "Removido override de Editar: $editPath"
            }
        }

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
        Write-Host "Revertido (editar-only): $ext"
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
foreach ($ext in $EditOnlyExtensions) {
    $systemProgId = switch ($ext) { '.bat' { 'batfile' } '.cmd' { 'cmdfile' } default { $null } }
    if ($systemProgId) {
        Export-IfPresent "HKCU\$regRoot\$systemProgId\shell\edit" (Join-Path $bkpRoot "edit$ext.reg")
    }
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

    # Verbo "Editar" no menu de contexto (o WinUI legado dependia do verbo do
    # sistema, que abria o Notepad; aqui o ProgId e nosso, entao o verbo e nosso).
    $edit = $p.CreateSubKey('shell\edit')
    $edit.SetValue('', 'Editar', [Microsoft.Win32.RegistryValueKind]::String)
    $ecmd = $edit.CreateSubKey('command')
    $ecmd.SetValue('', "`"$ExePath`" ""%1""", [Microsoft.Win32.RegistryValueKind]::String)
    $ecmd.Close(); $edit.Close()

    # ShellNew so para as extensoes do menu Novo (por padrao apenas .txt):
    # criar ShellNew para dezenas de extensoes poluiria o menu.
    if ($NewMenuExtensions -contains $ext) {
        $sn = $p.CreateSubKey('ShellNew')
        $sn.SetValue('NullFile', [string]::Empty, [Microsoft.Win32.RegistryValueKind]::String)
        $sn.SetValue('ItemName', 'Documento de texto', [Microsoft.Win32.RegistryValueKind]::String)
        $sn.Close()
    }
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

    Write-Host "Registrado: $ext -> $progId (abrir + Editar + icone + Abrir com)$(if ($NewMenuExtensions -contains $ext) { ' + Novo' })"
}

# ---------- TIPOS EDIT-ONLY (.bat/.cmd): sem sequestrar o duplo clique ----------
# O duplo clique em .bat/.cmd continua executando (ProgId do sistema batfile/
# cmdfile, open/runas intocados). Apenas o comando do verbo "Editar" e
# redirecionado para o Slinky, e o app entra em "Abrir com" (SupportedTypes).
foreach ($ext in $EditOnlyExtensions) {
    $systemProgId = switch ($ext) {
        '.bat' { 'batfile' }
        '.cmd' { 'cmdfile' }
        default { $null }
    }

    if ($systemProgId) {
        $editCmd = "$regRoot\$systemProgId\shell\edit\command"
        $ec = $hkcu.CreateSubKey($editCmd)
        $ec.SetValue('', "`"$ExePath`" ""%1""", [Microsoft.Win32.RegistryValueKind]::String)
        $ec.Close()
        Write-Host "Verbo Editar de $ext ($systemProgId) -> Slinky Notes"
    }

    $app = $hkcu.CreateSubKey($appKey)
    $app.SetValue('', $DisplayName, [Microsoft.Win32.RegistryValueKind]::String)
    $app.SetValue('FriendlyAppName', $DisplayName, [Microsoft.Win32.RegistryValueKind]::String)
    $st = @($app.GetValue('SupportedTypes')) | Where-Object { $_ }
    if ($st -notcontains $ext) {
        $st = @($st) + [string[]]@($ext)
    }
    $app.SetValue('SupportedTypes', [string[]]$st, [Microsoft.Win32.RegistryValueKind]::MultiString)
    $app.Close()

    Write-Host "Registrado (editar-only): $ext (open do sistema preservado)"
}

& ie4uinit.exe -show 2>$null | Out-Null
Write-Host 'Concluido. Se o icone nao atualizar de imediato, de F5 no Explorer ou reinicie o Explorer.'
Write-Host "Para reverter: powershell -ExecutionPolicy Bypass -File scripts\install-file-associations.ps1 -Uninstall"