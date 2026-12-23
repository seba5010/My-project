# Fix Reflexion Pruebas (H) — L4_12 AGY

**Alcance:** Pruebas EditMode en `Assets/_Projet/Scripts/Core/Editor/` con reflexión por nombre que falla en silencio (`GetField`/`GetProperty`/`GetMethod` seguido de `?.SetValue`/`?.GetValue`/`?.Invoke` sin comprobar existencia).  
**Restricciones respetadas:** sin tocar código de juego, sin cambiar lo que verifica cada prueba ni valores esperados, sin tocar los archivos excluidos por la tarea. No se ejecutó Unity. No se hicieron commits.

## Criterio aplicado

- Se guardó el `MemberInfo` (`FieldInfo`/`PropertyInfo`/`MethodInfo`) en variable, se agregó `Assert.IsNotNull(variable, "NombreTipo.miembro ... not found")` y luego se llamó sin `?.`.
- Antes de convertir a `Assert` se verificó con grep que el miembro existe hoy en el código del juego.
- Si el nombre **no existe** en el código actual, **no** se convirtió a `Assert` (rompería la prueba): se dejó el código como estaba y se documentó como hallazgo.

## Archivos cambiados

### `Assets/_Projet/Scripts/Core/Editor/AndroidSoloRestauranteEditModeTests.cs`
- **Líneas ~16-67 (static ctor / SetUp / TearDown):** miembros de reflexión ahora guardados como `static readonly` asignados en constructor estático con `Assert.IsNotNull` inmediato:
  - `SceneAvailability.CanLoadForTests` (Field) — verificado en `Assets/_Projet/Scripts/Core/SceneAvailability.cs`.
  - `ShopTransitionManager.IsTransitioning` (Property) — verificado en `Assets/_Projet/Scripts/NPC/ShopTransitionManager.cs`.
  - `ShopTransitionManager.PendingInteriorEntry` (Property) — verificado.
  - `ShopTransitionManager._hasReturnPosition` (Field) — verificado.
  - `ShopTransitionManager._returnSceneName` (Field) — verificado.
  - `ShopTransitionManager._returnPosition` (Field) — verificado.
- **Líneas ~129-136 (cuerpo del test):** `cachedScene` (`_returnSceneName`) y `cachedPending` (`_hasReturnPosition`) ahora se validan con `Assert.IsNotNull` antes de `GetValue`/`SetValue`.
- Se eliminaron los `?.GetValue`/`?.SetValue` silenciosos sobre esos miembros ya validados.

### `Assets/_Projet/Scripts/Core/Editor/BuildAdjacencyEditModeTests.cs`
- **Línea ~101:** `EconomyManager.coins` (Field) — verificado en `Assets/_Projet/Scripts/Economy/EconomyManager.cs`; se guarda en `FieldInfo coinsField`, `Assert.IsNotNull`, luego `SetValue`.
- **Helpers (~599-617):** `InvokeLifecycle` (MethodInfo), `GetStaticField` (FieldInfo), `SetStaticField` (FieldInfo), `SetStaticPropertyBacking` (PropertyInfo fallback) ahora validan el miembro con `Assert.IsNotNull` antes de invocar. Los nombres pasados por los tests (`_instance`, `Instance`, `Awake`, etc.) se verificaron en los tipos usados.

### `Assets/_Projet/Scripts/Core/Editor/BuildGridAndPassageValidationEditModeTests.cs`
- **Línea ~85:** `EconomyManager.coins` (Field) — verificado; assert + SetValue directo.
- **Helpers (~318-342):** mismo patrón de assert para `InvokeLifecycle`/`GetStaticField`/`SetStaticField`/`SetStaticPropertyBacking`.

### `Assets/_Projet/Scripts/Core/Editor/BuildManagerMoveStoreSellEditModeTests.cs`
- **Línea ~83:** `EconomyManager.coins` (Field) — verificado; assert + SetValue directo.
- **Helpers (~350-374):** mismo patrón de assert (helpers `public static` preservados).

### `Assets/_Projet/Scripts/Core/Editor/BuildManagerSellRefundAndTableMoveEditModeTests.cs`
- **Línea ~86:** `EconomyManager.coins` (Field) — verificado; assert + SetValue directo.
- **Helpers (~309-333):** mismo patrón de assert (helpers `public static` preservados).

