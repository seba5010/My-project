# FIX_EXPANSIONES - Corrección de hallazgos de Expansiones del Restaurante

**Fecha**: 2026-12-18
**Agente**: opencode (PROGRAMAR con cuidado)
**Informe de origen**: `Reports/L4_12/AGY/QA_EXPANSIONES.md`
**Alcance**: `RestaurantExpansionRoom`, `ExpansionSign`, `CameraController2D.dynamicRoomBounds`, `GameEvents.OnExpansionUnlocked`, `ExpansionManager`, `ExpansionUI`, `RestaurantFacadeStage`
**Unity**: NO ejecutado (sin batchmode ni playtest). Las pruebas quedan para que el propietario las corra.

---

## 1. Resumen ejecutivo

- **0 hallazgos BLOQUEANTES y 0 GRAVE confirmados.** Coincido con la conclusión del informe QA en ese punto.
- De las 9 SOSPECHAS del informe: **7 se descartan por evidencia en código/escena**, **1 es comportamiento por diseño**, **1 queda parcialmente sin verificar** (auditoría de GUIDs de arte dentro de la escena).
- Durante la verificación aparecieron **3 defectos menores reales** (no listados como GRAVE/MENOR en el informe original) que sí corregí, todos pequeños y acotados:
  1. `ExpansionUI` aplicaba el gate de requisitos **antes** de `SetupButton`, que vuelve a poner `interactable = true` → el botón de compra nunca respetaba nivel/monedas/maestría.
  2. `ExpansionSign` y `ExpansionUI` no respetaban `ExpansionCatalogGate` (el cartel/UI ofrecía comprar `exp_kitchen`, que `ExpansionManager` rechaza).
  3. `RestaurantFacadeStage` calculaba la etapa con el `SaveData` aún sin sincronizar justo en el evento de compra → la fachada quedaba un paso atrás.
- Se agregaron **8 pruebas EditMode** en `Assets/_Projet/Scripts/Core/Editor/ExpansionesEditModeTests.cs`.

---

## 2. Verificación de cada hallazgo del informe QA

Leyenda: **FALSO** = la sospecha no se confirma; **POR DISEÑO** = comportamiento intencional; **PARCIAL** = no verificable sin Unity/auditoría más profunda.

| Hallazgo | Veredicto | Evidencia verificada |
|---|---|---|
| 2.1 #7 - `CropPlot` del Huerto vinculados dentro del edificio bloqueado | **FALSO** | `PlazaCompositionBuilder.SceneSplitR1.cs:114-122` define 6 posiciones 3x2 dentro de `HuertoZoneBounds`; `:690-712` las ordena. `RestaurantSceneSetupEditor.cs:2540-2546` agrega los renderers de cada `CropPlot` a `hiddenWhileLocked` del Huerto. Ya lo cubren `CharacterAndRestaurantVisualRegressionTests.cs:407-416` y `SceneSplitR1EditModeTests.cs:504-521`. |
| 2.1 #8 - `dedicatedSignSprite` sin asignar en los 4 carteles | **FALSO en la escena actual** | `02_Restaurant.unity:3633, 6629, 12034, 22388` tienen `dedicatedSignSprite` serializado. En runtime `RestaurantBootstrap.cs:2506-2530` también lo asigna. *Observación*: `RestaurantSceneSetupEditor.SpawnEditorExpansionSigns` (`:2848-2868`) sólo pone `sign_wood` al renderer; no lo toqué porque la escena ya está correcta y regenerarla no corresponde a esta tarea. |
| 2.2 #4 - el cartel desaparece tras comprar | **POR DISEÑO** | `ExpansionSign.cs:114` desactiva el cartel de compra; `ExpansionManager.cs:164-174` (y `:80-83` al registrarse) también oculta carteles de expansiones ya desbloqueadas al cargar. Es un cartel de compra, no un indicador permanente. No se tocó. |
| 2.3 #2 - cámara más chica mientras la habitación está sellada | **POR DISEÑO** | `CameraController2D.cs:387-409` acota la cámara al área jugable; una habitación sellada no se transita. |
| 2.3 #4 - la cámara no se refresca tras la primera compra | **FALSO** | Cadena verificada: `ExpansionManager.cs:159-161` registra el ID **antes** de `:209 GameEvents.TriggerExpansionUnlocked`; `CameraController2D.cs:116-122` y `RestaurantExpansionRoom.cs:110-113` llaman a `RefreshInteriorRoomBounds()`. Además la sala lo refresca en `Start()` (`RestaurantExpansionRoom.cs:59-63`). Cubierto por nueva prueba `Camera_RefreshInteriorRoomBounds_ExpandsOnlyForUnlockedRooms`. |
| 2.3 #5 - `roomBounds` insuficientes | **FALSO** | Constantes `SceneSplitR1.cs:69-72` y valores serializados coinciden con la escena: Huerto `(-16,-5.5,7,10)` (`02_Restaurant.unity:22187-22190`), Terraza `(-9,6,7,5.5)` (`:6935-6938`), Taller `(9,-2,6.5,6.5)` (`:20339-20342`), Mercado `(9,-11.5,6.5,9)` (`:23516-23519`). Base cámara `(-9,-12)..(9,6)` (`CameraController2D.cs:60-61`): las 4 se extienden fuera. |
| 2.4 #4 - doble disparo / estado revertido de `OnExpansionUnlocked` | **FALSO** | Único call site de `TriggerExpansionUnlocked`: `ExpansionManager.cs:209`. `LoadFromSaveData` (`:228-245`) NO dispara el evento. Nueva prueba: `ExpansionManager_LoadFromSaveData_DoesNotTriggerPurchaseEvent` y `ExpansionManager_UnlockExpansion_TriggersOnExpansionUnlockedExactlyOnce`. |
| 3 #4 - sprites de expansión con dependencias de `05_Vicuna` | **PARCIAL** | El generador de habitaciones carga exclusivamente rutas `Assets/_Projet/Art/...` (`SceneSplitR1.cs:727-760`); no hay referencias a la escena de la ciudad. No se auditó GUID por GUID de toda la escena: no lo puedo cerrar sin Unity. |
| 3 #5 - `TryGetCityBounds` falla en `02_Restaurant` | **FALSO** | `CameraController2D.cs:32-46`: si `WorldBounds_Vicuna2026` no existe, `raiz == null` → `return false` (línea 36). No lanza excepción. No es probable en EditMode porque el método es `internal` y no hay `InternalsVisibleTo` en el proyecto (grep sin resultados). |
| Flujo 4→5 - IDs de `ExpansionSO` vs `expansionID` de cada sala | **FALSO** | Coinciden: `exp_crops` (`02_Restaurant.unity:22184`), `exp_terrace` (`:6932`), `exp_crafting` (`:20336`), `exp_market` (`:23513`), y los `.asset` en `Resources/Expansions/`. La comparación además es `OrdinalIgnoreCase` (`RestaurantExpansionRoom.cs:81`). |

