# Auditoría de control táctil móvil — Villa del Chef

- **Fecha:** 2026-12-21
- **Alcance:** control táctil del restaurante (solo lectura, sin ejecutar Unity).
- **Reglas auditadas:** AGENTS.md R28, R32, R36.
- **Método:** revisión estática de código C# y referencias de escena/setup. No se ejecutó Unity ni pruebas runtime.
- **Restricciones respetadas:** no se modificó ningún otro archivo; no se usó git; no se propuso envolver Input clásico en `STANDALONE`.

## Resumen

- **R28 (joystick/botón de acción solo en móvil y ocultos en PC):** implementado en código, con salvaguardas de ocultación.
- **R32 (toque iniciado sobre UI no mueve cámara):** implementado en `TouchInputManager` con `EventSystem.IsPointerOverGameObject(touchId)` y bandera `touchStartedOnUI`; además `CameraController2D` bloquea pan/zoom por UI/teléfono/foco de texto.
- **R36 (paridad de control):** hay joystick virtual + botón de acción táctil + tap contextual sobre objetos; también existen rutas de teclado/gamepad en `PlayerController`. La cobertura táctil para cocinar/recoger/entregar/cosechar está soportada por tap sobre `IInteractable` y por el botón de acción cercano.
- **Safe area / tamaños táctiles:** hay manejo de safe area en HUD (escena/setup) y en el teléfono (manual por código), pero se detectan huecos demostrables.

## Hallazgos

### F1 — Controles táctiles quedan fuera del `SafeAreaContainer` (no heredan safe area)
- **Severidad:** Media
- **Evidencia:**
  - `Assets/_Projet/Scripts/UI/HUDController.cs:214-215` instala controles en el canvas raíz: `Canvas mainCanvas = GetComponentInParent<Canvas>(); MobileTouchControlsUI.EnsureInstalled(mainCanvas);`.
  - `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs:121-129` crea `MobileTouchControlsUI` como hijo directo del canvas y lo estira a pantalla completa (`anchorMin=(0,0)`, `anchorMax=(1,1)`).
  - `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs:171-175` posiciona el joystick con offset fijo inferior izquierdo (`anchoredPosition = (36,36)`, base 128x128).
  - `Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs:220-224` posiciona el botón de acción con offset fijo inferior derecho (`anchoredPosition = (-46,100)`, 80x80).
  - `Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs:1157-1174` muestra que el HUD sí se crea dentro de `SafeAreaContainer` con `SafeAreaFitter`; los controles táctiles no se insertan en ese contenedor.
  - En contraste, el teléfono sí compensa safe area manualmente: `Assets/_Projet/Scripts/UI/PhoneUIController.cs:464-497` calcula `Screen.safeArea`, escala/posiciona panel y pestaña.
- **Escenario concreto en teléfono:** en un iPhone/Android con gesto inferior (home indicator) o recorte lateral en horizontal, el joystick queda a 36 px del borde inferior y el botón de acción a 46 px del borde derecho; ambos pueden caer dentro de la zona insegura del sistema.
- **Impacto:** toques menos fiables y riesgo de activar el gesto del sistema operativo en lugar del control del juego (mover/cocinar/interactuar).
- **Nota de alcance:** no se pudo demostrar el layout final en runtime, pero la relación padre/hijo y los offsets fijos son demostrables por código.

### F2 — Botones fallback del HUD quedan por debajo de 44 px de alto
- **Severidad:** Baja
- **Evidencia:**
  - `Assets/_Projet/Scripts/UI/HUDController.cs:606` crea botón fallback `ABRIR/CERRAR` con `sizeDelta = (130, 42)`.
  - `Assets/_Projet/Scripts/UI/HUDController.cs:652` crea botón fallback `PERSONAL` con `sizeDelta = (120, 42)`.
  - `Assets/_Projet/Scripts/UI/HUDController.cs:697` crea botón fallback `MAESTRÍA` con `sizeDelta = (120, 42)`.
  - El layout principal sí usa altura 48 px: `Assets/_Projet/Scripts/UI/RestaurantHUDPresentation.cs:161-163,200,211` aplica `LayoutButton(..., 48, ...)`.
- **Escenario concreto en teléfono:** si faltan referencias de UI y se generan estos botones fallback en una pantalla táctil, los tres botones superiores quedan con 42 px de alto, justo bajo la guía habitual de 44 px.
- **Impacto:** mayor probabilidad de toque fallido al abrir/cerrar restaurante, abrir personal o maestría.
- **Condición:** solo se manifiesta en la ruta fallback (`CreateFallback*Button`).

