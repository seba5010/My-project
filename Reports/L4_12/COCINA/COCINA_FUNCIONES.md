# COCINA_FUNCIONES — Mini funciones de props de cocina + auditoría estática de 02_Restaurant

**Fecha:** 2026-12-17
**Agente:** subq-savant (SubQ Savant 1.4 Free) / OpenCode
**Estado:** ENTREGADA_PARA_REVISION
**Alcance:** `02_Restaurant` únicamente. Sin Unity en esta sesión: compilación y EditMode quedan para Claude.

---

## 1. Resumen

Se implementaron las 4 mini funciones pedidas sobre los props hoy decorativos de la cocina, usando el mismo contrato de interacción de las estaciones existentes (`IInteractable` + detección de colliders de `PlayerController`/`TouchInputManager` + avisos de `HUDController`). La instalación es por código e idempotente desde `RestaurantBootstrap`, sin editar la escena a mano.

No se tocaron tiempos de cocción, paciencia, recetas, economía, `SaveData.cs`, escenas `.unity`, arte, `.meta` existentes ni alimentos de los Lotes 01-08.

| Función | Prop | Script nuevo | Persistencia |
|---|---|---|---|
| Pista del día / stock de condimentos | `Prop_SpiceShelf_Low` | `SpiceShelfFunction.cs` | ninguna |
| Riego diario + balanceo + 2 XP | `Prop_Plant_Wash`, `Prop_Plant_Storage`, `Prop_Plant_Dispatch` | `PlantWateringFunction.cs` | `PlayerPrefs` (`KitchenPropDailyState.cs`) |
| Botar descompuestos | `Prop_WasteBin` | `WasteBinFunction.cs` | ninguna (inventario real) |
| Ventana de 30 s con marcador y campana | `Prop_CartService` | `ServiceCartFunction.cs` | ninguna |

---

## 2. Correcciones al diseño (`Reports/L1_04/nv_DISENO_FUNCIONES_COCINA.md`)

El diseño inventó tres APIs que **no existen**. Se usaron solo las reales:

| API del diseño | Realidad en el código | Uso en esta entrega |
|---|---|---|
| `DeliveryCounter.GetReadyDishes()` | No existe. El mostrador expone `public List<DishInstance> readyDishes` (`Assets/_Projet/Scripts/Restaurant/DeliveryCounter.cs:93`) y `InteractionPrompt` (`DeliveryCounter.cs:17`) | `ServiceCartFunction.RefreshMarkers()` lee `DeliveryCounter.Instance.readyDishes` |
| `ProductionContracts.GetActiveMenu()` | No existe como menú activo consultable de esa forma | No se usa. La pista de sustitución recorre `RecipeManager.Instance.allRecipes` (`Assets/_Projet/Scripts/Managers/RecipeManager.cs:25`) |
| `KitchenActor.heldItem` | No existe. El plato cargado es `KitchenActor.CarriedDish` (`Assets/_Projet/Scripts/Cooking/KitchenActor.cs:24`) | No se usa: la papelera opera sobre la despensa, no sobre la mano |

También se ajustó el alcance del diseño de plantas: el diseño proponía un buff de propina; la tarjeta del director pide riego diario, balanceo y +2 XP, sin economía.

---

## 3. Parte A — implementación

### 3.1. Instalación idempotente (sin editar la escena)

- `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs:90-94` → en `SetupMVP()`, tras `CreateDefaultDataAndObjects()` y solo dentro del restaurante, se llama `KitchenPropFunctionsInstaller.InstallAll()`.
- `Assets/_Projet/Scripts/Restaurant/KitchenPropFunctionsInstaller.cs:37` → `InstallAll()` busca los 6 props por nombre (incluye inactivos, `FindProp` en `:102`), agrega el componente si falta y garantiza el collider de interacción. Segunda pasada devuelve 0.
- `KitchenPropFunctionsInstaller.cs:83-99` → `EnsureInteractionCollider`: crea un `BoxCollider2D` **trigger** (no bloquea caminata) y lo escala al tamaño de mundo del prop (se divide por `lossyScale`; la basura tiene escala 0.05, el carrito 0.18). Si el prop ya tuviera collider de autoría, **no lo modifica**.
- No se agregan luces, halos ni `SpriteRenderer`: cumple R10 (prohibición de halos frontales en cocina).

### 3.2. Interacción (R36: PC, táctil y mando)

Se reutiliza el sistema existente, no se inventó uno nuevo:

