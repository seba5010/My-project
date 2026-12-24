# FIX_PRUEBAS_FRAGILES — Corrección de pruebas frágiles EditMode

**Proyecto:** Villa del Chef  
**Base:** `Reports/L4_12/AGY/AUDIT_PRUEBAS_EDITMODE.md`  
**Ámbito modificado:** Exclusivamente archivos de prueba bajo `Assets/_Projet/Scripts/Core/Editor/` (sin tocar código de producción, escenas, arte ni `StreetClothesPlayerSelectionTests.cs`).  
**Unity ejecutado:** No (verificación estática por lectura directa de código).

---

## 1. Helpers `SetSingleton` endurecidos con `Assert.Fail`

En los 3 archivos señalados en la auditoría **y en 11 archivos adicionales** bajo `Assets/_Projet/Scripts/Core/Editor/`, el helper `SetSingleton` terminaba en un no-op silencioso si no encontraba ni campo ni propiedad escribible. Se agregó `return;` tras asignar la propiedad/campo final y `Assert.Fail(...)` al cierre del helper:

| Archivo:línea (post-edición) | Cambio aplicado |
|---|---|
| `Assets/_Projet/Scripts/Core/Editor/CapitulosWiringEditModeTests.cs:254-260` | `return;` tras `prop.SetValue` + `Assert.Fail(...)` si no encuentra campo ni propiedad escribible |
| `Assets/_Projet/Scripts/Core/Editor/ChapterCampaignResumeEditModeTests.cs:235-241` | `return;` tras `prop.SetValue` + `Assert.Fail(...)` |
| `Assets/_Projet/Scripts/Core/Editor/DailyQuestsEditModeTests.cs:453-459` | `return;` tras `field.SetValue` + `Assert.Fail(...)` |
| `Assets/_Projet/Scripts/Core/Editor/FirstSessionFlowTests.cs:454-460` | `return;` tras `prop.SetValue` + `Assert.Fail(...)` |
| `Assets/_Projet/Scripts/Core/Editor/FixCh14ProgresoEditModeTests.cs:228-245` | Soporte para propiedad escribible + `Assert.Fail(...)` si no encuentra campo ni propiedad |
| `Assets/_Projet/Scripts/Core/Editor/HuertoFix2EditModeTests.cs:80-86` | `return;` tras `field.SetValue` + `Assert.Fail(...)` |
| `Assets/_Projet/Scripts/Core/Editor/LevelUpModalEditModeTests.cs:278-284` | `return;` tras `backingField.SetValue` + `Assert.Fail(...)` |
| `Assets/_Projet/Scripts/Core/Editor/MerchantBenefitsEditModeTests.cs:316-322` | `return;` tras `property.SetValue` + `Assert.Fail(...)` |
| `Assets/_Projet/Scripts/Core/Editor/QaHuertoEditModeTests.cs:80-86` | `return;` tras `field.SetValue` + `Assert.Fail(...)` |
| `Assets/_Projet/Scripts/Core/Editor/QuestTrackerEditModeTests.cs:304-310` | `return;` tras `backingField.SetValue` + `Assert.Fail(...)` |
| `Assets/_Projet/Scripts/Core/Editor/Recetas2EditModeTests.cs:464-470` | `return;` tras `property.SetValue` + `Assert.Fail(...)` |
| `Assets/_Projet/Scripts/Core/Editor/ReputationMilestonesEditModeTests.cs:345-351` | `return;` tras `backingField.SetValue` + `Assert.Fail(...)` |
| `Assets/_Projet/Scripts/Core/Editor/TutorialToStoryEditModeTests.cs:486-492` | `return;` tras `prop.SetValue` + `Assert.Fail(...)` |
| `Assets/_Projet/Scripts/Core/Editor/VendorRelationshipAndArcLevelEditModeTests.cs:470-476` | `return;` tras `prop.SetValue` + `Assert.Fail(...)` |

*(Helpers que ya asercionaban y no requirieron cambios: `CoinSourceRefundEditModeTests.cs:85-93`, `P0QuestClaimAndClockEditModeTests.cs:374-387`, `QuestSourcesEditModeTests.cs:186-194`, `VillageMessageServiceEditModeTests.cs:711-719`.)*

---

## 2. Patrón 3 — `GraphicRaycaster` en canvas de prueba

**Resultado:** 0 cambios requeridos; **los 19 candidatos son falsos positivos**.

