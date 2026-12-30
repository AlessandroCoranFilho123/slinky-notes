# Skill: terceiros-recomendados — avaliação e adoção de skills de terceiros

Processo para avaliar, adotar ou criar skills de terceiros para o Slinky Notes. Não é uma skill executável sozinha; é o guia de decisão.

## Critério de admissão

Uma skill de terceiros só entra para o Slinky Notes se atender TODOS:

| Critério | Pergunta |
|---|---|
| Relevância | Resolve uma dor real deste projeto (UI Avalonia, tema, memória, associação de arquivos, empacotamento Windows/Linux)? |
| Não sobreposição | Não duplica funcionalidade já coberta pelas skills locais em `.opencode/skills/`? |
| Ação concreta | Tem comandos, scripts ou verificações copiáveis, não apenas teoria? |
| Manutenível | Pode ser atualizada quando versões mudam (Avalonia, .NET, Windows/Linux)? |

## Skills de terceiros recomendadas (para procurar no catálogo do OpenCode)

| Área | Nome sugerido | Dor que resolveria | Status |
|---|---|---|---|
| CI/CD | `github-actions-dotnet` | Otimizar `tests.yml` e `release.yml` (cache NuGet, matriz Windows/Linux, upload de artefatos) | Não verificada |
| Testes | `dotnet-mutation-testing` | Automatizar mutation testing (Stryker.NET) na CI | Não verificada |
| Tema | `avalonia-theme-auditor` | Varredura de recursos/estilos do Avalonia entre temas | Não verificada |
| Empacotamento | `linux-deb-packaging` | Revisar `install.sh`, `.desktop` e pacote `.deb` | Não verificada |

## Não recomendado para este projeto

- Skills de IA/ML (Copilot, codegen de LLM): o app é um editor de texto leve sem IA.
- Skills de frontend web (React, Vue, Tailwind): o app é desktop Avalonia/XAML, não web.
- Skills de mobile (MAUI, Xamarin): escopo diferente (desktop Windows/Linux).
- Skills específicas do WinUI 3/MSIX: o WinUI é legado (fora do CI/release desde 29/12/2026).

## Como adotar uma skill de terceiros

1. Verificar se existe no catálogo do OpenCode.
2. Criar arquivo em `.opencode/skills/<nome>.md` seguindo o padrão das skills locais (`Quando usar`, `Regras`, `Evidência`, `Integração`).
3. Registrar no `README.md` da pasta `.opencode/skills/`.
4. Avaliar com os critérios globais de qualidade (0–10, definidos em `AGENTS.md`).
5. Só manter se atingir 10/10.

## Skills globais do OpenCode (já existentes, não criar)

- `browse:browse`, `browser`, `link-eval`, `mod-audit`, `nim-probe`, `opencode`, `report`.
- `link-eval`, `mod-audit`, `nim-probe` são específicas do MinecraftAmigo/NIM — não trazer para o Slinky Notes.
