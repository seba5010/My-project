# FIX_HUD — Villa del Chef

**Fecha:** 2026-12-18  
**Agente:** opencode  
**Alcance:** Verificación de `Reports/L4_12/AGY/QA_HUD.md` contra código y correcciones pequeñas/seguras en HUD/UI de restaurante (sin tocar archivos prohibidos, sin Unity, sin git, sin .meta/escenas/arte).

## Verificación de hallazgos QA_HUD

| Hallazgo QA | Verificación en código | Acción |
|---|---|---|
| R11 dock 3 botones (sin TIENDA) | **Confirmado correcto.** `HUDController.HideLegacyMarketButton()` oculta `marketButton` y `questButton` (`Assets/_Projet/Scripts/UI/HUDController.cs:232-246`). `RestaurantHUDPresentation` también oculta quest/market y arma dock con CONSTRUIR/ALMACÉN/INVENTARIO (`Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs:173-184`). | Sin cambio. |
| R12 misiones en esquina, sin modal central | **Confirmado correcto.** `QuestUI.EnsureLayoutIntegrity()` ancla esquina superior derecha `anchorMin/Max=(1,1)`, `pivot=(1,1)`, `sizeDelta=440x560`, `pos=(-16,-80)` (`Assets/_Projet/Scripts/UI/QuestUI.cs:109-124`). `QuestHUDTrackerUI` ancla tarjeta/toast en esquina superior derecha (`Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs:198-206, 399-404, 484-513`). Apertura por teléfono priorizada (`QuestManager`/`OnCardClicked`). | Sin cambio. |
| R22/R28 joystick móvil y botón acción | **No confirmado como falta de código.** Existe `MobileTouchControlsUI` con joystick bottom-left y botón acción bottom-right, sprites `ui_touch_joystick_base/knob/ui_touch_action_button`, ocultamiento en PC por `IsMobilePlatform()` y `HideInstalledControls()` (`Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs:50-159, 165-244`). `HUDController.Start()` lo instala con `MobileTouchControlsUI.EnsureInstalled(mainCanvas)` (`Assets/_Projet/Scripts/UI/HUDController.cs:214-216`). Si falta en runtime, sería asunto de escena/prefab/recurso, no de lógica HUD corregible aquí. | Sin cambio de código (solo verificado). |
| R28.4 fuentes base < 14 pt | **Confirmado.** `UIFontHelper.ScaleFontSize` no sube un base menor al mínimo cuando `baseSize < minSize` (`Mathf.Min(baseSize,minSize)`; `Assets/_Projet/Scripts/UI/UIFontHelper.cs:55-62`), por lo que tamaños 11/12/13 quedan bajo 14. Se encontraron casos HUD reales en inventario, build y comandas. | Corregido (ver cambios). |
| R28 PAUSA no tapa reloj | **Confirmado correcto en layout responsive.** `RestaurantHUDPresentation` reserva 116 px para PAUSA y coloca reloj a la izquierda (`Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs:165-170`). `DayNightClockUI` solo fuerza top-right cuando no está gestionado por layout responsive (`Assets/_Projet/Scripts/UI/DayNightClockUI.cs:24-29, 197-210`). | Sin cambio. |
| 4.6.1 raycast/bloqueo | **Parcialmente confirmado.** `HUDController` pone `TopBar` con `raycastTarget=false` (`Assets/_Projet/Scripts/UI/HUDController.cs:249-255`). `QuestUI`/`InventoryUI` desactivan raycast en textos/fondos de cierre y mantienen botón cierre al frente (`InventoryUI:115-147`, `QuestUI:152-188`). `QuestHUDTrackerUI` deja fondo tarjeta sin raycast y solo botón Misiones interactivo (`Assets/_Projet/Scripts/UI/QuestHUDTrackerUI.cs:215-227, 365-387`). **Hallazgo confirmado no corregido:** `CookStationUI.BuildReferenceView()` asigna `shade.raycastTarget = true` (`Assets/_Projet/Scripts/UI/CookStationUI.cs:120`), lo que puede interceptar clicks bajo el panel. | **No tocado** (archivo prohibido). |

## Correcciones aplicadas

### 1) InventoryUI — mínimos tipográficos R28.4
- `Assets/_Projet/Scripts/UI/InventoryUI.cs:262` — tab de inventario `13 -> 14`.
- `Assets/_Projet/Scripts/UI/InventoryUI.cs:415` — nombre de objeto almacenado `11 -> 14`.
- `Assets/_Projet/Scripts/UI/InventoryUI.cs:427` — contador de almacén `12 -> 14`.
- `Assets/_Projet/Scripts/UI/InventoryUI.cs:450` — botón `COLOCAR` `11 -> 14`.

