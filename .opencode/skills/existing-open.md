# Skill: existing-open — skills globais do OpenCode aplicáveis ao Slinky Notes

Documenta as 4 skills globais do ambiente OpenCode que são úteis para trabalhar no Slinky Notes. Não pertencem ao repositório; são listadas aqui para não ser necessário lembrar de cabeça.

## 1. opencode

**Propósito:** gerenciar sessões, worktrees, modelos e configuração do próprio OpenCode.  
**Quando usar no Slinky Notes:**
- Criar worktree para testar uma mudança arriscada sem tocar no branch master:
  `tools.opencode.worktree_create({ name: "test-mudanca" })`
- Criar sessão isolada para rodar build/publish (Windows ou Linux) enquanto continua desenvolvendo no branch principal.
- Trocar de modelo se precisar de contexto maior para ler docs longos.

**Pré-requisito:** OpenCode instalado e autenticado.

## 2. report

**Propósito:** abrir issues e reportar bugs no GitHub com diagnósticos padrão.  
**Quando usar no Slinky Notes:**
- Reportar limitações do Windows que não dependem do app (ex.: verbo **Editar** preso no Notepad, `UserChoice` não automatizável).
- Reportar bug do app ou do ambiente com diagnóstico reproduzível (ex.: falha de build/teste na CI).

**Comando:** `gh issue create --repo AlessandroCoranFilho123/slinky-notes --title "<título>" --body "<corpo>"`  
**Token exigido:** escopo `repo` (a credencial git local não tem — tentativa de 29/10 falhou com 404).

## 3. browser

**Propósito:** abrir e ler páginas web no navegador in-app do OpenCode.  
**Quando usar no Slinky Notes:**
- Consultar documentação e release notes do Avalonia: `https://docs.avaloniaui.net/`
- Consultar o repositório do Avalonia para issues: `https://github.com/AvaloniaUI/Avalonia/issues`
- Consultar nuget.org para versões dos pacotes (`Avalonia`, xUnit). Para o WinUI legado, release notes do Windows App SDK 1.8 e issues do microsoft-ui-xaml continuam válidos.

**Comando:** `browser.tabs.open({ url: "https://..." })`

## 4. browse:browse

**Propósito:** controlar o navegador real do usuário (tabs, snapshots, pacing, logins).  
**Quando usar no Slinky Notes:**
- Navegar no GitHub para publicar releases do `slinky-notes`.
- Acessar o painel do repositório `AlessandroCoranFilho123/slinky-notes`.
- Verificar releases publicadas e assets.

**Regras:** sempre confirmar com o usuário antes de fazer login ou fechar tabs.

## Não trazer para o Slinky Notes

- `link-eval`, `mod-audit`, `nim-probe`: específicas do projeto MinecraftAmigo / NIM, não resolvem dor deste editor.

## Evidência de que a skill está correta

- `gh --version` retorna o cliente GitHub CLI.
- `browser.tabs.open({ url: "https://github.com/AlessandroCoranFilho123/slinky-notes" })` abre o repositório.
- Cada comando acima pode ser executado sem alterar código do Slinky Notes.
