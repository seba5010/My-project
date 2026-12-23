# VDC-L4-03 — Pasada móvil 20:9 (auditoría y correcciones de HUD)

- **Fecha:** 2026-12-17
- **Agente:** subq-savant (SubQ Savant 1.4 Free, opencode)
- **Tarjeta:** `VDC-L4-03` (P1) — `ENTREGADA_PARA_REVISION`
- **Ámbito:** `HUDController`, `TouchInputManager`, `CameraController2D`, `UIInputFocusGuard`, `QuestHUDTrackerUI`, `LevelUpModalUI`, `DaySummaryUI`, `SafeAreaFitter` (+ `RestaurantHUDPresentation`, `DayNightClockUI`, `MobileTouchControlsUI` como soporte directo del layout móvil).
- **Restricciones respetadas:** sin Unity, sin compilación, sin escenas `.unity`, sin arte/`.png`, sin `.meta`, sin `SaveData.cs`, sin operaciones git. No se tocaron `BuildManager`, `GridManager`, `GridObject`, `FurnitureSocketHost`, `KitchenFurniturePresentation`, `KitchenRunContinuity`, `RestaurantSceneSetupEditor` ni `QAGeometrico*`.

## 1. Resumen

Se auditó cada archivo contra AGENTS.md reglas 11, 12, 22 (R28) y 26 (R32). El núcleo táctil ya cumplía: `TouchInputManager` implementa la salvaguarda de toque-iniciado-en-UI y `MobileTouchControlsUI` ancla joystick/acción y se oculta en PC. Se corrigieron cuatro problemas reales de layout:

1. `DayNightClockUI` dejaba el texto de día en **11 pt** (bajo el mínimo de 14).
2. El tracker de misiones y las comandas compartían **exactamente el mismo anclaje** arriba-derecha (solape total).
3. El offset del tracker no se convertía a unidades de referencia del canvas: con `scaleFactor` ≠ 1 (p. ej. 720p, `S≈0.67`) el tracker quedaba **dentro** de la barra superior.
4. En móvil 20:9 (2400x1080) el dock caía en la rama de escritorio (columna vertical) porque la condición exigía `width < 1400`; la tarjeta y R28 piden **una fila inferior**. Además la reserva del teléfono/PAUSA no escalaba con la densidad del canvas.

Queda **una desviación documentada sin cambiar** (sección 4): el dock real tiene `CONSTRUIR / ALMACÉN / INVENTARIO` y `MISIONES` está desactivado por decisión previa reflejada en pruebas verdes, aunque la regla 11 nombra `CONSTRUIR / INVENTARIO / MISIONES`.

## 2. Auditoría archivo por archivo

### HUDController.cs
- `HUDController.cs:204-215` instala tracker, controles táctiles y teléfono en `Start`; orden correcto (widgets antes de `RestaurantHUDPresentation.Configure`).
- `HUDController.cs:253-256` tipografía del HUD 17/15/16/14 pt → **CUMPLE** R28.4.
- `HUDController.cs:228-242` `HideLegacyMarketButton` desactiva `questButton` (MISIONES) y `marketButton` → **DESVIACIÓN** frente a regla 11 (ver §4).
- `HUDController.cs:420-470` banner de notificación arriba-derecha en `(-18,-96)` con hasta 116 px de alto → puede pisar la tarjeta del tracker mientras está visible (transitorio; ver §4).
- `HUDController.cs:558-602`, `604-647`, `649-692` botones fallback: fuentes 17/16/15 → cumplen. El fallback de almacén (`708-743`) se ancla abajo-izquierda (0,0), zona del joystick en móvil; solo se crea si la escena no trae botón.

### TouchInputManager.cs
- `TouchInputManager.cs:77-82` `IsTouchOverUI` consulta `EventSystem.IsPointerOverGameObject(touchId)` con fallback de puntero.
- `TouchInputManager.cs:125-134` pinch (Input System) bloqueado si `touchStartedOnUI` o cualquier dedo está sobre UI.
- `TouchInputManager.cs:158-181` `Began` sobre UI marca `touchStartedOnUI`; `Moved` con ese flag retorna sin panear.
- `TouchInputManager.cs:214-224` al soltar se limpia el flag.
- `TouchInputManager.cs:366-374` misma guarda en la ruta legacy; `414-439` `ProcessSingleTouch` es la salvaguarda R32 (pública y testeada); `508-563` misma guarda para ratón con `mouseStartedOnUI` → **CUMPLE** R32.

