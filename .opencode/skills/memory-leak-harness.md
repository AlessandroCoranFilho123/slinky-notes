# Skill: memory-leak-harness

> **Escopo (29/12/2026):** harness do app WinUI 3 legado (pacote MSIX
> desinstalado; `NotePage.ReleaseForClose`/`Note.StopAutosave` existem em
> `SlinkyNotes/`). O app atual `SlinkyNotes.Avalonia/` não foi medido com este
> harness; para regressões do Avalonia, portar o harness para o exe não
> empacotado antes de reutilizar os números abaixo.

Harness de ciclos abrir/fechar aba para medir retenção de memória do Slinky Notes e validar critério de aceitação de leak.

## Quando usar

- Validar correções de vazamento de memória (ex.: após mexer em `NotePage.ReleaseForClose`, `Note.StopAutosave`, handlers de `PropertyChanged`).
- Detectar regressão de memória antes de commitar alterações na camada de UI/Tema.
- Medir working set gerenciado ocioso após ciclos de abrir/fechar abas com arquivo.

## Critério de aceitação (do repo)

| Métrica | Antes (com leak) | Depois (corrigido) | Limite |
|---|---|---|---|
| Gerenciado ocioso pós-ciclos | 62–82 MB | **~1,4 MB** | ≤ 2 MB |
| Crescimento linear por ciclo | +105–123 MB | Platô (não linear) | Não linear |
| Objetos retidos (NotePage/Nota) | Presentes no gcdeck | **Ausentes** | 0 |

## Como rodar (local, máquina do Alessandro)

Os scripts de ciclo estão em `%TEMP%\opencode\slinkynotes-mem\scripts\` (ativação por arquivo + UIA Invoke, sem foco).

Passos:
1. Abrir o Slinky Notes (pacote dev instalado).
2. Executar o harness de ciclos (`mem-cycles2.ps1` ou `mem-cycles3.ps1`).
3. Abrir/fechar `big-10mb.txt` (9.999.976 B) N vezes por ativação de arquivo + UIA.
4. Medir PWS (`Get-Process SlinkyNotes`) após cada fechamento.
5. Após N ciclos + 2 min de idle, verificar se o crescimento é platô (não linear).
6. Coletar `dotnet-gcdump` e verificar que não há `NotePage`/`Note`/strings grandes retidas.

## Exemplo de medição esperada (após correção)

```
PWS após fechar a 1ª aba: 129,9 MB
PWS após 10 ciclos fechados: 421,1 MB (com devolução a cada ciclo)
Idle ~2 min após 10+3 ciclos: 307,4 MB (platô)
GC heap gerenciado ocioso pós-ciclos: 1,4 MB (17.866 objetos; nenhum NotePage/string retida)
```

## Quando considerar a skill cumprida

- GC heap gerenciado ocioso pós-ciclos ≤ 2 MB.
- Nenhum `NotePage`, `Note` ou string grande no `gcroot`/`gcdump`.
- PWS não cresce linearmente (platô, não linha reta ascendente).

## Histórico

- Leak confirmado (Fase 3, 11/12/2026): cada abrir/fechar de aba com arquivo retinha ~105–123 MB porque `Note.PropertyChanged` nunca era removido (`MainWindow.xaml.cs` + x:Bind em `NotePage.g.cs`); abas em branco não disparam.
- Correção aplicada na Fase 5 (commit `af9d62a`): `NotePage.ReleaseForClose()`, handlers nomeados com `-=` no `RemoveTab`, `Note.StopAutosave()`, `GC.Collect` não-bloqueante para docs >5 MB.
