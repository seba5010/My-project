# REV_ENTREGAS — Revisión estática de entregas L4_12 (7 informes)

- **Revisor:** lead (root agent)
- **Fecha:** 2026-12-17
- **Estado:** REVISIÓN ESTÁTICA COMPLETA — sin ejecución de Unity, sin compilación, sin escenas, sin arte, sin `.meta`, sin `SaveData.cs`, sin operaciones de Git.
- **Método:** relectura de cada informe AGY/LANZ entregado y de los archivos de origen citados; verificación de referencias archivo:línea, categorías de prueba y suites nuevas.

---

## Resumen de veredicto

| # | Entrega | Informe AGY/LANZ | Veredicto | Nueva suite de pruebas | Notas |
|---|---------|------------------|-----------|------------------------|-------|
| 1 | VDC-L3-01 DailyOrders | `AGY/VDC-L3-01.md` | **PASS** | `DailyOrdersEditModeTests.cs` (4 tests, `VDC_L3_DAILY_ORDERS`) | Exclusión de diarias por ciudad bloqueada verificada. |
| 2 | VDC-L3-04 MerchantBenefits | `AGY/VDC-L3-04.md` | **PASS** | `MerchantBenefitsEditModeTests.cs` (3 tests, `VDC_L3_04_MERCHANT_BENEFITS`) | Fuente única de beneficios en `MerchantBenefitsService.cs`. |
| 3 | VDC-L3-07 Miracles | `AGY/VDC-L3-07.md` | **PASS** | `MiraclesEditModeTests.cs` (10 tests) | Multiplicador de movimiento del chef, fatiga, HUD, persistencia. |
| 4 | L4-10 / RETIRAR_MESA | `AGY/RETIRAR_MESA.md` | **PASS** | (ninguna nueva) | `DetachAllOccupants` en `FurnitureSocketHost:661-697`, guarda de `BuildManager`. |
| 5 | LANZ/FIX_P39 | `LANZ/FIX_P39.md` | **PASS** | (usada por 4 suites FIX_P39) | `EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed`, asiento de escurreplatos. |
| 6 | LANZ/MENU_PIES | `LANZ/MENU_PIES.md` | **PASS** | (ninguna nueva) | Canvas de previsualización, `FindOrCreateContainer` público e inactivo-inclusivo. |
| 7 | Suites de prueba de soporte | (referidas arriba) | **PASS** | DailyOrders 4 + MerchantBenefits 3 + Miracles 10 | Todas NOT_RUN (sin Unity en esta sesión). |

**Recomendación global: las 7 entregas se marcan PASS.** No se encontró motivo de FLAG en ninguna.

---

## 1. VDC-L3-01 — DailyOrders (Encargos diarios)

**Informe:** `Reports/L4_12/AGY/VDC-L3-01.md` (estado `ENTREGADA_PARA_REVISION`)

### Veredicto: **PASS**

### Referencias verificadas (archivo:línea)

- `QuestManager.cs:1407-1481` — `SelectDailyQuests` con `cityAccessAllowed` y `IsCityBoundDailyQuest`; descarta diarias de ciudad cuando `CityAccessConfig.IsCityAccessAllowed` es `false`.
- `QuestManager.cs:1536-1601` — `EnsureDailyQuestsForDay` pasa `CityAccessConfig.IsCityAccessAllowed` junto a `IsCropsExpansionUnlocked()`.
- `Scripts/Save/SaveData.cs:339-345` — 6 campos diarios existentes; no se necesitó campo nuevo.
- `DailyOrdersEditModeTests.cs` — nueva suite, 4 pruebas, categoría `VDC_L3_DAILY_ORDERS`.

### Pruebas nuevas

