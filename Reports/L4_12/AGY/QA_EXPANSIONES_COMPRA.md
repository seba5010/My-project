# QA_EXPANSIONES_COMPRA — Auditoría de Compra de Expansiones Interiores

## 1. Alcance y Reglas Verificadas
Auditoría del flujo completo de compra, desbloqueo y persistencia de las 4 expansiones interiores vendibles del restaurante (`exp_crafting`, `exp_crops`, `exp_terrace`, `exp_market`), sin ejecutar Unity y sin modificar `SaveData.cs`, `SaveManager.cs`, `QuestSO.cs`, precios, fórmulas de economía ni escenas/arte.

Precios verificados en `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs` y en los assets `Assets/_Projet/Resources/Expansions/*.asset`:
- `exp_crafting` (Taller de Molienda & Artesanía): **220.300 CLP** (Nivel 4, 6★)
- `exp_crops` (Huerto Alto del Valle): **300.000 CLP** (Nivel 2, 1★)
- `exp_terrace` (Terraza del Jardín): **359.100 CLP** (Nivel 2, 1★)
- `exp_market` (Plaza del Mercado Gastronómico): **551.600 CLP** (Nivel 5, 12★)

## 2. Resultados de la Auditoría por Criterio

1. **Compra con oro suficiente y protección contra doble toque** — **OK (sin bugs)**
   - `ExpansionManager.UnlockExpansion(ExpansionSO)` valida `CanUnlockExpansion`, debita exactamente `exp.costGold` mediante `EconomyManager.Instance.SpendCoins(exp.costGold)` antes de otorgar XP, aplicar la expansión o emitir eventos, e inserta `exp.expansionID` en `unlockedIDs` mediante `ApplyExpansion(exp, isPurchase: true)`.
   - Un segundo toque o llamada repetida es rechazado inmediatamente por `CanUnlockExpansion` (`unlockedIDs.Contains(exp.expansionID)` devuelve `false`), sin volver a cobrar.
   - `ExpansionUI.OnUnlockClicked()` también ignora clics en el mismo frame de apertura (`Time.frameCount == openedFrame`) y cierra el modal al completarse la compra.

2. **Compra con oro insuficiente** — **OK (sin bugs)**
   - `ExpansionManager.CanUnlockExpansion` rechaza la compra cuando `EconomyManager.Instance.Coins < exp.costGold`, devolviendo el motivo `"Saldo insuficiente..."` sin cobrar ni disparar `OnExpansionUnlocked`.
   - `ExpansionUI.RefreshUI()` deshabilita `unlockButton.interactable` cuando `!coinsMet`, resalta el costo en rojo y muestra el aviso `"🪙 Monedas Insuficientes"` en `unlockButtonText`.

3. **Apertura de puerta interior y vano A* con `GameEvents.OnExpansionUnlocked`** — **OK (sin bugs)**
   - `ExpansionManager.UnlockExpansion` emite `GameEvents.TriggerExpansionUnlocked(exp)`.
   - `RestaurantExpansionRoom.HandleExpansionUnlocked` (y `ExpansionRoomController.HandleExpansionUnlocked`) reciben el evento, llaman a `ApplyLockState(true, notifyCamera: true)`, desactivan `lockedDoorBlocker` y `lockedInteriorOverlay`, activan `openDoorVisual`, `openDoorTrigger` y `unlockedInteriorGroup`, y desbloquean las celdas del vano en `GridManager` (`UnblockDoorwayCell` / `UnblockWall`) para habilitar rutas `GridPathfinding.FindPath`.

4. **Ampliación de límites en `CameraController2D`** — **OK (sin bugs)**
   - `CameraController2D.HandleExpansionUnlocked` escucha `GameEvents.OnExpansionUnlocked` y ejecuta `RefreshInteriorRoomBounds()` cuando `dynamicRoomBounds` está activo, combinando `baseMinBounds`/`baseMaxBounds` con `roomBounds` de cada `RestaurantExpansionRoom` desbloqueado.

5. **Desaparición del cartel `ExpansionSign`** — **OK (sin bugs)**
   - `ExpansionManager.ApplyExpansion(exp, isPurchase: true)` llama a `sign.OnExpansionPurchased()`, que marca `isPurchased = true` (bloqueando `CanInteract`) y ejecuta `DisappearRoutine()` hasta desactivar el `GameObject`.
   - Al recargar o registrar carteles tardíos (`RegisterSign`), si `unlockedIDs.Contains(id)` es verdadero, `sign.gameObject.SetActive(false)` lo oculta de inmediato.

6. **Horno a leña solo con `exp_crops` y electrodomésticos base sin `exp_crafting`** — **OK (sin bugs)**
   - `BuildManager.CanPurchaseFurniture(string id, bool cropsUnlocked)` restringe únicamente `station_horno` y `station_horno_stone` a `exp_crops`.
   - Los electrodomésticos base (`station_juguera`, `station_cafetera`, `station_molino`, `station_microondas`) permanecen comprables y montables sin requerir `exp_crafting`.

7. **Persistencia al guardar y recargar** — **OK (sin bugs)**
   - `ExpansionManager.UnlockExpansion` invoca `SaveManager.Instance.SaveGame()` y `RequestSaveSoon("compra_expansion")`.
   - Al recargar, `ExpansionManager.Start()` -> `SyncWithSaveData()` -> `LoadFromSaveData(CurrentSave)` aplica las expansiones guardadas con `isPurchase: false` (sin cobrar de nuevo ni re-disparar `OnExpansionUnlocked`), sincroniza salas y cámara (`SyncSceneRoomsAndCamera`), oculta los carteles y evita duplicados.

## 3. Correcciones Realizadas
- No se detectaron bugs reales en el código de producción tras la lectura completa de `ExpansionManager.cs`, `ExpansionSign.cs`, `ExpansionUI.cs`, `RestaurantExpansionRoom.cs`, `ExpansionRoomController.cs`, `CameraController2D.cs`, `GridManager.cs` y `BuildManager.cs`. No se realizaron parches innecesarios en producción.

## 4. Pruebas Añadidas y Precompilación
- **Archivo creado**: `Assets/_Projet/Scripts/Core/Editor/ExpansionesCompraEditModeTests.cs`
  - Mock de `SaveManager` con snapshot JSON en memoria.
  - Limpieza de singletons previos con `DestroyImmediate` antes de invocar `Awake()` y `Start()` manualmente, reflexión sobre campos reales (incluyendo `EconomyManager._instance`), y `TearDown` protegido con `try / finally`.
  - Cubre: compra exacta de las 4 expansiones y doble toque sin doble cobro, oro insuficiente con aviso en `ExpansionUI`, apertura de puerta + vano A* + `CameraController2D` + `ExpansionSign`, exclusividad de `station_horno`/`station_horno_stone` con `exp_crops` y libre compra de `station_juguera`/`station_cafetera`/`station_molino`/`station_microondas`, y ciclo guardar/recargar sin recompra ni duplicados.
- **Precompilación**: `python Reports/Dispatch/precompila.py` ejecutado tras los cambios con **0 errores** en todos los ensamblados (`Assembly-CSharp`, `Assembly-CSharp-Editor`, `Jugador-PC`, `Jugador-Android`).