### `Assets/_Projet/Scripts/Core/Editor/BuildSystemEditModeTests.cs`
- **Línea ~193:** `SaveManager._instance` (Field) — verificado en `Assets/_Projet/Scripts/Save/SaveManager.cs`; assert + SetValue directo.
- **Línea ~207-209:** `InvokeLifecycle` ahora valida el `MethodInfo` con `Assert.IsNotNull` antes de `Invoke` (los métodos usados por el test: `Awake` existen en `GridManager`/`EconomyManager`/`BuildManager`).
- **Líneas ~194-196 (NO convertidas a Assert, hallazgo):** ver abajo.

### `Assets/_Projet/Scripts/Core/Editor/CookingTransactionEditModeTests.cs`
- **Líneas ~29-30 (SetUp) y ~65-66 (TearDown):** `InventoryManager.Instance` (Property) y `RecipeManager.Instance` (Property) — verificados en `Assets/_Projet/Scripts/Inventory/InventoryManager.cs` y `Assets/_Projet/Scripts/Managers/RecipeManager.cs`; se guardan en `PropertyInfo`, `Assert.IsNotNull`, luego `SetValue(null, null)`.

### `Assets/_Projet/Scripts/Core/Editor/MerchantCatalogEditModeTests.cs`
- **Línea ~57 (TearDown):** `SaveManager._instance` (Field) — verificado; assert + SetValue directo.
- **Líneas ~70-72:** `InvokeLifecycle` ahora valida el `MethodInfo` con `Assert.IsNotNull`.
- **Líneas ~346-349 (SaveManagerMock.Initialize):** `SaveManager.currentSaveData` (Field) y `SaveManager._instance` (Field) — verificados en `SaveManager.cs`; assert + SetValue directo.
- **Líneas ~58-59 (NO convertidas a Assert, hallazgo):** ver abajo.

### `Assets/_Projet/Scripts/Core/Editor/PrimeraSesionFixEditModeTests.cs`
- **Líneas ~65-77:** `RecipeManager._instance` (Field) y `RecipeManager.unlockedRecipeIDs` (Field) — verificados en `Assets/_Projet/Scripts/Managers/RecipeManager.cs`; se guardan en `FieldInfo`, `Assert.IsNotNull`, luego `SetValue/GetValue` sin `?.`. También se valida que el valor de `unlockedRecipeIDs` no sea null antes de usarlo.

### `Assets/_Projet/Scripts/Core/Editor/RecetasPedibleCacheEditModeTests.cs`
- **Línea ~72-73:** `RecipeManager._instance` (Field) — verificado; assert + SetValue directo.

### `Assets/_Projet/Scripts/Core/Editor/RestaurantServicePartyEditModeTests.cs`
- **Línea ~237:** `EconomyManager.Awake` (Method) — verificado en `Assets/_Projet/Scripts/Economy/EconomyManager.cs`; se guarda en `MethodInfo`, `Assert.IsNotNull`, luego `Invoke` sin `?.`.
- **Línea ~281 (NO convertida a Assert, hallazgo):** ver abajo.

## Hallazgos (miembros que NO existen con ese nombre hoy — no convertidos a Assert)

| Archivo:línea | Patrón | Miembro esperado (nombre usado) | Realidad verificada | Riesgo |
|---|---|---|---|---|
| `BuildSystemEditModeTests.cs:194` | `GetField("instance")?.SetValue` | `GridManager.instance` (minúscula) | `GridManager` tiene auto-prop `Instance` (`public static GridManager Instance { get; private set; }`) → backing `<Instance>k__BackingField`, no campo `instance`. | Medio: la limpieza de singleton falla en silencio. |
| `BuildSystemEditModeTests.cs:195` | `GetField("instance")?.SetValue` | `BuildManager.instance` (minúscula) | `BuildManager` tiene auto-prop `Instance` → backing `<Instance>k__BackingField`, no campo `instance`. | Medio. |
| `BuildSystemEditModeTests.cs:196` | `GetField("instance")?.SetValue` | `EconomyManager.instance` (minúscula) | `EconomyManager` tiene campo `_instance` y propiedad manual `Instance` (no auto-prop), por lo que no existe `instance` ni `<Instance>k__BackingField`. | Medio. |
| `MerchantCatalogEditModeTests.cs:58` | `GetField("instance")?.SetValue` | `EconomyManager.instance` (minúscula) | Igual que arriba: el campo real es `_instance`. | Medio. |
| `MerchantCatalogEditModeTests.cs:59` | `GetField("instance")?.SetValue` | `InventoryManager.instance` (minúscula) | `InventoryManager` tiene auto-prop `Instance` → backing `<Instance>k__BackingField`, no campo `instance`. | Medio. |
| `RestaurantServicePartyEditModeTests.cs:281` | `GetField("instance")?.SetValue` | `EconomyManager.instance` (minúscula) | Igual que arriba: el campo real es `_instance`. | Medio. |

