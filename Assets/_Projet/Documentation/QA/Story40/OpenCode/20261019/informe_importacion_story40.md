# Informe de importacion controlada - Modulo "40 Historias/Recetas" (Story40)

- Fecha: 2026-10-19
- Agente: OpenCode (subagente S1, direccion interina)
- Alcance: importar de forma aditiva el paquete `Assets/_Drop/Villa_del_Chef_40_Historias_y_Recetas/IMPORTAR_EN_UNITY/` hacia `Assets/_Projet/`, conservar bytes y `.meta`, verificar GUIDs, validar compilacion estatica con `dotnet build` y dejar evidencia. NO se abrio Unity. NO se hizo commit/push. NO se modificaron archivos existentes del producto (unica excepcion: los 2 `.csproj` locales de build, que son artefactos gitignored).

## 1. Baseline

- `git rev-parse HEAD` = `91d471121462fa263889e31c4a6cc24ad090fa3b` (coincide con el esperado).
- `git status --porcelain -- Assets/_Projet/Resources/Narrative Assets/_Projet/Scripts/StoryEpisodes Assets/_Projet/Scripts/Core/Editor` antes de importar = vacio (limpio).
- El JSON importado declara `project=Villa del Chef`, `repo_main_sha=91d471121462fa263889e31c4a6cc24ad090fa3b` (coincide con HEAD), `schema_version="1.0"`, `stories=40` (8 actos de 5), `story_id`/`recipe_id` unicos (0 duplicados).

## 2. Copia realizada (10 archivos, byte-exacta con Copy-Item)

Ningun destino existia previamente; no se sobrescribio nada. Se crearon las carpetas `Assets/_Projet/Resources/Narrative/` y `Assets/_Projet/Scripts/StoryEpisodes/` (sus `.meta` de carpeta vienen del paquete copiado). `Assets/_Projet/Scripts/Core/Editor/` ya existia.

Raiz origen: `Assets/_Drop/Villa_del_Chef_40_Historias_y_Recetas/IMPORTAR_EN_UNITY/Assets/_Projet/`

| # | Archivo (relativo a la raiz origen -> destino) | Bytes | SHA-256 origen = destino |
| - | ---------------------------------------------- | ----- | ------------------------ |
| 1 | `Resources/Narrative.meta` -> `Assets/_Projet/Resources/Narrative.meta` | 172 | `D6363C830469201650A7B699D3BDA22E89880A8810C6396E28CB91F5EB274CD7` |
| 2 | `Resources/Narrative/historias_40_datos.json` -> `Assets/_Projet/Resources/Narrative/historias_40_datos.json` | 204014 | `8E23F53E57E5032AE667B0E0CC0AEFE1306F0C7A77E3CE8D6FAE31519A3F0C8C` |
| 3 | `Resources/Narrative/historias_40_datos.json.meta` -> `Assets/_Projet/Resources/Narrative/historias_40_datos.json.meta` | 158 | `6F09F4E66F927A4D83C2719CB455D9E248D44D8B058ECC2CCB204C1AF70AAC34` |
| 4 | `Scripts/StoryEpisodes.meta` -> `Assets/_Projet/Scripts/StoryEpisodes.meta` | 172 | `D131289935D7728DB91E4461AEC610D0FEE40E8737E1358A0033AA1C5F455323` |
| 5 | `Scripts/StoryEpisodes/StoryRecipeCatalog40.cs` -> `Assets/_Projet/Scripts/StoryEpisodes/StoryRecipeCatalog40.cs` | 7033 | `6EC2864E64F721AABD0912E3F78662EAC400B98C1458E317D06065C83D086BCD` |
| 6 | `Scripts/StoryEpisodes/StoryRecipeCatalog40.cs.meta` -> `Assets/_Projet/Scripts/StoryEpisodes/StoryRecipeCatalog40.cs.meta` | 243 | `D0E3267257F64883C22DAA9DB06CA8AEAA870094B2A9EB287B0E706F70DBC21C` |
| 7 | `Scripts/Core/Editor/StoryRecipeCatalog40Validator.cs` -> `Assets/_Projet/Scripts/Core/Editor/StoryRecipeCatalog40Validator.cs` | 2403 | `687D3DC986C26E581F71CC7DA9CF91B305F2C3D3719BFBA55F1249A0343F84C5` |
| 8 | `Scripts/Core/Editor/StoryRecipeCatalog40Validator.cs.meta` -> `Assets/_Projet/Scripts/Core/Editor/StoryRecipeCatalog40Validator.cs.meta` | 243 | `C85B75F5FFD0B5470DB8F622B6B639A8A1C3DAD836ABBEDAE59F4517924528F8` |
| 9 | `Scripts/Core/Editor/StoryRecipeCatalog40EditModeTests.cs` -> `Assets/_Projet/Scripts/Core/Editor/StoryRecipeCatalog40EditModeTests.cs` | 1714 | `0F50B91340339F674F19AD5CE8154AED093A711D3CDF8D1ABD905312D33D7180` |
| 10 | `Scripts/Core/Editor/StoryRecipeCatalog40EditModeTests.cs.meta` -> `Assets/_Projet/Scripts/Core/Editor/StoryRecipeCatalog40EditModeTests.cs.meta` | 243 | `7E121CB695E765E1CBBFB256A78C154F9AC3F83D99803E8C98E1CF9A19FB6563` |

