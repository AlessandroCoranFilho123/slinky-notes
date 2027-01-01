# Slinky Notes

<p align="center">
  <a href="https://slinky-notes-site.vercel.app/"><img src="https://img.shields.io/badge/SITE-c8401f?style=for-the-badge" alt="SITE"></a>
</p>

Editor de texto leve para **Windows e Linux**, feito em **Avalonia UI 12.2.2** (.NET 10). Nasceu da vontade de ter algo do tamanho e da simplicidade do Bloco de Notas clássico, com abas em vez de uma janela por arquivo e recuperação de conteúdo não salvo.

O app Avalonia substitui a versão WinUI 3 a partir da v1.0.24. Detalhes técnicos, mapeamento WinUI→Avalonia e evidências: [`docs/AVALONIA.MD`](docs/AVALONIA.MD).

![Janela principal do Slinky Notes: abas, superfície de edição e barra de status](docs/assets/readme/editor-claro.png)

## Funcionalidades

- Abas — várias notas na mesma janela.
- Documentos de texto (`.txt`, `.log`, `.ini`, `.json`, `.csv`, `.md`, configuração e código-fonte), com uma superfície de edição simples e rápida. Tab indenta dentro do editor; Shift+Tab continua movendo o foco.
- Abrir arquivos por linha de comando (`SlinkyNotes.exe "arquivo.txt"`), por drag & drop na janela e por Ctrl+O. A integração “Abrir com” no gerenciador de arquivos está pendente (item 1 de [`docs/PENDENCIAS.MD`](docs/PENDENCIAS.MD)).
- 5 temas (Claro Padrão/Amarelado, Escuro Padrão/Azulado/Dracula), todos com contraste WCAG AA verificado; o tema escolhido se aplica às outras janelas ao ativá-las.
- Localizar / Localizar e substituir.
- Impressão nativa com margens, orientação e escala configuráveis (Windows via `PrintDlgEx`/GDI; Linux via CUPS `lp`/`lpr`).
- Recuperação automática de conteúdo não salvo após fechamento inesperado, reconectada ao arquivo original.
- Barra de status do editor (linha/coluna, codificação, fim de linha, quantidade de caracteres) e título da janela acompanhando a aba ativa.
- Menu completo (Arquivo / Editar) com atalhos de teclado reais.
- Instância única para arquivos abertos pelo shell, parser próprio de linha de comando e “Nova janela” (`--new-window`) para janelas independentes.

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

Requer apenas o SDK .NET 10 (Windows 10 versão 1809/build 17763 ou mais recente, ou Linux x64).

```bash
# Compilar e executar (Windows)
dotnet build SlinkyNotes.Avalonia/SlinkyNotes.Avalonia.csproj -c Release
.\SlinkyNotes.Avalonia\bin\Release\net10.0\SlinkyNotes.exe

# Linux (o executável não tem extensão)
dotnet build SlinkyNotes.Avalonia/SlinkyNotes.Avalonia.csproj -c Release
./SlinkyNotes.Avalonia/bin/Release/net10.0/SlinkyNotes
```

Antes de um smoke test ou medição, use `--no-incremental` no build do Avalonia: o build incremental pode manter binário obsoleto.

## Testes

```bash
# Núcleo multiplataforma (468 testes)
dotnet test Tests/SlinkyNotes.Tests.csproj -c Release

# UI headless do app Avalonia (90 testes)
dotnet test Tests/SlinkyNotes.Avalonia.Tests/SlinkyNotes.Avalonia.Tests.csproj -c Release

# Testes de integração WinRT (8 testes, apenas Windows)
dotnet test Tests/SlinkyNotes.IntegrationTests/SlinkyNotes.IntegrationTests.csproj -c Release

# Todas as suítes automatizáveis num comando (no Linux, use -SkipIntegration)
powershell -ExecutionPolicy Bypass -File scripts/run-tests.ps1
```

