# Skill: file-association-manifest

Gerencia associação de tipos de arquivo no manifesto MSIX do Slinky Notes e documenta limitações impostas pelo Windows.

## Quando usar
- Ampliar ou reduzir a lista de `uap:FileType` em `Package.appxmanifest`.
- Validar que um novo tipo de texto chega via `FileActivatedEventArgs` (AppLifecycle), não via argv.
- Documentar por que alguns tipos não podem ser associados (`.bat`/`.cmd` rejeitados pelo MakeAppx; verbo **Editar** preso no Notepad; `UserChoice` não automatizável).

## Regras do manifesto
- Uma única `FileTypeAssociation` chamada `textfile` com todos os `uap:FileType` (`.txt`, `.json`, `.md`, `.xml`, `.yaml`, `.ps1`, `.js`, `.cs`, `.sql`, etc.).
- O contêiner sob `<Application>` deve ser `<Extensions>` do namespace foundation (`uap:Extensions` não existe nesse nível → erro C00CE014).
- O arquivo chega ao app via `AppLifecycle` (`FileActivatedEventArgs`), não por linha de comando.

## Limitações registradas (não são bugs do app)
- `.bat`/`.cmd`: o MakeAppx rejeita a associação (`Applications can't register for the ".bat" file type association`).
- Verbo **Editar**: registrado pelo Windows em `HKLM\...\SystemFileAssociations\text\shell\edit` aponta para `NOTEPAD.EXE`; um pacote MSIX não pode substituir.
- `UserChoice` (aplicativo padrão): protegido por hash pelo sistema; não pode ser definido por código. O usuário deve definir nas Configurações → Aplicativos padrão.

## Histórico
- Associação `.txt` funcionando desde 10/11/2026.
- Lista ampliada para tipos de texto/configuração/código em 08/12/2026 (`docs/correcoes/FIXES-2026-12-08.md`).
- Script `scripts/Remove-StaleSlinkyNotesOpenWith.ps1` limpa entradas antigas do `.exe` avulso e entradas duplicadas por AUMID em "Abrir com".
