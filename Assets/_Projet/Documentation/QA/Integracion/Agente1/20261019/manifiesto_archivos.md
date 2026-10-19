# VDC-INT-QA-001 — Manifiesto del lote local (Agente 1)

**Fecha:** 19 de octubre de 2026 (toma ~05:20Z).  
**Auditor:** OpenCode (integrador/QA Unity).  
**Baseline auditado:** rama `main`, diff `58d56227..73258301` (lote local absorbido por el commit `73258301`) + estado local restante.

> **Nota de premisa:** la tarjeta describía «71 entradas locales (22 modificadas + 49 sin seguimiento)». El commit `73258301` ("feat: add character quest assets, dialogue modifiers, and related narrative and editor systems", 19/10/2026 02:11:50) absorbió ese lote **antes** de esta toma. Contenido real del commit: **73 archivos = 22 modificados + 51 altas + 0 borrados**. El estado local restante al tomar la tarea eran los 6 archivos de dirección; la diferencia 71→73 se explica por las 2 guías QA nuevas + sus `.meta` contabilizadas al momento del commit (ver sección E).

## A. Narrativa — Fases 3–5 (propietario: OpenCode; registros `VDC-NARRATIVA-FASES345-01`, `VDC-NARRATIVA-ARCOS-01`)

| Archivo | Δ | Propósito |
|---|---|---|
| `Scripts/Managers/QuestManager.cs` | M +272/−37 | Gating de arcos (`CanAcceptArcQuest`/`AcceptArcQuest`/`TryAcceptNextArcQuest`), capítulo idempotente, relación/bono, `isAccepted` |
| `Scripts/Save/SaveData.cs` | M +7 | `QuestSaveData.isAccepted` (persistencia con migración) |
| `Scripts/ScriptableObjects/QuestSO.cs` | M +7 | `requiresSpecificAttitude` (actitud en capítulo final) |
| `Scripts/ScriptableObjects/CharacterDialogueModifiers.cs` | M +25 | 21 líneas es-CL por actitud (`GetAttitudeLine`) |
| `Scripts/Characters/DialogueManager.cs` | M +62/−18 | Pipeline actitud/relación, restauración de actitud, caché |
| `Scripts/Characters/PlayerController.cs` | M +35/−54 | Solo diálogo: `GetAttitudeAffectedDialogue(string, CharacterSO)`, `GetCharacterDialogue`, `GetLiveRelationshipLevel` (movimiento intacto) |
| `Scripts/UI/VendorUI.cs` | M +215/−2 | Saludo por actitud/relación, línea de vínculo, tarjeta de misión con Aceptar |
| `Scripts/UI/QuestUI.cs` | M +182/−6 | Selector de actitud, tarjetas enriquecidas (comerciante/capítulo) |
| `Scripts/Core/GameEvents.cs` | M +3 | `OnMerchantRelationshipChanged` |
| `Scripts/Core/Editor/MerchantCharacterSOGenerator.cs` | M +38/−7 | Generador canónico: modifiers con 21 líneas |
| `Scripts/Core/Editor/MerchantQuestArcGenerator.cs` | M +18/−2 | Gating en `_03` (7 actualizados) |
| `Scripts/Core/Editor/MerchantNarrativeEditModeTests.cs` (+`.meta`) | A +359 | 10 tests EditMode NUnit (integridad, gating, capítulos, JSON) |

## B. Quests y modificadores generados (propietario: OpenCode, vía generadores canónicos)

| Archivo | Δ | Propósito |
|---|---|---|
| `Resources/Quests/quest_{elena,bruno,tomas,marina,amelia,lucas,sofia}_{01,02,03}.asset` | A (21) | Arcos de 3 misiones por comerciante (`merchantID`, `parentArcID`, `relationshipChange=1`, recompensa de receta real) |
| `Resources/Quests/*.asset.meta` | A (21) | Metas Unity de los 21 quests |
| `Resources/DialogueModifiers/dialogue_mod_{7 comerciantes}.asset` | M (7) | `pragmaticoLine`/`curiosoLine`/`acogedorLine` con las 21 líneas es-CL |

## C. Ayudante autónomo de cocina (propietario: OpenCode; registro `VDC-COCINA-AYUDANTE-01`)

| Archivo | Δ | Propósito |
|---|---|---|
| `Scripts/Workers/WorkerProductionPlanner.cs` (+`.meta`) | A +396 | Planificador de un paso: retiro de frío, variantes, crafting, `prep_*`, platos de electrodoméstico |
| `Scripts/Workers/WorkerController.cs` | M +80/−21 | P2 sin mostrador para elaboraciones, P2b recogida DishReady de electrodomésticos, P5 abastecimiento autónomo |

## D. QA ambiental (lote histórico sin entrada de autoría reciente)