---

## 3. Correcciones aplicadas (archivo:línea)

### 3.1 `ExpansionUI` no respetaba los requisitos ni la compuerta de catálogo (MENOR)
**Archivo**: `Assets/_Projet/Scripts/UI/ExpansionUI.cs:209-223` (+ `using VillaDelChef.Building;` en `:3`)

- **Defecto**: `RefreshUI` hacía `unlockButton.interactable = canUnlock;` y luego llamaba a `UIFontHelper.SetupButton(...)`, que en `UIFontHelper.cs:196` ejecuta `button.interactable = true;` incondicionalmente. Resultado: el botón de compra quedaba siempre habilitado, aunque faltara nivel, monedas, estrellas o la expansión no estuviera a la venta.
- **Cambio**: `SetupButton` se ejecuta primero y el gate se aplica después (`:214-215`). Se agregó `sellable` (`:209-210`) y el texto `"🔒 Próximamente"` para expansiones no vendibles (`:220-223`).
- **Prueba**: `ExpansionUI_UnlockButton_RespectsRequirementsAndCatalogGate`.

### 3.2 `ExpansionSign` no respetaba la compuerta única de venta (MENOR)
**Archivo**: `Assets/_Projet/Scripts/Building/ExpansionSign.cs:55-70` (gate en `:63`)

- **Defecto**: un cartel de `exp_kitchen` (si se regenera la escena con `RestaurantSceneSetupEditor`, que no filtra) podía abrir la UI de compra de una expansión que `ExpansionManager.CanUnlockExpansion` rechaza siempre (`ExpansionManager.cs:109-113`).
- **Cambio**: `CanInteract` devuelve `false` si `ExpansionCatalogGate.IsSellable(expansionData.expansionID)` es falso. Se conserva el resto de la lógica (ya comprada → `false`).
- **Prueba**: `ExpansionSign_CanInteract_RespectsUnlockedStateAndCatalogGate`.

### 3.3 `RestaurantFacadeStage` usaba un recuento de expansiones desfasado (MENOR)
**Archivo**: `Assets/_Projet/Scripts/Restaurant/RestaurantFacadeStage.cs:65-95`