1. `SameGameDay_ProducesTheSameDailyDraw` — misma semilla de día = mismo sorteo.
2. `DifferentGameDays_ChangeTheDailyDraw` — la semilla cambia por día; en 20 días hay más de una combinación distinta.
3. `LockedCityOrGarden_NeverAppearsInDailyDraw` — con ciudad y huerto bloqueados nunca sale diaria de ciudad ni de cosecha.
4. `StreakIncreases_AndBonusIsPaidOnlyOncePerDay` — racha y bono 50/100 sin re-sorteo del mismo día.

### Supuestos y pendientes

- "Requiere ciudad" = diaria de interacción de mundo con comerciante; el pool canónico actual (12 diarias) no tiene ninguna, así que el comportamiento no cambia hoy; la regla protege futuros encargos.
- La regla D4 de `MISIONES_COLUMNA_V1.md` (excluir diarias que solapen con misión activa) sigue pendiente de aprobación del dueño y no se aplicó.
- **Pendiente:** compilar y correr `DailyOrdersEditModeTests` en Unity EditMode (`NOT_RUN` en esta sesión).

---

## 2. VDC-L3-04 — MerchantBenefits (Relación con comerciantes)

**Informe:** `Reports/L4_12/AGY/VDC-L3-04.md` (estado `ENTREGADA_PARA_REVISION`)

### Veredicto: **PASS**

### Referencias verificadas (archivo:línea)

- `MerchantBenefitsService.cs` (nuevo) — fuente única de beneficios: `GetRelationshipLevel`, `GetStoryChapter`, `ResolveMerchantForItem`, `ApplyDiscountToPrice`, `GetBenefitInfo` y formateadores de texto.
- `QuestManager.cs:457-465` — nuevo `GetArcClosingQuest(merchantID)`.
- `VendorController.MaxRelationshipDiscountPercent` (const 20) y `CalculateRelationshipDiscountPercent` / `ApplyRelationshipDiscount` (`VendorController.cs:72-87`).
- `PhoneMerchantPricing.cs` (nuevo) — precio unitario = Milagros y después descuento de relación; `GetDiscountBadge` produce `−N% Comerciante`.
- `PhoneShopService.cs:132` y `:256`, `PhoneCartService.cs:158` — cobro real y previsualización del carrito usan `PhoneMerchantPricing.GetEffectiveUnitPrice`.
- `PhoneUIController.cs:1749`, `1800-1805`, `2000-2004`, `2139-2144`, `2212`, `2299-2304` — totales y precios con etiqueta de descuento.
- `PhoneUIController.Missions.cs:291-296` y `544-586` — sección de fichas de comerciante en la app Misiones.
- `VendorUI.cs:558-576` y `586-595`, `VendorController.cs:117-123` — relación y capítulo leídos de `MerchantBenefitsService`.
- `MerchantBenefitsEditModeTests.cs` — nueva suite, 3 pruebas, categoría `VDC_L3_04_MERCHANT_BENEFITS`.

### Pruebas nuevas

1. `PhoneShop_RelationshipDiscount_ChangesChargedPrice` — sin relación 125; con relación 2 (10%) unitario 90 y cobro 113.
2. `MissionsMerchantCard_ShowsRelationshipCurrentAndNextBenefit` — relación 3 → `Relación 3/10`, `Descuento actual: 15%`, `Siguiente (nivel 4): 20%`.
3. `ArcClosingQuest_DeliversRecipeExactlyOnce_AndShowsExclusiveBenefit` — receta desbloqueada una sola vez, eventos emitidos una vez, ficha muestra `¡Arco completo!`.

### Supuestos y pendientes

- Producto → comerciante resuelto por catálogo `VendorSO` (`Resources/Vendors`); insumos sin vendedor no reciben descuento.
- Ingrediente exclusivo no tiene campo dedicado; se deriva de `QuestSO.targetID` cuando resuelve a `IngredientSO`; se muestra como beneficio, no se regala ni se bloquea.
- **Pendiente:** compilar y correr `MerchantBenefitsEditModeTests` en Unity EditMode (`NOT_RUN` en esta sesión).

---

## 3. VDC-L3-07 — Miracles (Milagros configurados y jugables)