Verificacion SHA-256: 10/10 pares con hash identico (columna `iguales=SI` en `hashes_importacion_story40.csv`).

## 3. GUIDs

Mapa GUID -> archivo (leido de los metas fuente):

| GUID | Archivo |
| ---- | ------- |
| `94a24f1db07f484eb185c38956d6a3d4` | `Assets/_Projet/Resources/Narrative.meta` (carpeta) |
| `ff5a5b7d62a64d70b722a117f6f0725b` | `Assets/_Projet/Resources/Narrative/historias_40_datos.json.meta` |
| `be6f83b59fe9420aba66fd3b8593fda5` | `Assets/_Projet/Scripts/StoryEpisodes.meta` (carpeta) |
| `882d1bb1a8344f1caacf2f5f7399fbce` | `Assets/_Projet/Scripts/StoryEpisodes/StoryRecipeCatalog40.cs.meta` |
| `8aad901142e74d6a80da32c1bf649c74` | `Assets/_Projet/Scripts/Core/Editor/StoryRecipeCatalog40Validator.cs.meta` |
| `144f53c0b4c040c29fbde9686be3c270` | `Assets/_Projet/Scripts/Core/Editor/StoryRecipeCatalog40EditModeTests.cs.meta` |

Resultados del escaneo global (`Assets/**/*.meta`):

- Pre-copia (10706 metas, 10706 GUIDs unicos): cada uno de los 6 GUIDs aparecia exactamente 1 vez y esa ocurrencia era el meta fuente dentro de `Assets/_Drop/Villa_del_Chef_40_Historias_y_Recetas/`. No habia colisiones con assets preexistentes del proyecto -> se procedio.
- Post-copia (10716 metas, 10710 GUIDs unicos):
  - Fuera del paquete fuente `_Drop/Villa_del_Chef_40_Historias_y_Recetas/`: cada GUID aparece EXACTAMENTE 1 vez, en su destino en `_Projet` (PASS efectivo).
  - Conteo total dentro de `Assets`: cada GUID aparece 2 veces, exclusivamente por la copia fuente que permanece en `_Drop` (fuente + destino). Es inherente a la operacion solicitada (copiar conservando GUIDs sin retirar el paquete fuente).
  - OBSERVACION/PENDIENTE para direccion: `Assets/_Drop.meta` existe, por lo que Unity importa `_Drop` como parte del proyecto y puede reportar conflicto de GUID duplicado al reimportar. Se recomienda que direccion, tras confirmar la importacion en Unity, mueva/elimine el arbol `IMPORTAR_EN_UNITY` (o el paquete completo) fuera de `Assets/` o lo renombre con sufijo `~` para que cada GUID resuelva una sola vez. No ejecutado por restriccion de alcance.
