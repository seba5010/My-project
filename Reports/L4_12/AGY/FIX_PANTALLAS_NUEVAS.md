# FIX_PANTALLAS_NUEVAS

Corrección mínima de los 15 hallazgos reportados en `Reports/L4_12/AGY/AUDIT_PANTALLAS_NUEVAS.md`, sin modificar lógica de juego, economía, `SaveData`, escenas ni arte.

---

## Cambios realizados por archivo

### 1. Radio Elqui (`Assets/_Projet/Scripts/UI/PhoneUIController.MusicUnified.cs`)
- **Interruptor de música y botón de acceso**:
  - En `RenderDeviceMusic`, `Switch` ahora separa la etiqueta descriptiva a la izquierda (`flexibleWidth = 1f`, `AddLabel` con `RegisterScaledText`) del botón compacto `"Sí"` / `"No"` (`72 px`) a la derecha, evitando el truncado vertical de `"Detectar música del equipo · Sí/No"` y `"Buscar género en internet · Sí/No"`.
  - `"Abrir ajustes de acceso"` usa `flexibleWidth = 1f` y altura ampliada en modo **Texto grande**.
- **Tarjeta `DeviceMusic` y Texto grande**:
  - `RenderDeviceMusic` añade `ContentSizeFitter (verticalFit = PreferredSize)` y escala las alturas de etiquetas y filas con `UIFontHelper.GetTextScale()` / `UIFontHelper.IsLargeTextEnabled()`.
  - `EnsureMusicHub` / `DisconnectMusicHub` se suscriben/desuscriben a `UIFontHelper.OnTextScaleChanged` (`HandleMusicTextScaleChanged`) y `MusicButton` / `MusicDisabledButton` / etiquetas de `RenderDeviceMusic` registran sus `Text` con `UIFontHelper.RegisterScaledText`.

### 2. Álbum (`Assets/_Projet/Scripts/UI/AlbumUI.cs` y `Assets/_Projet/Scripts/UI/PhoneUIController.cs`)
- **Texto grande**:
  - `AlbumUI` implementa `RegisterAndScaleTmp` / `RefreshTmpTextScales` usando `UIFontHelper.ScaleFontSize(Mathf.Max(14, baseSize), 14)` sobre sus `TextMeshProUGUI` (modales, toggles, ítems y jerarquía fallback) y se suscribe a `UIFontHelper.OnTextScaleChanged` en `OnEnable` / `OnDisable`.
  - `CreateStaticText` también aplica `UIFontHelper.ScaleFontSize(Mathf.Max(14, fontSize), 14)`.
- **Tamaño mínimo 14 pt (R28)**:
  - Subidos de 12 pt a **14 pt**: `layoutHash` en `ShowPostalDetailModal`, `Text_Day` y `Text_Style` en `CreatePostalItemPrefab`, y `Hint` en `CreateCaptureButtonPrefab` (ajustando la altura del prefab de captura de `100` a `116`).
- **Traducción al español**:
  - `"¿Incluir screenshot de la casona actual?..."` → `"¿Incluir captura de la casona actual?..."`.
  - `"Incluir screenshot"` → `"Incluir captura"`.
  - `"Caption de la postal..."` → `"Descripción de la postal..."`.
- **Imágenes sin sprite (R27)**:
  - `Image_Full` inicia con `enabled = false` y `LoadFullImage` habilita `target.enabled = true` solo tras cargar la textura, manteniendo `target.enabled = false` en la rama `else` o ante error.
  - `Image_Placeholder` y `Image_Thumbnail` / `LoadThumbnail` aseguran `enabled = sprite != null`.
- **Botón `'✕'` y cierre exterior en sub-modales y dimmer**:
  - `ShowCaptureConfirmation` y `ShowPostalDetailModal` añaden botón `'✕'` (`AddModalCloseButton`, 48x48 con `LayoutElement.ignoreLayout = true` y `SetAsLastSibling()`) y botón invisible en el fondo oscuro (`AddModalBackdropClose`) para cerrar al tocar fuera.
  - `EnsureFallbackHierarchyIfMissing` añade `Button` en el `dimmer` (`panelRoot`) para cerrar con toque exterior y `raycastTarget = true` en `AlbumCard`.
