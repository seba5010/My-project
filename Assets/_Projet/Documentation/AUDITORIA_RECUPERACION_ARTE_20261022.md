# Auditoria de recuperacion y preservacion de arte — 2026-10-22

## Motivo

El propietario informo que trabajo concurrente podia estar borrando o degradando imagenes que ya habian sido mejoradas. Esta auditoria reconstruye los cambios mediante Git, compara candidatos visualmente y define que puede recuperarse sin destruir trabajo valido.

## Linea de tiempo comprobada

- Baseline anterior a la pasada concurrente: `a530a7c3`.
- HEAD encontrado al iniciar esta auditoria: `c2780c4c`.
- Entre ambos existen cinco commits (`664284aa`, `ba3c8127`, `89f366ef`, `f39fed09`, `c2780c4c`) realizados sin la autorizacion de commit/push exigida por `AGENTS.md`.
- El worktree contiene ademas cambios locales de codigo y escena de otros agentes. Se preservaron; no se hizo reset, checkout global ni revert masivo.

## Resultado sobre PNG

1. **No hay PNG borrados en los cinco commits recientes.** El barrido `git diff-tree --diff-filter=D` devuelve cero eliminaciones.
2. **Arte gastronomico aprobado:** `664284aa` integro los Lotes 01–08 desde `Assets/_Drop/Villa_del_Chef_Comida_LOTES_01_a_08_COMPLETO.zip`. Ningun commit posterior modifica esos PNG. Por tanto, la version canonica mejorada sigue intacta y restaurarla desde una revision anterior la degradaria.
3. **Trabajo nocturno:** `89f366ef` agrego variantes independientes para fachadas, puestos, tiendas, faroles y ventanas. Las fachadas y comercios diurnos no fueron reemplazados. Las unicas bases diurnas modificadas fueron `window_glass_rustic.png` y `window_wood_curtains.png`; la comparacion visual con `ba3c8127` confirma que las versiones anteriores eran sprites geometricos mas simples, no una fuente estetica superior.
4. **Unica eliminacion historica rastreada:** `villa_del_chef_background.png`, en `6c48ebfe`. Era una textura de cesped duplicada. El menu conserva `villa_del_chef_main_menu_background.png`, que en ese mismo cambio fue sustituida por una version de mayor resolucion y detalle. No corresponde recuperarla en la escena.
5. Las tiras de contacto de `Documentation/QA_Visual/DayNight/AssetQA/` fueron inspeccionadas. Las variantes de fachadas conservan muros, tejados, marcos y molduras diurnos; los cambios estan concentrados en vanos, luces y cierres.

## Causa destructiva encontrada y corregida

`DropFolderImporter.cs` tenia dos comportamientos peligrosos:

- `File.Copy(file, targetFilePath, true)` sobrescribia sin confirmacion cualquier asset homonimo ya mejorado.
- `File.Delete(file)` y `File.Delete(zip)` eliminaban la fuente y el paquete de recuperacion despues de importar.

El importador ahora es estrictamente aditivo:

- conserva siempre PNG/JPG y ZIP de `_Drop`;
- nunca sobrescribe un destino existente;
- registra cada colision para revision visual manual;
- evita reconfigurar masivamente todos los sprites existentes;
- informa conteos de importados, colisiones, sobrescrituras y eliminaciones.

## Mapa de recuperacion

| Familia | Fuente segura | Estado |
|---|---|---|
| Comida Lotes 01–08 | ZIP completo en `_Drop` + commit `664284aa` | Intacta y blindada |
| Fachadas/puestos/tiendas diurnos | Git anterior a `89f366ef` y archivos diurnos actuales | Intactos |
| Variantes nocturnas | Commit `89f366ef` + tiras QA | Separadas del arte base |
| Ventanas anteriores | Commit `ba3c8127` | Recuperables, pero visualmente inferiores |
| Fondo principal del menu | `villa_del_chef_main_menu_background.png` actual | Canonico y mejorado |
| Textura de cesped eliminada del menu | Padre de `6c48ebfe` | Recuperable por Git, no necesaria en escena |

## Decision de restauracion

No se aplico una restauracion binaria indiscriminada porque restaurar por fecha habria reemplazado los Lotes 01–08 y las ventanas actuales por versiones mas simples. Tras la identificacion concreta del propietario se recuperaron quirurgicamente el Memorial Mistral v5 y la Torre Bauer v4, segun el addendum de este documento. El resto del arte permanece sin sustituciones masivas.

Si el propietario identifica una imagen concreta en pantalla, debe registrarse su ruta/GUID y compararse visualmente con estas fuentes antes de reemplazarla. Ningun lote protegido ni `.meta` puede tocarse sin autorizacion humana expresa.

## Git

No se realizo commit ni push durante esta auditoria.

## Addendum: recuperacion patrimonial solicitada por el propietario

El propietario identifico dos sustituciones concretas que la primera auditoria general no habia detectado porque los archivos detallados seguian presentes bajo nombres de candidato, sin aparecer como eliminaciones de Git:

- `cand_memorial_rostro_mistral_v5.png`: rostro petreo reclinado de Gabriela Mistral, 96x64, SHA-256 `D15DF0B9363E207928FE8911E223292D56A7D311EE14FD72E907CF92A9A84FA8`.
- `cand_torre_bauer_almenada_v4.png`: Torre Bauer roja almenada, 64x128, SHA-256 `18DC504A34E82092B4A173E84F5B77AA68D50A7F5D8324A75DE995C231578C59`.

La comparacion visual contra las referencias y las laminas `memorial-nuevo-vs-referencia.png` / `torre-nueva-vs-referencia.png` confirma que son las versiones patrimoniales detalladas. Las rutas activas contenian respectivamente un busto dorado generico y una torre gris/verde distinta.

Se recuperaron las versiones detalladas en las rutas activas de `Art` y `Resources`, conservando los GUID existentes para no romper escenas ni cargas por `Resources`. La Torre Bauer v4 tambien se asigno a `decor_torre_bauer_night_lit.png`; de este modo el ciclo nocturno conserva la misma arquitectura en lugar de volver a la version incorrecta. Los candidatos y fuentes supersampled originales permanecen intactos como respaldo.

Los `.meta` del memorial conservan PPU 16, filtro Point y ahora usan Compression None en todas las plataformas declaradas. No se modificaron los pivotes/centros activos, para mantener la colocacion ya serializada en escena y bootstrap.
