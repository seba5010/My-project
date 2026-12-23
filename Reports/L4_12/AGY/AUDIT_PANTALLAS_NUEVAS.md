# AUDIT_PANTALLAS_NUEVAS

Auditoría de solo lectura sobre las pantallas agregadas o modificadas hoy:
- Radio Elqui: interruptores *Detectar música del equipo*, *Buscar género en internet*, texto *Escuchando* y aviso/botón de permiso de notificaciones en Android (`PhoneUIController.MusicUnified.cs`).
- Botones agrandados y cierre por capas en Álbum (`AlbumUI.cs`).
- Botones agrandados y paneles de Cocina (`CookStationUI.cs`, `KitchenStationView.cs`, `KitchenEquipmentView.cs`, `KitchenReferenceLayout.cs`), Huerto (`CropSelectionUI.cs`), Taller (`CraftingUI.cs`), Resumen del día (`DaySummaryUI.cs`), Expansiones (`ExpansionUI.cs`) y Comandas (`OrderBoardInitializer.cs`, `OrderCardUI.cs`, `OrderBoardUI.cs`).

---

## Hallazgos por archivo y línea

### 1. Radio Elqui y permiso de notificaciones Android (`PhoneUIController.MusicUnified.cs`)

1. **`Assets/_Projet/Scripts/UI/PhoneUIController.MusicUnified.cs:163-164` y `243, 253, 257`**
   - **Qué pasa**: `MusicButton` fija `label.resizeTextForBestFit = false` y `AddFullText` usa `HorizontalWrapMode.Wrap` + `VerticalWrapMode.Truncate`. Los interruptores `"Detectar música del equipo · Sí/No"` (29–30 caracteres), `"Buscar género en internet · Sí/No"` (30–31 caracteres) y `"Abrir ajustes de acceso"` (23 caracteres) se crean con `width = 280`, altura `MusicControlHeight()` (48 px en escala 1.0) y tamaño base 20 pt (24 pt con **Texto grande**). En `Fredoka-Bold` a 20–24 pt, esos textos superan 280 px, saltan a 2 líneas y se truncan verticalmente dentro de los 48 px de altura.
   - **Arreglo sugerido**: Ampliar el ancho disponible del botón (p. ej. `flexibleWidth = 1` ocupando el ancho de la tarjeta) o separar la etiqueta descriptiva del botón compacto `"Sí / No"`, y permitir altura dinámica cuando el texto haga wrap (especialmente con Texto grande).

2. **`Assets/_Projet/Scripts/UI/PhoneUIController.MusicUnified.cs:228-234, 249-250, 260`**
   - **Qué pasa**: La tarjeta `DeviceMusic` tiene altura fija `height * 2 + 132 + (showingDeviceAccess ? height + 132 : 0)` sin `ContentSizeFitter` y sus etiquetas tienen `preferredHeight` fijos (`deviceSongLabel` 60 px, aviso Android 120 px, nota iTunes 30 px). Al activar **Texto grande** (`UIFontHelper.LargeTextScale = 1.18f`) o con canciones/artistas largos en `"Escuchando: ..."`, el texto puede envolver una línea adicional y recortarse.
   - **Arreglo sugerido**: Añadir `ContentSizeFitter (verticalFit = PreferredSize)` a la tarjeta o escalar los `preferredHeight` y la altura de `DeviceMusic` cuando `UIFontHelper.IsLargeTextEnabled()` (siguiendo el patrón de `SettingsTextScaleCard` en `PhoneUIController.Apps.cs:569`).

*(Nota de verificación: `PhoneUIController.MusicUnified.cs` usa `AddLabel`/`AddFullText` que aplican `UIFontHelper.ScaleFontSize(..., 15)`, cumple R28 >= 15 pt, está 100 % en español, vive dentro de `PhoneUIController` en `sortingOrder = 850` sin tapar `phoneTab` ni `joystick`, y responde a `EscapePriority.Phone` en `PhoneUIController.cs:547`.)*

---

### 2. Álbum y cierre por capas (`AlbumUI.cs`)