- Contrato `IInteractable` (`Assets/_Projet/Scripts/Interaction/IInteractable.cs:5-10`): `InteractionPrompt`, `CanInteract`, `Interact()`.
- PC/teclado: `PlayerController.TryInteractWithNearby()` busca el interactable más cercano por `Physics2D.OverlapCircle` (`Assets/_Projet/Scripts/Characters/PlayerController.cs:416-447`).
- Táctil/ratón y mando: `TouchInputManager.HandleTap()` resuelve `IInteractable` sobre el collider tocado (`Assets/_Projet/Scripts/Input/TouchInputManager.cs:643-718`, detección polimórfica en `:679-705`).
- Avisos: `HUDController.NotifyPlayer(mensaje, duración)` (`Assets/_Projet/Scripts/UI/HUDController.cs:332`), el canal de notificaciones de esquina existente (R14/R27).

### 3.3. Especiero bajo

`Assets/_Projet/Scripts/Restaurant/SpiceShelfFunction.cs`

- `:35-36` prompt y `CanInteract`; `:38-47` `Interact()` muestra el aviso 3.5 s (`HintDurationSeconds` en `:23`) y, si no hay HUD, cae a `FloatingTextManager`.
- `:53-81` `BuildDailyHint()`: recorre las recetas ordenadas por `recipeID` con semilla = día de juego (`Mathf.Abs(day) % count` en `:70`) y devuelve la primera con sustituto viable usando la API real `RecipeSubstitutionService.GetBestSubstitute(original)` (`RecipeSubstitutionService.cs:191-195`, que a su vez usa `GetSubstituteRecipes` en `:52`).
- Si no hay sustituto, `:92-105` `BuildCondimentStockLine()` consulta los condimentos canónicos del Lote 04 (`:29-33`) con `InventoryManager.GetItemCount` (`InventoryManager.cs:66`) y formatea con `FormatCondimentStock` (`:108-118`).
- Sin despensa: `EmptyPantryMessage` (`:26`).

### 3.4. Plantas

`Assets/_Projet/Scripts/Restaurant/PlantWateringFunction.cs` + `KitchenPropDailyState.cs`

- `PlantWateringFunction.cs:63-78` `TryWater(day)`: si la planta ya se regó ese día de juego, avisa y no da XP; si no, marca el día, otorga `WaterExperience = 2` (`:20`) con `ProgressionManager.Instance.AddExperience` (`Assets/_Projet/Scripts/Progression/ProgressionManager.cs:56-87`), muestra `+2 XP` con `FloatingTextManager.ShowXP` (`FloatingTextManager.cs:132`), suena el pop táctil existente y ejecuta el balanceo.
- `:81-86` `SwayAngleAt(t)` es una función pura acotada a ±5° que se apaga al final; `:88-112` la corrutina rota suavemente y restaura la rotación original (solo en Play Mode, `:90`).
- Persistencia diaria: `KitchenPropDailyState.cs:31` clave `VDC_KitchenProp_{propID}_Day`; `:34-39` `IsMarkedToday`; `:41-46` `MarkToday` en `PlayerPrefs`. **No se toca `SaveData.cs`.** El día sale de `WorldClockManager.DayOfPlaythrough` con respaldo de solo lectura en `SaveData.currentDay` (`:23-29`).
- Cada planta usa su propio `propID` (nombre del GameObject por defecto, `:31`), por lo que el estado es independiente por planta.

### 3.5. Papelera

`Assets/_Projet/Scripts/Restaurant/WasteBinFunction.cs`

- `:75-82` `IsSpoiledItem`: reconoce el estado Descompuesto real de `IngredientSO.preservationState == PreservationState.Descompuesto` (`Assets/_Projet/Scripts/ScriptableObjects/IngredientSO.cs:25-32`), el ítem canónico `ing_comida_descompuesta` que produce `PreservationManager` (`PreservationManager.cs:36,133,202`) y IDs que lo indiquen.
- `:44-61` `DiscardSpoiledFromInventory()`: copia `InventoryManager.GetAllItems()` (`InventoryManager.cs:130`) y retira cada ítem descompuesto con `RemoveItem` (`InventoryManager.cs:147`).
- `:28-41` `Interact()`: sin descompuestos muestra exactamente `Nada que botar` (`:22`); con descompuestos muestra cuántos se botaron y un texto flotante de éxito.

### 3.6. Carrito de servicio

`Assets/_Projet/Scripts/Restaurant/ServiceCartFunction.cs`