### CameraController2D.cs
- `CameraController2D.cs:29-30` `EntradaExteriorBloqueada` = foco de texto o teléfono bloqueando mundo.
- `CameraController2D.cs:175-188` no procesa rueda ni atajos con entrada bloqueada; `214-223` no hace zoom si el puntero está sobre UI; `299-313` `Pan`/`Zoom` bloqueados por la guarda → **CUMPLE** (no recibe deltas de toques nacidos en UI porque `TouchInputManager` no los envía).

### UIInputFocusGuard.cs
- `UIInputFocusGuard.cs:12-23` detecta `InputField`/`TMP_InputField` activo y habilitado.
- `UIInputFocusGuard.cs:25-44` libera foco; `50-58` consume Escape del frame para que no cierre el teléfono/panel → **CUMPLE**.

### QuestHUDTrackerUI.cs
- `QuestHUDTrackerUI.cs:25` `MinFontSize = 14`; textos 14/16/14/14 (líneas 269, 283, 300, 384) → **CUMPLE** R28.4.
- `QuestHUDTrackerUI.cs:200-204` tarjeta anclada arriba-derecha `(-16, -topOffset)` → **CUMPLE** R14.
- `QuestHUDTrackerUI.cs:306-314` barra de progreso anclada estrictamente a `Vector2.zero` con pivote cero → **CUMPLE** R28.3.
- `QuestHUDTrackerUI.cs:464-513` layout responsive: ancho 260–440, toast debajo de la tarjeta; sin división de fuentes por escala → **CUMPLE** (el offset recibido se corrigió en la presentación, ver §3.3).

### LevelUpModalUI.cs
- `LevelUpModalUI.cs:71-122` panel 440x226 anclado `Vector2.one` con pivote (1,1) → esquina superior derecha, nunca centro (R14).
- `LevelUpModalUI.cs:95-97` fuentes 26/18/17 con `resizeTextMinSize = 14` → **CUMPLE**.
- `LevelUpModalUI.cs:124-134` se coloca debajo del toast del tracker y se escala si el padre es angosto → **CUMPLE** (sin solape con reloj/PAUSA/tracker/toast según pruebas nuevas).

### DaySummaryUI.cs
- `DaySummaryUI.cs:181-185` panel inferior `anchor (0.5,0)`, pivote (0.5,0), 720x250 → **CUMPLE** R14 (nunca modal central).
- `DaySummaryUI.cs:21` `MinFontSize = 14`; textos 20/15/16/18 y clamp en `494-505` → **CUMPLE** R28.4.
- `DaySummaryUI.cs:156-175` catcher exterior solo activo con el panel visible; `286-291`/`393-396` cierre 'X' al frente; `103-109` ESC respeta foco de texto → **CUMPLE** §4.6.1.

### SafeAreaFitter.cs
- `SafeAreaFitter.cs:27-49` normalizaba `safeArea` dividiendo por `Screen.width/height` sin validar tamaño de pantalla; en batchmode/primer frame puede ser cero → NaN en anclas. Se añadió guarda en `30-32` → **CORREGIDO**.

## 3. Correcciones aplicadas

### 3.1 Tipografía del reloj (R28.4)
`DayNightClockUI.cs:303-304`: `dayText` pasaba de **11 pt** a **14 pt** (`UIFontHelper.ApplyCozyStyle` no eleva a 14 un tamaño base menor: `ScaleFontSize` conserva `min(baseSize, minSize)`).

