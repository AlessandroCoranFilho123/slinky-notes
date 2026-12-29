# Decisões da auditoria de testes

## 28/12/2026 — aposentar Tests/SlinkyNotes.UITests (rota B, pré-aprovada)

Decisão do usuário na rodada de perguntas da auditoria: "A com fallback p/ B".
A rota A foi tentada e falhou; a B foi executada.

### Evidência gathered

1. A suíte **nunca executou em lugar nenhum**: o testhost não empacotado falha na
   ativação WinRT de `Microsoft.UI.Xaml.Application` com
   `REGDB_E_CLASSNOTREG (0x80040154)` (reproduzido em 28/12 em
   `UITestFixture.cs`, linha de `Application.Start`).
2. **Não existe pacote NuGet de bootstrap** do WindowsAppSDK para C# (consulta ao
   NuGet em 28/12: nenhum resultado Microsoft). O auto-initializer do pacote
   (ModuleInitializer) não é compilado no assembly de teste; o wrapper gerenciado
   (`Microsoft.WindowsAppRuntime.Bootstrap.Net.dll`) colide com o
   ModuleInitializer do pacote (a parte DeploymentManager roda antes do bootstrap
   e falha com REGDB).
3. **Rota A tentada**: cópia do DLL nativo
   (`microsoft.windowsappsdk.foundation/.../runtimes/win-x64/native/Microsoft.WindowsAppRuntime.Bootstrap.dll`)
   para o output + P/Invoke de `MddBootstrapInitialize` com a assinatura de
   `MddBootstrap.h` (UINT, PCWSTR, PACKAGE_VERSION por valor, opções, HRESULT*).
   A suíte continua falhando com o mesmo TypeInitializationException/REGDB: o
   auto-initializer do assembly do APP roda no primeiro toque a um tipo do app e
   falha antes do registro ter efeito. Assinatura não verificável em
   documentação pública (learn.microsoft.com devolve 404 para as páginas do
   bootstrap).
4. As asserções auto-contraditórias e o cheiro de clipboard foram corrigidos
   (commit 59695e5, aprovado pelo usuário), mas nunca puderam ser executados.
   A limpeza de cheiros aprovada na mesma pergunta (Task.Delay ×4,
   `Assert.True(true)`) ficou moot com o aposentamento.

### Cobertura alternativa (por que o aposentamento não deixa buraco)

- `Tests/SlinkyNotes.IntegrationTests`: serviços WinRT reais (StorageFolder
  isolado) cobrindo recovery/sessão/recentes — a superfície WinRT de verdade.
- `Tests/SlinkyNotes.Avalonia.Tests`: espelho headless 1:1 dos comportamentos de
  `NotePage`/`Note` do WinUI (zoom, Ln/Col, clipboard, busca, substituição,
  undo/redo, salvar) — port das mesmas asserções.
- `Tests/automation/*.ps1`: E2E manual/interativo no app instalado (UIA +
  SendInput), incluindo regressões de tab-hover, theme-sync e window-snap.
- Contexto de produto: o WinUI é o produto publicado apenas até a release
  Avalonia (pendente); depois dela a superfície WinUI se aposenta de qualquer
  forma.

### Como reverter

O projeto (com as asserções corrigidas) vive no histórico: commits `7ef332b` e
`59695e5`. Retomar exige uma assinatura verificada de `MddBootstrapInitialize`
ou um runner empacotado (MSIX) para as UITests.