# QA_DIALOGOS_FLOTANTES — Informe de Auditoría

- **Fecha**: 2026-12-22
- **Alcance revisado**:
  - `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs` (solo presentación; lógica de contratación intacta)
  - `Assets/_Projet/Scripts/UI/NPCConversationDialogueUI.cs`
  - `Assets/_Projet/Scripts/UI/FloatingText.cs`
  - `Assets/_Projet/Scripts/UI/FloatingTextManager.cs`
- **Resoluciones objetivo**: Móvil apaisado (`2400x1080` y `1280x720`) y PC (`UICanvasHelper` `1920x1080`, `matchWidthOrHeight = 0.5f`).

---

## Hallazgos y Correcciones (`archivo:línea`)

### 1. `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs`
1. **Tipografía mínima en 14 pt en lugar de 16 pt** (`HelperIntroDialogUI.cs:175-195`, `607-686`):
   - `OpenInviteModal` y `EnsureMinLabelFontSize` imponían piso `14` en título, cuerpo y botones; `CreateFallbackModal` fijaba `resizeTextMinSize = 14`.
   - **Corrección**: Elevado el mínimo a `16` pt en `OpenInviteModal`, `EnsureMinLabelFontSize` y `CreateFallbackModal`, con `horizontalOverflow = HorizontalWrapMode.Wrap` en `inviteBodyText`.
2. **Botones de fallback de 50 px de alto** (`HelperIntroDialogUI.cs:642-674`):
   - **Corrección**: Ampliados `AcceptBtn` y `RejectBtn` a `200x56` para mejor objetivo táctil en móvil.
3. **Retrato de vista previa sin desactivar `Image` cuando `sprite == null`** (`HelperIntroDialogUI.cs:405`, `470-482`):
   - `LoadAvailableFriends` y `UpdatePreview` dejaban `previewImage.sprite = null` con `enabled = true`, pudiendo renderizar un cuadro blanco (R27).
   - **Corrección**: Se fuerza `previewImage.enabled = previewImage.sprite != null` (y `false` cuando es `null`).
4. **Sin cierre por `ESC` ni botón `B` de gamepad** (`HelperIntroDialogUI.cs:88-115`):
   - No existía `Update()` para escuchar `Escape` o `UIInputFocusGuard.IsGamepadBackPressed()`.
   - **Corrección**: Añadido `Update()` con guarda de `openedFrame`, `PauseMenuUI.IsPaused` y `UIInputFocusGuard.IsTextInputFocused` que vuelve desde `selectionPanel` a `invitePanel` o cierra rechazando la oferta transitoria, y uso unificado de `HideTransient()` al aceptar/rechazar.

### 2. `Assets/_Projet/Scripts/UI/NPCConversationDialogueUI.cs`
1. **Tipografía de rol y botones en 14 pt y caja apretada** (`NPCConversationDialogueUI.cs:115-252`):
   - `roleText` (`14` pt) y `CreateButton` (`14` pt) estaban por debajo de `16` pt. La caja `dialogueBox` (`880x200`) dejaba solo `74` px de alto para `dialogueText`, arriesgando recorte en misiones largas o con Texto Grande.
   - **Corrección**: Elevado `roleText` y etiquetas de botones a `16` pt; ampliada `dialogueBox` a `880x244`, `nameRt`/`roleRt` a `640` px de ancho, `dialogueText` con `offsetMin=(160,66)`, `offsetMax=(-28,-80)`, `Wrap` y `BestFit` con mínimo `16` pt.
2. **Botones pequeños para toque móvil** (`NPCConversationDialogueUI.cs:211-229`):
   - `CloseBtn` medía `36x36` y `AcceptQuestBtn`/`OpenShopBtn` `42` px de alto.
   - **Corrección**: Ampliados `CloseBtn` a `50x50` (con `SetAsLastSibling()`), `AcceptQuestBtn` a `210x50` y `OpenShopBtn` a `190x50`.
3. **Retrato sin `enabled = false` inicial** (`NPCConversationDialogueUI.cs:172`):
   - **Corrección**: Inicializado `portraitImage.enabled = portraitImage.sprite != null` en `EnsureLayout()`.
4. **Avance sin antirrebote y sin toque directo en `DialogueBox`** (`NPCConversationDialogueUI.cs:115`, `410-424`):
   - Un doble evento en el mismo frame o toque inmediato podía completar el texto y cerrar el diálogo de un solo golpe; además tocar sobre `DialogueBox` no avanzaba.
   - **Corrección**: Añadido `Button` sin transición en `DialogueBox` y guarda de `openedFrame`, `lastAdvanceFrame` y `0.12s` (`Time.unscaledTime`) en `OnBackdropClicked()`.
5. **Sin cierre por `ESC` ni botón `B` de gamepad** (`NPCConversationDialogueUI.cs:54`):
   - `HUDController.HandleGamepadModalInput` no gestiona `NPCConversationDialogueUI`.
   - **Corrección**: Añadido `Update()` con cierre por `Escape` (legacy + Input System) y `UIInputFocusGuard.IsGamepadBackPressed()`.

### 3. `Assets/_Projet/Scripts/UI/FloatingText.cs` y `FloatingTextManager.cs`
1. **Textos congelados al pausar y vivos tras cambiar de escena** (`FloatingText.cs:48`, `FloatingTextManager.cs:20-55`):
   - `FloatingText.Update` usaba `Time.deltaTime` (se congelaba con `Time.timeScale == 0`), y `FloatingTextManager` (`DontDestroyOnLoad`) no escuchaba `SceneManager.sceneLoaded` ni limpiaba al pausar.
   - **Corrección**: `FloatingText.Update` usa `Time.unscaledDeltaTime`; `FloatingTextManager` suscribe a `SceneManager.sceneLoaded` y detecta pausa en `Update()` para ejecutar `ClearAllActive()`. Duración acotada a `[0.4, 1.2]` s.
2. **Sin pool de respaldo si `ObjectPoolManager.Instance == null`** (`FloatingTextManager.cs:90-108`, `FloatingText.cs:43`):
   - Si `ObjectPoolManager` aún no existía, `Show` instanciaba sin límite y `FloatingText` destruía con `Destroy`.
   - **Corrección**: Añadido `localPool` en `FloatingTextManager` con `ReturnToLocalPool` y tope `MaxActiveTexts = 16`.
3. **Solapamiento ilegible de textos simultáneos** (`FloatingTextManager.cs:76-119`):
   - Varias llamadas en la misma posición (`ShowGold` + `ShowXP` + `ShowReputation`) se dibujaban exactamente encima.
   - **Corrección**: Añadido `ResolveNonOverlappingPosition` con desplazamiento vertical progresivo (`+0.48` u) cuando hay textos activos dentro de `1.6` u horizontal y `0.45` u vertical.

---

## Pruebas EditMode Añadidas
- `Assets/_Projet/Scripts/Core/Editor/QaDialogosFlotantesEditModeTests.cs` (`[Category("VDC_QA_DIALOGOS_FLOTANTES")]`): 5 pruebas cubriendo tipografía `>= 16` pt, retratos sin cuadro blanco, botones táctiles `>= 48` px, cierre sin `raycastTarget` activos, antirrebote de avance en diálogos, reciclaje en pool y apilamiento sin solapamiento en textos flotantes.
- **Estado de ejecución**: `NOT_RUN` (prohibición de ejecutar Unity en esta sesión).
