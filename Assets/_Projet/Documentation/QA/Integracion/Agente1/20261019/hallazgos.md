# VDC-INT-QA-001 — Hallazgos de la auditoría de integración

**Auditor:** OpenCode (integrador/QA Unity).  
**Fecha:** 19/10/2026.  
**Baseline:** diff `58d56227..73258301` (73 archivos: 22 M + 51 A + 0 D) + estado local (13 entradas).  
**Regla aplicada:** cero modificaciones al producto durante la auditoría; solo lectura + carpeta de evidencia + append en bitácora.

## Veredicto de integración

**Sin fallos bloqueantes.** El lote commiteado compila limpio (runtime/editor: 0 errores / 0 advertencias), la suite EditMode completa pasa **20/20** en este worktree, y el commit **no toca** escenas, prefabs, arte, audio ni archivos congelados de otros componentes. Los hallazgos siguientes son de limpieza/proceso y **ninguno pertenece al lote auditado**.

## Tabla de hallazgos

| ID | Severidad | Hallazgo | Evidencia | Acción sugerida |
|---|---|---|---|---|
| H-01 | **C3** (limpieza) | `Assets/_Projet/Scenes/02_Restaurant.unity.bak` (+`.meta`) trackeado dentro de `Assets` (719.799 bytes). Histórico: commit `9ba260f5` (16/10/2026). | `temporales_duplicados.txt`; `git ls-files` | Candidato para `VDC-CLEAN-001` (retiro/traslado con revisión del propietario). **No se tocó.** |
| H-02 | **C3** (limpieza) | Duplicación funcional `TestVicunaQA.cs`: global (`_Projet/TestVicunaQA.cs`) vs `VillaDelChef.Validation.TestVicunaQA` (`Scripts/Validation/TestVicunaQA.cs`). Sin colisión de compilación (namespaces distintos); ambos referenciados por escenas QA. Histórico: commit `5cff2deb` (18/10/2026). | `temporales_duplicados.txt`; contenido de ambos archivos | Consolidar a una única versión en `VDC-CLEAN-001`. **No se tocó.** |
| H-03 | **C3** (proceso) | `Scripts/Core/Editor/AmbientCharacterSystemTest.cs` modificado en el lote (+143/−96; añade SKIPs TEST 44/58) **sin entrada de bitácora reciente que atribuya autoría** (último cambio previo registrado: 25/09). Es harness Editor, no producto runtime. | `inventario_lote_name_status.txt`; búsqueda en `AI_SESSION_LOG.md` | Que dirección confirme procedencia al revisar; no bloquea compilación ni tests. |
| H-04 | **Info** | `git diff --check`: 75 avisos de «trailing whitespace», **100 % en YAML generado por Unity** (`.meta`/`.asset`, patrón `clave: ` con espacio final — idéntico a metas preexistentes); **0 en C#**. | `diff_check.txt` (`diff_check_worktree.txt` limpio) | Ninguna; artefacto estándar del serializador de Unity. |
| H-05 | **Info** | Premisa de la tarjeta («71 entradas locales») vs realidad: **73 archivos** en `73258301`. El commit externo ocurrió a las 02:11:50 (previo a la toma, ~05:20Z). Diferencia = 2 guías QA nuevas + sus `.meta` contabilizadas al momento del commit. | `conteos.txt`, `commit_stat.txt` | Documentado en `manifiesto_archivos.md` §E; sin acción. |

> **Contraste exigido (discordancias):** no se encontraron fallos de integración, migraciones incompletas ni APIs duplicadas dentro del diff. El único cruce aparente con archivos congelados de otros componentes fue un **falso positivo** del primer check (el patrón `Table` contra la ruta `ScriptableObjects`); el check corregido (case-sensitive por nombre de archivo) da **0 intersecciones**.

## No-hallazgos verificados (positivos)

- **Pares `.asset`/`.meta`:** `Resources/Quests` = 32/32 (21/21 arcos con meta, 0 huérfanos, 0 faltantes). C# bajo `_Projet` = 202; **0 sin `.meta`**. Los C# nuevos del lote (`MerchantNarrativeEditModeTests.cs`, `WorkerProductionPlanner.cs`) tienen su `.meta` en el commit.
- **Congelados ajenos:** 0 intersecciones (18 patrones, case-sensitive, por nombre de archivo).
- **Escenas/prefabs/arte/audio en el lote:** 0 (sin cambios `.unity`, `.prefab`, `.png`, `.wav`).
- **Persistencia de `isAccepted`:** roundtrip JSON verificado por test NUnit (`QuestSaveData_RoundTripsIsAccepted_ThroughJson`, PASS) + mapeos en `QuestManager.cs` (L37/385/434/444/581) y `SaveData.cs` (L97).
- **Alcance de `PlayerController`:** el diff solo añade métodos de diálogo (`GetAttitudeAffectedDialogue`, `GetCharacterDialogue`, `GetLiveRelationshipLevel`); movimiento/lógica de jugador intactos.
- **Compilación:** `dotnet build` runtime y editor → exit 0, 0 errores / 0 advertencias (`compilacion_runtime.log`, `compilacion_editor.log`).
- **Suite EditMode:** 20/20 PASS, 0 failed, 0 skipped, exit 0 (`resultado_editmode.md`, `editmode_full.xml`, `unity_editmode_full.log`).

## Límites

Play Mode, playtest visual, Android y migración de save real: **NOT_RUN** (fuera del alcance de esta tarjeta). Las 59 pruebas ambientales pertenecen a `VDC-QA-AMBIENT-001`.

---

## Anexo A — Observación de cierre (protocolo §7): cambios externos durante la auditoría

Registrado el 19/10/2026 02:28 local (05:28Z). Rutas **ajenas al lote auditado** y **no cubiertas** por la corrida 20/20 (02:19:07 local):

| Ruta | Tipo | Timestamps (hora local) |
|---|---|---|
| `Scripts/Customers/CustomerController.cs` | Modificado (271+/71−) | mtime 19/10 **02:25:06** |
| `Scripts/Core/Editor/CustomerOrderBubbleTests.cs` (+`.meta`) | Nuevo | creado 19/10 **02:21:22**; mtime 02:25:06 |

- Sin entrada de RESERVA en la bitácora para esas rutas al cierre; sin procesos Unity activos; última escritura observada 02:25:06.
- El `.meta` del test nuevo lo generó el import de cierre de esta auditoría (~02:21) al detectar el archivo en `Assets`; no hubo otra intervención de este agente.
- **Acción solicitada a dirección:** confirmar autor/reserva y exigir su verificación propia (compilación + tests + Unity) antes de integrar. Este agente no tocó ni verificó esas rutas.
