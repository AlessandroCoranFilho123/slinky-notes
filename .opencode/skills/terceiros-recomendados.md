# Skills famosas de terceiros recomendadas para Slinky Notes

Não verifiquei se existem exatamente com esses nomes no catálogo do OpenCode. São sugestões baseadas em habilidades comuns do ecossistema .NET/WinUI/GitHub Actions. Avalie antes de adotar.

## Vale a pena procurar/criar

| Área | O que uma skill de terceiros resolveria | Por que ajuda o Slinky Notes |
|---|---|---|
| `github-actions-dotnet` | Otimizar workflows CI (cache de NuGet, matriz de build, upload de artefatos MSIX) | O repo já tem `tests.yml` e `release.yml`; uma skill padronizaria restore/build/assinatura sem repetição. |
| `dotnet-trimming-analyzer` | Analisar impacto de trim em apps WinUI/reflection | Produção fica sem trimming por causa do `System.Text.Json` reflexivo; uma skill ajudaria a decidir quando habilitar trimmed build como diagnóstico. |
| `winui-theme-auditor` | Varredura automática de recursos XAML e `{ThemeResource}` órfãos após troca de tema | Previne regressão de cores (bug dos pincéis estáveis, 20/11/2026). |
| `msix-certificate-manager` | Gerenciar cert dev local vs CI efêmero, importar/remover stores de máquina | O repo lida com isso manualmente (`scripts/`, `INSTALACAO-MSIX.md`). |
| `wpf-winui-migration-linter` | Detectar APIs WPF/WinForms usadas acidentalmente em projeto WinUI | Evita referências a assemblies fora do escopo WinUI 3. |

## Não recomendado para este projeto

- Skills de IA/ML (Copilot, codegen de LLM): o app é um editor de texto leve sem IA; não traz valor.
- Skills de frontend web (React, Vue, Tailwind): o app é WinUI 3/XAML, não web.
- Skills de mobile (MAUI, Xamarin): escopo diferente (desktop Windows).

## Como adotar
Se encontrar uma skill de terceiros útil, crie um arquivo em `.opencode/skills/<nome>.md` seguindo o padrão dos já criados (`Quando usar`, `Regras`, `Histórico`, `Script existente`) e registre no `README.md` da pasta.
