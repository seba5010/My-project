# FIX_TEXTO_GRANDE_RESTO — Texto Grande en paneles restantes del restaurante

- **Fecha**: 2026-12-22
- **Agente**: Antigravity (Gemini Hydrogen Medium)
- **Origen**: `Reports/L4_12/AGY/QA_TEXTO_GRANDE.md` (sección 3) y `Reports/L4_12/AGY/FIX_TEXTO_GRANDE_PANELES.md`.
- **Alcance editado**: `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs`, `Assets/_Projet/Scripts/UI/TableOrderNotesUI.cs`, `Assets/_Projet/Scripts/UI/NarrativeBubbleUI.cs` y pruebas nuevas en `Assets/_Projet/Scripts/Core/Editor/FixTextoGrandeRestoEditModeTests.cs`.
- **Reglas**: R22, R27, R28 (`R28.4`: mínimo 14-16 pt y nunca dividir tamaños por `canvas.scaleFactor`).
- **Unity**: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).

---

## 1. Cambios por archivo (`archivo:línea`)

### `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs`
- **`:51`**: Agregado diccionario `sceneBaseFontSizes` (`Dictionary<Text, int>`) para memorizar el tamaño base original de los `Text` del modal serializado en escena y evitar acumulación de multiplicadores al reabrir el diálogo.
- **`:213`, `:219`, `:225`, `:230`**: En `OpenInviteModal(CharacterSO)`, `inviteTitleText`, `inviteBodyText`, `chooseHelperButton` y `notNowButton` aplican escala tipográfica mediante `ApplyScaledSceneText(..., 16, true)` y `EnsureMinLabelFontSize(..., 16)`.
- **`:234-259`**: `EnsureMinLabelFontSize` y `ApplyScaledSceneText` escalan con `UIFontHelper.ScaleFontSize(baseSize, minSize)`, actualizan `resizeTextMaxSize` si está activo `BestFit`, habilitan `VerticalWrapMode.Overflow` para evitar recortes verticales, y registran el texto con `UIFontHelper.RegisterScaledText(text, baseSize, minSize)` para refresco en vivo.

### `Assets/_Projet/Scripts/UI/TableOrderNotesUI.cs`
- **`:207-208`**: `headerTitleText` registrado con `UIFontHelper.RegisterScaledText(headerTitleText, 15, MinFontSize)` y `verticalOverflow = VerticalWrapMode.Overflow`.
- **`:406`**: `btText` (badge de mesa) registrado con `UIFontHelper.RegisterScaledText(btText, MinFontSize, MinFontSize)`.
- **`:447`, `:451`**: `tlText` (título de receta) registrado con `UIFontHelper.RegisterScaledText(tlText, MinFontSize, MinFontSize)` y cambiado de `VerticalWrapMode.Truncate` a `VerticalWrapMode.Overflow` para evitar recorte vertical en Texto Grande.
- **`:467-468`**: `slText` (estado de comanda) registrado con `UIFontHelper.RegisterScaledText(slText, MinFontSize, MinFontSize)` y `verticalOverflow = VerticalWrapMode.Overflow`.

### `Assets/_Projet/Scripts/UI/NarrativeBubbleUI.cs`
- **`:31`, `:34-35`**: Agregados `maxHeight = 2.6f`, `MaxBubbleTextScale = 1.20f` y `MaxWorldFontSize = 36` como tope para que la burbuja en mundo no tape la cocina.
- **`:58-59`, `:71`**: Suscripción/desuscripción segura a `UIFontHelper.OnTextScaleChanged` en `Awake`/`OnDestroy`.
- **`:128`, `:249`**: `CreateBubbleFromCode()` y `DisplayMessage()` asignan `textMesh.fontSize = GetScaledWorldFontSize()`.
- **`:459-460`**: En `AutoSizeBubble()`, la altura de fondo se acota con `clampedHeight = Mathf.Min(Mathf.Max(textHeight, 0.45f), maxHeight)`.
- **`:620-639`**: Agregados `GetScaledWorldFontSize()` (aplica `UIFontHelper.GetTextScale()` con tope `MaxBubbleTextScale` y `MaxWorldFontSize`) y `HandleTextScaleChanged(float)` para actualizar burbujas activas en vivo.

### `Assets/_Projet/Scripts/Core/Editor/FixTextoGrandeRestoEditModeTests.cs` (NUEVO)
- 3 pruebas EditMode (`[Category("VDC_FIX_TEXTO_GRANDE_RESTO")]`):
  1. `HelperIntroDialogUI_SceneModal_AppliesLargeText_RefreshesLive_WithoutCompounding`
  2. `TableOrderNotesUI_AppliesLargeText_RefreshesLive_AndUsesOverflowOnTitle`
  3. `NarrativeBubbleUI_WorldTextMesh_ScalesWithCap_AndClampsHeight`

---

## 2. Verificación

- **Unity EditMode/PlayMode**: `NOT_RUN` (prohibición explícita de ejecutar Unity en esta sesión).
- **Verificación estática**: balance de llaves `{}` (`diff = 0`) y ausencia de `GetInstanceID` verificados en los 4 archivos `.cs` tocados.
