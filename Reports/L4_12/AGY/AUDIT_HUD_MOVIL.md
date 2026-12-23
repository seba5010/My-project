# Auditoría HUD móvil / gamepad — Restaurante (solo lectura)

**Alcance (lectura de código):** `TouchInputManager.cs`, `RestaurantHUDPresentation.cs`, `HUDController.cs`, `PauseMenuUI.cs`, `SafeAreaFitter.cs`, `DayNightClockUI.cs`, `MobileTouchControlsUI.cs`, `OrderBoardInitializer.cs`/`OrderBoardUI.cs`, `TutorialUI.cs`, `PlayerController.cs`.  
**Reglas revisadas:** R28, R32, R36, 4.6.1 (AGENTS.md). No se ejecutó Unity ni se tocaron escenas/assets/QuestSO.

## Hallazgos verificados (máx. 12)

### 1. [ALTA] Dock canónico no coincide con R11/R12/R28
- **Evidencia:** `RestaurantHUDPresentation.cs:174-183` desactiva `questButton` (“MISIONES”) y arma el dock con `buildModeButton`, `storageButton`, `inventoryButton` (CONSTRUIR/ALMACÉN/INVENTARIO). `HUDController.cs:235-246` también oculta TIENDA/MISIONES del HUD.
- **Impacto:** rompe el canon de 3 botones `CONSTRUIR, INVENTARIO, MISIONES` y elimina el acceso de dock a Misiones exigido por R12 (el acceso queda en teléfono/tracker).
- **Arreglo sugerido (2 líneas):** Reemplazar `storageButton` por `questButton` en el dock responsive (o definir explícitamente el canon vigente) y mantener `questButton` activo abriendo `PhoneUIController.ShowMissions`.  
  Actualizar textos/comentarios/tests para que el dock y el comportamiento coincidan con la regla aprobada.

### 2. [MEDIA] Setup de escena regenera un dock inconsistente con el canon/runtime
- **Evidencia:** `RestaurantSceneSetupEditor.cs:1248-1254` comenta “exactamente 3 acciones: CONSTRUIR, ALMACÉN e INVENTARIO”, pero crea 4 botones: `BuildBtn`, `MarketBtn` (TIENDA), `InvBtn`, `QuestBtn` (MISIONES); no crea `storageButton`.
- **Impacto:** regenerar HUD por editor puede producir jerarquía/botones divergentes del runtime y del canon.
- **Arreglo sugerido (2 líneas):** Hacer que el generador cree solo los botones canónicos del dock y el wiring esperado por `HUDController`/`RestaurantHUDPresentation`.  
  Eliminar o separar explícitamente botones legacy (TIENDA/MISIONES) para que no reaparezcan en escenas regeneradas.

### 3. [ALTA] Reserva de PAUSA no cubre la huella real del botón y no comparte safe area
- **Evidencia:** `RestaurantHUDPresentation.cs:165-170` reserva `116f * canvas.scaleFactor` px antes del reloj (`clockX = width - margin - pauseReserve - clockWidth`). `PauseMenuUI.cs:192-196` crea `PauseButton` en otro canvas (1920x1080) anclado top-right con `anchoredPosition (-16,-16)` y `sizeDelta (104,44)` (huella 120 u), sin `SafeAreaFitter`.
- **Impacto:** riesgo de solape reloj/PAUSA o invasión de notch en móviles (R28/safe area), al usar canvases y sistemas de coordenadas distintos.
- **Arreglo sugerido (2 líneas):** Unificar PAUSA y reloj en el mismo canvas/safe-area container o aplicar `SafeAreaFitter` al canvas de pausa.  
  Elevar la reserva a >= huella real (margen+ancho) en las mismas unidades y validar en notch portrait/landscape.

### 4. [MEDIA] Botón de pausa carece de ajuste por safe area
- **Evidencia:** `PauseMenuUI.cs:172-196` construye `PauseCanvas` screen-space overlay y coloca `PauseButton` fijo en esquina superior derecha; no agrega `SafeAreaFitter` ni compensa `Screen.safeArea`. `SafeAreaFitter.cs:20-52` existe y sí se usa en otros controles.
- **Impacto:** en dispositivos con notch/isla dinámica el botón puede quedar en zona insegura o tapar/competir con elementos del sistema.
- **Arreglo sugerido (2 líneas):** Instalar `SafeAreaFitter` en un contenedor padre del botón (o mover el botón al HUD safe-area).  
  Mantener el mismo orden visual (sorting 5000) pero con anclaje dentro del área segura.

### 5. [MEDIA] Fallback de `ALMACÉN` del HUD queda en coordenadas fijas y puede chocar con layout móvil
- **Evidencia:** `HUDController.cs:743-781` crea `Btn_AlmacenHUD` bottom-center (`anchoredPosition (0,80)`, `size 100x48`) cuando falta `storageButton`. `RestaurantHUDPresentation.cs:186-214` solo recoloca botones que ya están asignados en `hud.*`.
- **Impacto:** si la escena no trae `storageButton` serializado, aparece un botón fijo fuera del dock responsive y puede aproximarse/competir con el dock móvil y controles táctiles.
- **Arreglo sugerido (2 líneas):** Al crear fallback, asignarlo a `hud.storageButton` y disparar `RefreshResponsiveLayout()` para re-parenting al dock.  
  Evitar posicionamiento fijo fuera del `RestaurantHUDPresentation` cuando la presentación está activa.

