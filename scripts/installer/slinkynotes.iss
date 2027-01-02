; ---------------------------------------------------------------------------
; Instalador do Slinky Notes (Windows x64, por usuário — sem UAC/admin).
;
; Compilação (normalmente via scripts/build-windows-installer.ps1):
;   iscc /DSourceDir=<pasta publish self-contained> /DVersion=<versão> slinkynotes.iss
;
; Saída: dist\SlinkyNotes-Setup-<versão>.exe
;
; Instala em %LOCALAPPDATA%\Programs\SlinkyNotes, cria atalho no menu Iniciar
; (opcional: área de trabalho) e, se a tarefa de associação estiver marcada,
; registra os tipos de texto/código (lista padrão do
; install-file-associations.ps1), o verbo Editar (inclusive de .bat/.cmd, sem
; trocar o duplo clique) e o menu Novo de .txt, reaproveitando
; scripts/install-file-associations.ps1 (o mesmo script reversível usado
; localmente; a desinstalação reverte com a mesma lista padrão).
; ---------------------------------------------------------------------------

#ifndef SourceDir
  #define SourceDir ..\publish
#endif
#ifndef Version
  #define Version 0.0.0
#endif

#define MyAppName "Slinky Notes"
#define MyAppExeName "SlinkyNotes.exe"

[Setup]
; AppId estável e próprio do instalador Avalonia (não é o GUID do MSIX legado).
; GUID literal: no Inno, "{" e escapam como "{{" (um "{" abre constante).
AppId={{8FEB6BAB-76A7-42DF-9DAC-CEA02977E9CA}
AppName={#MyAppName}
AppVersion={#Version}
VersionInfoVersion={#Version}.0
VersionInfoProductName={#MyAppName}
VersionInfoCompany=Alessandro Coran Filho
VersionInfoDescription=Editor de texto leve
DefaultDirName={localappdata}\Programs\SlinkyNotes
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\..\dist
OutputBaseFilename=SlinkyNotes-Setup-{#Version}
SetupIconFile=..\..\SlinkyNotes.Avalonia\Assets\AppIcon.ico
UninstallDisplayName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName}
WizardStyle=modern
ShowLanguageDialog=no
CloseApplications=yes

[Tasks]
Name: "desktopicon"; Description: "Criar atalho na área de trabalho"; Flags: unchecked
Name: "txtassoc"; Description: "Associar tipos de texto/código ao Slinky Notes (abrir, Editar, ícone, menu Novo de .txt e Editar em .bat/.cmd)"

[Files]
; Conteúdo do publish self-contained (SlinkyNotes.exe + runtime + Avalonia/Skia).
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
; Script de associação (reversível) empacotado para a tarefa txtassoc.
Source: "..\install-file-associations.ps1"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "Executar {#MyAppName}"; Flags: nowait postinstall skipifsilent
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -File ""{app}\install-file-associations.ps1"" -ExePath ""{app}\{#MyAppExeName}"""; Flags: runhidden postinstall; Tasks: txtassoc; StatusMsg: "Registrando a associação de .txt..."

[UninstallRun]
; Sem filtro de Tasks: a reversão do ps1 é idempotente e remove apenas chaves
; Slinky (e overrides de Editar que ele próprio criou); rodar sempre garante a
; limpeza mesmo se o estado da tarefa não for lembrado pelo uninstaller.
Filename: "powershell.exe"; Parameters: "-NoProfile -ExecutionPolicy Bypass -File ""{app}\install-file-associations.ps1"" -Uninstall"; Flags: runhidden; RunOnceId: "slinkynotes-unassoc"
