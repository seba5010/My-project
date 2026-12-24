# Auditoría QA_HUD_MOVIL (R11 y R28)

**Fecha:** 2026-12-24  
**Alcance:** Auditoría en código del HUD del restaurante (`HUDController`, `RestaurantHUDPresentation`, `MobileTouchControlsUI`, `PauseMenuUI`, `OrderCardUI`, `TableOrderNotesUI`, `UIFontHelper`) contra las reglas **R11** y **R28** de `AGENTS.md`, sin ejecutar Unity.

---

## 1. Hallazgos por Requisito

| Requisito | Estado | Evidencia en Código |
| :--- | :--- | :--- |
| **Sin botón TIENDA en el HUD (R11)** | ✅ Cumple | `HUDController.HideLegacyMarketButton()` y `RestaurantHUDPresentation.Configure()` / `ApplyLayoutForSize()` desactivan `hud.marketButton` con `SetActive(false)`. |
| **Dock de 3 botones en fila inferior de 56 px sin tapar `phoneTab` (R11 / R28)** | ⚠️ Observación documentada | `RestaurantHUDPresentation.ApplyLayoutForSize()` coloca `actionDock` en una sola fila inferior de `56f` px (`height - margin - 56f`, `dockWidth = Min(460f, width - leftReserve - phoneTabReserve)`), reservando `250f * scale` para `phoneTab` y `176f * scale` para el joystick. **Nota de canon:** `AGENTS.md` R11 lista `CONSTRUIR`, `INVENTARIO` y `MISIONES`, pero en el código actual (`RestaurantHUDPresentation.cs` y `HUDController.cs`) `hud.questButton` (`MISIONES`) se desactiva intencionalmente (`SetActive(false)`) por `P0_R14_QUEST_SINGLE_ACCESS` (misiones únicamente en teléfono y tracker superior derecho), dejando el dock con 3 botones: `CONSTRUIR` (`buildModeButton`), `ALMACÉN` (`storageButton`) e `INVENTARIO` (`inventoryButton`). No se alteró para no romper `P0PlayModeRuntimeUat`, `HudAspectRatioSafeAreaEditModeTests` ni `MobileLayoutEditModeTests`. |
| **Joystick abajo-izquierda y botón de acción abajo-derecha SOLO en móvil/táctil; `SetActive(false)` en PC (R28.1)** | ✅ Cumple | `MobileTouchControlsUI.Awake()` ejecuta `if (!IsMobilePlatform()) { gameObject.SetActive(false); return; }` y `EnsureInstalled()` invoca `HideInstalledControls()` devolviendo `null` en PC. En móvil, `joystickBase` ancla en `(0, 0)` con posición `(36, 36)` y `actionButtonRect` ancla en `(1, 0)` con posición `(-46, 100)`. |
| **Barra superior centra `ABIERTO`, `PERSONAL` y `MAESTRÍA` y `PAUSA` no se solapa con reloj (R28.2)** | ✅ Cumple | `RestaurantHUDPresentation.ApplyLayoutForSize()` calcula `controlsX = (width - opsWidth) * 0.5f` en modo horizontal (y `margin` con ancho repartido en 3 columnas iguales en modo apilado), y posiciona `clockX = width - margin - pauseReserve - clockWidth` usando `PauseMenuUI.PauseReservePixels(scale)` (`(104f + 16f) * scale`). En `4:3` escritorio muy estrecho (`1152x864`), `controlsX` se desplaza a `418` para no solaparse con `LevelProgress`/`RestaurantWallet`, manteniendo 0 solapamiento con el reloj y `PAUSA`. |
| **Barras de paciencia de comandas ancladas en `Vector2.zero` (R28.3)** | ✅ Cumple | `OrderCardUI.UpdatePatienceDisplay()` fija `anchorMin = Vector2.zero`, `anchorMax = Vector2.zero`, `pivot = Vector2.zero`, `anchoredPosition = Vector2.zero`. `TableOrderNotesUI.CreateSlip()` y `BindSlip()` fijan `anchorMin = Vector2.zero`, `anchorMax = Vector2.zero`, `pivot = Vector2.zero`. |
| **Textos sin división por factor de escala (R28.4)** | ✅ Cumple | `RestaurantHUDPresentation.Style()` calcula `Mathf.Max(14, Mathf.RoundToInt(pixels * fontMultiplier))` (`1.25f` en móvil, `1.0f` en PC) sin dividir por `canvas.scaleFactor`. `UIFontHelper.ScaleFontSize()` aplica `Mathf.Max(baseSize, Mathf.Max(floor, scaled))` con `VDC_TextScale >= 1.0f`. |
| **Cambios de orientación y resoluciones `16:9`, `19.5:9` y `4:3`** | ✅ Cumple | `RestaurantHUDPresentation.LateUpdate()` detecta cambios en `Screen.safeArea`, `Screen.width`, `Screen.height`, `canvas.scaleFactor` y `PauseReservePixels`, recalculando `ApplyLayout()`. Se verificó la matemática de layout para `16:9` (`1920x1080`, `1080x1920`), `19.5:9` (`2340x1080`, `1080x2340`), `20:9` (`2400x1080`, `1080x2400`) y `4:3` (`2048x1536`, `1536x2048`, `1024x768`, `768x1024`). |

---

## 2. Cambios Realizados

No se detectaron bugs de producción que requirieran modificar `RestaurantHUDPresentation.cs`, `HUDController.cs`, `MobileTouchControlsUI.cs`, `OrderCardUI.cs` ni `TableOrderNotesUI.cs`. Tampoco se tocaron `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, arte, escenas ni fórmulas de economía.

Se actualizó únicamente la suite de pruebas en [HudMovilEditModeTests.cs](file:///D:/escritorio/juego%20creado/My%20project/Assets/_Projet/Scripts/Core/Editor/HudMovilEditModeTests.cs):
- **`SetUp` y `TearDown` endurecidos:** limpieza previa de singletons (`SaveManager`, `MobileTouchControlsUI`, `QuestHUDTrackerUI`, `DayNightClockUI`, `HUDController`, `TableOrderNotesUI`, `QuestUI`) con `DestroyImmediate` antes de `Awake()`, y `TearDown` protegido con bloque `try / finally`.
- **Cobertura ampliada de resoluciones y orientación:** casos `[TestCase]` para `16:9`, `19.5:9`, `20:9` y `4:3` (vertical y horizontal), prueba `TouchControls_DeactivatedWithSetActiveFalse_OnPC`, y prueba `HUD_OrientationChange_RecomputesLayoutCleanly` para rotaciones sucesivas.

---

## 3. Verificación de Compilación (`precompila.py`)

Se ejecutó `python Reports/Dispatch/precompila.py` tras la edición final:
- `Assembly-CSharp`: **0 errores**
- `Assembly-CSharp-Editor`: **0 errores**
- `Jugador-PC`: **0 errores**
- `Jugador-Android`: **0 errores**

*(Nota: Unity no fue ejecutado conforme a la restricción de la tarea; los EditMode tests quedan listos para ejecución en batchmode).*
