# Slinky Notes

<p align="center">
  <a href="https://slinky-notes-site.vercel.app/"><img src="https://img.shields.io/badge/SITE-c8401f?style=for-the-badge" alt="SITE"></a>
</p>

Um editor de texto leve para Windows, feito com WinUI 3. Nasceu da vontade de ter algo do tamanho e da simplicidade do Bloco de Notas clássico, com suporte nativo a `.txt` e abas, em vez de uma janela por arquivo.

A reescrita multiplataforma em **Avalonia UI 12.2.2** (Windows e Linux, mesmo código-fonte, compartilhando `SlinkyNotes.Core`) preserva a aparência e o comportamento do app WinUI e está pronta para publicação com pacotes próprios; o app WinUI 3 continua sendo o produto publicado até a release dessa versão. Detalhes técnicos e evidências: [`docs/AVALONIA.md`](docs/AVALONIA.md).

![Janela principal do Slinky Notes: abas, superfície de edição e barra de status](docs/assets/readme/editor-claro.png)

## Funcionalidades

- Abas — várias notas na mesma janela.
- Documentos de texto (`.txt`, `.log`, `.ini`, `.json`, `.csv`, `.md`, configuração e código-fonte), com uma superfície de edição simples e rápida. Tab indenta dentro do editor; Shift+Tab continua movendo o foco.
- Abrir arquivos por duplo clique/“Abrir com” no Explorer (associação registrada para os tipos de texto suportados), por linha de comando (`SlinkyNotes.exe "arquivo.txt"`) e por drag & drop na janela. Com a janela minimizada, abrir um arquivo a restaura.
- 5 temas (Claro Padrão/Amarelado, Escuro Padrão/Azulado/Dracula), todos com contraste WCAG AA verificado; o tema escolhido se aplica às outras janelas ao ativá-las.
- Localizar / Localizar e substituir.
- Impressão com margens, orientação e escala configuráveis.
- Recuperação automática de conteúdo não salvo após fechamento inesperado, reconectada ao arquivo original.
- Barra de status do editor (linha/coluna, codificação, fim de linha, quantidade de caracteres) e título da janela acompanhando a aba ativa.
- Menu completo (Arquivo / Editar) com atalhos de teclado reais.

## Temas

Cinco temas com contraste WCAG AA verificado — o tema claro está na captura acima; os demais:

<p>
  <img src="docs/assets/readme/tema-amarelado.png" alt="Tema amarelado" width="48%">
  <img src="docs/assets/readme/tema-escuro.png" alt="Tema escuro" width="48%">
</p>
<p>
  <img src="docs/assets/readme/tema-azulado.png" alt="Tema azulado" width="48%">
  <img src="docs/assets/readme/tema-dracula.png" alt="Tema Dracula" width="48%">
</p>

## Como compilar