- Metas de evidencia creados en esta sesion: 4 GUIDs nuevos generados y verificados como unicos antes de escribirlos (`9c8c2c23c5c8489697a81564cda14d9f`, `51f705415bfe4048ad6e083c7cac069e`, `20ac6361ebd34bdfa1791ef0de72ac02`, `70759527ebac4fde922dc1c62e79e4dd`).

## 4. Compilacion estatica (dotnet build)

- `git check-ignore Assembly-CSharp.csproj Assembly-CSharp-Editor.csproj` -> exit 0: ambos estan gitignored (artefactos locales de Unity, no versionados). Se editaron como artefactos locales de build.
- Baseline (ambos PASS, 0 errores, 0 advertencias):
  - `dotnet build Assembly-CSharp.csproj -nologo -v:m` -> Compilacion correcta (15.71 s).
  - `dotnet build Assembly-CSharp-Editor.csproj -nologo -v:m` -> Compilacion correcta (5.40 s).
- Entradas anadidas (patron `<Compile Include="Assets\_Projet\..." />`, sin duplicados, verificadas 1/1 y 2/2):
  - `Assembly-CSharp.csproj`: `Assets\_Projet\Scripts\StoryEpisodes\StoryRecipeCatalog40.cs`
  - `Assembly-CSharp-Editor.csproj`: `Assets\_Projet\Scripts\Core\Editor\StoryRecipeCatalog40Validator.cs` y `Assets\_Projet\Scripts\Core\Editor\StoryRecipeCatalog40EditModeTests.cs`
- Post (ambos PASS, 0 errores, 0 advertencias; ejecutados tambien con `--no-incremental` para forzar recompilacion):
  - `dotnet build Assembly-CSharp.csproj -nologo -v:m --no-incremental` -> Compilacion correcta (3.11 s).
  - `dotnet build Assembly-CSharp-Editor.csproj -nologo -v:m --no-incremental` -> Compilacion correcta (3.53 s).
- Verificacion adicional: busqueda binaria de nombres en los DLLs generados (`Temp/bin/Debug/`): `StoryRecipeCatalog40` presente en `Assembly-CSharp.dll`; `StoryRecipeCatalog40Validator` y `StoryRecipeCatalog40EditModeTests` presentes en `Assembly-CSharp-Editor.dll`. El codigo nuevo compila realmente.
- Re-verificacion final (3:57, con las ediciones paralelas ajenas de la seccion 5 ya presentes en el arbol): `dotnet build Assembly-CSharp.csproj -nologo -v:m` -> Compilacion correcta (2.40 s); `dotnet build Assembly-CSharp-Editor.csproj -nologo -v:m` -> Compilacion correcta (3.07 s). Ambos 0 errores / 0 advertencias.
- Logs crudos completos: `build_runtime.txt` y `build_editor.txt` (baseline + post). No hubo errores, por lo que no hay pendientes de parcheo de codigo.

## 5. git status --porcelain posterior (Assets/_Projet, primeras 60 lineas)

```text
?? Assets/_Projet/Documentation/DesignProposals.meta
?? Assets/_Projet/Documentation/DesignProposals/
?? Assets/_Projet/Documentation/QA/Story40.meta
?? Assets/_Projet/Documentation/QA/Story40/
?? Assets/_Projet/Resources/Narrative.meta
?? Assets/_Projet/Resources/Narrative/
?? Assets/_Projet/Scripts/Core/Editor/StoryRecipeCatalog40EditModeTests.cs
?? Assets/_Projet/Scripts/Core/Editor/StoryRecipeCatalog40EditModeTests.cs.meta
?? Assets/_Projet/Scripts/Core/Editor/StoryRecipeCatalog40Validator.cs
?? Assets/_Projet/Scripts/Core/Editor/StoryRecipeCatalog40Validator.cs.meta
?? Assets/_Projet/Scripts/StoryEpisodes.meta
?? Assets/_Projet/Scripts/StoryEpisodes/
```

