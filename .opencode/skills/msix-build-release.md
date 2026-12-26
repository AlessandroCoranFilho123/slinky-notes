# Skill: msix-build-release

Receita de build, assinatura e instalação de pacotes MSIX do Slinky Notes, seguida pela CI e usada localmente para validar releases.

## Quando usar
- Gerar MSIX assinado para instalação local ou release no GitHub.
- Reinstalar o pacote de desenvolvimento na máquina após alterar o app.
- Validar que o pacote não crasha no startup (armadilha do XamlCompiler).

## Build local (Release x64, self-contained, assinado)
```powershell
dotnet build SlinkyNotes/SlinkyNotes.csproj -c Release --no-incremental `
  -p:Platform=x64 -p:RuntimeIdentifier=win-x64 `
  -p:GenerateAppxPackageOnBuild=true -p:PublishReadyToRun=false `
  -p:PublishTrimmed=false -p:WindowsAppSDKSelfContained=true `
  -p:AppxPackageSigningEnabled=true `
  -p:PackageCertificateThumbprint=307E3EC24E852C4588156FDB999433A1CCC11BC0
```
Saída: `SlinkyNotes\AppPackages\SlinkyNotes_<versão>_Test\SlinkyNotes_<versão>_x64.msixbundle`

## Instalação local
```powershell
Add-AppxPackage -Path <bundle> -ForceUpdateFromAnyVersion -ForceApplicationShutdown
Start-Process 'shell:AppsFolder\46cebc95-b2f1-4e6a-819f-0227204d1c62_1xsa4dc8b90qj!App'
```

## Armadilhas
- **XamlCompiler**: se falhar em qualquer build, NÃO gere o pacote sobre o `obj/` existente — ele será empacotado com XAML inconsistente e crashará no startup (`0xc000027b`). Sempre rode `--no-incremental` (ou limpe `obj/`) após falha do XamlCompiler.
- **Versão**: o MSIX não aceita mesma versão com conteúdo diferente. Bump a versão em `SlinkyNotes/Package.appxmanifest` antes de reinstalar sobre a existente.
- **Certificado**: nunca commitar `.cer`/`.pfx` (cobertos pelo `.gitignore`). A CI gera certificado efêmero por execução (`CN=SlinkyNotes Release`).
- **Avisos benignos**: `mspdbcmf.exe` não encontrado (símbolos) e `PRI249 DESKTOP-EVENTLOG-INSTRUMENTATION`.

## CI
- `.github/workflows/tests.yml` — testes, builds x86/x64/ARM64, MSIX x64 assinado com cert efêmero, smoke de instalação, build trimmed diagnóstico.
- `.github/workflows/release.yml` — packages assinados por arquitetura (cert efêmero `CN=SlinkyNotes Release`) publicados como release com `SlinkyNotes-Release.cer` e `Install-SlinkyNotes.ps1`.