- `:53-69` `ActivateServiceWindow(seconds)`: abre la ventana de `ServiceWindowSeconds = 30` (`:21`), suena la campana suave, marca los platos listos actuales y arranca la corrutina solo en Play Mode.
- `:99-120` `RefreshMarkers()`: sincroniza con `DeliveryCounter.Instance.readyDishes` real; retira marcas de platos que dejaron el mostrador y agrega las nuevas.
- `:129-153` `EnsureMarker`: crea un hijo `CartReadyMarker` con el ícono de estrella existente (`Resources/UI/Icons/ui_icon_star_3d.png`, ruta en `:24`), escala al tamaño de mundo `0.22` (`:25`) y `sortingOrder = plato + 5`. Si el sprite faltara, el renderer queda deshabilitado (R27, nada de cuadros blancos).
- `:177-184` `PlaySoftBell()`: usa `AudioManager.dayStartClip` («campanas suaves», `AudioManager.cs:69`) vía `PlayAmbientEvent("DayStart")` (`AudioManager.cs:330-367`); si no existe, `PlayDishReady()` (`AudioManager.cs:276`). Se usa `AudioManager.ExistingInstance` (`AudioManager.cs:40`) para no crear managers en EditMode.
- No mueve platos ni altera tiempos/paciencia/recetas/economía.

---

## 4. Tests EditMode

`Assets/_Projet/Scripts/Core/Editor/CocinaFuncionesEditModeTests.cs` (categoría `COCINA_FUNCIONES`, 16 pruebas):

1. `Installer_AddsComponentAndTriggerCollider_OnlyOnce` — idempotencia y collider trigger.
2. `Installer_ScalesColliderToWorldSize_ForTinyProps` — prop de escala 0.05.
3. `Installer_DoesNotTouchAuthoredCollider` — no altera collider de autoría.
4. `InstalledProps_DoNotAddLightsHalosOrRenderers` — R10 + sin sprites nuevos.
5. `Plants_WaterOncePerDay_PerPlant_AndAgainNextDay` — riego diario por planta.
6. `PlantDailyState_StaleDayFromPreviousPlaythrough_DoesNotBlock` — día viejo no bloquea.
7. `Plant_FirstWaterOfDay_GrantsTwoXP_AndNotTheSecond` — +2 XP una vez.
8. `PlantSway_IsBoundedAndReturnsToRest` — balanceo acotado.
9. `WasteBin_DetectsSpoiledIngredientStates` — estados Descompuesto.
10. `WasteBin_DiscardsOnlySpoiledItems_FromInventory` — descarte selectivo.
11. `SpiceShelf_FormatsSubstitutionHint_WithRealRecipeNames` — formato de pista.
12. `SpiceShelf_FormatsCondimentStock_AndEmptyFallback` — stock y fallback.
13. `SpiceShelf_WithoutServices_FallsBackToEmptyPantry` — fallback sin servicios.
14. `ServiceCart_MarksReadyDishes_AndClearsOnStop` — marcador y limpieza.
15. `ServiceCart_RemovesMarker_WhenDishLeavesCounter` — sincronización con el mostrador.
16. `Props_ExposeNonEmptyInteractionPrompts` — contrato `IInteractable`.

La categoría permite ejecutarlos con `-testCategory COCINA_FUNCIONES`.

Aislamiento de estáticos por prueba (R19): `InventoryManager`, `DeliveryCounter`, `ProgressionManager`, `RecipeSubstitutionService`, `MiracleManager` y `SaveManager` se anulan en `SetUp`/`TearDown`; las claves de `PlayerPrefs` `TEST_*` se limpian.

**Ejecución:** `NOT_RUN` en esta sesión (sin terminal ni Unity). Claude debe compilar y correr `COCINA_FUNCIONES` en EditMode.

---

## 5. Supuestos y pendientes

- **Supuesto de persistencia diaria:** la clave guarda solo el número de día. Un día guardado mayor al actual (partida nueva o save anterior) no bloquea el riego; un save distinto que coincida exactamente en el mismo número de día podría heredar el estado. Se evitó tocar `SaveData.cs` según la directiva.
- **Supuesto de descompuestos:** todo ítem cuyo `IngredientSO` sea `Descompuesto` (o el ítem canónico de comida descompuesta) se considera basura; la papelera no discrimina si el jugador pensaba compostarlo.
- **Pendiente:** compilar ambos ensamblados y ejecutar EditMode en Unity (Claude).
- **Pendiente:** revisión visual en Play Mode del balanceo de plantas, la campana del carrito y los marcadores sobre platos reales.
- No se creó arte nuevo: el marcador del carrito reutiliza la estrella existente.

---

## 6. Parte B — Auditoría estática de 02_Restaurant

**Método y límites:** lectura estática del YAML de `Assets/_Projet/Scenes/02_Restaurant.unity` (bloques dirigidos: props, muros, puerta, colliders, `sortingOrder`, `m_Sprite` nulos, límites de cámara) más `Reports/L4_12/COCINA/posiciones_cocina.txt`. No se abrió la escena en Unity: los hallazgos son verificables por línea, pero la oclusión visual final requiere Play Mode. **Solo se lista; no se corrigió nada.**

