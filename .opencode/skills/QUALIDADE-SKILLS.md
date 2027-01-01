# Avaliação de qualidade das skills — Slinky Notes

Critérios globais (definidos em `AGENTS.md`):

| # | Critério | Peso | O que avalia |
|---|---|---|---|
| 1 | Propósito claro | 20% | O que faz, quando usar, para quem é |
| 2 | Especificidade e acionabilidade | 20% | Comandos exatos, caminhos, exemplos copiáveis |
| 3 | Regras e restrições | 20% | O que NÃO fazer, armadilhas, pré-requisitos |
| 4 | Evidência e validação | 15% | Como provar que funciona, saídas esperadas |
| 5 | Manutenibilidade | 10% | Quando revisar, o que muda com versões |
| 6 | Integração com o projeto | 10% | Referências a arquivos reais do repo |
| 7 | Clareza e linguagem | 5% | Sem ambiguidade, PT-BR, bem escrito |

Revisão de 01/01/2027. As skills de escopo WinUI/MSIX legado foram removidas
junto com o fonte WinUI. Skills globais instaladas em
`~/.config/opencode/skills/` pontuadas contra o critério 6 no contexto do
projeto DONO de cada skill (não do Slinky Notes). As skills built-in do
harness (`opencode`, `report`, `browser`) não são arquivos versionados e não
são pontuadas aqui.

## Skills do repo (`.opencode/skills/`)

| Skill | Nota | Status | Gap principal |
|---|---|---|---|
| `existing-open` | 10/10 | OK | Referências desatualizadas ao WinUI legado removidas (01/01/2027) |
| `terceiros-recomendados` | 10/10 | OK | Nota de escopo do WinUI atualizada para “removido em 01/01/2027” |

## Skills globais instaladas (`~/.config/opencode/skills/`)

| Skill | Projeto-dono | Nota | Status | Gap principal |
|---|---|---|---|---|
| `documentacao` | genérico | 10/10 | OK | Nenhum |
| `auditoria-testes` | genérico | 10/10 | OK | Nenhum |
| `slinky-build` | Slinky Finance | 10/10 | OK | Nenhum (escopo é outro repo) |
| `mod-audit` | MinecraftAmigo | 10/10 | OK | Nenhum (escopo é outro repo) |
| `nim-probe` | MinecraftAmigo/Link | 10/10 | OK | Nenhum (escopo é outro repo) |
| `link-eval` | MinecraftAmigo/Link | 10/10 | OK | Bloco “Regras de uso” duplicado removido (01/01/2027) |

`README.md` desta pasta é o índice, não uma skill.