Verificación contra producción (`Assets/_Projet/Scripts/`):
- Las únicas UIs de producción cuyo canvas nace oculto con `GraphicRaycaster.enabled = false` son `OrderBoardInitializer.cs:88` / `OrderBoardUI.cs:138` (ya cubierto por `OrderBoardQaEditModeTests.cs:304,335` y `QaComandasEditModeTests.cs:68-70`) y `TutorialUI.cs:775` (ya cubierto por `FixPrimera2BajosEditModeTests.cs:144,150` y `QaTutorialUiEditModeTests.cs:80`).
- Los 19 archivos candidatos (`DaySummaryUIEditModeTests.cs:96`, `FirstHelperEditModeTests.cs:107`, `HuertoFix2EditModeTests.cs:254`, `PrimerDiaCompletoEditModeTests.cs:188`, `PrologoMejorasEditModeTests.cs:87`, `PulidoC2EditModeTests.cs:215`, `QaAtrasAndroidEditModeTests.cs:32`, `QaCierreDiaEditModeTests.cs:431`, `QaDialogosFlotantesEditModeTests.cs:90,150`, `QaGamepadEditModeTests.cs:272`, `QaInventarioUiEditModeTests.cs:28`, `QaMaestriaUiEditModeTests.cs:28`, `QaMenuOpcionesEditModeTests.cs:92`, `QaPausaAjustesEditModeTests.cs:90`, `QaPersonalEditModeTests.cs:73`, `QaPrologoUiEditModeTests.cs:108`, `QaResumenDiaEditModeTests.cs:99`, `RevContratarAyudanteEditModeTests.cs:77`, `TableOrderTakingEditModeTests.cs:140,158`) prueban UIs (`DaySummaryUI`, `HelperIntroDialogUI`, `CropSelectionUI`, `PrologueController`, `NPCConversationDialogueUI`, `InventoryUI`, `RecipeMasteryUI`, `PauseMenuUI`, `TableOrderNotesUI`) que en producción mantienen el `GraphicRaycaster` del canvas habilitado (ocultan su `panelRect`/`panelRoot` con `SetActive(false)` o comparten `ModalOverlay_Canvas`).

---

## 3. Patrón 4 — `Destroy` en EditMode (`Awake`/`OnEnable`) sin `LogAssert`

**Resultado:** 0 cambios requeridos; **el candidato señalado es falso positivo**.

- `DailyQuestsEditModeTests.cs:80-81`: crea `economyObject.AddComponent<EconomyManager>()`. En EditMode Unity **no** invoca `Awake()`, `Start()` ni `OnEnable()`, y `DailyQuestsEditModeTests.cs` tampoco llama `Awake()` por reflection sobre `economyManager`. Por tanto `EconomyManager.Awake()` (`Destroy(gameObject)`) nunca se ejecuta en esa prueba. Además, en `TearDown()` usa `DestroyImmediateSafe` (`DestroyImmediate`) y restaura el singleton previo.
- Las pruebas que sí invocan `Awake()` con duplicados que llaman `Destroy` en producción ya tienen manejo explícito (`BuildSystemEditModeTests.cs:129,147` con `LogAssert.Expect`; `QaPausaAjustesEditModeTests.cs:250` con `LogAssert.ignoreFailingMessages = true`).

---

## 4. Patrón 5 — Comparaciones de texto exacto frágiles

### Cambios aplicados

| Archivo:línea | Cambio aplicado | Motivo |
|---|---|---|
| `Assets/_Projet/Scripts/Core/Editor/ArenaVsMatchEditModeTests.cs:82-84` | `Assert.AreEqual("02:00", ...)` / `"$1.500"` / `"$1.000"` → `StringAssert.Contains("02:00", timerText.text)`, `StringAssert.Contains("1.500", localSalesText.text)`, `StringAssert.Contains("1.000", oppSalesText.text)` | El formato de moneda (`$`, separadores) y prefijos de tiempo provienen del formateo interno de `LiveSalesScoreboardUI`, no de texto inyectado por el test. |
| `Assets/_Projet/Scripts/Core/Editor/ArenaVsMatchEditModeTests.cs:89` | `Assert.AreEqual("01:00", timerText.text)` → `StringAssert.Contains("01:00", timerText.text)` | Ídem (formato de cronómetro UI). |
| `Assets/_Projet/Scripts/Core/Editor/ArenaVsMatchEditModeTests.cs:94` | `Assert.AreEqual("00:10", timerText.text)` → `StringAssert.Contains("00:10", timerText.text)` | Ídem (formato de cronómetro UI). |
| `Assets/_Projet/Scripts/Core/Editor/QaProgresionEditModeTests.cs:228,232` | `Assert.AreEqual("Nivel 2", hud.levelText.text)` → `StringAssert.Contains("2", hud.levelText.text)`; `Assert.AreEqual("70 / 415 XP", hud.xpText.text)` → `StringAssert.Contains("70 / 415", hud.xpText.text)` | El prefijo `"Nivel "` y sufijo `" XP"` son formato de presentación de `HUDController`, no datos controlados por la prueba. |

### Falso positivo descartado

- `Assets/_Projet/Scripts/Core/Editor/CustomerOrderBubbleTests.cs:88-89`: `Assert.AreEqual("Dafne", controller.customerNameText.text)` y `Assert.AreEqual("Completo italiano", controller.recipeNameText.text)`. **Descartado:** en las líneas `77` y `79` del mismo test se asignan explícitamente `character.displayName = "Dafne"` y `recipe.recipeName = "Completo italiano"`, por lo que son datos controlados por la propia prueba.
