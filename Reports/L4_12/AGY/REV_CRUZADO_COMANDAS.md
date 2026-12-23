# REV_CRUZADO_COMANDAS — Revisión cruzada de QA_TABLERO_COMANDAS

- **Fecha**: 2026-12-23
- **Alcance revisado**: `Reports/L4_12/AGY/QA_TABLERO_COMANDAS.md` y cambios en `OrderBoardUI.cs`, `OrderCardUI.cs`, `OrderBoardQaEditModeTests.cs` (revisión por lectura; sin ejecución de Unity por directiva).
- **Contexto leído (solo lectura)**: `OrderBoardService.cs`, `OrderBoardInitializer.cs`, `TableOrderNotesUI.cs`, `OrderBoardServiceEditModeTests.cs`.
- **Restricciones respetadas**: no Unity, no git destructivo/commit/push, no arte/escenas/QuestSO/SaveData, no cambios de fórmulas. No se tocaron `Table.cs`, `CustomerController`, `CustomerManager`, `WorkerManager`, `CharacterSO`, `DeliveryCounter`, `CookingStation`, `PhoneUIController`, `QuestManager`.

## Hallazgos

### 1) Bug real corregido — pedidos invisibles en ruta programática
- **Síntoma**: las comandas podían existir en `OrderBoardService` pero no verse en la pizarra.
- **Causa**: `OrderBoardUI.CreateOrderCard()` instanciaba `orderCardPrefab` y nunca activaba la instancia. El prefab programático se crea inactivo (`OrderBoardInitializer.CreateProgrammaticOrderCardPrefab()` hace `cardGO.SetActive(false)`), y `Instantiate` preserva ese estado.
- **Impacto**: en la ruta real sin prefab en `Resources/UI/` (no hay prefab `OrderBoard`/`OrderCard` en Resources), las tarjetas quedaban inactivas.
- **Fix mínimo aplicado**: activar la instancia al crearla (`if (!cardGO.activeSelf) cardGO.SetActive(true);`) en `Assets/_Projet/Scripts/UI/OrderBoardUI.cs`.
- **Prueba**: se reforzó `T1/T4/T5` para exigir `gameObject.activeSelf == true`.

### 2) Pruebas que no probaban el caso real — corregidas
- **Problema A (visibilidad)**: `T1/T4/T5` usaban `GetComponentsInChildren<OrderCardUI>(true)`, que incluye objetos inactivos; pasaban aunque las tarjetas estuvieran ocultas.
- **Problema B (refresco en EditMode)**: `T1` abría la pizarra antes de disparar eventos y luego esperaba ver cards; `T5` cambiaba sprite y esperaba refresco. La pizarra se suscribe en `Start()`/`SubscribeToService()`, que no corre en esta prueba EditMode. El servicio sí actualizaba datos, pero la UI no se reconstruía automáticamente.
- **Fix mínimo aplicado**: se agregó `RefreshBoard()` (Close/Open, API pública) en `OrderBoardQaEditModeTests` y se usó tras mutaciones; además se añadieron asserts de visibilidad.
- **Archivo**: `Assets/_Projet/Scripts/Core/Editor/OrderBoardQaEditModeTests.cs`.

### 3) Cambio de Antigravity revisado — barra de paciencia (`OrderCardUI`)
- `fillRect.anchoredPosition = Vector2.zero;` en modo no-`Filled` es correcto y consistente con R28.3 y con el anclaje ya aplicado. Evita desbordes por offset previo. No vi regresión.

### 4) Cambio de Antigravity revisado — `ApplySafeArea()` en `Open()` (`OrderBoardUI`)
- Mover `ApplySafeArea()` después de activar `backdropRoot` es plausible: el tamaño se calcula desde el `parentRect` del panel; con el padre activo se reduce el fallback a `Screen.safeArea`. No vi regresión. El panel interno sigue activándose después y `sizeDelta` se asigna igual.

### 5) Clics y contención
- **Oculto/no bloquea**: `Awake`/`Close`/`HandleSceneLoaded` dejan `panelRoot` y `backdropRoot` inactivos, `blocksRaycasts=false`, `interactable=false`, `alpha=0` y deshabilitan `GraphicRaycaster`. `T3` cubre este estado.
- **Abierto**: activa backdrop/panel, habilita raycaster y blocksRaycasts; comportamiento modal esperado.
- **RectMask2D**: `OrderBoardInitializer.CreateScrollView()` agrega `RectMask2D` al viewport y `OrderBoardUI.EnsureScrollMasks()` lo garantiza también para workers. `T4` lo verifica.

## Pendiente (no corregido)
- **Scroll en áreas vacías (a validar en móvil)**: en `OrderBoardInitializer.CreateScrollView()` el `Image` del ScrollView y del Viewport tienen `raycastTarget = false` y color transparente. El `ScrollRect` puede no recibir drag en zonas vacías si no hay un Graphic raycastable detrás; sobre las cards sí hay graphics. No lo cambié porque no fue archivo modificado por Antigravity y la tarea pide corrección mínima de bugs reales confirmados; queda como pendiente de validación. Fix mínimo sugerido si se confirma en dispositivo: `viewportImage.raycastTarget = true;` manteniendo color clear.

## Verificación
- No se ejecutó Unity/EditMode (directiva del usuario). Pruebas tocadas: `OrderBoardQaEditModeTests` (`QA_TABLERO_COMANDAS`). Se recomienda correr esa categoría en Test Runner y una smoke manual móvil/PC abriendo la pizarra con 4+ comandas.