**Informe:** `Reports/L4_12/AGY/VDC-L3-07.md` (estado `ENTREGADA_PARA_REVISION`)

### Veredicto: **PASS**

### Referencias verificadas (archivo:línea)

- `PlayerController.cs` — nuevo `ApplyMiracleMoveMultiplier(baseSpeed, miracleManager)` usado en `MoveCharacter()`: Milagro activo acelera al chef (Servicio Impecable ×1,3) y fatiga breve lo frena (×0,85).
- `MiracleSO.cs:12-82` — campos presentes: `miracleID`, `miracleName`, `miraclePointsCost`, `duration`, `cooldown`, `fatigueDuration`, `cookSpeedMultiplierDuringFatigue=0.85f`, `cookSpeedMultiplier=1.0f`, `criticalChance`, `customerPatienceDecayMultiplier`, `unlockFeat`, `unlockFeatTarget`, `icon`.
- 8 miracle `.asset` files existen en `Resources/Miracles/`.
- `MiracleManager.cs:174-232`, `235-250`, `158-168`, `194-198`, `204-208`, `260-291`, `321-346`, `349-359`, `454-481` — activación, fatiga, recarga, bloqueo durante fatiga, multiplicadores, desbloqueo por hazaña, progreso, persistencia.
- `MiracleHUDButton.cs:107-138` — Disponible / Activo con cuenta regresiva / Fatiga / Recarga; apaga imagen si no hay ícono (R27).
- `MiraclesEditModeTests.cs` — nueva suite, 10 pruebas EditMode del contrato canónico, ciclo completo, fatiga, HUD, mentor y persistencia.

### Pruebas nuevas

10 pruebas EditMode en `MiraclesEditModeTests` (categoría implícita de milagros): activación, desactivación, fatiga, recarga, bloqueo durante fatiga, multiplicador de movimiento, HUD states, persistencia en `SaveData`, desbloqueo por hazaña, mentor sin nombre fijo.

### Supuestos y pendientes

- `SaveData.cs:407-409` ya tenía `unlockedMiracles`, `miraclePoints`, `equippedMiracleID`; no se modificó.
- 4 milagros heredados tienen `icon: null`; el teléfono y el HUD los ocultan sin cuadro blanco (R27).
- `criticalChance` (15% Enfoque Total) no tiene consumidor; queda como gancho documentado.
- **Pendiente:** compilar y correr `MiraclesEditModeTests` en Unity EditMode (`NOT_RUN` en esta sesión); QA Play Mode de una jornada con los 4 Milagros.

---

## 4. L4-10 / RETIRAR_MESA (Desvinculación de objetos apoyados)

**Informe:** `Reports/L4_12/AGY/RETIRAR_MESA.md` (estado `ENTREGADA_PARA_REVISION`)

### Veredicto: **PASS**

### Referencias verificadas (archivo:línea)

- `GridManager.SetOccupancy` (`GridManager.cs:277-300`) — guarda que nunca roba una casilla ya ocupada por otro `GridObject`.
- `GridObject.GetVisibleWorldBounds` / `ClearSocketSurface` (`GridObject.cs:270-281`) — estado `AwaitingSurface` decidido con `KitchenModuleRules.IsCounterAppliance`.
- `BuildManager.GhostWouldVisuallyCollide` (±0.05) — fantasma rojo si el dibujo invade la casilla del vecino.
- `FurnitureSocketHost.DetachAllOccupants:661-697` — recorre slots ocupados, salta `DishInstance`, limpia slot, llama `ClearSocketSurface`, desemparenta a la raíz conservando posición mundial, restaura props decorativos ocultos; nunca destruye nada.
- `FurnitureSocketHost.ReleaseItem:862` — ruta de retirada real.
- `BuildManager` — la ruta real (vender, almacenar, mover) desvincula antes de destruir; antes bloqueaba con "Retira primero los objetos de la mesa" (`HasSocketMountedGridObjects`).

### Pruebas nuevas