1. Instale o [Visual Studio](https://visualstudio.microsoft.com/) (Community serve).
2. No instalador, em **Cargas de trabalho**, marque **Desenvolvimento de aplicativo WinUI**.
3. Se o restore de pacotes reclamar não encontrando `Microsoft.WindowsAppSDK` ou `Microsoft.Windows.SDK.NET.Ref`, adicione o NuGet.org como fonte em **Ferramentas → Opções → Gerenciador de Pacotes NuGet → Fontes de Pacotes** (`https://api.nuget.org/v3/index.json`), caso ainda não esteja lá.
4. Abra `SlinkyNotes.slnx` e rode com F5.

Requer Windows 10 versão 1809 (build 17763) ou mais recente e Visual Studio
17.13 ou mais recente, com o workload de WinUI instalado. O perfil suportado é
o empacotado (`SlinkyNotes (Package)`); o perfil sem pacote foi removido porque a
persistência usa APIs de armazenamento com identidade de pacote.

### Versão Avalonia (Windows e Linux)

Requer apenas o SDK .NET 10 (não precisa do workload WinUI):

```bash
# Compilar e executar
dotnet build SlinkyNotes.Avalonia/SlinkyNotes.Avalonia.csproj -c Release
./SlinkyNotes.Avalonia/bin/Release/net10.0/SlinkyNotes.exe   # no Linux: SlinkyNotes

# Testes (Core e UI headless do Avalonia)
dotnet test Tests/SlinkyNotes.Tests.csproj -c Release
dotnet test Tests/SlinkyNotes.Avalonia.Tests/SlinkyNotes.Avalonia.Tests.csproj -c Release

# Gerar pacotes
powershell -File scripts/build-windows-package.ps1 -OutputDir dist
bash scripts/build-linux-package.sh linux-x64 dist 0.0.0-dev
```

No Windows o pacote é um `.zip` self-contained (`SlinkyNotes-<versão>-win-x64.zip`).
No Linux o `tar.gz` traz `install.sh`, que instala em `~/.local/share/SlinkyNotes`
com atalho em `~/.local/bin/slinky-notes`, entrada no menu de aplicativos e ícone;
quando há `dpkg-deb`, também é gerado um `.deb`. O workflow de release publica
esses pacotes junto com os MSIXbundle.

## Como instalar localmente

No Windows, execute `instalar-slinkynotes.bat` na raiz do repositório. O script restaura as dependências, gera um pacote MSIX self-contained para a arquitetura da máquina, assina-o com um certificado de desenvolvimento local e instala o Slinky Notes para o usuário atual. Na primeira instalação, o Windows pode solicitar elevação para confiar no certificado de desenvolvimento; isso também é necessário para reinstalações.

Para apenas gerar o pacote sem instalar, execute `instalar-slinkynotes.bat --build-only`. O arquivo será criado em `SlinkyNotes/AppPackages`.

Se a instalação falhar, consulte [`docs/INSTALACAO-MSIX.md`](docs/INSTALACAO-MSIX.md): ele mapeia os erros do AppX (confiança de certificado, conflito de identidade entre builds locais e de release) às causas raiz verificadas e à receita de instalação que funciona. Orientação de trabalho para agentes de IA está em [`AGENTS.md`](AGENTS.md).

O certificado de desenvolvimento é criado ou reutilizado no armazenamento do usuário atual (`CN=Alessandro`) e não é enviado para nenhum lugar. O script usa um certificado compatível com assinatura de pacotes, registra-o em `TrustedPeople` por meio do instalador de desenvolvimento do Windows e pode solicitar confirmação do UAC. Se o Windows bloquear sideloading, habilite o **Modo de Desenvolvedor** em **Configurações → Sistema → Para desenvolvedores**.

Durante a instalação local, o certificado autoassinado é registrado em
`TrustedPeople` do computador para que o Windows aceite a assinatura do MSIX
(`Root` não é necessário — comprovado por experimento em
[`docs/auditorias/AUDITORIA-CERTIFICADOS-2026-11-02.md`](docs/auditorias/AUDITORIA-CERTIFICADOS-2026-11-02.md)).
Esse certificado é apenas de desenvolvimento; não é usado nos pacotes de distribuição.

Para instalar um pacote publicado, baixe na [release mais recente](https://github.com/AlessandroCoranFilho123/slinky-notes/releases/latest) o `.msixbundle`, `SlinkyNotes-Release.cer` e `Install-SlinkyNotes.ps1` na mesma pasta. Execute `Install-SlinkyNotes.ps1` e aceite o UAC: ele valida que o certificado é o signatário do pacote, registra-o em `TrustedPeople` (não em `Root` — comprovado suficiente para MSIX; ver `docs/auditorias/AUDITORIA-CERTIFICADOS-2026-11-02.md`), remove somente o pacote de identidade do Slinky Notes e instala.
Para a versão Avalonia, use o `.zip` para Windows (extraia e execute `SlinkyNotes.exe`) ou o `tar.gz`/`.deb` para Linux (extraia e execute `install.sh`, ou instale o `.deb`).
Para removê-lo, abra `certmgr.msc` ou o Gerenciador de Certificados do computador e
remova os certificados `CN=Alessandro` que foram criados para o Slinky Notes.

## Testes

Os testes automatizados (`SlinkyNotes.Tests`, xUnit) cobrem busca/substituição, contraste WCAG, estados de abas, transições entre temas e leitura/escrita de texto com diferentes codificações e finais de linha. O projeto `Tests/SlinkyNotes.Avalonia.Tests` (xUnit v3 + `Avalonia.Headless.XUnit`) cobre a UI do app Avalonia sem abrir janela: `NotePage`, busca, diálogos, tema, impressão e `MainWindow` (abas, menus, atalhos, sessão, drag & drop). O workflow do GitHub Actions executa os testes e também compila o aplicativo WinUI x64 em Release; um job em Linux roda os testes headless e empacota a versão Avalonia.

O CI também valida builds x86, x64 e ARM64, gera e inspeciona o MSIX x64, executa
um smoke test de instalação do pacote e compila o aplicativo com trimming habilitado.
Cenários de interação que exigem janela real (recovery E2E, tema entre duas
instâncias, codificações, stress) têm scripts de automação UIA versionados em
[`Tests/automation/`](Tests/automation/README.md) — execuções manuais nesta
máquina, por instabilidade conhecida de timing/reativação MSIX em CI.

O pacote de produção permanece sem trimming deliberadamente: os codecs de sessão,
recovery e arquivos recentes ainda usam `System.Text.Json` reflexivo. O build
trimmed continua disponível na CI como diagnóstico, não como artefato de release.

### Persistência de documentos

O editor mantém o texto internamente com finais de linha `LF`. Ao abrir um arquivo,
o Slinky Notes detecta UTF-8, UTF-8 com BOM, UTF-16 LE/BE e Windows-1252, preservando a
codificação, o BOM e o estilo de final de linha ao salvar. Novos documentos usam
UTF-8 sem BOM e CRLF.

A sessão de arquivos abertos é separada do recovery de conteúdo não salvo. A sessão
usa `FutureAccessList`; o recovery usa snapshots JSON gravados de forma temporária e
substituídos atomicamente. Salvar remove o snapshot atual, mas o recovery continua
disponível para edições futuras. Fechar a aba desativa novos snapshots daquela nota.

### Temas, abas e superfície de edição

Cada aba aplica a paleta completa no momento em que é criada e novamente durante uma
troca de tema. A superfície do editor e os estados `PointerOver`/`Focused` do `TextBox`
usam a cor do tema, portanto passar o mouse sobre a área de texto não introduz uma cor
do sistema nem exige selecionar a aba para atualizar a aparência.

O hover do cabeçalho das abas permanece habilitado, mas seus estados normal, selecionado,
hover e hover selecionado usam as cores da paleta atual. Isso mantém a diferenciação
visual das abas sem voltar ao azul/branco ou preto/branco padrão do sistema.

## Sobre a capability `runFullTrust`

O `Package.appxmanifest` pede a capability `runFullTrust`. Isso é esperado: é o que permite empacotar um app Win32/desktop (não-UWP) como MSIX. Não concede nada além do que um `.exe` comum já teria fora de um pacote.

## Contribuições

Para a auditoria completa da arquitetura, decisões pendentes, testes, CI e histórico
de implementação, consulte [`docs/auditorias/AUDITORIA-ARQUITETURA-E-PLANO.md`](docs/auditorias/AUDITORIA-ARQUITETURA-E-PLANO.md).

Este é um projeto pessoal — código aberto para leitura e uso, mas **não estou aceitando pull requests** no momento. Issues relatando bugs são bem-vindas, só não esperem PR de correção sendo aceito.

## Licença

MIT — veja [`LICENSE`](LICENSE).
