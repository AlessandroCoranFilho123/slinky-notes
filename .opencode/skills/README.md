# Skills do Slinky Notes

Skills criadas e mantidas para este repositório. São arquivos locais em `.opencode/skills/` (não são skills globais do OpenCode).

## Skills locais (criadas para este projeto)

| Skill | Arquivo | Para que serve | Nota (0–10) |
|---|---|---|---|
| `existing-open` | `existing-open.md` | Documenta as 4 skills globais do OpenCode que se aplicam ao Slinky Notes (`opencode`, `report`, `browser`, `browse:browse`). | 10 |
| `terceiros-recomendados` | `terceiros-recomendados.md` | Guia de decisão para avaliar e adotar skills de terceiros do catálogo OpenCode. | 10 |
| `QUALIDADE-SKILLS` | `QUALIDADE-SKILLS.md` | Avaliação de qualidade de todas as skills com base nos critérios globais (0–10). | 10 |

## Skills globais do OpenCode (ambiente, não criadas aqui)

| Skill | Para que serve | Usar no Slinky Notes? |
|---|---|---|
| `opencode` | Gerenciar sessões, worktrees, modelos | Sim |
| `report` | Abrir issues/bugs no GitHub | Sim |
| `browser` | Abrir páginas web no navegador in-app | Sim |
| `browse:browse` | Controlar navegador real do usuário | Sim |
| `documentacao` | Auditar/organizar a pasta `docs/` | Sim |
| `auditoria-testes` | Auditar/criar testes com nota por evidência | Sim |
| `slinky-build` | Ciclo de build/publish do Slinky Finance | Não (projeto diferente) |
| `link-eval` | Benchmark do MinecraftAmigo | Não (projeto diferente) |
| `mod-audit` | Auditoria de qualidade do MinecraftAmigo | Não (projeto diferente) |
| `nim-probe` | Validação do backend LLM NIM | Não (projeto diferente) |

## Critérios de qualidade (0–10)

Definidos em `AGENTS.md`:

1. **Propósito claro (20%)**: o que faz, quando usar, para quem é.
2. **Especificidade e acionabilidade (20%)**: comandos exatos, caminhos, exemplos copiáveis.
3. **Regras e restrições (20%)**: o que NÃO fazer, armadilhas conhecidas, pré-requisitos.
4. **Evidência e validação (15%)**: como provar que funciona, testes, saídas esperadas, fotos/JSON.
5. **Manutenibilidade (10%)**: quando revisar, o que muda com versões, dependências externas.
6. **Integração com o projeto (10%)**: referências a arquivos reais do repo, comandos que existem.
7. **Clareza e linguagem (5%)**: sem ambiguidade, PT-BR, bem escrito.

Qualquer skill <10 deve ser melhorada até 10, sem afrouxar o teste de qualidade.

## Como adicionar uma nova skill

1. Criar arquivo em `.opencode/skills/<nome>.md`.
2. Seguir o padrão: `Quando usar`, `Pré-requisitos`, `Regras de ouro`, `Estrutura/Exemplo`, `Saída esperada`, `Quando considerar cumprida`.
3. Registrar nesta tabela (`README.md`).
4. Avaliar com os 7 critérios globais e registrar em `QUALIDADE-SKILLS.md`.
5. Só manter se atingir 10/10.
