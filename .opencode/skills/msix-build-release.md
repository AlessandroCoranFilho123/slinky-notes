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

Saída esperada: `SlinkyNotes\AppPackages\SlinkyNotes_<versão>_Test\SlinkyNotes_<versão>_x64.msixbundle`

## Instalação local

```powershell
Add-AppxPackage -Path <bundle> -ForceUpdateFromAnyVersion -ForceApplicationShutdown
Start-Process 'shell:AppsFolder\46cebc95-b2f1-4e6a-819f-0227204d1c62_1xsa4dc8b90qj!App'
```

## Verificação pós-instalação

```powershell
Get-AppxPackage -Name '46cebc95-b2f1-4e6a-819f-0227204d1c62' | Select-Object Name,Version,PackageFullName | Format-List
# Esperado: Version = 1.0.23.0, PackageFullName = ..._1.0.23.0_x64__1xsa4dc8b90qj
```

## Armadilhas

1. **XamlCompiler**: se o XamlCompiler falhar em qualquer build (aviso MSB3073), NÃO gere o pacote sobre o `obj/` existente — ele será empacotado com XAML inconsistente e crashará no startup (`0xc000027b`, offset `0x39dce5`). Sempre rode `--no-incremental` (ou limpe `obj/`) após qualquer falha do XamlCompiler antes de gerar o MSIX.
2. **Versão**: o MSIX não aceita mesma versão com conteúdo diferente. Bump a versão em `SlinkyNotes/Package.appxmanifest` antes de reinstalar sobre a existente.
3. **Certificado**: nunca commitar `.cer`/`.pfx` (cobertos pelo `.gitignore`). A CI gera certificado efêmero por execução (`CN=SlinkyNotes Release`).
4. **Avisos benignos**: `mspdbcmf.exe` não encontrado (pacote de símbolos) e `PRI249 DESKTOP-EVENTLOG-INSTRUMENTATION`.

## CI

- `.github/workflows/tests.yml` — testes, builds x86/x64/ARM64, MSIX x64 assinado com cert efêmero, smoke de instalação, build trimmed diagnóstico.
- `.github/workflows/release.yml` — packages assinados por arquitetura (cert efêmero `CN=SlinkyNotes Release`) publicados como release com `SlinkyNotes-Release.cer` e `Install-SlinkyNotes.ps1`.

## Exemplo de erro de build (não ignorar)

```
C:\...\Microsoft.Windows.SDK.BuildTools.MSIX.Packaging.targets(3015,5): warning : Path to `mspdbcmf.exe` could not be found.
WINAPPSDKGENERATEPROJECTPRIFILE : warning : PRI249: 0xdef00520 - Invalid qualifier: DESKTOP-EVENTLOG-INSTRUMENTATION
```
Estes dois são benignos. Qualquer erro diferente (ex.: XamlCompiler falhou) exige rebuild `--no-incremental`.

## Quando considerar a skill cumprida

- MSIX gerado com 0 erros (avisos benignos aceitáveis).
- Pacote instalado e `Get-AppxPackage` mostra a versão correta.
- App inicia normalmente (`Start-Process shell:AppsFolder\...!App` abre a janela).
- `window-snap.ps1` passa (regressão de Aero Snap).
