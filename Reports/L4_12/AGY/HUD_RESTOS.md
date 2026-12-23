# VDC-L4-03 (seguimiento HUD_RESTOS) — HUD móvil: banner, comandas y almacén de reserva

- **Fecha:** 2026-12-17
- **Agente:** subq-savant (SubQ Savant 1.4 Free, opencode)
- **Tarjeta:** `VDC-L4-03` (P1) — `ENTREGADA_PARA_REVISION`
- **Base:** `Reports/L4_12/AGY/VDC-L4-03.md` §4 (hallazgos sin cambio que requieren decisión)
- **Ámbito:** `HUDController`, `RestaurantHUDPresentation`, `TableOrderNotesUI` (+ pruebas EditMode).
- **Restricciones respetadas:** sin Unity, sin compilación, sin escenas `.unity`, sin arte/.png, sin `.meta`, sin `SaveData.cs`, sin operaciones git, sin borrar archivos. No se tocaron los archivos de la lista de coordinación (`BuildManager`, `GridManager`, `GridObject`, `FurnitureSocketHost`, `SuperficiesEditModeTests`, `EconomySimulator`, comerciantes, `Miracle*`, `MainMenuAmbient*`, `Ambient*`, `RecipeDiscoveryWorldBootstrap`, `RestaurantSceneSetupEditor`, `DiningLayoutPlan`, `QAGeometrico*`).

## 1. Resumen

Se atendieron los tres puntos asignados por dirección sobre los hallazgos §4 del informe anterior:

| Punto | Estado |
|---|---|
| §4.1 MISIONES en el dock | **No se tocó** (pendiente de decisión del dueño, por instrucción). |
| §4.2 Banner de notificación sobre el tracker | **CORREGIDO**: arriba al centro, debajo de la barra y de la columna de misiones (tarjeta + toast). |
| §4.3 Fuentes de `TableOrderNotesUI` bajo 14 pt | **CORREGIDO**: 14–15 pt y fichas más altas/ancho recalibrado; prueba EditMode de tamaño y ajuste. |
| §4.4 Fallback de almacén sobre el joystick | **CORREGIDO**: anclado abajo al centro, por encima del dock. |

## 2. Cambios por archivo

### 2.1 `Assets/_Projet/Scripts/UI/HUDController.cs`

- **§4.2 — Banner de avisos (zona libre):**
  - Nuevos campos `notificationRect` y `notificationTopOffset` (default 98).
  - `EnsureNotificationBanner()` ahora ancla el banner arriba al centro (`anchorMin = anchorMax = (0.5, 1)`, `pivot = (0.5, 1)`) en lugar de la esquina superior derecha `(1,1)/(1,1)` en `(-18, -96)`.
  - Nuevo método público `ApplyNotificationPlacement(float topOffset)`: recoloca el banner por offset (en unidades de referencia del canvas), reafirma el anclaje superior central y limita el ancho al disponible del padre (`parentWidth - 32`, mínimo 220) para no salirse en pantallas angostas.
  - `ShowNotification()` reaplica el último offset conocido tras fijar el tamaño (390 × 76/116).
- **§4.4 — Almacén de reserva:** `CreateFallbackStorageButton()` pasa de ancla/pivote abajo-izquierda `(0,0)` a abajo-centro `(0.5, 0)` con `anchoredPosition = (0, 80)` y tamaño 100×48, por encima del dock inferior y lejos del joystick (abajo-izquierda), del botón de acción y de la pestaña del teléfono (abajo-derecha).

### 2.2 `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs`

- `LayoutAuxiliaryWidgets(...)`: además de colocar tracker y comandas, ahora calcula el offset del banner:
  - Tracker visible: `topOffset + CardHeight + 8 + altoToast + 8` (debajo de la tarjeta y del toast de recompensa).
  - Tracker oculto: `topOffset` (zona inmediata bajo la barra superior).
  - Invoca `hud.ApplyNotificationPlacement(offset)`. Así el banner nunca comparte rectángulo con el tracker/toast y queda lejos del reloj y de PAUSA, que viven dentro de la barra superior.

### 2.3 `Assets/_Projet/Scripts/UI/TableOrderNotesUI.cs`

- Nuevas constantes públicas/privadas: `MinFontSize = 14` (pública), `SlipHeight = 78` (pública), `SlipWidth = 260`, `SlipSpacing = 4`, `HeaderHeight = 34`, `WidgetWidth = 260`, `MaxVisibleSlips = 5`.
- Tipografía (§4.3, R28.4):
  - Cabecera `COMANDAS`: 13 → 15 pt (`ScaleFontSize(15, 14)`).
  - Badge de mesa, título de receta y estado: 12/13/11 → 14 pt mínimo (`ScaleFontSize(14, 14)`).
- Geometría de ficha recalibrada para que el texto de 14 pt no desborde:
  - Ficha 208×54 → 260×78 (`LayoutElement.preferredHeight/minHeight = 78`).
  - Badge 48×40 en x=8 → 44×44 en x=4; icono 36 en x=60 → 30 en x=52; columna de texto desde x=86 (antes 100) y márgenes verticales de 2 px.
  - Título 66 % del alto de la columna y estado 34 % (antes 50/50), suficiente para 2 líneas de título y 1 de estado a 14 pt.
  - Barra de paciencia 204 → `SlipWidth - 4` (228) para seguir pegada al borde de la ficha.
  - Altura del widget 320 → `HeaderHeight + 5·(SlipHeight + SlipSpacing)` = 444 para alojar 5 fichas completas.

