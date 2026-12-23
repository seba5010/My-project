# REV_CRUZADO_PANTALLAS

Revisión cruzada de los cambios reportados en `Reports/L4_12/AGY/FIX_PANTALLAS_NUEVAS.md` (trabajo Antigravity). No se ejecutó Unity ni Test Runner. No se editó `EscapeRouter.cs` (archivo compartido / pendiente documentado por el autor), ni archivos de radio/música, ni puerta de salida/gating de ciudad, ni arte/escenas/QuestSO/SaveData.

## Archivos revisados (git diff / estado observado)
- `Assets/_Projet/Scripts/UI/PhoneUIController.MusicUnified.cs` (M)
- `Assets/_Projet/Scripts/UI/AlbumUI.cs` (M)
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs` (M)
- `Assets/_Projet/Scripts/UI/KitchenReferenceLayout.cs` (M)
- `Assets/_Projet/Scripts/UI/CookStationUI.cs` (M)
- `Assets/_Projet/Scripts/UI/CropSelectionUI.cs` (M)
- `Assets/_Projet/Scripts/UI/CraftingUI.cs` (M)
- `Assets/_Projet/Scripts/UI/DaySummaryUI.cs` (M)
- `Assets/_Projet/Scripts/UI/ExpansionUI.cs` (M)
- `Assets/_Projet/Scripts/Core/Editor/FixPantallasNuevasEditModeTests.cs` (A)

Verificado con `git diff --name-status -- <archivos>`.

## Hallazgos revisados

### 1) Subir letras a 14 pt no corta textos ni desborda tarjetas
- **CropSelectionUI**: el cambio sube `subtitle/info/cost/btn` a 14 pt y compensa layout (`subtitle` 22→28, `info` 34→40, `cost` 18→24 con `anchoredPosition.y` -138→-146, `cellSize` 160x212→160x228). La tarjeta mantiene margen entre `cost` (termina ~-170 desde arriba) y botón inferior (44 px anclado abajo, ocupa ~176-220). No se observó desborde obvio en layout fijo.
- **CraftingUI**: `subtitle` 26→30, `reqT` 22→26, `timeT` 24→28; la fila base sigue siendo 80 px y los textos son líneas cortas. Sin desborde obvio.
- **ExpansionUI**: solo cambia estilo de `levelRequirementText`/`xpRewardText` a 14 pt vía `UIFontHelper.ApplyCozyStyle`; no ajusta layout serializado. Riesgo menor de ajuste fino en escenas/prefabs con cajas muy justas, pero no hay fix seguro en código sin tocar escena/prefab. **No cambié** (limitación de alcance).
- **AlbumUI**: textos de item/confirmación/detalle pasan a >=14 y el prefab de captura sube 100→116. OK.
- **KitchenReferenceLayout.Text**: fuerza mínimo 14 y aplica escala (`ScaleFontSize` con base/min). En tamaño normal conserva el tamaño base; en Texto grande escala por preferencia global. No corta por código propio, aunque layouts de coordenadas fijas pueden requerir QA visual en Unity.
- **DaySummaryUI**: mantiene >=14 y además eleva panel en ancho estrecho/móvil (`availableWidth < 1100f || Application.isMobilePlatform` => `anchoredPosition.y = 116f`). `tomorrowObjectiveText` y métricas usan `VerticalWrapMode.Overflow` para evitar truncado en Texto grande.

### 2) Texto grande: registro único y sin fugas
- **AlbumUI**: suscripción idempotente en `OnEnable` (`-=` luego `+=`) y desuscripción en `OnDisable`. Los TMP se registran en `_trackedTmpTexts` con `WeakReference` y limpieza de entradas muertas. Sin suscripción duplicada clara.
- **CookStationUI**: suscripción idempotente en `OnEnable` y desuscripción en `OnDisable`; handler solo actúa si la vista está activa. Sin fuga clara por evento.
- **PhoneUIController.MusicUnified**: `EnsureMusicHub()` hace `UIFontHelper.OnTextScaleChanged -= HandleMusicTextScaleChanged; += HandleMusicTextScaleChanged;` (idempotente). `DisconnectMusicHub()` desuscribe font scale y hub; PhoneUIController ya llama `DisconnectMusicHub()` en `OnDisable`/`OnDestroy`. Sin duplicado evidente.
- **UIFontHelper.RegisterScaledText** (verificado): deduplica por referencia y limpia referencias muertas (`WeakReference<Text>`). `RefreshTrackedTexts()` también limpia muertos.

### 3) Botón X del álbum al frente y sin tapar contenido
- **Fallback hierarchy**: crea `CloseButton` como hijo de la tarjeta y lo deja último con `SetAsLastSibling()`; `Show()` y `RefreshUI()` también hacen `SetAsLastSibling()`. Tamaño 48x48, anclado esquina superior derecha.
- **Submodales** (`ShowCaptureConfirmation`/`ShowPostalDetailModal`): `AddModalCloseButton()` crea `Btn_CloseX` con `LayoutElement.ignoreLayout = true`, ancla top-right y `SetAsLastSibling()`. No entra al layout vertical y no tapa el contenido principal salvo la esquina (comportamiento esperado de cierre).

### 4) Toque en fondo no cierra al tocar dentro del modal
- **Submodales**: el fondo oscuro (`modal` + `Image` raycastTarget true) recibe `AddModalBackdropClose()` (Button que llama `CloseModal`). El panel interior tiene `Image` con `raycastTarget = true` y no botón de cierre; por jerarquía/raycast de uGUI el panel bloquea el click al fondo. Los controles internos (toggle/botones) capturan su interacción.
- **Álbum principal**: dimmer (`panelRoot`) tiene Button para cerrar; `AlbumCard` tiene `Image.raycastTarget = true`, bloqueando el cierre cuando se toca dentro de la tarjeta.

### 5) Imágenes ocultas se muestran cuando llega su sprite
- **AlbumUI detalle**: `Image_Full` inicia deshabilitada (`enabled=false`) y `LoadFullImage` habilita solo en carga exitosa con textura (`sprite` asignado + `enabled=true`); errores/null dejan `enabled=false` (sin cuadro blanco R27).
- **AlbumUI thumbnails**: si hay screenshot, deshabilita temporalmente y carga async; en éxito asigna sprite y `enabled=true`. Si falla carga, cae a placeholder y habilita según `sprite != null`.
- **Placeholder sin screenshot**: asigna placeholder y `enabled = sprite != null`.
- **CraftingUI/CropSelectionUI**: iconos usan `enabled = sprite != null`.

## Bugs claros corregidos en esta revisión
1. **AlbumUI thumbnail fallback defensivo** (`Assets/_Projet/Scripts/UI/AlbumUI.cs`): `LoadThumbnail` retornaba temprano cuando `!FileExists(path)` después de asignar placeholder pero sin reactivar `enabled`. Esto podía dejar la miniatura oculta en ese caso defensivo. Fix mínimo: `target.enabled = target.sprite != null;` antes del `yield break`.
2. **CropSelectionUI listener duplicado** (`Assets/_Projet/Scripts/UI/CropSelectionUI.cs`): `EnsureLayoutIntegrity()` añadía `Close` al `closeButton` sin quitar previo; `OpenForPlot()` llama a `EnsureLayoutIntegrity()` y `Start()` también cablea el botón, pudiendo acumular listeners. Fix mínimo: `RemoveListener(Close)` antes de `AddListener(Close)` en la creación del botón.
3. **Prueba vacuamente verde** (`Assets/_Projet/Scripts/Core/Editor/FixPantallasNuevasEditModeTests.cs`): el test de switches de música solo validaba si existía `DeviceMusic`, pero `RenderDeviceMusic()` retorna si `DeviceNowPlayingService.Instance == null`, permitiendo pasar sin aserciones. Fix mínimo: crear/asegurar instancia de `DeviceNowPlayingService` por reflexión, exigir `deviceCard != null`, exigir botones y validar que haya >=2 switches compactos `Sí/No` con `preferredWidth == 72`.

## No corregido / falso positivo / pendiente
- **Falso positivo (no cambio):** suscripciones de Texto grande en Album/CookStation/Phone music están protegidas con `-=`/`+=` o desuscripción en Disable/Destroy; no vi duplicación clara.
- **Falso positivo (no cambio):** cierre por toque exterior en modales de álbum no cierra al tocar dentro porque el panel interno tiene `Image.raycastTarget=true` y captura el raycast.
- **Pendiente externo (no editable por instrucción):** `EscapeRouter.IsAnyDialogOpen()` no incluye `AlbumUI.IsVisible`. Ya lo documentó Antigravity; `PhoneUIController` sí protege ESC con `!AlbumUI.IsVisible` y `AlbumUI` consume `EscapePriority.Dialog`.
- **Riesgo menor no tocado:** `ExpansionUI` aumenta a 14 pt sin cambiar layout de escena/prefab; validar visualmente en Unity si algún label queda justo.

## Validación
- `git diff --name-status --` sobre los 10 archivos del trabajo: confirmado.
- Revisión estática de código en los archivos listados.
- No se ejecutó Unity/EditMode tests por instrucción explícita.
- Diagnósticos LSP no disponibles para `.cs` en este entorno (`typescript-language-server` instalado, sin servidor C# configurado).