**Motivo:** evita textos sub-14 pt en HUD/inventario móvil (R28.4), cambio local y seguro.

### 2) BuildUI — mínimos tipográficos R28.4
- `Assets/_Projet/Scripts/UI/BuildUI.cs:156` — pestañas de categorías `13 -> 14`.
- `Assets/_Projet/Scripts/UI/BuildUI.cs:212` — botón fallback `ALMACÉN` `13 -> 14`.
- `Assets/_Projet/Scripts/UI/BuildUI.cs:405` — mensaje de almacén vacío `13 -> 14`.
- `Assets/_Projet/Scripts/UI/BuildUI.cs:512` — botones contextuales (`ALMACENAR/VENDER/CANCELAR`) `13 -> 14`.

**Motivo:** legibilidad mínima en modo construcción HUD (R28.4).

### 3) OrderBoardUI — mínimos tipográficos R28.4
- `Assets/_Projet/Scripts/UI/OrderBoardUI.cs:670` — texto de acción de comanda `13 -> 14`.
- `Assets/_Projet/Scripts/UI/OrderBoardUI.cs:711` — estado de trabajador `13 -> 14`.
- `Assets/_Projet/Scripts/UI/OrderBoardUI.cs:722` — razón de bloqueo `12 -> 14`.

**Motivo:** tablero de comandas más legible en móvil (R28.4).

### 4) OrderCardUI — mínimos tipográficos R28.4
- `Assets/_Projet/Scripts/UI/OrderCardUI.cs:63` — texto de botón `13 -> 14`.
- `Assets/_Projet/Scripts/UI/OrderCardUI.cs:147` — estado `13 -> 14`.
- `Assets/_Projet/Scripts/UI/OrderCardUI.cs:194` — prioridad `11 -> 14`.

**Motivo:** tarjetas de comanda legibles (R28.4).

### 5) OrderBoardInitializer — mínimos tipográficos R28.4
- `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs:432` — receta `13 -> 14`.
- `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs:488` — estado `13 -> 14`.
- `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs:515` — prioridad `11 -> 14`.
- `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs:550` — botón `13 -> 14`.

**Motivo:** coherencia con OrderCardUI/OrderBoardUI para tarjetas generadas.

## Pruebas EditMode añadidas
- `Assets/_Projet/Scripts/Core/Editor/HUDFixEditModeTests.cs`
  - `InventoryUI_UsesMinimumReadableFontSizes_ForTabsAndStoredItemCards`
  - `BuildUI_UsesMinimumReadableFontSizes_ForTabsAndContextActions`
  - `OrderBoardUI_UsesMinimumReadableFontSizes_ForStateAndReasonLabels`
  - `OrderCardUI_UsesMinimumReadableFontSizes_ForCardLabels`
  - `OrderBoardInitializer_UsesMinimumReadableFontSizes_ForGeneratedOrderCards`
  - `CookStationUI_ShadeRaycast_RemainsForbiddenToTouch_DocumentedOnly` (guard/documentación de hallazgo confirmado no corregible por restricción)

## Lo que NO se tocó / por qué
- **`Assets/_Projet/Scripts/UI/CookStationUI.cs`**: confirmado `shade.raycastTarget = true` en `BuildReferenceView()` (línea ~120, 4.6.1), pero está en la lista prohibida. Requiere decisión: apagar raycast del dimmer o reestructurar cierre sin bloquear HUD, validando UX de cocina.
- **Escenas/prefabs/assets/`.meta`**: prohibidos por tarea. Por eso no se pudo validar/ajustar visualmente colocación real del joystick/phone tab en `02_Restaurant.unity` ni sprites faltantes.
- **Archivos prohibidos por coordinación**: `ChileEconomyPrices.cs`, `TutorialManager.cs`, `LevelUpModalUI.cs`, `QuestManager.cs`, `EconomyManager.cs`, `BuildManager.cs`, `KitchenModuleJoin.cs`, `KitchenFurniturePresentation.cs`, `KitchenRunContinuity.cs`, `KitchenLayoutPlan.cs`, `SaveManager.cs`, `SaveData*.cs`, `CookStationUI.cs`, `PhoneUIController*.cs`, `RecipeManager.cs`.
- **Sin ejecución de Unity/tests**: no se corrió Editor/PlayMode por instrucción.

## Compilación / seguridad
- Cambios limitados a constantes de tamaño de fuente en llamadas existentes a `UIFontHelper.ApplyCozyStyle` (firma ya usada en los mismos archivos). No se agregaron miembros nuevos ni dependencias.
- No se ejecutó compilación Unity en este entorno (prohibido por instrucción); revisión hecha por inspección estática y grep de las líneas modificadas.
