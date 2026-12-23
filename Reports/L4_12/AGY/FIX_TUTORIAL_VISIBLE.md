# FIX_TUTORIAL_VISIBLE

**Tarea:** el dueño jugó una partida nueva y reportó "falta un tutorial al principio que no se ve".
**Agente:** opencode (SubQ Savant 1.4 Free) · **Fecha:** 2026-12-19 · **Unity:** no ejecutado (el dueño tiene el editor abierto).

---

## 1. Evidencia del log (`Logs/Editor.log`)

| Línea | Hecho |
| --- | --- |
| 7876 | `[PlayerController] Protagonista dinámico aplicado: 'Mario'` (partida nueva en marcha). |
| 7900-7947 | `[CampaignContract] ... NotStarted` y `[Chapter19_TutorialOnboarding] Capítulo 19 inicializado` (el capítulo narrativo existe, pero no dibuja UI). |
| 8239 | `[SaveManager] Partida guardada con éxito` (layout inicial de cocina). |
| **8268** | **`[TutorialUI] Botón Saltar presionado.`** (stack: `TutorialUI.<EnsureVisualHierarchy>b__19_1`, `TutorialUI.cs:387`). |
| 8291-8318 | `SkipTutorial → CompleteTutorial` guarda `tutorialCompleted = true` y da la recompensa. |

No hay ningún log de "Siguiente" ni de pasos previos: el único control que el dueño pudo tocar fue **Saltar**, y con un solo toque el tutorial quedó completado y persistido.

## 2. Diagnóstico (por qué no se veía / se perdió)

1. **El primer paso ocultaba el botón Siguiente.** `TutorialUI.HandleStepChanged` hacía `nextButton.SetActive(step == ExplainMarketAndFarming || step == ExplainQuestsAndFinish)`. En el paso 0 (`HarvestFirstCrop`) el único botón visible era `Saltar ✕` (90×26 px), que además completaba el tutorial de inmediato.
2. **Carrera de orden de `Start`.** `TutorialUI` es un objeto de escena y `TutorialManager` lo crea `RestaurantBootstrap.Start` (línea 402). Si `TutorialUI.Start` corría antes, `TutorialManager.Instance` era `null`: no se suscribía ni se reintentaba después, por lo que el mensaje del primer paso podía no llegar nunca al panel.
3. **Sin capa propia sobre el HUD.** El banner vive dentro de `SafeAreaContainer` del Canvas del HUD (`sortingOrder = 100`). Cualquier overlay por encima (OrderBoard 200, KitchenEquipmentView 190, modales 650, teléfono 850, pausa 5000) lo tapa, y los widgets creados después del tutorial (p. ej. `QuestHUDTrackerUI`) quedan por delante en el mismo Canvas.
4. **Sin activación/opacidad explícitas.** La ruta de inicio no llamaba `SetActive(true)` ni forzaba `CanvasGroup.alpha`; si el panel quedaba inactivo o transparente, no había recuperación.
5. `Chapter19_TutorialOnboarding` es un capítulo narrativo de datos (pasos en `SaveData`), no la UI de onboarding visible: no se modificó.

## 3. Cambios aplicados (archivo:línea ANTES → DESPUÉS)

### `Assets/_Projet/Scripts/UI/TutorialUI.cs`