### F3 — El canvas del teléfono no usa `SafeAreaFitter`; depende de ajuste manual propio
- **Severidad:** Baja (observación de cumplimiento parcial)
- **Evidencia:**
  - `Assets/_Projet/Scripts/UI/PhoneUIController.cs:464-497` aplica safe area manualmente (`Screen.safeArea`, offsets derecho/inferior, escala de panel/pestaña).
  - `Assets/_Projet/Scripts/UI/PhoneUIController.cs:508-510` re-aplica al cambiar `Screen.safeArea`/tamaño/escala.
  - No se observó adición de `SafeAreaFitter` al canvas del teléfono en `PhoneUIController.cs`; otros canvases sí lo añaden (`Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs:88`, `Assets/_Projet/Scripts/UI/OrderBoardUI.cs:239-241`, `Assets/_Projet/Scripts/UI/StoryCampaignUI.cs:396-398`, `Assets/_Projet/Scripts/Core/Editor/RestaurantSceneSetupEditor.cs:1164,3785`).
- **Escenario concreto en teléfono:** en dispositivos con notch/isla dinámica, el teléfono depende de su propio código de safe area; si ese flujo no corre para algún caso de layout, no hay `SafeAreaFitter` de respaldo en ese canvas.
- **Impacto:** riesgo acotado de regresión visual/táctil en bordes seguros del teléfono (pestaña/botones cercanos al borde). No se demostró un fallo activo en runtime.

## Comprobaciones sin hallazgo demostrable

- **R28 — solo móvil / oculto en PC:** `MobileTouchControlsUI.IsMobilePlatform()` (`Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs:50-59`) devuelve móvil por `Application.isMobilePlatform/DeviceType.Handheld` fuera de standalone/editor (con simulación en editor). `Awake` desactiva en no-móvil (`:76-80`). `EnsureInstalled` oculta controles instalados y retorna null en no-móvil (`:95-105,145-159`).
- **R32 — no mover cámara si el toque comenzó sobre UI:** `TouchInputManager` usa `EventSystem.current.IsPointerOverGameObject(touchId)` con fallback no-arg (`Assets/_Projet/Scripts/Input/TouchInputManager.cs:77-82`), marca `touchStartedOnUI` en inicio sobre UI y bloquea arrastre/pinch posteriores (New Input System: `:128-136,159-170,176-183,216-224`; Legacy: `:371-375,407,419-439`; `ProcessSingleTouch`: `:414-444`).
- **Pinch zoom / paneo respetan teléfono abierto y UI:** `TouchInputManager` corta input de mundo cuando `PhoneUIController.BlocksWorldInput` es true (`:119-124,359-364`). `CameraController2D` bloquea pan/zoom por `EntradaExteriorBloqueada` (foco de texto o teléfono abierto) y por puntero sobre UI / teléfono abierto en rueda (`:29-30,176-177,216-223,301-312`).
- **Interacción táctil de juego (cocinar/recoger/entregar/cosechar):** tap contextual llama `HandleTap` y resuelve `KitchenActor`/`IInteractable` (`:643-718`), incluyendo `CookingStation.Interact()` (`Assets/_Projet/Scripts/Cooking/CookingStation.cs:236-244`) y `CropPlot.Interact()/Harvest()` (`Assets/_Projet/Scripts/Farming/CropPlot.cs:24-25,144-147,180-182,218-245`); el botón de acción táctil llama `PlayerController.TryInteractWithNearby()` (`Assets/_Projet/Scripts/UI/MobileTouchControlsUI.cs:578-585`, `Assets/_Projet/Scripts/Characters/PlayerController.cs:436-467`).
- **Tamaños táctiles principales verificados >=44 px:** botón acción 80x80 (`MobileTouchControlsUI.cs:224`), joystick 128x128 (`:175`), pestaña teléfono 215x62 (`PhoneUIController.cs:831`), botones nav teléfono 60x60 (`:1124`), botones dock HUD 48 px alto (`RestaurantHUDPresentation.cs:200,211`), botón pausa 104x44 (`PauseMenuUI.cs:192-194`).

## Limitaciones

- Auditoría estática: no se validó en dispositivo real/emulador, ni se comprobó visualmente el solapamiento final con safe area en todas las resoluciones.
- No se evaluaron todos los botones de todos los subpaneles del teléfono (solo puntos de entrada/HUD y controles solicitados).
- No se propusieron fixes que impliquen cambios de comportamiento fuera del informe.
