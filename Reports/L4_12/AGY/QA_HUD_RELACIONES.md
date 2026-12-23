# QA_HUD_RELACIONES — Auditoría de HUD por Relaciones de Aspecto y Safe Area

## 1. Alcance y Reglas Auditadas
Se auditó el HUD del restaurante (`HUDController`, `RestaurantHUDPresentation`, `DayNightClockUI`, `PauseMenuUI`, `PhoneUIController`, `MobileTouchControlsUI`, `QuestHUDTrackerUI`, `TableOrderNotesUI`, `SafeAreaFitter`) para las relaciones de aspecto:
- **16:9** (horizontal `1920x1080`, vertical `1080x1920` y vertical angosto `720x1280` con notch)
- **19.5:9** (horizontal `2340x1080` y vertical `1080x2340` con notch / isla dinámica)
- **20:9** (horizontal `2400x1080` y vertical `1080x2400` con notch)
- **4:3 Tablet** (horizontal `2048x1536` / `1024x768` y vertical `1536x2048` / `768x1024`)
- **PC Escritorio** (`1920x1080`, controles táctiles ocultos)

Reglas verificadas:
- **R11**: Dock de 3 botones (`CONSTRUIR`, `ALMACÉN`, `INVENTARIO`) en una fila de `56 px` en móvil; `TIENDA` y `MISIONES` ocultos en el HUD/dock; pestaña del teléfono (`PhoneTab`) nunca tapada.
- **R22 / R28.2**: Barra superior con `ABIERTO`, `PERSONAL`, `MAESTRÍA` centrados sin solaparse con los contadores, el reloj ni `PAUSA`.
- **R28.1**: Joystick abajo-izquierda y botón de acción abajo-derecha activos solo en móvil y desactivados en PC.
- **R28.4**: Fuentes `>= 14 pt` y sin dividir por `canvas.scaleFactor`.

---

## 2. Hallazgos y Correcciones Aplicadas

### Corrección 1 — Solape en `TopBar` entre `MAESTRÍA` y `Reloj` en anchos seguros `1100–1220 px`
- **Archivo**: `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs` (`ApplyLayoutForSize`)
- **Causa**: El umbral para pasar la barra superior a modo apilado (`stacked`) era fijo (`width < 1100f || width < height`), mientras que una sola fila completa requiere `1087f + pauseReserve` (~`1160–1235 px` según `canvas.scaleFactor`). En anchos intermedios (ej. `1152x864` o `1280x720` con notch), `controlsX` se empujaba a la derecha para no pisar `RestaurantWallet`, haciendo que `MAESTRÍA` invadiera el área del `DayNightClockUI`.
- **Solución**: Se calcula `minSingleRowWidth = margin * 2 + 160f + 230f + 436f + 205f + pauseReserve + gap * 4` y se usa `width < Mathf.Max(1100f, minSingleRowWidth) || width < height` para activar `stacked`.

### Corrección 2 — Solape del dock inferior móvil con `PhoneTab` en retrato angosto (`720x1280`, `768x1024`)
- **Archivo**: `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs` (`ApplyLayoutForSize`)
- **Causa**: El ancho del dock restaba `phoneTabReserve` una sola vez asumiendo `dockX = margin`, pero luego centraba `dockX = (width - dockWidth) * 0.5f`. En retrato angosto (`720x1280`, `scale = 0.667`), el dock (`[130, 590]`) invadía `PhoneTab` (`[560.7, 704]`) por `~29 px`.
- **Solución**: En móvil se reserva `leftReserve = 176f * scale` (joystick) a la izquierda y `phoneTabReserve = 250f * scale` a la derecha, acotando `dockWidth` a `Mathf.Min(460f, Mathf.Max(0f, width - leftReserve - phoneTabReserve))` y centrando `dockX` dentro de `[leftReserve, width - phoneTabReserve - dockWidth]`.

### Verificación de Otros Componentes (Sin Bugs de Anclaje/Tamaño)
- **`DayNightClockUI` vs `PauseMenuUI`**: `clockX = width - margin - pauseReserve - clockWidth` deja `12 px` libres respecto a `PauseButton` (`PauseReservePixels = 120 * scale`) dentro de `SafeArea`.
- **`MobileTouchControlsUI` vs `PhoneUIController`**: `PhoneTab` ocupa `[22, 84]` unidades canvas desde el borde inferior de la safe area y `actionButtonRect` ocupa `[100, 180]`, sin solape. En PC `EnsureInstalled` desactiva el objeto (`SetActive(false)`).
- **Fuentes (`R28.4`)**: `HUDController.ApplyCozyHUDStyle`, `RestaurantHUDPresentation.Style`, `QuestHUDTrackerUI` y `TableOrderNotesUI` mantienen tamaños `>= 14 pt` y no dividen `fontSize` por `canvas.scaleFactor`.

---

## 3. Pruebas EditMode Creadas
Se agregó la suite `Assets/_Projet/Scripts/Core/Editor/HudAspectRatioSafeAreaEditModeTests.cs` (`[Category("QA_HUD_RELACIONES")]`):
- `HUD_NoOverlap_And_InsideSafeArea_ForAspectRatio`: arma el HUD completo sobre un `Canvas` + `SafeAreaContainer` para los 12 casos (`16:9` horizontal/vertical/angosto, `19.5:9` horizontal/vertical con notch, `20:9` horizontal/vertical con notch, `4:3` tablet `2x` y `1x` horizontal/vertical, y `PC 16:9`) verificando:
  - Contención estricta dentro de la safe area.
  - Cero solapes entre `LevelProgress`, `RestaurantWallet`, `ABIERTO`, `PERSONAL`, `MAESTRÍA`, `Reloj`, `PAUSA`, `Tracker Misiones`, `Comandas`, `Dock`, `PhoneTab`, `Joystick` y `Botón Acción`.
  - Dock móvil en una fila de `56 px` con 3 botones; `TIENDA` y `MISIONES` inactivos.
  - Controles táctiles activos solo en móvil y ausentes en PC.
  - Todas las fuentes auditables `>= 14 pt`.
- `HUD_Fonts_DoNotShrink_WhenCanvasScaleChanges`: verifica que `fontSize` no cambia al variar `canvas.scaleFactor` (`2.25f`).

> **Nota de ejecución**: Por restricción explícita de la tarea (`NO ejecutes Unity`), las pruebas no se ejecutaron en el Test Runner de Unity y quedan listas para su ejecución en EditMode.