- **Defecto**: `GetUnlockedExpansionCount()` prefería `SaveManager.CurrentSave.unlockedExpansions`, pero ese listado sólo se sincroniza al guardar (`SaveManager.cs:954-957` → `ExpansionManager.PopulateSaveData`). `ExpansionManager.UnlockExpansion` dispara `OnExpansionUnlocked` (`:209`) **antes** de `SaveGame()` (`:215`), así que el handler de la fachada leía el recuento viejo y no avanzaba de etapa.
- **Cambio**: se calculan `saveCount` y `runtimeCount` y se devuelve `Mathf.Max(...)`. Las expansiones nunca se revierten, por lo que el máximo es siempre el recuento real.
- **Prueba**: `Facade_UnlockedExpansionCount_UsesLiveRuntimeStateOverStaleSave`.

---

## 4. Pruebas EditMode agregadas

**Archivo**: `Assets/_Projet/Scripts/Core/Editor/ExpansionesEditModeTests.cs` (categoría `VDC_EXPANSIONES`)

| Prueba | Cubre |
|---|---|
| `Room_ApplyLockState_TogglesSealedBlockerDoorTriggerAndInterior` | 2.1 #1, #2, #4, #6 |
| `Room_Start_ResolvesPurchaseFromSaveDataWhenExpansionManagerIsAbsent` | 2.1 #5 (fallback de persistencia) |
| `Camera_RefreshInteriorRoomBounds_ExpandsOnlyForUnlockedRooms` | 2.3 #2, #4, #5 |
| `ExpansionManager_UnlockExpansion_TriggersOnExpansionUnlockedExactlyOnce` | 2.4 #4 (compra) |
| `ExpansionManager_LoadFromSaveData_DoesNotTriggerPurchaseEvent` | 2.4 #4 (carga) |
| `ExpansionSign_CanInteract_RespectsUnlockedStateAndCatalogGate` | 2.2 #1 + corrección 3.2 |
| `ExpansionUI_UnlockButton_RespectsRequirementsAndCatalogGate` | corrección 3.1 |
| `Facade_UnlockedExpansionCount_UsesLiveRuntimeStateOverStaleSave` | corrección 3.3 |

Las pruebas aíslan singletons (`ExpansionManager`, `GridManager`, `CameraController2D`, `SaveManager`) en `SetUp`/`TearDown` y usan un `MockSaveManager` polimórfico (R19), igual que `ExpKitchenEditModeTests`.

---

## 5. Lo que se dejó SIN tocar

- **Horno a leña**: no se tocó (se moverá a la expansión Huerto en otra tarea).
- **Archivos prohibidos**: no se editó `ChileEconomyPrices.cs`, `TutorialManager.cs`, `LevelUpModalUI.cs`, `QuestManager.cs`, `EconomyManager.cs`, `BuildManager.cs`, `KitchenModuleJoin.cs`, `KitchenFurniturePresentation.cs`, `KitchenRunContinuity.cs`, `KitchenLayoutPlan.cs`, `SaveManager.cs`, `SaveData*.cs`, `CookStationUI.cs`, `PhoneUIController*.cs`, `RecipeManager.cs`.
- **Escenas, arte, `.meta`, git**: no se modificaron `02_Restaurant.unity`/`05_Vicuna.unity`, ningún sprite, ningún `.meta`; no se ejecutó git, no se borraron ni movieron archivos.
- `RestaurantExpansionRoom.cs`, `ExpansionManager.cs`, `CameraController2D.cs` y `GameEvents.cs` quedaron intactos: no se encontró defecto que justificara cambiarlos.

## 6. Observaciones no corregidas (fuera de un arreglo seguro)

1. **`lockedInteriorOverlay` nunca se ve mientras la sala está bloqueada**: el GO se activa (`RestaurantExpansionRoom.cs:104-105`), pero su `SpriteRenderer` está dentro de `hiddenWhileLocked` en la escena (`02_Restaurant.unity:22199`, `:6947`) y `ApplyLockState` lo deshabilita (`:92-93`). Corregirlo exige decidir si el diseño quiere la sala sellada visible o totalmente oculta, y el contrato actual está fijado por `CharacterAndRestaurantVisualRegressionTests.cs:417`. No se tocó.
2. **`ExpansionSO.gridBounds` desalineados con las habitaciones interiores**: `exp_crops` coincide con el Huerto en coordenadas de grilla (origen `(-16,-12)`, `GridManager.cs:47`), pero `exp_terrace` (`x0..6, y7..16`) cae sobre el área del Huerto y no sobre la Terraza `(-9..-2, 6..11.5)`. Es dato de diseño de `ExpansionSO` y afecta `LockZoneArea`/`UnlockZoneArea` (`ExpansionManager.cs:55-67, 146-157`); requiere decisión del propietario y playtest. No se tocó.
3. **`TryGetCityBounds` es `internal`** (`CameraController2D.cs:32`) y no hay `InternalsVisibleTo`: no se puede cubrir directamente en EditMode sin tocar asmdefs.
4. **Auditoría de dependencias de arte de la escena**: no se hizo GUID por GUID; requiere Unity abierto.