| # | ANTES | DESPUÉS | Cambio |
| --- | --- | --- | --- |
| 1 | L16-L26 (campos UI) | **L28-L47** | Nuevos campos `tutorialCanvas`, `canvasGroup`, `tutorialRaycaster`, `skipButtonText`, `TutorialSortingOrder = 300`, `SkipConfirmationSeconds = 3`, estado de confirmación. |
| 2 | L43-L72 (`Start` con la lógica de save y suscripción) | **L64-L68** (`Start`) + **L70-L85** (`Update`) + **L91-L129** (`RefreshTutorialPresentation`) | `Start` delega; `Update` reintenta enlazar el manager si apareció después; `Refresh...` es idempotente, muestra el panel, dispara el mensaje y rellena el texto si el evento se perdió. |
| 3 | L74-L81 (`OnDestroy` usando `TutorialManager.Instance`) | **L164-L172** | Se desuscribe de la referencia realmente enlazada (`boundTutorialManager`). |
| 4 | (no existía) | **L131-L142** (`BindTutorialManager`) | Suscripción única y re-enlazable a `OnTutorialStepChanged` / `OnTutorialFinished`. |
| 5 | (no existía) | **L144-L162** (`ShowTutorialPanel` / `HideTutorialPanel`) | Activación explícita del panel y `CanvasGroup.alpha = 1`, `interactable`, `blocksRaycasts`. |
| 6 | L105-L115 (`EnsureVisualHierarchy`: anclas y tamaño fijo) | **L196-L214** | Llamada a `EnsureTutorialCanvasAboveHud()` (L198) y ancho responsivo acotado al padre (L206-L213); las anclas superiores se conservan (R14). |
| 7 | (no existía) | **L515-L547** (`EnsureTutorialCanvasAboveHud`) | Canvas anidado con `overrideSorting = true` y `sortingOrder = 300` (> HUD 100 y OrderBoard 200), `GraphicRaycaster` propio para los botones y `CanvasGroup` de visibilidad. |
| 8 | L376-L380 (texto Saltar) | **L475-L480** | Se cachea `skipButtonText` y se usa la etiqueta canónica. |
| 9 | L385-L401 (Saltar omite de inmediato) | **L484-L512** | Primera pulsación sólo arma la confirmación (`¿Seguro? ✕`, ventana de 3 s); la segunda confirma. Sin segundo toque no se completa ni se guarda nada. |
| 10 | (no existía) | **L549-L568** (`ArmSkipConfirmation` / `ResetSkipConfirmation`) | Estado y feedback visual de la confirmación; se reinicia en cada paso. |
| 11 | L404-L440 (`HandleStepChanged` con texto y visibilidad de botones) | **L570-L625** (`HandleStepChanged` → `ShowStep`) | Se conserva el nombre/método privado (lo usa `VillaChefAuditMcpBridge` por reflexión) y se añade `ShowStep` público para pruebas. |
| 12 | L422 (`nextButton` oculto salvo pasos 3-4) | **L607** | `nextButton.gameObject.SetActive(step != TutorialStep.Completed)`: el primer paso (y todo paso activo) muestra **Siguiente**. |
| 13 | L455-L462 (`HandleTutorialFinished`) | **L640-L644** | Reutiliza `ResetSkipConfirmation()` + `HideTutorialPanel()`. |

Se respeta AGENTS.md §4.6.1: `panelBackground.raycastTarget = false` (L223), `innerParchment.raycastTarget = false` (L251), textos y avatar sin raycast, y `SkipBtn` se conserva como último hermano (`skipTr.SetAsLastSibling()`, L483) para que el cierre quede al frente.

### `Assets/_Projet/Scripts/Managers/TutorialManager.cs`

| ANTES | DESPUÉS | Cambio |
| --- | --- | --- |
| L238 `private string GetMessageForStep(...)` | **L238-L239** `public string GetMessageForStep(...)` | Se expone el mensaje canónico para que `TutorialUI` lo use como respaldo determinista y para las pruebas. Sin cambios de lógica. |

### `Assets/_Projet/Scripts/Core/Editor/TutorialToStoryEditModeTests.cs`

| ANTES | DESPUÉS | Cambio |
| --- | --- | --- |
| (no existía; inserción antes de `CreateStory01Quest`, antigua L221) | **L221-L263** | Nueva prueba EditMode `TutorialUI_OnNewGame_IsActiveVisibleAndSortedAboveHud`. |

La prueba crea un HUD de prueba con `sortingOrder = 100`, un `TutorialManager` en el paso 0 y un `TutorialUI` hijo, y verifica:

- `panelRoot.activeSelf` y `activeInHierarchy` (panel activo en partida nueva).
- `CanvasGroup` con `alpha > 0` y `blocksRaycasts`.
- Canvas propio con `overrideSorting` y `sortingOrder > 100` (mayor al HUD).
- Nombre del mentor (`Don Mateo`), texto del primer paso no vacío y botón **Siguiente** visible.
- Un primer toque en **Saltar** NO completa el tutorial y cambia la etiqueta a confirmación.

## 4. Comportamiento resultante en partida nueva

- El panel del tutorial se mantiene activo, opaco y por encima del HUD (orden 300) al iniciar.
- El primer paso muestra a Don Mateo (Mentor), el texto del paso y el botón **Siguiente** (`TutorialUI.cs:607`).
- **Saltar** requiere dos toques separados (3 s máximo) y ya no omite el tutorial por accidente.
- Si `TutorialManager` se crea después del panel, `Update` lo enlaza y refresca el mensaje sin intervención del jugador.

## 5. Verificación realizada por el agente

- `grep` de cada miembro usado antes de usarlo (`GetMessageForStep`, `nextButton`, `skipButton`, `ExistingInstance`, `IsCropsExpansionUnlocked`, `Instance` de `TutorialTargetIndicator`).
- Relectura completa de `TutorialUI.cs` editado y del tramo nuevo de la prueba.
- Sin ejecución de Unity ni de compilador (indicación expresa: el dueño tiene el editor abierto).
- No se modificaron escenas, `.meta`, arte, `.asset`, `PlayerController.cs`, `CookingStation.cs` ni `Table.cs`; no se usó git ni se borraron/movieron archivos.