> Estos casos se dejaron sin `Assert.IsNotNull` para no romper la prueba (la tarea lo exige). Requieren revisión: probablemente deban usar `SetStaticPropertyBacking`/backing field correcto o `_instance` según el tipo.

## Pendientes (fuera de esta pasada / no tocados)

Sigue habiendo usos `?.SetValue/?.GetValue/?.Invoke` sobre reflexión por nombre en otros EditMode tests no tocados en esta pasada (ejemplos detectados por grep: `CoinSourceRefundEditModeTests.cs`, `CrossAuditWave1EditModeTests.cs`, `FirstHelperEditModeTests.cs`, `FixPrimera2BajosEditModeTests.cs`, `FixSceneLoadedEditModeTests.cs`, `FrenzyAndButtonAuditEditModeTests.cs`, `HelperMessagesEditModeTests.cs`, `KitchenStarterLayoutEditModeTests.cs`, `Lanz2EditModeTests.cs`, `LanzSoloRestauranteEditModeTests.cs`, `MerchantNarrativeEditModeTests.cs`, `OrderLifecycleEditModeTests.cs`, `P0QuestClaimAndClockEditModeTests.cs`, `PhoneAppsV2EditModeTests.cs`, `PhoneHUDVerificationEditModeTests.cs`, `PhoneLauncherHomeEditModeTests.cs`, `PhoneMissionsTabEditModeTests.cs`, `PhoneShopAndHUDRefinementEditModeTests.cs`, `PrimeraSesionFixEditModeTests.cs` restante en otros puntos, `PrologoMejorasEditModeTests.cs`, `QaDialogosFlotantesEditModeTests.cs`, `QaInventarioUiEditModeTests.cs`, `QaMaestriaUiEditModeTests.cs`, `QaPersonalEditModeTests.cs`, `QaTelLanzadorEditModeTests.cs`, `QaTelMisionesRecetarioEditModeTests.cs`, `QaTutorialUiEditModeTests.cs`, `Qc06AffinityHooksEditModeTests.cs`, `Qc07Qc04ServiceAndChairEditModeTests.cs`, `QuestSourcesEditModeTests.cs`, `RevCocinarFlujoEditModeTests.cs`, `RevContratarAyudanteEditModeTests.cs`, `RevEventosR34EditModeTests.cs`, `RevMisionesRestauranteEditModeTests.cs`, `SceneCycleAuditD20EditModeTests.cs`, `SceneSplitR1EditModeTests.cs`, `TutorialToStoryEditModeTests.cs`, `VendorRelationshipAndArcLevelEditModeTests.cs`, `VicunaCity2026EditModeTests.cs`, `VillageMessageServiceEditModeTests.cs`).

También se excluyeron explícitamente (otros agentes / instrucción): `SaveManagerLifecycleEditModeTests`, `SmokeDiaEditModeTests`, `FixCh06RadioEditModeTests`, `QaTransicionesEditModeTests`, `QaPrologoUiEditModeTests`, `QaGamepadEditModeTests`, `QaTactilEditModeTests`, `MobileAndCameraQualityEditModeTests`, `MobileLayoutEditModeTests`, `MobilePassL403EditModeTests`, `RevMesasSillasEditModeTests`.

## Archivos no tocados (confirmación)

- No se editó código de juego (`Assets/_Projet/Scripts/` fuera de `Core/Editor/`).
- No se tocaron escenas, arte, `SaveData`, fórmulas de precios/tiempos ni el `QuestSO` original.
- No se tocaron los archivos excluidos listados arriba.
- No se ejecutó Unity, no se hicieron commits/push.