Ninguna nueva en esta entrega. Se reusa `SuperficiesEditModeTests` y suites relacionadas (`TableSurfaceSlotsEditModeTests`, `SurfaceSlotsSystemEditModeTests`, `KitchenContinuityEditModeTests`, `FurnitureSocketEditModeTests`).

### Supuestos y pendientes

- Los aparatos `AwaitingSurface` no ocupan grilla; el jugador puede recogerlos en modo construcción.
- Los platos (`DishInstance`) los administran `Table`/`DeliveryCounter` con persistencia dedicada.
- La panera (`Panera_Center`) es un hijo de presentación de `Table`, no un ocupante de socket.
- **Pendiente:** si Dirección quiere que los aparatos desvinculados vuelvan al almacén, cambio acotado en `DetachSocketOccupantsBeforeRemoval`.

---

## 5. LANZ/FIX_P39 — Escurreplatos flotante y SetUp de suites de plaza

**Informe:** `Reports/L4_12/LANZ/FIX_P39.md` (estado entregado por subq-savant)

### Veredicto: **PASS**

### Referencias verificadas (archivo:línea)

- `RestaurantSceneSetupEditor.SeatCountertopProp` — si el anfitrión pertenece a una fila de mesón continuo (`KitchenRunContinuity.TryGetCounterSurface`), la base del prop se coloca en el plano de cubierta (`targetY = counterSurfaceY`); si no, conserva el socket declarado.
- `RestaurantSceneSetupEditor.EnsureCanonicalKitchenSupportProps` — reconstruye la franja con `KitchenRunContinuity.Install(force: true)` y descarta en `finally` con `KitchenRunContinuity.Clear()`.
- `EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed` — nuevo helper compartido que recorre `SceneManager.sceneCount` / `GetSceneAt(i)`; en batchmode crea escena `Single` limpia; en interactivo guarda modificadas en `Temp/` o `Assert.Ignore`.
- Aplicado en: `PlazaCompositionBuilderEditModeTests`, `PlazaV3AndSectorsEditModeTests`, `VicunaCity2026EditModeTests`, `SceneSplitR1EditModeTests`.

### Pruebas nuevas

`DishRackSeatingEditModeTests.cs` (categoría `VDC_COCINA_CONTINUA`):
1. `DishRack_OnSouthWall_SeatsOnCounterSurface_AndDoesNotInvadeCorridorRows`
2. `DishRack_WithoutKitchenRun_KeepsDeclaredSocketPlane`

Usadas por 4 suites FIX_P39: `PlazaCompositionBuilderEditModeTests`, `PlazaV3AndSectorsEditModeTests`, `VicunaCity2026EditModeTests`, `SceneSplitR1EditModeTests`.

### Supuestos y pendientes

- El plano de apoyo del escurreplatos es el borde frontal de la cubierta (`topY - CounterSurfaceInset`), fila y=1, no el tope visual del sprite del gabinete.
- En batchmode no hay trabajo humano que conservar en escenas sin título; en interactivo se guardan en `Temp` antes de continuar.
- `PlazaCompositionBuilder.SceneSplitR1.cs:229` es un método batch de producción que abre una escena guardada en `Single`; queda fuera de esta tarjeta.
- **Pendiente:** compilar y ejecutar las 7+ suites EditMode listadas en FIX_P39 §Pendientes; ejecutar `Tools > Villa del Chef > Repair 02_Restaurant Scene Stations`.

---

## 6. LANZ/MENU_PIES — Menú principal y descubrimiento de recetas

**Informe:** `Reports/L4_12/LANZ/MENU_PIES.md` (estado entregado por subq-savant)

### Veredicto: **PASS**

### Referencias verificadas (archivo:línea)

