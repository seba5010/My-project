# FIX_GRILLA_AYUDANTE — HelperIntroDialogUI (L4-12)

## Alcance
- **Código modificado:** `Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs`
- **Prueba agregada:** `Assets/_Projet/Scripts/Core/Editor/HelperIntroDialogGridScrollTests.cs`
- **Sin tocar:** escenas, arte, personajes, `StreetClothesPlayerSelectionTests.cs`, `SaveData`, fórmulas de precios/tiempos.
- **No ejecuté Unity / tests** (restricción de la tarea). La prueba es EditMode y no llama Unity runtime tests aquí.

## Hallazgo ALTA #1 (confirmado) — Grilla sin ScrollRect/RectMask2D
**Fuente:** `Reports/L4_12/AGY/AUDIT_SELECTOR_ELENCO.md` riesgo 1.

**Verificación en código (real):**
- `HelperIntroDialogUI.PopulateGrid()` (`Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs`) instanciaba tarjetas directamente en `characterGridContainer` (sin `ScrollRect` ni `RectMask2D`).
- `CreateFallbackModal()` solo construye el modal de invitación (silueta/título/cuerpo/aceptar/rechazar) y **no** crea panel/grilla de selección; por tanto no aporta contención de scroll.
- Búsqueda en escena `Assets/_Projet/Scenes/02_Restaurant.unity`: no hay referencia serializada a `HelperIntroDialogUI`/`characterGridContainer` en la escena (la instancia real puede estar cableada fuera de esa escena o depender del flujo runtime). No se tocó ninguna escena.

**Fix aplicado (mínimo, compatible):**
- `LoadAvailableFriends()` ahora llama `EnsureScrollableGrid()` antes de `PopulateGrid()`.
- `EnsureScrollableGrid()`:
  - Si el contenedor ya está bajo un `ScrollRect` con `RectMask2D` (o tiene viewport con máscara), no reestructura.
  - Si hay `ScrollRect` pero falta `RectMask2D` en el viewport, agrega solo la máscara.
  - Si no hay `ScrollRect`, envuelve el contenedor original en un **viewport** con `Image` (raycast), `RectMask2D` y `ScrollRect` vertical (`horizontal=false`, `vertical=true`, `movementType=Clamped`, `scrollSensitivity=30`), manteniendo el **mismo Transform** original como `content` (preserva referencias existentes y no cambia la lógica de selección).
  - Añade `GridLayoutGroup` + `ContentSizeFitter` (vertical PreferredSize) solo si faltan. `cellSize = 100x130` para coincidir con `CharacterCardUI.CreateProceduralCard()` (no cambia tamaño de tarjetas procedurales).
- No se modificó `PopulateGrid()`, ni callbacks de selección, ni la lógica de contratación.
- Cumplimiento R27: contenedor con desplazamiento contenido por `RectMask2D`. R32: los toques sobre la grilla quedan sobre UI (viewport Image raycastTarget=true / botones), por lo que `TouchInputManager` no debe mover cámara.

**Compatibilidad verificada por inspección de código:**
- `FirstHelperEditModeTests.PopulateGrid_*` asigna `characterGridContainer` por reflexión y luego cuenta hijos sobre el mismo Transform. El fix preserva ese Transform como content (se reparenta bajo viewport) y las tarjetas siguen instanciándose como hijos del mismo contenedor; no debería romper esos tests.

## Hallazgo ALTA #2 (confirmado, NO corregido por alcance de archivos)
**Archivo:** `Assets/_Projet/Scripts/NPC/ShopInteriorController.cs` líneas ~1294-1302.
- El código intenta resolver el jugador por `SaveData.selectedPlayerCharacterID` y luego por `Resources.Load("Characters/{id}")`.
- Fallback real: si no lo encuentra, usa `Resources.LoadAll<CharacterSO>("Characters")` y toma `allChars[0]` (orden no garantizado). Riesgo real de protagonista incorrecto.
- **No lo corregí** porque la tarea limita ediciones a los archivos de esta tarea (HelperIntroDialogUI + prueba nueva). Pendiente para un fix acotado en `ShopInteriorController`.

## Otros riesgos del informe (revisión rápida)
- **Media #3 (PrologueController carrusel lineal 41 personajes):** no corregido; es UX, no bug de desborde del mismo tipo y fuera de archivos de tarea.
- **Media #4 (PhoneUIController contactos hardcodeados):** no corregido; fuera de alcance.
- **Media #5 (CropSelectionUI usa `typeof(Mask)` en vez de `RectMask2D`):** confirmado en código (`CropSelectionUI.cs` línea 221 crea `ScrollRect` con `typeof(Mask)`). No corregido por estar fuera de los archivos permitidos; pendiente (R27).
- **Baja #6/#7/#8:** no evaluados para cambio; no requeridos por la tarea.

## Prueba EditMode agregada
`Assets/_Projet/Scripts/Core/Editor/HelperIntroDialogGridScrollTests.cs`
- Categoría: `VDC_L4_12_HELPER_GRID_SCROLL`.
- Crea `HelperIntroDialogUI` con panel/grilla por reflexión (sin depender de Resources).
- Inyecta 40 `CharacterSO` falsos en `availableFriends`.
- Invoca `Awake`, `EnsureScrollableGrid` y `PopulateGrid` por reflexión (EditMode no ejecuta lifecycle automáticamente).
- Usa `LogAssert.ignoreFailingMessages = true` porque `CharacterCardUI` loguea error cuando falta preview en personajes falsos.
- Verifica: contenedor bajo `ScrollRect` vertical, viewport con `RectMask2D`, content = contenedor original, `GridLayoutGroup` + `ContentSizeFitter` vertical `PreferredSize`, y 40 tarjetas `CharacterCardUI` instanciadas.

## Validación sugerida (cuando Claude ejecute Unity)
- Ejecutar EditMode tests categoría `VDC_L4_12_HELPER_GRID_SCROLL`.
- Ejecutar también `VDC_L4_11_HELPER_INTRO` (regresión por el cambio en `LoadAvailableFriends/EnsureScrollableGrid`).
- Smoke manual en móvil/1080x1920: abrir selección de ayudante con ~40 personajes, confirmar scroll vertical, selección de tarjeta y que el toque no mueva cámara (R32).