### 6.1. Objetos fuera de cámara

- Límites base de cámara: `minBounds (-9,-12)`, `maxBounds (9,6)`, `dynamicRoomBounds: 1` (`02_Restaurant.unity:8246-8251`).
- `WorldBounds_North (-0.25, 12.5)` (`:2701`), `WorldBounds_South (-0.25, -13)` (`:20823`) y `WorldBounds_East (16.5, -0.25)` (`:13609`): colliders invisibles de contención fuera de los límites base. Esperado; el mundo jugable es mayor que la cámara.
- Contenido de habitaciones de expansión fuera de los límites base:
  - Huerto oeste: parcelas a `x = -11` (`:813`), `-13.4` (`:551`), `-17` (`:2223`), entre otras.
  - Habitaciones este: `x = 11–16.5` (`:2404`, `:8538`, `:14896`, `:15492`, `:16498`, `:18561`).
  - Terraza norte: `y = 10–12.5` (`:11201`, `:16284`).
  - Al desbloquearse, `CameraController2D` amplía el clamp (`dynamicRoomBounds: 1`); conviene verificar en Play Mode que la ampliación ocurra antes de que el jugador entre a la habitación.
- `ExpansionSign_exp_crops`: serializado en `(-8.2, -0.5)` (`:11046`). La ruta de reparación `RestaurantBootstrap.RepairCanonicalSceneLayoutAtRuntime` lo movería a `(-13, 7.5)` (`RestaurantBootstrap.cs:1331`) si `respectAuthoredWorldLayout` estuviera desactivado; la escena lo tiene activado (`02_Restaurant.unity:13114`), así que hoy manda la posición serializada. Inconsistencia latente entre ambos caminos.

### 6.2. Objetos tapados por muros u otros objetos (sortingOrder)

Convención verificada: pisos `-35/-30`, muros perimetrales `-20` (`Wall_Bottom`, `:14330`), tabiques de cocina `3` (`:7399`, `:15183`), estaciones `2` (fregadero `:3670`, `DeliveryCounter` `:24496`), props `4` (plantas `:13570`, `:16739`, `:19536`; basura `:17100`; carrito `:27111`), escurridor `3` (`:8405`), especiero `5` (`:18312`), bandeja `8` (`:14778`).

- Ningún prop de los intervenidos queda por debajo del orden de un muro: no hay prop oculto por muro.
- Especiero `5` > estación de cocción `2`: el especiero se dibuja delante de la cocina a gas si sus sprites se solapan (ambos en `y=-10.5`; solape horizontal estimado ~0.1 unidades). Revisar visualmente.
- `Prop_Plant_Dispatch` `4` está en `y=-10.15`, detrás de la fila del mostrador (`-10.5`), pero se dibuja encima de la base del mostrador (`2`). En `x=7.6` no se solapa con el `DeliveryCounter` (`x≈3.5–6.5`), así que hoy no se ve mal.
- `BandejaDespacho` en `(5,-10.5)` tiene el `SpriteRenderer` deshabilitado (`:14739`) y sprite nulo (`:14780`): es una copia inactiva; la bandeja real la crea `DeliveryCounter` en runtime.
- Coincidencias de posición local a revisar (pueden ser anclas padre-hijo o solapes): `(-5.5, 5)` en `:5979`, `:12079`, `:21988`; `(-0.5, 0.25)` en `:5111`, `:11573`, `:18652`, `:19836`.

### 6.3. Colliders que bloquean pasillos o la puerta interior (13,5)

- **Puerta interior (13,5):** `Door_Kitchen` en `(-2.5, -5)` (`:25115`) tiene `BoxCollider2D` **trigger** (`:25151`), tamaño `1.2×1.8` (`:25165`), apertura automática por proximidad 2.2 (`:25184`): **no bloquea**.
- **Tabiques:** `Wall_Kitchen_Partition_Left` en `(-5.5,-5.5)` con collider sólido `5×1` (`:7336-7350`) y `Wall_Kitchen_Partition_Right` en `(3,-5.5)` con collider sólido `10×1` (`:15120-15134`). Dejan exactamente un hueco de 1 casilla centrado en `x=-2.5`, que coincide con la puerta.
- **Estaciones:** colliders sólidos dentro de las filas de pared: `Station_Fregadero Doble` `1.8×0.82` en `y=-6.5` (`:3607`, `:3621`) y `DeliveryCounter` `1.8×0.82` en `y=-10.5` (`:24433`, `:24447`). No invaden el corredor central `y=-9.5/-8.5/-7.5`.
- **Entrada al comedor:** `Entrance_DoubleDoors` usa trigger (`:2613`), no bloquea.
- No se revisaron uno a uno los 51 colliders sólidos de la escena (muebles del comedor y habitaciones); los muestreados de cocina, muros y puerta cumplen el plano canónico R15.

