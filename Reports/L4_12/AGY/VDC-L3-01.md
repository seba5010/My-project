# VDC-L3-01 - Encargos diarios: verificación y cierre de reglas

**Tarjeta:** `VDC-L3-01` (Encargos diarios: 3 misiones Diaria por día de juego, semilla determinista, racha y bono).
**Agente:** SubQ Savant 1.4 Free (opencode) · **Fecha:** 2026-12-17 · **Estado:** `ENTREGADA_PARA_REVISION`.
**Alcance:** solo código. Sin escenas, arte, `.meta`, `SaveData.cs`, `git` ni ejecución de Unity.

---

## 1. Verificación previa (qué ya existía)

La tarjeta ya tenía una entrega técnica del 2026-12-15 (Antigravity). Antes de escribir nada revisé:

| Pieza | Estado encontrado |
|---|---|
| `Scripts/Save/SaveData.cs:339-345` | 6 campos diarios con defaults: `dailyQuestsDay`, `dailyQuestIDs`, `dailyCompletedQuestIDs`, `dailyStreak`, `lastDailyStreakDay`, `dailyBonusClaimedToday`; normalizados en `NormalizeCollections()` (`:536-540`). |
| `Scripts/Save/SaveManager.cs:856-860` | Normalización defensiva de los mismos campos al cargar. |
| `Scripts/Managers/QuestManager.cs:1350-1710` | Sorteo determinista (`ComputeDailySeed`, `SelectDailyQuests`), racha (`TryAdvanceDailyStreak`), bono `50 * racha` con tope 500, restauración por día, exclusión del tope 1+3 y evento `OnDailyStreakBonusAwarded`. |
| `Scripts/UI/PhoneUIController.Missions.cs` | Pestaña **Diarias**, tarjeta de racha/bono/progreso y cobro idempotente vía `CompleteQuest`. |
| `Scripts/Core/Editor/DailyQuestGenerator.cs` + `Resources/Quests/Daily/*.asset` | 12 encargos diarios generados (niveles 1-5). |
| `Scripts/Core/Editor/DailyQuestsEditModeTests.cs` | Suite heredada: determinismo, tope 1+3, racha con tope, migración de save antiguo. |
| `Scripts/Core/Editor/LanzSoloRestauranteEditModeTests.cs:334-385` | Exclusión de diarias de cosecha sin `exp_crops`. |

No se duplicó ninguno de esos sistemas.

## 2. Qué se completó en esta pasada

La única regla del encargo que faltaba era la **exclusión por ciudad bloqueada**. El sorteo filtraba nivel y huerto, pero no `CityAccessConfig`.

### `Assets/_Projet/Scripts/Managers/QuestManager.cs`

1. **Nuevo helper público `IsCityBoundDailyQuest(QuestSO)`** (`:1460-1481`): clasifica como dependiente de la ciudad una diaria con interacción de mundo de comerciante (`StartMerchantMission`, `CompleteMerchantMission`, `UnlockMerchantRecipe`, `ImproveMerchantRelationship`). Es conservador y no afecta a los arcos normales, que se aceptan por teléfono con la ciudad cerrada (R12).
2. **Sobrecarga completa de `SelectDailyQuests(...)`** (`:1407-1448`) con `cityAccessAllowed`: si es `false`, descarta las diarias de ciudad además de las de cosecha sin huerto y las de nivel superior. Las sobrecargas de 4 y 5 argumentos se conservan delegando con `cityAccessAllowed: true` (API pública intacta y comportamiento previo).
3. **`EnsureDailyQuestsForDay`** (`:1594-1601`) pasa el estado real `CityAccessConfig.IsCityAccessAllowed(out _)` junto a `IsCropsExpansionUnlocked()`.

### Persistencia

No hizo falta ningún campo nuevo: los 6 campos existentes de `SaveData` cubren día sorteado, IDs del día, completados, racha, último día de racha y bono cobrado. `SaveData.cs` no se tocó.

## 3. Archivos tocados

- `Assets/_Projet/Scripts/Managers/QuestManager.cs` (cambio mínimo: helper + sobrecarga + paso de estado en `EnsureDailyQuestsForDay`).
- `Assets/_Projet/Scripts/Core/Editor/DailyOrdersEditModeTests.cs` (**nuevo**, 4 pruebas).
- `Assembly-CSharp-Editor.csproj` (artefacto generado: una línea `<Compile Include>` para el test nuevo; Unity lo regenera igual).
- `Reports/L4_12/AGY/VDC-L3-01.md` (este informe).
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md` (entrada agregada).

## 4. Pruebas nuevas (`DailyOrdersEditModeTests`, categoría `VDC_L3_DAILY_ORDERS`)

1. `SameGameDay_ProducesTheSameDailyDraw`: misma semilla de día = mismo sorteo, independiente del orden del pool.
2. `DifferentGameDays_ChangeTheDailyDraw`: la semilla cambia por día y en 20 días hay más de una combinación distinta.
3. `LockedCityOrGarden_NeverAppearsInDailyDraw`: en 60 días, con ciudad y huerto bloqueados nunca sale una diaria de ciudad ni de cosecha; con ambos abiertos sí pueden salir.
4. `StreakIncreases_AndBonusIsPaidOnlyOncePerDay`: día 1 racha 1 y bono 50; reintentos del mismo día no re-sortean ni pagan dos veces; día 2 consecutivo racha 2 y bono 100.

Mock polimórfico R19 de `SaveManager` (propiedades `virtual` sobreescritas), sin tocar el save real.

## 5. Supuestos

- "Requiere ciudad" = diaria de interacción de mundo con comerciante. El pool canónico actual (12 diarias de cocina/servicio/cosecha) no tiene ninguna, así que hoy el comportamiento no cambia; la regla protege futuros encargos.
- La restauración del mismo día conserva el sorteo ya guardado. Si `CityAccessConfig` cambiara a bloqueada con el mismo día ya sorteado, las diarias guardadas se mantienen (no se re-sortea a mitad de día para no perder progreso). El filtro se aplica al sortear un día nuevo.
- La regla D4 de `MISIONES_COLUMNA_V1.md` (excluir diarias que solapen con una misión activa) sigue **pendiente de aprobación del dueño** (sección 9 del documento) y no se aplicó.

## 6. Pendientes / no hecho

- **No se ejecutó Unity ni la suite EditMode** (tarea solo de código): compilación y corrida quedan para la revisión de Dirección.
- Sin capturas ni arte: no se creó ningún PNG (regla de arte).
- Sin `git commit`, `push`, `reset`, `checkout`, `clean` ni borrado de archivos.