- Nuevos de esta sesion: `Resources/Narrative*`, `Scripts/StoryEpisodes*`, los 4 archivos `StoryRecipeCatalog40*` en `Scripts/Core/Editor/` y los archivos de evidencia dentro de `Documentation/QA/Story40/OpenCode/20261019/` (este informe, CSV, builds y 4 metas).
- `Documentation/DesignProposals*` y `Documentation/QA/Story40.meta` + `Story40/` no fueron creados por esta sesion (carpetas/metas preexistentes de direccion, ya untracked antes). No se tocaron.
- Archivos rastreados: sin modificaciones ni borrados por esta sesion. Nota de concurrencia: despues de la captura de arriba (y despues de los builds de la seccion 4), un workstream paralelo ajeno a S1 modifico `Assets/_Projet/Scripts/Core/GameEvents.cs` (mtime 19/10/2026 3:55:24) y `Assets/_Projet/Scripts/NPC/VendorController.cs` (mtime 19/10/2026 3:55:53) con cambios de "Merchant Mission Tracking" (+61 / -1 lineas), y aparecio la carpeta nueva `Assets/_Projet/ScriptableObjects/Characters/` (untracked, ajena a Story40). S1 no toco ninguno de esos archivos en ningun comando; el re-build final de la seccion 4 sigue en PASS con esas ediciones presentes. Quedan como trabajo de otra sesion, sin commit.
- Sin commits ni pushes.

## 6. Pasos PENDIENTES en Unity (no ejecutados en esta sesion)

1. Abrir el proyecto en Unity 6000.6.2f1, esperar la importacion completa y revisar la consola antes de usar el Editor. Precaucion: si aparecen avisos de GUID duplicado, corresponden a la copia fuente en `_Drop` (seccion 3); resolver moviendo/retirando el paquete fuente.
2. Menu del Editor: `Tools > Villa del Chef > Validar 40 historias y recetas` (valida 40 historias, RecipeSO por ID, plato final y arte; imprime `[VDC-40]` en consola).
3. Test Runner EditMode: `StoryRecipeCatalog40EditModeTests` (clase `VillaDelChef.EditorTests.StoryRecipeCatalog40EditModeTests`, 2 tests) y luego la suite EditMode completa; conservar XML/log y capturas.
4. Comando de ejemplo (propuesto, NO ejecutado en esta sesion; sustituir rutas de salida por las definitivas):

```powershell
"C:\Program Files\Unity\Hub\Editor\6000.6.2f1\Editor\Unity.exe" -batchmode -projectPath "D:\escritorio\My project" -runTests -testPlatform EditMode -testFilter VillaDelChef.EditorTests.StoryRecipeCatalog40EditModeTests -testResults "<ruta xml>" -logFile "<ruta log>"
```

Sugerencia de salidas: `<ruta xml>` = `D:\escritorio\My project\Assets\_Projet\Documentation\QA\Story40\OpenCode\20261019\unity_editmode_results.xml`; `<ruta log>` = `D:\escritorio\My project\Assets\_Projet\Documentation\QA\Story40\OpenCode\20261019\unity_editmode.log` (crear con sus `.meta` si Unity no los genera en la misma pasada).

## 7. Limites y siguientes dependencias

- La validacion de esta sesion es estatica (dotnet build + verificacion de bytes/GUIDs). NO reemplaza la importacion real en Unity ni Play Mode; los EditMode tests deben correr dentro de Unity.
- Restricciones vigentes del paquete: NO activar los episodios como misiones con recompensa, NO duplicar `QuestManager`/`OnCustomerOrdered`, NO introducir un segundo temporizador de paciencia. La integracion de gameplay depende de las tareas canonicas `VDC-ORD` y `VDC-ATR` (politica de guardado/progreso).
- Siguiente dependencia inmediata: turno de Unity (importacion + menu de validacion + EditMode tests) y decision de direccion sobre el paquete fuente en `_Drop` para eliminar la duplicacion de GUIDs dentro de `Assets`.
- Sin commit/push por restriccion expresa; todo queda como archivos nuevos sin rastrear para revision de direccion.