### 6. [MEDIA] Tamaño de fuente del botón “Saltar” del tutorial está bajo mínimo móvil
- **Evidencia:** `TutorialUI.cs:519-523` aplica `UIFontHelper.ApplyCozyStyle(skipBtnTxt, 12, ...)`. R28 pide textos de menú/estado/misiones en móvil con mínimo 14-16 pt; el tutorial es UI interactiva visible en móvil.
- **Impacto:** legibilidad reducida en móvil, especialmente con etiqueta multilínea (`Saltar\nRetroceso / LB`).
- **Arreglo sugerido (2 líneas):** Subir la tipografía base de “Saltar” a >=14 pt y permitir ajuste por plataforma (`IsMobilePlatform`).  
  Recalcular `buttonHeight` con ese mínimo para que no se recorte el texto.

### 7. [BAJA] Atajos de tutorial usan gamepad/teclado sin choque detectado, pero dependen de reserva de Submit
- **Evidencia:** `TutorialUI.cs:95-149` consume `N`, `Backspace`, `X` (`buttonWest`), `LB` (`leftShoulder`) y Submit/A con guardas (`ShortcutsAllowed`, `IsTextInputFocused`, cocina abierta, phone bloqueando, tiempo en pausa). Búsqueda en código no mostró otros usos de `N/Backspace/JoystickButton2/4/buttonWest/leftShoulder`. `PlayerController.cs:273-295` consume `E/Enter/A` y `Y` (teléfono) por separado.
- **Impacto:** no se verificó choque directo; riesgo residual es doble acción si otra UI captura Submit sin pasar por `UIInputFocusGuard`.
- **Arreglo sugerido (2 líneas):** Mantener la guarda central y añadir test EditMode de atajos (N/Backspace/X/LB) sin conflicto con teléfono/cocina/pausa.  
  Documentar en código que `X/LB` son exclusivos del tutorial cuando `ShortcutsAllowed()` es true.

### 8. [INFO VERIFICADO] R32 móvil: TouchInputManager bloquea cámara cuando el toque inicia sobre UI
- **Evidencia:** `TouchInputManager.cs:159-181, 214-244, 366-445, 487-505` marca `touchStartedOnUI` en `Began`/`IsPointerOverGameObject` y retorna sin pan/zoom mientras ese toque siga activo; también bloquea pinch si algún dedo comenzó sobre UI.
- **Impacto:** comportamiento alineado con R32 para evitar paneo/zoom accidental desde joystick/scroll/botones.
- **Arreglo sugerido (2 líneas):** Conservar esta guarda y cubrirla con test de regresión para `Began` sobre UI + `Moved` fuera de UI.  
  Incluir también el caso de segundo dedo sobre UI durante pinch.

### 9. [INFO VERIFICADO] Controles táctiles se ocultan en PC y se instalan en safe area en móvil
- **Evidencia:** `MobileTouchControlsUI.cs:50-106, 147-176, 219-233` devuelve null/oculta controles cuando `!IsMobilePlatform()` (PC/editor no simulado), e instala dentro de `SafeAreaContainer`/`SafeAreaFitter` cuando existe.
- **Impacto:** cumple R28/R36 para no mostrar joystick/botón de acción en PC y respetar safe area en móvil.
- **Arreglo sugerido (2 líneas):** Mantener `EnsureInstalled` como única vía de creación y evitar instancias manuales fuera de safe area.  
  Añadir prueba de escena para confirmar que en standalone PC no queda instancia activa.

### 10. [INFO VERIFICADO] OrderBoard inicia inactivo y evita blocker fantasma por defecto
- **Evidencia:** `OrderBoardInitializer.cs:100-106` crea `panelRoot` con imagen semitransparente `raycastTarget = true` pero lo deja `SetActive(false)`. `OrderBoardUI.cs:85-90, 113-121` mantiene panel/backdrop inactivos y solo habilita bloqueos al abrir.
- **Impacto:** cumple 4.6.1 al no bloquear HUD por defecto; al abrir, el backdrop sí captura cierre.
- **Arreglo sugerido (2 líneas):** Mantener este patrón para cualquier nuevo modal/canvas superior.  
  Añadir assert EditMode: canvas sorting > HUD + raycast blocker => activo por defecto = false.

## Nota de cumplimiento puntual
- **Gamepad (R36):** `PlayerController.cs:281-295` mapea `buttonSouth/A` a interacción y `buttonNorth/Y` a teléfono; no se observó conflicto con los atajos nuevos del tutorial (`N`, `Backspace`, `X/buttonWest`, `LB/leftShoulder`).
- **Cierres con `SetAsLastSibling`:** verificados en modales clave (`OrderBoardUI`, `CookStationUI`, `PhoneUIController`, `DaySummaryUI`, etc.) por búsqueda de código; no se detectó ausencia obvia en los archivos auditados.