3. **`Assets/_Projet/Scripts/UI/AlbumUI.cs:562-573, 623-641, 708-720, 797-831, 861-880, 942-1029`**
   - **Qué pasa**: **Texto grande** no aplica en `AlbumUI`. Todos los textos usan `TextMeshProUGUI` directamente (`CreateModalText`, `CreateStaticText`, `CreateToggle`, `EnsureFallbackHierarchyIfMissing`) sin consultar `UIFontHelper.GetTextScale()` / `UIFontHelper.IsLargeTextEnabled()` ni suscribirse a `UIFontHelper.OnTextScaleChanged`.
   - **Arreglo sugerido**: Multiplicar el `fontSize` de los `TextMeshProUGUI` por `UIFontHelper.GetTextScale()` al construir/refrescar el álbum y sus sub-modales, y refrescar al recibir `UIFontHelper.OnTextScaleChanged` si el álbum está visible.

4. **`Assets/_Projet/Scripts/UI/AlbumUI.cs:717, 812, 816, 879`**
   - **Qué pasa**: **Tamaño mínimo de letra (R28)** incumplido: hay 4 textos en **12 pt** (< 14 pt): `layoutHash` en `ShowPostalDetailModal` (línea 717), `Text_Day` (línea 812), `Text_Style` (línea 816) y `Hint` en `CreateCaptureButtonPrefab` (línea 879).
   - **Arreglo sugerido**: Subir los 4 tamaños base a un mínimo de **14 pt**.

5. **`Assets/_Projet/Scripts/UI/AlbumUI.cs:542, 545, 859`**
   - **Qué pasa**: **Restos en inglés**: `ShowCaptureConfirmation` muestra `"¿Incluir screenshot de la casona actual?"` (línea 542) y el toggle `"Incluir screenshot"` (línea 545). Además el helper de prefab en línea 859 usa `"Caption de la postal..."`.
   - **Arreglo sugerido**: Cambiar `"screenshot"` por `"captura de pantalla"` (o `"captura"`) y `"Caption"` por `"Descripción"`.

6. **`Assets/_Projet/Scripts/UI/AlbumUI.cs:698-704, 739-747`**
   - **Qué pasa**: **Cuadro blanco (R27)**: en `ShowPostalDetailModal`, `Image_Full` se instancia con `img.color = Color.white` y `sprite = null` mientras carga `LoadFullImage`. Además `LoadFullImage` (líneas 739-747) no tiene rama `else` si falla la carga, dejando un cuadro blanco sólido en pantalla.
   - **Arreglo sugerido**: Inicializar `img.enabled = false` hasta asignar la textura cargada, y en caso de error mostrar el sprite placeholder o mantener `img.enabled = false`.

7. **`Assets/_Projet/Scripts/UI/AlbumUI.cs:63-68`**
   - **Qué pasa**: **Cierre por capas con `EscapeRouter`**: `HandleBack` usa `EscapePriority.Panel` (30). Cuando `AlbumUI` se abre desde el teléfono (`PhoneUIController.Apps.cs:494-504`), `PhoneUIController` permanece abierto con `EscapePriority.Phone` (40 > 30). `EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.Panel)` (`EscapeRouter.cs:81`) devuelve `true` porque `UIInputFocusGuard.IsPhoneBlockingWorld` es `true`, por lo que `ESC` / botón Atrás cierra o retrocede el teléfono antes que `activeModal` o `AlbumUI`.
   - **Arreglo sugerido**: Usar `EscapePriority.Dialog` en `AlbumUI.HandleBack` (y registrar `AlbumUI.IsVisible` en `EscapeRouter.IsAnyDialogOpen()`), o cerrar el panel del teléfono al abrir `AlbumUI`.

8. **`Assets/_Projet/Scripts/UI/AlbumUI.cs:510-560, 650-733, 915-922`**
   - **Qué pasa**: **Botón `'✕'` al frente y cierre exterior (4.6.1)**: los sub-modales `ShowCaptureConfirmation` y `ShowPostalDetailModal` no tienen botón `'✕'` en esquina superior derecha con `SetAsLastSibling()` ni `Button` en el `bg` oscuro para cerrar al tocar fuera (solo botones inferiores "Cancelar"/"Cerrar"). El `dimmer` de `EnsureFallbackHierarchyIfMissing` (línea 915) tampoco tiene `Button` para cierre exterior.
   - **Arreglo sugerido**: Añadir botón `'✕'` con `SetAsLastSibling()` en ambos sub-modales y un `Button` en el fondo oscuro (`bg` / `dimmer`) que invoque `CloseModal()` / `Hide()`.

