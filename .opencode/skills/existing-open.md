# Skills existentes do OpenCode aplicáveis ao Slinky Notes

Estas 4 skills já estão disponíveis no ambiente OpenCode. Não pertencem ao repositório Slinky Notes, mas são úteis para trabalhar nele.

## 1. opencode
**Para que serve:** gerenciar sessões, worktrees, modelos e configuração do próprio OpenCode.  
**Quando usar no Slinky Notes:** criar worktree para testar uma versão antiga do WindowsAppSDK sem tocar no branch master; criar sessão isolada para rodar build MSIX enquanto continua desenvolvendo no branch principal; trocar de modelo se precisar de contexto maior para ler docs longos.

## 2. report
**Para que servir:** abrir issues e reportar bugs no GitHub com diagnósticos padrão.  
**Quando usar no Slinky Notes:** reportar limitações do Windows que não dependem do app (ex.: `.bat`/`.cmd` rejeitados pelo MakeAppx, verbo **Editar** preso no Notepad, `UserChoice` não automatizável) ou bugs do WindowsAppSDK encontrados durante testes.

## 3. browser
**Para que serve:** abrir e ler páginas web no navegador in-app do OpenCode.  
**Quando usar no Slinky Notes:** consultar release notes do WindowsAppSDK, issues do microsoft/microsoft-ui-xaml (ex.: #10374), documentação do WinUI 3 e nuget.org para versões dos pacotes granulares.

## 4. browse:browse
**Para que serve:** controlar o navegador real do usuário (tabs, snapshots, pacing, logins).  
**Quando usar no Slinky Notes:** navegar no GitHub para publicar releases, acessar o painel do repositório `slinky-notes`, baixar assets ou verificar releases publicadas.

**Não trazer para o Slinky Notes:** `link-eval`, `mod-audit` e `nim-probe` são específicas do projeto MinecraftAmigo / NIM e não resolvem dor deste editor.
