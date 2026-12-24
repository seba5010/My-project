# QA_AVISOS_FLOTANTES — Auditoría de Avisos Flotantes y Notificaciones (`02_Restaurant`)

## 1. Alcance y Sistemas Auditados
Se auditaron en código los sistemas de avisos flotantes, toasts, notificaciones, popups de nivel y burbujas activos en `02_Restaurant`:
1. `HUDController` (`Assets/_Projet/Scripts/UI/HUDController.cs`): banner de notificaciones (`NotifyPlayer`, `ShowNotification`, `EnsureNotificationBanner`, `ApplyNotificationPlacement`).
2. `QuestHUDTrackerUI` (`Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs`): toast de recompensa de misión / hitos (`ShowRewardClaimedToast`, `ShowMilestoneToast`, `HideRewardToastAfterDelay`).
3. `FloatingTextManager` / `FloatingText` (`Assets/_Projet/Scripts/UI/FloatingTextManager.cs`, `FloatingText.cs`): popups de monedas, XP, reputación, éxito y advertencia en espacio de mundo.
4. `NarrativeBubbleUI` (`Assets/_Projet/Scripts/UI/NarrativeBubbleUI.cs`): burbujas narrativas de clientes.
5. `LevelUpModalUI` (`Assets/_Projet/Scripts/UI/LevelUpModalUI.cs`): aviso de subida de nivel.
6. `CustomerController.orderBubble` y `CustomerPatienceCountdownUI`: burbuja de pedido y contador de paciencia en mundo.

---

## 2. Resultados por Criterio (a – e)

| Criterio | Estado inicial | Hallazgos y Correcciones |
| :--- | :--- | :--- |
| **a) Apilado/encolado y límite de cola** | Parcialmente fallido | `HUDController.ShowNotification` sobrescribía inmediatamente el mensaje anterior sin cola. `QuestHUDTrackerUI` (`ShowRewardClaimedToast`/`ShowMilestoneToast`) sobrescribía el toast activo sin cola. `NarrativeBubbleUI` tenía `_messageQueue` sin límite máximo. **Corregido**: colas acotadas (`HUDController.MaxQueuedNotifications = 8`, `QuestHUDTrackerUI.MaxQueuedToasts = 8`, `NarrativeBubbleUI.MaxQueueSize = 12`) con deduplicación en `HUDController` y descarte del más antiguo al alcanzar el tope. `FloatingTextManager` ya apila verticalmente (`ResolveNonOverlappingPosition`) y limita a `MaxActiveTexts = 16`. |
| **b) No tapa teléfono, dock de 3 botones, reloj ni PAUSA (R11/R28)** | Cumple | `HUDController` ancla el banner arriba al centro debajo de la barra superior y debajo del tracker/toast (`ApplyNotificationPlacement`). `QuestHUDTrackerUI` y `LevelUpModalUI` se anclan en la esquina superior derecha bajo la barra superior. `FloatingTextManager` (`sortingOrder = 60`), `NarrativeBubbleUI` (`sortingOrder = 30..175`) y `CustomerController.orderBubble` viven en espacio de mundo por debajo de los canvas HUD. |
| **c) `raycastTarget = false` y no bloquea toques** | Cumple | Banner HUD (`Image` y `Text`), toast de `QuestHUDTrackerUI` (`Canvas` sin `GraphicRaycaster`, `blocksRaycasts = false`, gráficos con `raycastTarget = false`) y `FloatingText` (`raycastTarget = false`, sin `GraphicRaycaster`) no bloquean toques. `LevelUpModalUI` bloquea únicamente su propia superficie mientras está activo y se cierra con `Cerrar ×` o clic fuera. |
| **d) Comportamiento en pausa (`timeScale == 0`)** | Fallido | `HUDController.Update`, `QuestHUDTrackerUI.HideRewardToastAfterDelay` (`WaitForSecondsRealtime`), `NarrativeBubbleUI.DisplayMessage` y `FloatingText.Update` usaban `Time.unscaledDeltaTime` / tiempo real sin respetar pausa, provocando que los avisos expiraran mientras el juego estaba pausado. Además `LevelUpModalUI.LateUpdate` podía cerrarse por clic fuera mientras `PauseMenuUI.IsPaused` estaba activo. **Corregido**: los temporizadores se congelan cuando `PauseMenuUI.IsPaused || Time.timeScale <= 0.001f`, las colas acotadas impiden acumulación masiva, y `LevelUpModalUI.LateUpdate` no se auto-cierra durante pausa. |
| **e) Destrucción/reciclaje sin huérfanos al cambiar de escena** | Parcialmente fallido | `NarrativeBubbleUI` usa `DontDestroyOnLoad` pero no estaba suscrito a `SceneManager.sceneLoaded`, pudiendo dejar burbujas o mensajes pendientes al cambiar de escena. **Corregido**: `NarrativeBubbleUI` se suscribe a `SceneManager.sceneLoaded` en `Awake` (y se desuscribe en `OnDestroy`) ejecutando `ClearAll()`. `FloatingTextManager` ya limpiaba en `HandleSceneLoaded`; `HUDController` y `QuestHUDTrackerUI` limpian sus colas en `OnDestroy`/`OnDisable`. |

---

## 3. Archivos Modificados y Creados
- `Assets/_Projet/Scripts/UI/HUDController.cs`
- `Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs`
- `Assets/_Projet/Scripts/UI/NarrativeBubbleUI.cs`
- `Assets/_Projet/Scripts/UI/LevelUpModalUI.cs`
- `Assets/_Projet/Scripts/UI/FloatingText.cs`
- `Assets/_Projet/Scripts/Core/Editor/AvisosFlotantesEditModeTests.cs` (nuevo archivo de pruebas EditMode)
- `Reports/L4_12/AGY/QA_AVISOS_FLOTANTES.md` (este informe)

---

## 4. Verificación
- Pruebas EditMode agregadas en `Assets/_Projet/Scripts/Core/Editor/AvisosFlotantesEditModeTests.cs` con `MockSaveManager`, sin `DontDestroyOnLoad`, sin `while` sin límite y restaurando todo estado estático en `TearDown` dentro de `try/finally`.
- Compilación validada con `python Reports/Dispatch/precompila.py` (0 errores).