O CI (`.github/workflows/tests.yml`) roda as suítes no Windows e no Linux, gera o pacote Windows (`.zip`) e o pacote Linux (`.tar.gz`/`.deb`) como artefatos. Os scripts UIA em [`Tests/automation/`](Tests/automation/README.md) são legados da versão WinUI 3 (pacote MSIX descontinuado; ver [`Tests/automation/README.md`](Tests/automation/README.md)).

## Pacotes e instalação

Na [release mais recente](https://github.com/AlessandroCoranFilho123/slinky-notes/releases/latest), baixe o pacote da sua plataforma:

- **Windows**: duas opções —
  - `SlinkyNotes-Setup-<versão>.exe`: instalador por usuário (Inno Setup, sem UAC/admin). Instala em `%LOCALAPPDATA%\Programs\SlinkyNotes`, cria o atalho no menu Iniciar, e oferece atalho na área de trabalho e a associação de `.txt` (ícone, “Abrir com” e menu “Novo”, reversíveis na desinstalação).
  - `SlinkyNotes-<versão>-win-x64.zip` (self-contained): versão portable — extraia e execute `SlinkyNotes.exe` (sem instalador nem associação automática; item 1 de [`docs/PENDENCIAS.MD`](docs/PENDENCIAS.MD) segue aberto para os demais tipos de texto e o verbo “Editar”).
- **Linux**: `SlinkyNotes-<versão>-linux-x64.tar.gz` com `install.sh`, que instala em `~/.local/share/SlinkyNotes`, cria o atalho `~/.local/bin/slinky-notes`, a entrada `.desktop` e o ícone; quando disponível, há também `slinky-notes_<versão>_amd64.deb`.

Para gerar os pacotes localmente:

```bash
powershell -File scripts/build-windows-package.ps1 -OutputDir dist
powershell -File scripts/build-windows-installer.ps1 -Version 0.0.0-dev   # requer Inno Setup 6 (ISCC)
bash scripts/build-linux-package.sh linux-x64 dist 0.0.0-dev
```

### Persistência de documentos

O editor mantém o texto internamente com finais de linha `LF`. Ao abrir um arquivo, o Slinky Notes detecta UTF-8, UTF-8 com BOM, UTF-16 LE/BE e Windows-1252, preservando a codificação, o BOM e o estilo de final de linha ao salvar. Novos documentos usam UTF-8 sem BOM e CRLF.

A sessão de arquivos abertos fica em `session-<pid>.json` no diretório de dados (`%APPDATA%\SlinkyNotes` no Windows; `$XDG_DATA_HOME/SlinkyNotes` ou `~/.local/share/SlinkyNotes` no Linux). Configurações e arquivos recentes ficam no diretório de configuração (`%APPDATA%\SlinkyNotes` no Windows; `$XDG_CONFIG_HOME/SlinkyNotes` ou `~/.config/SlinkyNotes` no Linux). O recovery usa snapshots JSON em `Recovery/`, gravados de forma temporária e substituídos atomicamente; salvar remove o snapshot atual, mas o recovery continua disponível para edições futuras; fechar a aba desativa novos snapshots daquela nota.

### Temas, abas e superfície de edição

Cada aba aplica a paleta completa no momento em que é criada e novamente durante uma troca de tema. A superfície do editor e os estados `PointerOver`/`Focused` do `TextBox` usam a cor do tema, portanto passar o mouse sobre a área de texto não introduz uma cor do sistema. A hierarquia das abas é `ControlHover > Hover > Selection`, com o “x” e o “+” no papel mais claro; trocar de aba foca o editor.

## Contribuições

Para a auditoria de arquitetura, decisões e histórico de implementação, consulte [`docs/auditorias/AUDITORIA-ARQUITETURA-E-PLANO.MD`](docs/auditorias/AUDITORIA-ARQUITETURA-E-PLANO.MD) e [`docs/AVALONIA.MD`](docs/AVALONIA.MD). Orientação de trabalho para agentes está em [`AGENTS.md`](AGENTS.md).

Este é um projeto pessoal — código aberto para leitura e uso, mas **não estou aceitando pull requests** no momento. Issues relatando bugs são bem-vindas, só não esperem PR de correção sendo aceito.

## Licença

MIT — veja [`LICENSE`](LICENSE).
