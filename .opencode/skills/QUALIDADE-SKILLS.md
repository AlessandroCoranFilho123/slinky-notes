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

Notas atuais:

| Skill | Nota | Status | Gap principal |
|---|---|---|---|
| `existing-open` | 7/10 | ❌ <10 | Falta comandos exatos por skill e saídas esperadas |
| `winui-desktop-automation` | 8/10 | ❌ <10 | Falta exemplo de saída de erro e pré-requisitos de instalação do pacote |
| `msix-build-release` | 8/10 | ❌ <10 | Falta exemplo de saída de erro do build e validação pós-instalação |
| `winapp-sdk-version-align` | 8/10 | ❌ <10 | Falta comando de verificação copiável e exemplo de conflito de versões |
| `memory-leak-harness` | 7/10 | ❌ <10 | Falta script exato de medição e valores de referência atualizados |
| `contrast-theme-matrix` | 8/10 | ❌ <10 | Falta exemplo de saída de falha e critério de corrigir |
| `file-association-manifest` | 8/10 | ❌ <10 | Falta exemplo de entrada do manifesto e comando de verificação |
| `terceiros-recomendados` | 4/10 | ❌ <10 | Não é skill acionável; é lista de recomendações |
| `README` (índice) | 6/10 | ❌ <10 | Não é skill executável; é apenas índice |

Plano: reescrever as skills abaixo de 10 até todas atingirem 10/10, sem afrouxar nenhum critério.
