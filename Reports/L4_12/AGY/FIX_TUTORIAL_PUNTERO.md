# FIX — Puntero tutorial paso 0 con huerto bloqueado

## Problema
En `TutorialTargetIndicator.UpdateTargetForStep()` el paso `HarvestFirstCrop` ocultaba el indicador cuando `QuestManager.IsCropsExpansionUnlocked()` era `false` (`TutorialTargetIndicator.cs`, caso de lanzamiento). El jugador no recibía guía hacia la tienda del teléfono, aunque el texto del tutorial sí lo pedía.

## Cambio aplicado (mínimo)
- `Assets/_Projet/Scripts/UI/TutorialTargetIndicator.cs`
  - En paso 0 con huerto bloqueado: ya no hace `Hide()` inmediato; activa `guidingPhone` y refresca objetivo UI.
  - Nuevo `RefreshPhoneTarget()`: si el teléfono está cerrado, apunta a la pestaña `PhoneTab` del HUD (misma mecánica UI que el paso 2 usa para `openCloseButton`: flecha `statusArrow` parentada al botón/rect UI, se oculta la flecha de mundo).
  - Si el teléfono ya está abierto (`PhoneUIController.BlocksWorldInput == true`), intenta apuntar al tile `Tile_Tienda` si es fácil de encontrar; si no existe/no está activo, no apunta.
  - Null-safe en toda la ruta (instancia, activeInHierarchy, tab, tile).
  - Se agregó `internal static FindPhoneShopTileFromTab(RectTransform)` para búsqueda simple y testeable.
  - Ajuste defensivo sin cambio de comportamiento: `RefreshServiceTarget()` re-aplica rotación `180°` al reutilizar `statusArrow` (antes solo se fijaba al crearla), evitando que la reutilización de la flecha UI afecte al paso 2.
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs`
  - Se expuso `public RectTransform PhoneTab => phoneTab;` (accesor mínimo, solo lectura) para que el indicador reutilice la referencia real de la pestaña.

## Test EditMode
- `Assets/_Projet/Scripts/Core/Editor/TutorialTargetIndicatorEditModeTests.cs`
  - `FindPhoneShopTileFromTab_WhenTileExistsAndActive_ReturnsTileTransform`
  - `FindPhoneShopTileFromTab_WhenMissingOrInactive_ReturnsNull`
  - Prueba pequeña, sin escena, sin singletons de juego.

## Verificaciones realizadas
- `grep` confirmó miembros usados: `PhoneUIController.Instance`, `PhoneUIController.BlocksWorldInput`, `PhoneUIController.PhoneTab`, `QuestManager.IsCropsExpansionUnlocked()`, `FindPhoneShopTileFromTab`, `RefreshPhoneTarget`, `PointToUITransform`.
- No se ejecutó Unity (pedido explícito).
- No se tocó arte, escenas, ni otros pasos del tutorial.

## Limitaciones
- No se ejecutaron tests EditMode/Unity en este entorno (no se corrió Unity).
- El puntero al tile `Tienda` solo aparece cuando el teléfono está abierto en una vista donde `Tile_Tienda` está activo (p. ej. Home); en otras vistas no apunta, por diseño pedido.
