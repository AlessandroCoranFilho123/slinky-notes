# Skill: winapp-sdk-version-align

Controla que os pacotes granulares do Windows App SDK (WinUI, Runtime, DWrite, Foundation) fiquem na mesma linha de versão, evitando bumps isolados que quebram a CI.

## Quando usar
- Antes de atualizar qualquer pacote `Microsoft.WindowsAppSDK.*` no `.csproj`.
- Quando o Dependabot proposta um major bump isolado (ex.: DWrite 2.6.x com Runtime 1.8.x).
- Ao resolver o `HintPath` da projeção `Microsoft.Windows.AppLifecycle.Projection.dll`, que deve bater com a versão do Foundation resolvida.

## Regras
- Os pacotes granulares devem ficar na **mesma linha** (ex.: tudo 1.8.x). Não aceitar major bump isolado de um componente (o DWrite 2.6.5 foi rejeitado por incompatibilidade com Runtime 1.8: `Runtime expected version 1.8.25090401`).
- O metapacote `Microsoft.WindowsAppSDK` NÃO é usado (puxa AI/ML/Widgets e ~40 MB de payload não usado). Manter referências granulares.
- Base/Foundation/InteractiveExperiences/WinUI/DWrite/Runtime resolvidas no `project.assets.json` devem ser exatamente as fixadas pelo metapackage alvo (ex.: 1.8.12 → `WinUI 1.8.260803003`, `Runtime 1.8.260921001`, `DWrite 1.8.25122902`, `Foundation 1.8.260803002`).
- A projeção AppLifecycle é referenciada diretamente por `HintPath`; manter essa versão sincronizada com os pacotes acima.

## Como verificar
```powershell
Select-String -Path SlinkyNotes\obj\project.assets.json -Pattern 'WindowsAppSDK.(WinUI|Runtime|DWrite|Foundation|Base)/' | Select-Object -First 15
```
Todos devem ter a mesma versão base (ex.: 1.8.26xxxx).

## Histórico
- Dependabot major bump do DWrite 2.6.5 REJEITADO (18/11/2026): incompatível com Runtime 1.8. Só se reconsidera com a linha 2.x do Runtime adotada.
- Upgrade para 1.8.12 (24/12/2026) corrigiu bug de Aero Snap com `TitleBar.IconSource` (#10374).