### 3.2 Solape tracker/comandas (R14)
`RestaurantHUDPresentation.cs:216-238`: `TableOrderNotesUI` se anclaba en el mismo punto que la tarjeta de misión (`-16, -topOffset`). Ahora las comandas se apilan debajo (`topOffset + QuestHUDTrackerUI.CardHeight + 8`). Se actualizó la expectativa existente en `PhoneShopAndHUDRefinementEditModeTests.cs:112-115` (`148 + CardHeight + 8`). Las comandas conservan la esquina derecha y su ancho de 212.

### 3.3 Offset del tracker en unidades de referencia (R28)
La barra superior se posiciona en píxeles físicos (`Place` divide por `canvas.scaleFactor`), pero el tracker recibía el offset en unidades de referencia. Con `scaleFactor = 0.667` (720p) el tracker quedaba 25 px dentro de la barra. `RestaurantHUDPresentation.cs:224` convierte el offset con `unitsPerPixel`. Con `scaleFactor = 1` (1920x1080, 2400x1080 lógicos) el valor no cambia (148/98), por lo que las pruebas existentes siguen válidas.

### 3.4 Dock móvil 20:9 en fila inferior y reservas escaladas
- `RestaurantHUDPresentation.cs:181-196`: la fila inferior ahora aplica en **todo móvil** (`stacked || isMobile`), no solo si `width < 1400`; en 2400x1080 antes caía en la columna de escritorio. El dock se centra en móvil (`dockX = (width - dockWidth) * 0.5`) para no pisar el joystick en retrato angosto.
- `RestaurantHUDPresentation.cs:130-135`: la reserva de la pestaña del teléfono se multiplica por la escala del canvas (la pestaña vive en unidades de referencia).
- `RestaurantHUDPresentation.cs:162-166`: la reserva de PAUSA se multiplica por la escala; `CodexPlayModeUat.CaseHud` exige que reloj y PAUSA no se solapen, y con `scaleFactor = 1.118` (2400x1080 físico) la reserva fija de 116 px dejaba ~6 px de solape.

### 3.5 Guarda de pantalla en SafeAreaFitter
`SafeAreaFitter.cs:30-32`: si `Screen.width/height <= 0` se conserva el último estado válido en lugar de generar anclas NaN.

## 4. Hallazgos documentados, sin cambio (requieren decisión de dirección)

1. **Composición del dock (regla 11).** La regla 11 dice `CONSTRUIR, INVENTARIO, MISIONES`, pero el estado actual del repositorio tiene `CONSTRUIR, ALMACÉN, INVENTARIO` y `MISIONES` desactivado "permanentemente" (`HUDController.cs:228-242`, `RestaurantHUDPresentation.cs:167-172`, `RestaurantSceneSetupEditor.cs:1117-1125`). Varias pruebas verdes fijan ese contrato (`PhoneShopAndHUDRefinementEditModeTests.cs:62-94,124-127`, comentario en `P0PlayModeRuntimeUat.cs:290`). No se revirtió unilateralmente: habría que decidir si se restaura el botón MISIONES (y qué botón sale), actualizar esas pruebas y AGENTS.md. El `MISIONES` sigue accesible por la app del teléfono y el botón del tracker.
2. **Banner de notificación del HUD** (`HUDController.cs:440-448`): anclado en `(-18,-96)` puede cubrir el tracker durante 4.5 s. No se movió porque es transitorio y no forma parte de la lista de widgets auditados.
3. **Fuentes de `TableOrderNotesUI`** (`TableOrderNotesUI.cs:178,385,434,451`, 11–13 pt): el widget completo de comandas conserva tamaños legados por debajo de 14. No se cambiaron sin QA visual (podrían desbordar sus fichas). El widget sí se movió (§3.2).
4. **Fallback de almacén** (`HUDController.cs:708-743`) anclado abajo-izquierda: solo se crea si falta el botón de escena; en móvil quedaría sobre el joystick.

## 5. Pruebas EditMode nuevas

Archivo: `Assets/_Projet/Scripts/Core/Editor/MobileLayoutEditModeTests.cs` (categoría `VDC_L4_03_MOBILE_LAYOUT`). 10 métodos que generan 14 casos al simular 2400x1080 (20:9) y 1920x1080 (16:9) en unidades de referencia (`canvas.scaleFactor = 1`) construyendo el HUD real (`HUDController`, `RestaurantHUDPresentation`, `QuestHUDTrackerUI`, `TableOrderNotesUI`, `DayNightClockUI`).