---

### 3. Cocina (`CookStationUI.cs`, `KitchenStationView.cs`, `KitchenEquipmentView.cs`, `KitchenReferenceLayout.cs`)

9. **`Assets/_Projet/Scripts/UI/KitchenReferenceLayout.cs:20-25` y `Assets/_Projet/Scripts/UI/CookStationUI.cs:251, 724, 782, 815, 822, 1006-1012`**
   - **Qué pasa**: **Texto grande** no aplica en las vistas de cocina. `KitchenReferenceLayout.Text(...)` asigna `t.fontSize = size;` directamente sin `UIFontHelper.ScaleFontSize` ni `UIFontHelper.RegisterScaledText` (afecta a `CookStationUI`, `KitchenStationView` y `KitchenEquipmentView`). Asimismo, `CookStationUI.MobileText(...)` (línea 1008) asigna `text.fontSize = Mathf.Max(14, size);` y `CookStationUI.cs:782` asigna `startLabel.fontSize = canCook ? 38 : 24;` sin escalar ni registrar en `UIFontHelper`.
   - **Arreglo sugerido**: En `KitchenReferenceLayout.Text` y `CookStationUI.MobileText`, aplicar `UIFontHelper.ScaleFontSize(Mathf.Max(14, size), 14)` y `UIFontHelper.RegisterScaledText(text, Mathf.Max(14, size), 14)` (y en `startLabel`, `ScaleFontSize(canCook ? 38 : 24, 14)`).

*(Verificado OK en Cocina: botones `'✕'` `>= 48x48` con `SetAsLastSibling()`, cierre exterior y `EscapeRouter`/`KitchenBackPressed`, `ChileanCurrency.Format`, fuentes `>= 14 pt`, sprites con `enabled = sprite != null`.)*

---

### 4. Huerto (`CropSelectionUI.cs`)

10. **`Assets/_Projet/Scripts/UI/CropSelectionUI.cs:184, 310, 327, 343, 385`**
    - **Qué pasa**: **Tamaño mínimo de letra (R28)** incumplido en 5 textos: `subtitleText` (`13 pt`, línea 184), `nameTxt` (`13 pt`, línea 310), `infoTxt` (`11 pt`, línea 327), `costTxt` (`11 pt`, línea 343) y `btnTxt` (`12 pt`, línea 385).
    - **Arreglo sugerido**: Subir todos esos tamaños base a un mínimo de **14 pt** (ajustando el alto de tarjeta `cellSize` si es necesario para evitar truncado con Texto grande).

11. **`Assets/_Projet/Scripts/UI/CropSelectionUI.cs:117` y `292`**
    - **Qué pasa**: **Cuadros blancos (R27)**: en `EnsureLayoutIntegrity` (línea 117), `CloseBtn` se crea con `Image` sin asignar sprite ni color (queda blanco por defecto). En `PopulateCropCards` (línea 292), si `iconSp == null`, `iconImg` no se desactiva (`enabled = false`) y queda como cuadro blanco.
    - **Arreglo sugerido**: Asignar sprite/color de peligro (`UIDesignTheme.ColorDanger` o `ui_button_danger_9slice`) a `cImg` en `CloseBtn` y añadir `iconImg.enabled = iconSp != null;` en `PopulateCropCards`.

*(Verificado OK en Huerto: usa `UIFontHelper.ApplyCozyStyle`, `ChileanCurrency.Format`, `EscapeRouter.TryConsume(EscapePriority.Panel)`, `closeButton.transform.SetAsLastSibling()`, botón `PlantButton` de `136x44`.)*

---

### 5. Taller (`CraftingUI.cs`)

