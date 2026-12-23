# Fix control táctil móvil — Villa del Chef

- **Fecha:** 2026-12-21
- **Alcance:** corrección de F1 y F2 del informe `Reports/L4_12/AGY/AUDIT_MOVIL.md` (solo código, sin ejecutar Unity).
- **F3:** no tocado (observación).

## Verificación de hallazgos

- **F1 confirmado:** `MobileTouchControlsUI.EnsureInstalled` instalaba los controles como hijo directo del canvas raíz y el root se estiraba a pantalla completa (`Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs:121-129` en la versión auditada), con offsets fijos para joystick (`:171-175`) y botón de acción (`:220-224`). Eso dejaba los controles fuera del `SafeAreaContainer` usado por el HUD.
- **F2 confirmado:** los botones fallback del HUD usaban `sizeDelta` de alto 42 px en ABRIR/CERRAR, PERSONAL y MAESTRÍA (`Assets/_Projet/Scripts/UI/HUDController.cs:606`, `:652`, `:697` en la versión auditada).
- **F3 no tocado:** `PhoneUIController` mantiene su ajuste manual de safe area; no se modificó.

## Cambios aplicados

### F1 — Controles táctiles dentro del área segura
- `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs:91-145`: `EnsureInstalled` ahora resuelve un contenedor seguro (`SafeAreaFitter`) y crea/instala `MobileTouchControlsUI` dentro de ese contenedor cuando existe. Si no existe contenedor seguro, agrega `SafeAreaFitter` al propio root para auto-ajustarse.
- `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs:147-175`: nueva lógica `AttachToSafeArea` para reubicar una instancia ya existente al contenedor seguro, evitar duplicar `SafeAreaFitter` y mantener el root estirado al padre seguro.
- `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs:177-212`: `ResolveSafeAreaParent` prioriza `SafeAreaContainer`/fitters directos del canvas y evita capturar fitters internos de otros overlays; `StretchToParent` mantiene el root full-screen dentro del área segura.
- `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs:382-397`: `ClampJoystickPosition` limita el joystick al rect raíz de los controles (safe area cuando exista), evitando arrastrarlo a zonas inseguras.

**Efecto esperado:** en móvil, el joystick queda abajo-izquierda y el botón de acción abajo-derecha, pero sus offsets se interpretan dentro del área segura (respetando notch/home indicator). En PC siguen ocultos/desactivados porque `EnsureInstalled` retorna `null` y oculta controles cuando `IsMobilePlatform()` es falso (`Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs:99-106`).

### F2 — Altura mínima táctil en botones fallback del HUD
- `Assets/_Projet/Scripts/UI/HUDController.cs:593-607`: fallback `ABRIR/CERRAR` sube de 42 px a 48 px de alto.
- `Assets/_Projet/Scripts/UI/HUDController.cs:639-653`: fallback `PERSONAL` sube de 42 px a 48 px de alto.
- `Assets/_Projet/Scripts/UI/HUDController.cs:684-698`: fallback `MAESTRÍA` sube de 42 px a 48 px de alto.

## Test EditMode agregado

- `Assets/_Projet/Scripts/Core/Editor/MobileSafeAreaAndFallbackHudEditModeTests.cs:1`: prueba pequeña EditMode.
  - Verifica que, en móvil simulado, `EnsureInstalled` instala los controles dentro de `SafeAreaContainer` con `SafeAreaFitter`.
  - Verifica que, sin contenedor seguro, el root recibe `SafeAreaFitter`.
  - Verifica que los 3 botones fallback del HUD (`Btn_OpenCloseRestaurant`, `Btn_StaffMenu`, `Btn_RecipeMastery`) tengan alto `>= 44` px.

## Restricciones respetadas

- No se ejecutó Unity.
- No se envolvió Input clásico en `STANDALONE`.
- No se tocó F3 ni `PhoneUIController`/archivos prohibidos.
- No se cambiaron firmas públicas.
- No se usó git ni se tocaron assets/escenas.
- R28/R36: controles táctiles solo visibles en móvil; en PC ocultos; joystick izquierda / acción derecha; la pestaña del teléfono no se modificó y el dock existente mantiene su reserva.