### 2.4 Pruebas existentes ajustadas al nuevo contrato del banner

El anclaje superior derecho del banner estaba fijado por dos pruebas verdes; al moverlo por instrucción de dirección se actualizó la expectativa (no se cambió ningún otro contrato):

- `Assets/_Projet/Scripts/Core/Editor/HelperMessagesEditModeTests.cs` (`HUDController_ShowNotification_UsesNonBlockingCornerBanner_R14`): ahora exige `(0.5, 1)`.
- `Assets/_Projet/Scripts/Core/Editor/MiracleTeachingAndPhoneEditModeTests.cs` (`FirstMiracleUnlock_ShowsDonMateoCornerNotice_OnlyOnce`): ahora exige `(0.5, 1)`.

## 3. Pruebas EditMode nuevas

Archivo: `Assets/_Projet/Scripts/Core/Editor/HUDRestosEditModeTests.cs` (categoría `VDC_L4_03_HUD_RESTOS`). Construye el HUD real (`HUDController`, `RestaurantHUDPresentation`, `QuestHUDTrackerUI`, `TableOrderNotesUI`, `DayNightClockUI`) a 2400×1080 (20:9), 1920×1080 (16:9) y 1080×1920 (retrato) con `canvas.scaleFactor = 1`.

| Prueba | Verifica |
|---|---|
| `NotificationBanner_StaysClearOfTrackerClockAndPause` (×3) | Banner anclado `(0.5,1)`, debajo de la barra superior; sin solape con tracker, toast, reloj, PAUSA ni comandas; dentro de pantalla; fondo y textos con `raycastTarget = false`. |
| `NotificationBanner_MovesUp_WhenTrackerIsHidden` | Con el tracker oculto el banner sube (offset menor) y sigue debajo de la barra. |
| `OrderNotes_TextsAreAtLeast14_AndFitInsideTheirSlip` | Cabecera y textos de ficha ≥ 14 pt; con el nombre de plato más largo del catálogo, cada texto cabe en su rect (`preferredHeight`/`preferredWidth`), el alto declarado coincide con el rect y hay espacio para título + estado. |
| `FallbackStorageButton_AnchorsClearOfJoystickPhoneTabActionAndDock` (×2) | El almacén de reserva se ancla abajo-centro y no solapa joystick, pestaña del teléfono, botón de acción ni dock; etiqueta ≥ 14 pt. |

Además se agregó la línea `<Compile Include>` del test nuevo en `Assembly-CSharp-Editor.csproj` (artefacto generado por Unity) para que una verificación con `dotnet build` lo incluya; Unity lo regenera al reimportar.

## 4. Supuestos

- El banner de avisos es transitorio y no bloqueante; la regla R14/R12 aplica a modales de misión, por lo que arriba al centro (nunca modal central) es una zona válida y es la sugerida por dirección.
- El "toast de recompensa" del tracker (64 px) se reserva siempre que el tracker está visible, aunque el toast no esté mostrándose, para evitar que un toast que aparece después vuelva a tapar el banner.
- El peor caso de texto de una comanda es el nombre más largo de un plato servible (`outputIngredient == null`); las preparaciones intermedias no llegan como pedido de mesa.
- En la ruta de reserva sin Canvas padre, el banner cae en `HUDNotificationCanvas` (1280×720); el offset en unidades del canvas del HUD es aproximado en ese caso extremo.
- El botón de almacén de reserva solo se crea si la escena no trae `storageButton`; en el flujo normal `Start()` lo crea antes de `Configure`, y la presentación lo adopta al dock.

## 5. Verificación realizada

- Sin compilación ni ejecución de Unity (regla del brief). Relectura completa de cada archivo guardado, balance de llaves y `#if UNITY_EDITOR ... #endif` de la suite nueva.
- Tipos y miembros usados comprobados contra el árbol actual: `HUDController.ShowNotification/ApplyNotificationPlacement`, `QuestHUDTrackerUI.IsVisible/trackerCard/rewardToastPanel/trackerCanvasGroup`, `TableOrderNotesUI.MinFontSize/SlipHeight/notesContainer/headerTitleText/rootRect/TableOrderEntry/OrderSlipStatus`, `MobileTouchControlsUI.EnsureInstalled/ResetToDefaultPosition/IsMobilePlatform/joystickBase/actionButtonRect`, `DayNightClockUI.EnsureLayoutIntegrity`, `RestaurantHUDPresentation.Configure/ApplyLayoutForSize`, `UIFontHelper.TextScalePrefsKey`, `RecipeSO.recipeName/outputIngredient`.
- Comparaciones explícitas `!= null` sobre objetos Unity en el código nuevo; sin `?.` sobre ellos.

## 6. Pendientes

- Compilar (`dotnet build` runtime/editor) y correr `VDC_L4_03_HUD_RESTOS`, `VDC_L4_03_MOBILE_LAYOUT`, `VDC_L3_MIRACLES` y `HelperMessagesEditModeTests` en Unity (dirección): en esta sesión no se pudo.
- Captura real en móvil 20:9 y retrato del banner, las comandas y el dock.
- Decisión del dueño sobre §4.1 (MISIONES en el dock) sigue abierta.
- Sin arte nuevo: no se dibujó ni generó ningún PNG (regla de arte); si el banner o las fichas requieren acabado visual, lo hace Codex.
