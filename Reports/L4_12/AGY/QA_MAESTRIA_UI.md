# QA_MAESTRIA_UI — Auditoría de panel MAESTRÍA y aviso de receta bloqueada

Fecha: 2026-12-22  
Ámbito: `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs`, `Assets/_Projet/Scripts/UI/RecipeLockTooltip.cs` (y lectura de `HUDController.cs`, `CookStationUI.cs`, `RecipeMasteryManager.cs`, `GameEvents.cs`).

## 1. Hallazgos verificados (`archivo:linea`)

1. **Sin refresco por eventos al cocinar o servir (solo al abrir)**:
   - `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs:54-67` — No existían suscripciones a `GameEvents.OnRecipeMasteryUpgraded`, `GameEvents.OnCustomerServed`, `GameEvents.OnDishReady` ni `GameEvents.OnLevelUp`, por lo que si el panel permanecía abierto al completarse un plato o servicio, las estrellas, tandas y el estado no se actualizaban.
2. **Propiedad `IsOpen` errónea cuando `panelRoot` es un hijo cerrado bajo un host activo**:
   - `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs:69` — `IsOpen => (panelRoot != null && panelRoot.activeSelf) || gameObject.activeSelf;` devolvía `true` si `panelRoot` estaba cerrado pero el `GameObject` anfitrión seguía activo.
3. **Sin bloqueo de apertura encima del Teléfono o Tutorial**:
   - `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs:262-275` (`Open()`) y `619-626` (`CreateFallbackModal()`) — No validaban `PhoneUIController.Instance.BlocksWorldInput` ni `TutorialUI.Instance` activo antes de abrir.
4. **Cierre `ESC` solo con Legacy Input y `backdrop` sin limpieza explícita de `raycastTarget` al cerrar**:
   - `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs:85-92` — `Update()` solo usaba `Input.GetKeyDown(KeyCode.Escape)` sin `Keyboard.current.escapeKey.wasPressedThisFrame` (`ENABLE_INPUT_SYSTEM`) ni `UIInputFocusGuard.HandleEscapeForTextFocus()`.
   - `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs:277-281` — `Close()` no desactivaba explícitamente `backdrop` ni su `Image.raycastTarget`.
5. **Fallback incompleto de iconos a `Food/InUse` / `IngredientSO`**:
   - `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs:436-445` — `ResolveRecipeIcon()` no consultaba `Resources/Food/InUse/PreparedDishes/{recipeID}` ni `Resources/Ingredients/{recipeID}` cuando `icon` y `finishedDishSprite` venían nulos.
6. **Posible solapamiento y truncado en tarjetas de maestría**:
   - `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs:476-502` — En `CreateRecipeMasteryCard()`, `titleRt` tenía solo `25 px` de alto y `detailRt` usaba `offsetMax.y = +18f` sobre `anchorMax.y = 0.5f`, tocándose con el título si el texto envolvía a 2-3 líneas en tarjetas con nombres largos. Además `RefreshUI()` no reenviaba `closeButton.transform.SetAsLastSibling()`.
7. **Aviso de receta bloqueada (`RecipeLockTooltip`) quedaba pegado al cerrar y usaba 13 pt**:
   - `Assets/_Projet/Scripts/UI/RecipeLockTooltip.cs:27-31` — Faltaba `OnDisable()` para llamar `Hide()`, dejando `TooltipBubble` activo si se cerraba `CookStationUI` antes de `OnPointerExit` o del temporizador de 2.5 s.
   - `Assets/_Projet/Scripts/UI/RecipeLockTooltip.cs:67, 89` — `label.fontSize = 13` estaba bajo el mínimo de `14 pt` (R28) y la burbuja de `166x60` podía truncar el texto al subir a `14 pt`.

## 2. Criterios verificados sin bug (ya conformes en código)

- **Iconos sin cuadros blancos**: `RecipeMasteryUI.cs:472, 567` ya aplican `img.enabled = img.sprite != null;`.
- **Scroll con `RectMask2D`**: `RecipeMasteryUI.cs:234-240, 795` ya aseguran `RectMask2D` en el viewport del `ScrollRect`.
- **Escalado responsivo en 2400x1080, 1280x720 y PC**: `RecipeMasteryUI.cs:147-196` (`AdaptToScreen`) adapta `720x520` al área segura lógica sin recalcular `RefreshUI()` por frame.

## 3. Correcciones aplicadas

- `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs`:
  - Suscripción en `Awake()`/`OnDestroy()` a `GameEvents.OnRecipeMasteryUpgraded`, `OnCustomerServed`, `OnDishReady` y `OnLevelUp` para refrescar solo cuando `IsOpen` es verdadero, sin recrear la lista cada frame.
  - Corregido `IsOpen` (`panelRoot != null ? panelRoot.activeSelf : gameObject.activeSelf`).
  - Agregado `IsBlockedByPhoneOrTutorial()` en `Open()` y `CreateFallbackModal()`.
  - Agregado soporte `ENABLE_INPUT_SYSTEM` + `UIInputFocusGuard.HandleEscapeForTextFocus()` en `Update()`, `SetBackdropActive(false)` en `Close()` y `OnDisable()`, y enlace de botón en `backdrop` dentro de `EnsureLayoutIntegrity()`.
  - Ampliado `ResolveRecipeIcon()` con fallback a `Resources/Food/InUse/PreparedDishes/` y `Resources/Ingredients/{recipeID}`.
  - Ajustada altura de tarjeta (`114 px` / `100 px`) y anclajes sin solapamiento entre `Title` (`16 pt`) y `Detail` (`14 pt`), más `closeButton.transform.SetAsLastSibling()` al final de `RefreshUI()`.
- `Assets/_Projet/Scripts/UI/RecipeLockTooltip.cs`:
  - Agregado `OnDisable()` -> `Hide()` para evitar que el tooltip quede pegado al cerrar el panel de cocina.
  - Subido `label.fontSize` a `UIFontHelper.ScaleFontSize(14, 14)` y ampliado `TooltipBubble` a `210x76`.
- `Assets/_Projet/Scripts/Core/Editor/QaMaestriaUiEditModeTests.cs`:
  - Creada suite EditMode (`[Category("VDC_QA_MAESTRIA_UI")]`) con 6 pruebas cubriendo iconos sin cuadros blancos y fallbacks, `2400x1080`/`1280x720`/`1920x1080`, `>= 14 pt`, `RectMask2D`, no solapamiento, `SetAsLastSibling`, limpieza de `backdrop` al cerrar, bloqueo sobre tutorial, suscripción a eventos sin recrear cada frame y ocultación de `RecipeLockTooltip` en `OnDisable()`.

## 4. Verificación

- Unity EditMode/PlayMode: `NOT_RUN` (prohibición explícita de ejecutar Unity).
- Verificación estática de balance de llaves en los archivos C# modificados y creados: ejecutada tras la última edición.