| Prueba | Verifica |
|---|---|
| `HUD_PersistentWidgets_StayClearOfTopBarClockAndPause` (x2) | tracker debajo de TopBar, sin solape con reloj, PAUSA ni comandas; tracker y comandas a 16 px del borde derecho (R14). |
| `HUD_LevelUpModal_StaysTopRight_ClearOfClockPauseTrackerAndToast` (x2) | modal de nivel ancla (1,1), no solapa reloj/PAUSA/tracker/toast y todos sus textos ≥ 14 pt. |
| `HUD_Fonts_AreAtLeast14_AndDoNotShrinkWithCanvasScale` (x2) | todos los textos de TopBar + tracker + botones del dock ≥ 14 pt; con `scaleFactor = 2` los tamaños no cambian (R28.4). |
| `Tracker_ProgressBar_RemainsAnchoredAtZero` | `anchorMin/Max` y pivote de la barra de progreso en `Vector2.zero` (R28.3). |
| `DaySummary_BottomCenter_AllTextsAtLeast14` (x2) | resumen del día anclado abajo-centro (R14) y todos sus textos ≥ 14 pt. |
| `Mobile20x9_Dock_IsSingleBottomRow_ClearOfPhoneTabJoystickAndAction` | joystick ancla (0,0), acción (1,0); en 2400x1080 el dock es una fila inferior, los 3 botones comparten fila y no solapan pestaña del teléfono, joystick ni botón de acción. |
| `Desktop16x9_Dock_StaysWithinRightMargin_AndClearOfPhoneTab` | dock vertical de PC dentro del margen derecho y por encima de la pestaña. |
| `PC_HidesTouchControls` | `EnsureInstalled` devuelve null en PC y oculta controles preexistentes (R28.1). |
| `TouchStartedOnUI_At20x9_DoesNotPanCamera_EvenWhenDraggedOffUI` | R32: toque iniciado en UI no mueve cámara aunque salga de la UI; flag se limpia al soltar. |
| `TouchStartedOnWorld_At20x9_PansCamera` | contraste: arrastre nacido en el mundo sí panea. |

## 6. Verificación realizada

- Sin compilación ni ejecución de Unity (regla del brief). Relectura completa de cada archivo guardado, balance de llaves y `#if UNITY_EDITOR ... #endif` de la suite nueva, y comprobación de que todos los tipos/miembros usados existen en el árbol actual (`HUDController`, `RestaurantHUDPresentation.Configure/ApplyLayoutForSize`, `QuestHUDTrackerUI.EnsureInstalled/EnsureLayout/CardHeight/trackerCard/rewardToastPanel/progressBar`, `TableOrderNotesUI.EnsureInstalled/rootRect`, `DayNightClockUI.EnsureLayoutIntegrity`, `LevelUpModalUI.ConfigureLayout`, `DaySummaryUI.EnsureUI/Show/PanelRect/MinFontSize`, `MobileTouchControlsUI.EnsureInstalled/ResetToDefaultPosition/IsMobilePlatform`, `TouchInputManager.ProcessSingleTouch/TouchStartedOnUI`, `CameraController2D.Awake/Pan/TargetPosition/isFollowing`).
- Comparaciones explícitas `!= null` sobre objetos Unity en el código nuevo.

## 7. Pendientes

- Correr `dotnet build` de runtime y editor y la suite EditMode en Unity (dirección). En esta sesión no se pudo.
- `VDC-L4_03_MOBILE_LAYOUT` y las suites `MobileAndCamera` / `MobileAndCameraQuality` / `PhoneShopAndHUDRefinement` deben ejecutarse para confirmar la actualización de la expectativa de comandas.
- Decisión de dirección sobre el punto §4.1 (MISIONES en el dock).
- Captura real 2400x1080 y 1920x1080 en Play Mode (el brief de esta tarjeta es solo código).