- **Prioridad de ESC sobre el teléfono**:
  - `AlbumUI.HandleBack` usa `EscapePriority.Dialog` (60 > `EscapePriority.Phone` 40).
  - `PhoneUIController.cs` protege su `Update` con `!AlbumUI.IsVisible` antes de consumir `EscapePriority.Phone`.

### 3. Cocina (`Assets/_Projet/Scripts/UI/KitchenReferenceLayout.cs`, `Assets/_Projet/Scripts/UI/CookStationUI.cs`)
- `KitchenReferenceLayout.Text` aplica `UIFontHelper.ScaleFontSize(Mathf.Max(14, size), 14)` y `UIFontHelper.RegisterScaledText(t, baseSize, 14)` (cubre `CookStationUI`, `KitchenStationView` y `KitchenEquipmentView`).
- `CookStationUI.MobileText`, `AddTouchHitZone`, `DiscardExpired`, `startLabel`, `mobileClose` y `mobileExperiment` aplican `UIFontHelper.ScaleFontSize` + `UIFontHelper.RegisterScaledText`.
- `CookStationUI` se suscribe a `UIFontHelper.OnTextScaleChanged` en `OnEnable` / `OnDisable` para refrescar textos y vista móvil en vivo.

### 4. Huerto (`Assets/_Projet/Scripts/UI/CropSelectionUI.cs`)
- Subidos a **14 pt**: `subtitleText` (altura `22` → `28`), `nameTxt`, `infoTxt` (altura `34` → `40`), `costTxt` (altura `18` → `24`, `anchoredPosition.y` `-138` → `-146`) y `btnTxt`; `cellSize` ampliado de `(160, 212)` a `(160, 228)`.
- `CloseBtn` asigna sprite/color de peligro (`ui_button_danger_9slice` / `ui_btn_kitchen_danger` y rojo).
- `iconImg.enabled = iconSp != null;` en `PopulateCropCards`.

### 5. Taller (`Assets/_Projet/Scripts/UI/CraftingUI.cs`)
- Subidos a **14 pt**: `subtitleText` (altura `26` → `30`), `reqT` (altura `22` → `26`) y `timeT` (altura `24` → `28`).
- `iconImg.enabled = recipe.icon != null;` en `BuildDefaultCraftCard` y `activeProductIcon.enabled = recipe.icon != null;` en `RefreshStationView`.

### 6. Resumen del día (`Assets/_Projet/Scripts/UI/DaySummaryUI.cs`)
- En `Show()`, cuando `Application.isMobilePlatform || availableWidth < 1100f`, `panelRect.anchoredPosition.y` sube a `116f` para no solaparse con el joystick ni `phoneTab`.

### 7. Expansiones (`Assets/_Projet/Scripts/UI/ExpansionUI.cs`)
- `levelRequirementText` y `xpRewardText` subidos de `13` a `14 pt`.

---

## Pendiente documentado

- **`Assets/_Projet/Scripts/UI/EscapeRouter.cs`** (no editado por restricción de archivo compartido):
  - `IsAnyDialogOpen()` actualmente no incluye `AlbumUI.IsVisible`. Aunque `AlbumUI.HandleBack` ya usa `EscapePriority.Dialog` y `PhoneUIController.cs` verifica `!AlbumUI.IsVisible`, conviene agregar `if (AlbumUI.IsVisible) return true;` dentro de `EscapeRouter.IsAnyDialogOpen()` cuando se libere ese archivo.

---

## Pruebas y estado de verificación

- Se creó la prueba EditMode `Assets/_Projet/Scripts/Core/Editor/FixPantallasNuevasEditModeTests.cs` (`[Category("VDC_FIX_PANTALLAS_NUEVAS")]`) cubriendo:
  - Escalado en vivo con `UIFontHelper` en cocina (`KitchenReferenceLayout.Text`) y `AlbumUI`.
  - Mínimo 14 pt y textos en español en `AlbumUI`, `CropSelectionUI`, `CraftingUI` y `ExpansionUI`.
  - `enabled = false` en imágenes sin sprite (R27) en `AlbumUI` y `CraftingUI`.
  - Botón `'✕'`, cierre exterior y prioridad de `ESC` en `AlbumUI`.
  - Elevación inferior de `DaySummaryUI` en ancho estrecho.
  - Interruptores compactos y `ContentSizeFitter` en `DeviceMusic` (`PhoneUIController.MusicUnified`).
- **Nota**: No se ejecutó Unity ni el Test Runner por instrucción expresa del usuario (`NO ejecutes Unity`).