| Archivo | Δ | Propósito | Observación |
|---|---|---|---|
| `Scripts/Core/Editor/AmbientCharacterSystemTest.cs` | M +143/−96 | Suite de pruebas ambientales (harness Editor; añade SKIPs de TEST 44/58) | Modificado dentro del lote pero **sin entrada de bitácora reciente que lo atribuya**; la dirección lo censó y congeló hasta este gate. Es harness Editor, no producto runtime. Último cambio anterior: 25/09/2026. |

## E. Documentación incluida en el commit

| Archivo | Δ | Propósito |
|---|---|---|
| `Documentation/AI_SESSION_LOG.md` | M | Bitácora (entradas de las entregas del lote) |
| `Character_Narrative_Vitacora.md` | M | Vitácora narrativa: Fases 3–5 ✅, §12/§13 |
| `Documentation/QA/Narrativa/GUIA_QA_NARRATIVA_FASES345_20261019.md` (+`.meta`) | A | Guía QA Play Mode P1–P9 de este lote |
| `Documentation/QA/PlazaRestaurante/OpenCode/GUIA_QA_AYUDANTE_COCINA_AUTONOMA_20261019.md` (+`.meta`) | A | Guía QA E1–E8 del ayudante autónomo |
| `Documentation/QA/PlazaRestaurante/OpenCode.meta` | A | Meta de la carpeta `OpenCode` |

## F. Estado local restante (fuera del commit; 13 entradas al auditar)

| Entrada | Δ | Propietario | Propósito |
|---|---|---|---|
| `Documentation/DIRECCION_PROYECTO_ACTUAL.md` (+`.meta`) | ?? | Codex/root | Dirección vigente |
| `Documentation/BACKLOG_MAESTRO_ACTIVO.md` (+`.meta`) | ?? | Codex/root | Cola única de trabajo |
| `Documentation/PROTOCOLO_DIRECCION_BITACORA.md` (+`.meta`) | ?? | Codex/root | Protocolo de reservas/entregas |
| `Documentation/TAREAS_INMEDIATAS_20261019.md` (+`.meta`) | ?? | Codex/root | Tarjetas despachadas (`VDC-INT-QA-001`, `VDC-ART-CW02-001`) |
| `Documentation/COORDINACION_ACTUAL.md` | M (+2) | Codex/root | Actualización de dirección 19/10 |
| `Documentation/PlanIntegral2026/INSTRUCCIONES_PARA_EMPEZAR.md` | M | Codex/root | Advertencia de backlog histórico |
| `Documentation/PlanIntegral2026/documentacion/06_BACKLOG_PRIORIZADO.md` | M | Codex/root | Advertencia de backlog histórico |
| `Documentation/AI_SESSION_LOG.md` | M | OpenCode (Agente 1) | Reserva + entrega de esta auditoría |
| `Documentation/QA/Integracion/` | ?? | OpenCode (Agente 1) | Carpeta de evidencia de esta auditoría |

## G. Verificaciones de estructura (resultados)

- **Pares de meta:** `Resources/Quests` = 32 `.asset` / 32 `.meta` (21/21 arcos completos, 0 huérfanos, 0 faltantes). C# bajo `_Projet` = 202; sin `.meta` = **0**.
- **C# nuevos del lote con meta:** `MerchantNarrativeEditModeTests.cs.meta`, `WorkerProductionPlanner.cs.meta` ✅ (ambos en el commit).
- **Archivos fuera de grupo en el lote:** ninguno (los 73 quedan clasificados en A–E).
- **Escenas/prefabs/arte/audio en el lote:** 0 (sin cambios de `.unity`, `.prefab`, `.png`, `.wav`…).
- **Congelados de otros componentes:** 0 intersecciones (check case-sensitive por nombre de archivo; el check inicial tuvo 2 falsos positivos por el patrón `Table` contra `ScriptableObjects` en la ruta).
- **Temporales/duplicados *dentro de* `Assets`:** 1 `.bak` trackeado (`Scenes/02_Restaurant.unity.bak` + `.meta`, desde `9ba260f5` del 16/10) y 1 duplicación funcional de nombre (`TestVicunaQA.cs` global vs `Scripts/Validation/TestVicunaQA.cs` en `VillaDelChef.Validation`, desde `5cff2deb` del 18/10). **Ninguno pertenece a este lote**; se reportan para `VDC-CLEAN-001`. No se tocaron.
- **`git diff --check`:** 75 avisos de «trailing whitespace», todos en YAML generado por Unity (`.meta`/`.asset`, patrón `clave: ` con espacio final — igual que metas preexistentes); **0 avisos en C#**. Se considera artefacto estándar del serializador, no defecto del lote.

## H. Compilación (comandos exactos de la tarjeta)

| Comando | Resultado |
|---|---|
| `dotnet build Assembly-CSharp.csproj --no-restore --nologo -v:q` | exit 0 — «Compilación correcta», **0 errores / 0 advertencias** (`compilacion_runtime.log`) |
| `dotnet build Assembly-CSharp-Editor.csproj --no-restore --nologo -v:q` | exit 0 — «Compilación correcta», **0 errores / 0 advertencias** (`compilacion_editor.log`) |
