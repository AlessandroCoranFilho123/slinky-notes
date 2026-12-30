# Skill: winapp-sdk-version-align

> **Escopo (29/12/2026):** legado WinUI 3 (`SlinkyNotes/SlinkyNotes.csproj`). O
> app atual é o Avalonia (`SlinkyNotes.Avalonia/`) e não usa Windows App SDK; a
> regra vale se o projeto WinUI voltar a ser compilado/publicado.

Controla que os pacotes granulares do Windows App SDK (WinUI, Runtime, DWrite, Foundation) fiquem na mesma linha de versão, evitando bumps isolados que quebram a CI.

## Quando usar

- Antes de atualizar qualquer pacote `Microsoft.WindowsAppSDK.*` em `SlinkyNotes/SlinkyNotes.csproj`.
- Quando o Dependabot propõe um major bump isolado (ex.: DWrite 2.6.x com Runtime 1.8.x).
- Ao resolver o `HintPath` da projeção `Microsoft.Windows.AppLifecycle.Projection.dll`, que deve bater com a versão do Foundation resolvida.

## Regras

1. **Mesma linha para todos os granulares**: WinUI, Runtime, DWrite, Foundation devem estar na mesma linha (ex.: tudo 1.8.x). Não aceitar major bump isolado de um componente.
   - Exemplo rejeitado: DWrite 2.6.5 com Runtime 1.8.x (incompatível: `Runtime expected version 1.8.25090401` na CI).
   - O bump do DWrite para 2.x só se reconsidera com a linha 2.x do Runtime adotada.
2. **Não usar metapacote**: manter referências granulares (WinUI + Runtime + DWrite), sem `Microsoft.WindowsAppSDK` metapacote (~40 MB de payload AI/ML/Widgets não usado).
3. **HintPath sincronizado**: o `HintPath` do `Microsoft.Windows.AppLifecycle.Projection.dll` deve bater com a versão do Foundation resolvida.

## Versões atuais (alinhadas com metapackage 1.8.12)

| Pacote | Versão | Arquivo |
|---|---|---|
| `Microsoft.WindowsAppSDK.WinUI` | `1.8.260803003` | `SlinkyNotes/SlinkyNotes.csproj` |
| `Microsoft.WindowsAppSDK.Runtime` | `1.8.260921001` | `SlinkyNotes/SlinkyNotes.csproj` |
| `Microsoft.WindowsAppSDK.DWrite` | `1.8.25122902` | `SlinkyNotes/SlinkyNotes.csproj` |
| `Microsoft.WindowsAppSDK.Foundation` (HintPath) | `1.8.260803002` | `SlinkyNotes/SlinkyNotes.csproj` |

## Como verificar (comando copiável)

```powershell
Select-String -Path SlinkyNotes\obj\project.assets.json -Pattern 'WindowsAppSDK.(WinUI|Runtime|DWrite|Foundation|Base)/' | Select-Object -First 15 | ForEach-Object { $_.Line.Trim() }
```

Saída esperada (exemplo):
```
"Microsoft.WindowsAppSDK.Base/1.8.251216001": {
"Microsoft.WindowsAppSDK.DWrite/1.8.25122902": {
"Microsoft.WindowsAppSDK.Foundation/1.8.260803002": {
"Microsoft.WindowsAppSDK.InteractiveExperiences/1.8.260708001": {
"Microsoft.WindowsAppSDK.Runtime/1.8.260921001": {
"Microsoft.WindowsAppSDK.WinUI/1.8.260803003": {
```

Todas as versões de WinUI/Runtime/DWrite/Foundation devem ser 1.8.x e alinhadas com o metapackage 1.8.12.

## Exemplo de conflito (não fazer)

```
<PackageReference Include="Microsoft.WindowsAppSDK.DWrite" Version="2.6.5" />
<PackageReference Include="Microsoft.WindowsAppSDK.Runtime" Version="1.8.260921001" />
```
→ CI bloqueia: `Runtime expected version 1.8.25090401`.

## Quando considerar a skill cumprida

- `dotnet build` passa com 0 erros.
- `project.assets.json` mostra todas as versões granulares alinhadas (1.8.x).
- Após qualquer bump dos pacotes, rodar `tab-hover.ps1` (matriz 5×5) e `window-snap.ps1` (regressão de Aero Snap).

## Histórico

- Dependabot major bump do DWrite 2.6.5 REJEITADO (18/11/2026): incompatível com Runtime 1.8.
- Upgrade para 1.8.12 (24/12/2026) corrigiu bug de Aero Snap com `TitleBar.IconSource` (#10374).