12. **`Assets/_Projet/Scripts/UI/CraftingUI.cs:236, 407, 421`**
    - **Qué pasa**: **Tamaño mínimo de letra (R28)** incumplido: `subtitleText` usa `13 pt` (línea 236), `reqT` usa `12 pt` (línea 407) y `timeT` usa `13 pt` (línea 421).
    - **Arreglo sugerido**: Subir los 3 tamaños base a un mínimo de **14 pt**.

13. **`Assets/_Projet/Scripts/UI/CraftingUI.cs:375`**
    - **Qué pasa**: **Cuadro blanco (R27)**: `if (recipe.icon != null) iconImg.sprite = recipe.icon;` deja `iconImg` habilitado con `sprite = null` y `color = Color.white` cuando `recipe.icon == null`.
    - **Arreglo sugerido**: Añadir `iconImg.enabled = recipe.icon != null;`.

*(Verificado OK en Taller: usa `UIFontHelper.ApplyCozyStyle`, `CloseBtn` `48x48` con `SetAsLastSibling()`, `ProduceBtn` `85x48`, `EscapeRouter.TryConsume(EscapePriority.Panel)`.)*

---

### 6. Resumen del día (`DaySummaryUI.cs`)

14. **`Assets/_Projet/Scripts/UI/DaySummaryUI.cs:204-206` y `363`**
    - **Qué pasa**: `panelRect` tiene `sizeDelta = (720, 290)` anclado abajo-centro en `anchoredPosition = (0, 20)` sobre `ModalOverlay_Canvas` (`sortingOrder = 650`). En pantallas móviles estrechas o verticales, un panel de 720 px en el borde inferior solapa visualmente el joystick virtual (`MobileTouchControlsUI.cs:248-249`, esquina inferior izquierda en `sortingOrder = 100`) y queda detrás de `phoneTab` (`PhoneUIController.cs:872`, esquina inferior derecha en `sortingOrder = 850`).
    - **Arreglo sugerido**: En móvil/pantallas estrechas, elevar `anchoredPosition.y` por encima de la franja del joystick y `phoneTab` (p. ej. `>= 110 px`) o reducir el ancho útil entre ambos controles.

*(Verificado OK en Resumen del día: `MinFontSize = 14`, `UIFontHelper.ApplyCozyStyle`, `ChileanCurrency.Format`, español completo, sin cuadros blancos, `CloseBtn` `48x48` con `SetAsLastSibling()`, cierre por toque exterior y `EscapePriority.Dialog`.)*

---

### 7. Expansiones (`ExpansionUI.cs`)

15. **`Assets/_Projet/Scripts/UI/ExpansionUI.cs:211` y `225`**
    - **Qué pasa**: **Tamaño mínimo de letra (R28)** incumplido: `levelRequirementText` usa `13 pt` (línea 211) y `xpRewardText` usa `13 pt` (línea 225).
    - **Arreglo sugerido**: Subir ambos tamaños base a un mínimo de **14 pt**.

*(Verificado OK en Expansiones: `UIFontHelper.ApplyCozyStyle`, `ChileanCurrency.Format`, español completo, sin cuadros blancos, `CloseBtn` `48x48` con `SetAsLastSibling()`, `EscapePriority.Dialog`.)*

---

### 8. Comandas (`OrderBoardInitializer.cs`, `OrderCardUI.cs`, `OrderBoardUI.cs`)

- **Sin hallazgos bloqueantes en lo auditado**:
  - Todas las etiquetas usan `UIFontHelper.ApplyCozyStyle` con tamaño `>= 14 pt`.
  - `OrderCardUI.cs:117-127` desactiva `dishSpriteImage.enabled = false` si falta el sprite (sin cuadros blancos).
  - `OrderBoardInitializer.cs:248` coloca `CloseButton` (`48x48`) al frente con `SetAsLastSibling()`, incluye cierre por backdrop y `OrderBoardUI.cs:170` cierra con `EscapeRouter.TryConsume(EscapePriority.Panel)`.
  - Botones de tarjeta (`viewTableButton`) agrandados a `36–44 px` de alto (`OrderCardUI.cs:76-78`, `OrderBoardInitializer.cs:550-554`).
  - Panel centrado (`520x720`) sin tapar `phoneTab` ni `joystick`.