### 6.4. Sprites nulos (`m_Sprite: {fileID: 0}`)

25 referencias. Clasificación verificada:

- **Esperados (parcelas vacías):** hijos `PlantVisual` de `CropPlot` sin cultivo en `:512`, `:774`, `:1036`, `:1742`, `:8194`, `:23602`.
- **Intencionales (paneles/ barras/ viewports solo color):** `QuestModal` `:1321`, `ProgressBarBg` `:1520`, `InventoryModal` `:3498`, `Viewport` `:9731`, `VendorModal` `:12432`, `ExpansionUI` `:14559`, `Viewport` `:14650`, `Viewport` `:16454`, `CookStationModal` `:16642`, `Fill` `:17170`, `Fill` `:17548`, `MarketUI` `:18517`, `Background` `:20779`, `BuildUI` `:22525`, `CraftingUI` `:23023`, `LevelUpModal` `:25967`.
- **Riesgo R27 (icono blanco hasta que se pueble en runtime):** `ProductIcon` (`:10566`, Image blanca con `raycastTarget`) y `Portrait` (`:25773`, Image blanca del vendedor).
- **Copia inactiva:** `BandejaDespacho` (`:14780`, renderer deshabilitado).

### 6.5. Objetos flotando o fuera de la grilla

- Props sin sombra de contacto (`ContactShadow`): `Prop_Plant_Wash (-7.5,-6.35)` (`:13517`), `Prop_Plant_Storage (7.5,-6.35)` (`:16686`), `Prop_Plant_Dispatch (7.6,-10.15)` escala 0.75 (`:19483-19484`), `Prop_WasteBin (-3.5,-6.5)` escala 0.05 (`:17047-17048`), `Prop_CartService (6.5,-10.5)` escala 0.18 (`:27058-27059`). Solo `Prop_SpiceShelf_Low` tiene `ContactShadow` (`:1365`).
- Desalineación respecto a la fila canónica: las dos plantas de la fila norte están en `y=-6.35` (fila `-6.5`, +0.15) y la planta de despacho en `y=-10.15` (fila `-10.5`, +0.35). Puede leerse como «elevado»; verificar visualmente.
- Los 6 props son objetos puramente decorativos (no son `GridObject`): no se registran en la grilla; el instalador solo agrega collider trigger de interacción.

### 6.6. La «caja de cartón» del comedor

`Spot_Caja_Restaurante` en `(6, 2.5)` (`02_Restaurant.unity:3005-3025`) es un `SecretRecipeCache` (`:3037`) con la pista `clue_01_caja_pastel` (`:3038`), sprite `obj_caja_recetas` (`:3127`), `CircleCollider2D` trigger de radio 0.85 (`:3077`), `sortingOrder 4` (`:3125`) y activación por `quest_elena_01` (`:3041`). Es la caja de descubrimiento de recetas del pastel de choclo, no decoración.

---

## 7. Archivos tocados

- `Assets/_Projet/Scripts/Restaurant/KitchenPropDailyState.cs` (nuevo)
- `Assets/_Projet/Scripts/Restaurant/SpiceShelfFunction.cs` (nuevo)
- `Assets/_Projet/Scripts/Restaurant/PlantWateringFunction.cs` (nuevo)
- `Assets/_Projet/Scripts/Restaurant/WasteBinFunction.cs` (nuevo)
- `Assets/_Projet/Scripts/Restaurant/ServiceCartFunction.cs` (nuevo)
- `Assets/_Projet/Scripts/Restaurant/KitchenPropFunctionsInstaller.cs` (nuevo)
- `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs` (3 líneas aditivas en `SetupMVP`)
- `Assets/_Projet/Scripts/Core/Editor/CocinaFuncionesEditModeTests.cs` (nuevo)
- `Reports/L4_12/COCINA/COCINA_FUNCIONES.md` (este informe)
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md` (entrada al final)

Sin cambios en: escenas `.unity`, arte/`.png`, `.meta` existentes, `SaveData.cs`, alimentos Lotes 01-08, `QASceneCaptureTool.cs`, `PhoneUIController.Missions.cs`, `QuestHUDTrackerUI.cs`. Sin commit, push, reset, checkout, clean ni borrados.