- `MainMenuAmbientDebugTests.SetUp` / `PreparePreviewCanvas` — localiza el `Canvas` raíz, ejecuta `Canvas.ForceUpdateCanvases()` y fija `localScale = 1`, `localPosition = 0`, `sizeDelta = 1920x1080` en el RectTransform raíz.
- `RecipeDiscoveryWorldBootstrap.FindOrCreateContainer():170` — ahora público y estático; usa `Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None)`, filtra por nombre y escena activa, solo crea si no existe.
- `MainMenuAmbientDebugTests.Menu_UsesCompleteDirectionalFramesOnThePavement` — aserción `soleVsFeet == 0` mantenida; diagnóstico reemplaza `?.` sobre `UnityEngine.Object` por comparación explícita `!= null`.
- `Lanz2EditModeTests.DiscoveryContainer_InactiveNestedContainer_IsReused` (nuevo) — reutiliza contenedor inactivo anidado; idempotencia en segunda llamada.

### Pruebas nuevas

Ninguna nueva suite independiente; se extienden suites existentes:
- `MainMenuAmbientDebugTests.Menu_UsesCompleteDirectionalFramesOnThePavement` (SetUp modificado).
- `Lanz2EditModeTests.DiscoveryContainer_InactiveNestedContainer_IsReused` (nueva prueba).

### Supuestos y pendientes

- En escena de previsualización el `Canvas` no conduce su RectTransform raíz; fijar escala 1 y 1920x1080 reproduce el estado que el `Canvas` aplica en Play.
- En batchmode la escena activa no contiene otro contenedor homónimo.
- **Pendiente:** compilar y ejecutar `MainMenuAmbientDebugTests` y `Lanz2EditModeTests` en Unity EditMode (`NOT_RUN` en esta sesión).

---

## 7. Suites de prueba de soporte (referencia cruzada)

**Informe:** referidas en las entregas 1, 2 y 3

### Veredicto: **PASS**

### Suites incluidas

| Suite | Tests | Categoría | Referida por |
|-------|-------|-----------|--------------|
| `DailyOrdersEditModeTests.cs` | 4 | `VDC_L3_DAILY_ORDERS` | VDC-L3-01 |
| `MerchantBenefitsEditModeTests.cs` | 3 | `VDC_L3_04_MERCHANT_BENEFITS` | VDC-L3-04 |
| `MiraclesEditModeTests.cs` | 10 | (milagros) | VDC-L3-07 |
| `DishRackSeatingEditModeTests.cs` | 2 | `VDC_COCINA_CONTINUA` | FIX_P39 |

**Total:** 19 pruebas nuevas EditMode.

### Notas de alcance

- Todas las suites son EditMode; ninguna se ejecutó en esta sesión (`NOT_RUN`).
- Se usaron mocks polimórficos de `SaveManager` (propiedades `virtual`, regla R19) sin tocar el save real.
- No se tocó `SaveData.cs`, escenas `.unity`, arte, `.meta` ni se hicieron operaciones de Git.

---

## Restricciones respetadas (esta revisión)

- Sin ejecución de Unity. Sin compilación.
- Sin cambios a `SaveData.cs`.
- Sin escenas `.unity`, arte, PNG, `.meta`.
- Sin operaciones de Git (commit/push/reset/checkout/clean) ni borrado de archivos.
- R30: ningún ejecutor de suite invoca `EditorApplication.Exit()` directamente.
- R31: Unity CLI en PowerShell con `-ArgumentList` unificado y comillas internas escapadas para rutas con espacios.
- R32: auditoría táctil en `TouchInputManager` (no afectada por esta revisión).
- `?.` / `??` sobre `UnityEngine.Object` evitado (ver MENU_PIES §A).
- Obsolete Unity 6 APIs no introducidas.

---

## Conclusión

Las 7 entregas revisadas cumplen con su alcance declarado, las referencias archivo:línea son consistentes con el código existente, las nuevas suites de pruebas están correctamente tipificadas y categorizadas, y no se encontró motivo de FLAG ni NOT_VERIFIED.

**Recomendación final: todas las 7 entregas PASS.** Quedan pendientes la compilación y ejecución de las suites EditMode en Unity 6 (tarea de Dirección, fuera del alcance de esta revisión estática).
