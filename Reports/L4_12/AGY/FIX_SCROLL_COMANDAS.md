# FIX_SCROLL_COMANDAS — Scroll táctil en áreas vacías de la Pizarra de Comandas

- **Fecha**: 2026-12-23
- **Alcance**: fix mínimo en `OrderBoardInitializer.CreateScrollView` + prueba EditMode.
- **Restricciones respetadas**: no Unity, no git, no arte/escenas/QuestSO/SaveData, no cambios de fórmulas/precios/tiempos. No se tocaron `Table.cs`, `WorkerController`, `KitchenActor`, `DayStatsTracker`, `CustomerManager`, `CharacterSO` ni `SaveData`.

## Hallazgo (verificado en código)

- `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs` (ruta programática de la pizarra): `ScrollView` y `Viewport` creaban `Image` transparente con `raycastTarget = false`.
- El `ScrollRect` vive en el `ScrollView` y usa ese `Viewport`; sin un `Graphic` raycastable, el drag no se recibe en zonas vacías del viewport (solo sobre hijos que ya tengan graphic raycastable, como las cards).
- Esto coincidía con el pendiente registrado en `Reports/L4_12/AGY/REV_CRUZADO_COMANDAS.md`.

## Cambio aplicado (mínimo)

- Archivo: `Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs`
- En `CreateScrollView(...)`: `viewportImage.raycastTarget = true` (color sigue `Color.clear`). Se agregó comentario puntual.
- No se cambió firma de método ni se tocaron otros sistemas.

## Compatibilidad con AGENTS 4.6.1 / UX

- **Tablero oculto no bloquea HUD/mundo**: no se modificó el comportamiento de ocultación. `panelRoot/backdropRoot` siguen desactivados por defecto y `OrderBoardUI` sigue desactivando raycaster/canvas group al cerrar (`Close()`/`Awake()`/`HandleSceneLoaded()`), por lo que el `raycastTarget` del viewport solo aplica cuando la pizarra está abierta.
- **Botón de cierre sigue encima**: no se tocó. `OrderBoardInitializer.CreateHeader()` mantiene `closeBtn.transform.SetAsLastSibling()` y `OrderBoardUI` también lo reeleva en `SetupCloseButton()`/`Open()`.
- **Botones de cada pedido siguen recibiendo clics**: la tarjeta (`ViewTableButton` con `Image`+`Button`, raycastable) es hija del `Content`; en uGUI los hijos se renderizan/raycastean por encima del `Image` del viewport padre, por lo que el botón queda encima del receptor de drag del viewport. Confirmación estructural en la prueba; se recomienda smoke manual táctil en dispositivo.

## Prueba EditMode agregada

- Archivo: `Assets/_Projet/Scripts/Core/Editor/OrderBoardQaEditModeTests.cs`
- Test: `T6_ScrollViewport_ReceivesRaycasts_ForEmptyAreaDrag_WithoutBlockingOrderButtons` (`Category("QA_TABLERO_COMANDAS")`).
- Verifica por reflexión de `OrderBoardInitializer.CreateScrollView`:
  - `ScrollRect` vertical presente.
  - `Viewport` con `Image` transparente y `raycastTarget == true` (recibe drag en áreas vacías).
  - `RectMask2D` conservado.
  - `viewport/content` cableados al `ScrollRect`.
  - Un `Button` hijo del `Content` permanece interactuable y con `raycastTarget` activo (no bloqueado por el viewport).
  - Con tablero cerrado (`OrderBoardUI.Close()`), canvas raycaster y roots quedan desactivados (no bloquea HUD/mundo).

## Pendiente (no tocado por alcance)

- `Assets/_Projet/Scripts/Core/Editor/CreateOrderBoardPrefabs.cs` tiene el mismo patrón en su `CreateScrollView` privado (`viewportImage.raycastTarget = false`). No lo modifiqué porque la tarea indicó explícitamente `OrderBoardInitializer.CreateScrollView`; queda pendiente aplicar el mismo ajuste mínimo si ese prefab-editor se usa para regenerar prefabs.

## Verificación

- No se ejecutó Unity/EditMode (directiva del usuario). Recomendado: correr `QA_TABLERO_COMANDAS` en Test Runner y smoke manual móvil/PC: abrir pizarra con 4+ comandas, arrastrar en espacio vacío entre tarjetas, tocar "Ver mesa" en una tarjeta, cerrar con ✕ y confirmar que HUD/mundo reciben clics con la pizarra oculta.
