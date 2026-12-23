# Auditoría R11 — Tienda del teléfono (Villa del Chef)

**Fecha:** 2026-12-20
**Tipo:** Auditoría estática **solo lectura** (sin ejecutar Unity, sin modificar código/assets, sin operaciones Git de escritura).
**Regla auditada:** `AGENTS.md` R11 — sección 11 "Canon de Tiendas, Comercio y Experiencia Móvil" (`AGENTS.md:101-108`; punto de la tienda digital en `AGENTS.md:105`).

**Archivos principales revisados**

| Archivo | Rol |
|---|---|
| `Assets/_Projet/Scripts/UI/PhoneUIController.cs` | `ShowShop` (`:1724-1805`), tarjeta seleccionada (`:1807-1943`), carrito (`:2308-2521`), paquetes (`:2563-2670`) |
| `Assets/_Projet/Scripts/Phone/PhoneShopService.cs` | Catálogo, compra directa, checkout del carrito, paquetes |
| `Assets/_Projet/Scripts/Phone/PhoneCartService.cs` | Carrito multilínea persistido y totales |
| `Assets/_Projet/Scripts/Phone/PhoneShopModels.cs` | `PhoneShopPricing`, modelos y estados |
| `Assets/_Projet/Scripts/Phone/PhoneMerchantPricing.cs` | Precio unitario efectivo (milagros + relación comerciante) |
| `Assets/_Projet/Scripts/Phone/PhoneParcelPickup.cs` | Buzón físico opcional |
| `Assets/_Projet/Scripts/UI/HUDController.cs` | Contexto del dock R11 (sin botón TIENDA) |

**Método:** lectura línea a línea, búsqueda de GUIDs/rutas y cruce con las suites EditMode existentes. No se ejecutó Unity ni ninguna prueba; todo veredicto es estático.

---

## 1. Resumen ejecutivo

| # | Punto R11 | Veredicto |
|---|---|---|
| P1 | Categorías `Todos/Verduras/Carnes/Despensa/Condimentos/Procesados` | **Parcial** |
| P2 | Tarjeta del producto seleccionado arriba + stock en despensa | **Parcial** |
| P3 | Selector de cantidad `-`, `1`, `5`, `10`, `+` | **Cumple** |
| P4 | `Directo +25%` vs `Paquete Buzón +5🪙` con precio final correcto | **Parcial** (Directo cumple; Paquete cobra `$1.500`, no 5) |
| P5 | Compra inmediata + carrito multilínea | **Cumple** |
| P6 | Sonido `AudioManager.PlayCoin` | **Cumple** |
| P7 | Productos de nivel superior ocultos | **Parcial** |
| Ctx | Prohibición del botón genérico `TIENDA` en el HUD | **Cumple** |

**Conclusión corta:** la tienda del teléfono está funcionalmente implementada y es transaccionalmente sólida (cobro único, rollback, carrito persistente), pero **no cumple R11 al 100%**: el recargo de paquete anunciado (`+5`) no coincide con el cobrado (`$1.500`), la clasificación por categorías es heurística y miscategoriza, y el stock mostrado no refleja la variante realmente entregada.

---

## 2. Cumplimiento R11 punto por punto

### P1. Categorías oficiales

**Veredicto: PARCIAL**

- Las seis píldoras exigidas existen exactamente: `Todos`, `Verduras`, `Carnes`, `Despensa`, `Condimentos`, `Procesados` (`PhoneUIController.cs:1763-1768`), con estado activo destacado (`:2031-2050`).
- El filtrado existe: `FilterProducts` (`PhoneUIController.cs:2198-2202`) y `MatchesCategory` (`:2204-2278`).
- **Por qué parcial:** `MatchesCategory` usa heurística por subcadena y evalúa `Verduras`/`Carnes` antes que `Despensa`/`Condimentos`/`Procesados`, por lo que productos ya procesados caen en la categoría equivocada:
  - `ing_papa_frita` (`ing_papa_frita.asset:18` → `category: 2` = Procesado) se clasifica en **Verduras** por contener `papa` (`PhoneUIController.cs:2229`).
  - `ing_huevo_frito` (`ing_huevo_frito.asset:18` → `category: 2`) se clasifica en **Carnes** por contener `huevo` (`:2222`).
  - `ing_tomate_picado` (`ing_tomate_picado.asset:18` → `category: 2`) se clasifica en **Verduras** por contener `tomate` (`:2227`).
- Además, los ítems que no calzan con ninguna heurística solo aparecen en `Todos` (p. ej. `ing_agua_hervida`), y el enum tiene `Semillas`/`Decoracion` (`PhoneUIController.cs:51`) sin píldora, por lo que `ing_fertilizante_organico` (único match `Semillas`, `:2270`) queda sin categoría propia.

### P2. Tarjeta destacada del producto seleccionado con stock actual

**Veredicto: PARCIAL**

- La tarjeta se renderiza **arriba del catálogo**, antes de la grilla: `PhoneUIController.cs:1770-1778` llama a `RenderSelectedProductCard` (`:1807-1943`).
- Muestra nombre, icono, **stock**, precio unitario, insignia de descuento y cadena de frío: `PhoneUIController.cs:1867-1875` (`stock` en `:1812`, `:1869-1870`), además del badge en cada tarjeta de producto (`:2086-2094`).
- **Por qué parcial:** el stock se cuenta por el `ingredientID` solicitado (`:1812`, `:2086`), pero la compra puede entregar otra variante (cadena de frío): `PhoneShopService.GetFrozenDeliveryVariant` (`PhoneShopService.cs:211-249`) y la orden se crea con `deliveredID` (`:306-320`). Ejemplo: comprar `ing_tomate` entrega `ing_tomate_congelado`; `InventoryManager.GetItemCount("ing_tomate")` no suma `ing_tomate_congelado` (claves normalizadas distintas, `InventoryManager.cs:67-71`, `:73-113`), por lo que la tarjeta puede seguir mostrando `Sin stock en despensa` inmediatamente después de comprar.
- Efecto secundario: al tener stock de la variante congelada, esta se agrega al catálogo visible como **producto distinto** (`PhoneShopService.cs:113-118`), duplicando estados del mismo alimento.

### P3. Selector de cantidad `-`, `1`, `5`, `10`, `+`

**Veredicto: CUMPLE**

- Los cinco controles están presentes, con `Quitar` adicional: `PhoneUIController.cs:1891-1916`.
- Límites correctos: mínimo 1 (`:1895`), máximo `PhoneShopPricing.MaxQuantity = 20` (`:1908`; `PhoneShopModels.cs:62`), y el cobro rechaza cantidades fuera de rango (`PhoneShopModels.cs:81`).
- La cantidad inicial es 1 (`PhoneUIController.cs:112`) y se fuerza a 1 si quedara <= 0 (`:2079`).

### P4. Modalidades de entrega y precio final

**Veredicto: PARCIAL**

- **Directo +25%: cumple.** `DirectSurchargePercent = 25` (`PhoneShopModels.cs:59`) y recargo `(subtotal*25+99)/100` (`:84-85`); botón en `PhoneUIController.cs:1920-1924`; el total del botón `Comprar` usa ese cálculo (`:1816`, `:1932`).
- **Paquete Buzón +5: NO cumple.** La etiqueta dice `Paquete Buzón (+5)` (`PhoneUIController.cs:1925`) y R11/documentación dicen `+5🪙` (`AGENTS.md:105`; `Documentation/Release_1_0_Final/09_AUDITORIA_UI_TELEFONO.md:35`), pero el cobro real es `ParcelFlatFee = 1500` (`PhoneShopModels.cs:60`, aplicado en `:86`; compra directa `PhoneShopService.cs:415-417`; carrito `PhoneCartService.cs:164-167`; preview `PhoneUIController.cs:2358-2360`).
- Las pruebas fijan el valor `1500`: `PhoneShopTests.cs:17-21` (`1700` para 100×2) y `ChileEconomy2026EditModeTests.cs:89`.
- **Precio final:** el botón `Comprar Nx ($total)` sí muestra el total real (`PhoneUIController.cs:1932`), y el carrito desglosa subtotal/recargo/total (`:2371-2373`), por lo que no hay un cobro oculto; la discrepancia es la etiqueta `+5` frente al `$1.500` cobrado. Ya está registrada como texto obsoleto en `Documentation/PlanLanzamiento/TRAZABILIDAD_WORD_V1.md:87,324`.

### P5. Compra inmediata y carrito multilínea

**Veredicto: CUMPLE**

- Compra inmediata: botón `Comprar` → `ExecutePurchase` (`PhoneUIController.cs:1932-1936`) → `PhoneShopService.TryOrder` (`PhoneShopService.cs:251-270`) → `ExecuteOrder` (`:272-353`).
- Carrito multilínea: `PhoneCartService` con hasta 12 productos distintos (`PhoneCartService.cs:16-17`, `Add` `:36-73`), UI de carrito con edición de cantidades y eliminación (`PhoneUIController.cs:2308-2521`), y checkout único `PhoneShopService.TryCheckoutCart` (`PhoneShopService.cs:362-499`).
- Atomicidad: un solo cobro, un pedido por línea, limpieza del carrito y reversión completa si falla el guardado (`PhoneShopService.cs:433-443`, `:474-486`, `:501-516`). Cubierto por `PhoneCheckoutTransactionEditModeTests.cs` T1 (`:107-130`) y T5 (`:190-208`).
- Protección anti doble clic/reentrada: `purchaseInProgress` (`PhoneShopService.cs:255-269`, `:365-380`) y bloqueos de UI (`PhoneUIController.cs:2290-2293`, `:2497-2502`).

### P6. Feedback sonoro `AudioManager.PlayCoin`

**Veredicto: CUMPLE**

- Compra directa exitosa: `PhoneUIController.cs:2299` (`audioManagerRef.PlayCoin()`).
- Checkout del carrito exitoso: `PhoneUIController.cs:2511`.
- El método existe en `Assets/_Projet/Scripts/Managers/AudioManager.cs:263`. Correctamente no suena en compras rechazadas.

### P7. Productos de nivel superior ocultos

**Veredicto: PARCIAL**

- El catálogo visible filtra por nivel: `PhoneShopService.cs:120` (`if (item.unlockLevel > effectiveLevel) continue;`), dentro de `GetVisibleCatalog`/`RebuildVisibleCatalog` (`:89-125`).
- **Fisuras:**
  1. **Stock anula el filtro de nivel:** `:113-118` agrega el ítem si `hasStock`, sin mirar `unlockLevel`; luego la compra sí lo rechaza por nivel (`:280-284`). Resultado: producto visible pero no comprable.
  2. **Dos fuentes de nivel:** la visibilidad usa el nivel efectivo `max(save.level, ProgressionManager.CurrentLevel)` (`:200-209`), pero la compra usa solo `Data.level` (`:280`). Si difieren, un producto visible puede rechazarse.
  3. **El índice de recetas ignora el nivel de la receta y la disponibilidad:** `EnsureResourceIndex` incorpora ingredientes de **todas** las `RecipeSO` (`:127-144`) y guarda `availableInRecipeBook` de crafteo (`:161-166`) sin usarlo en `IsIngredientUsedByRecipeOrCrafting` (`:170-187`).
- La prueba `TiendaNivelEditModeTests.cs:66-84` solo valida el caso con inventario vacío, por lo que no cubre la fisura 1.

### Contexto: prohibición del botón `TIENDA` en el HUD

**Veredicto: CUMPLE** — `HUDController.HideLegacyMarketButton` desactiva `marketButton` y `questButton` (`HUDController.cs:232-246`), y el comercio se canaliza por puestos/villa y por el teléfono.

---

## 3. Bugs funcionales solicitados

### B1. Cantidad que puede quedar en 0 o negativa

**Veredicto: NO REPRODUCIDO (con defensas y un riesgo residual menor).**

- Tienda: la cantidad arranca en 1 (`PhoneUIController.cs:112`), `-` aplica `Mathf.Max(1, quantity - 1)` (`:1895`), `+` aplica `Mathf.Min(MaxQuantity, ...)` (`:1908`) y al seleccionar producto se corrige a 1 (`:2079`).
- Carrito: `GetLines()` elimina líneas nulas, sin ID o con `quantity <= 0` (`PhoneCartService.cs:27`); `Add` rechaza `quantity <= 0` (`:44`); `SetQuantity` con <= 0 elimina la línea (`:90`); el cobro rechaza cantidades inválidas (`PhoneShopModels.cs:81`; `PhoneShopService.cs:410-414`).
- **Riesgo residual:** `CalculateTotal` cae a `effectiveUnitPrice * qty` si `TryGetTotal` falla (`PhoneUIController.cs:2280-2285`), y el total de línea resta la tarifa de paquete (`:2443-2445`). Con datos corruptos (cantidad > 20) podría mostrarse un monto negativo, aunque el checkout lo rechaza. Además, la purga de líneas inválidas (`PhoneCartService.cs:27`) no llama a `MarkDirty`, por lo que la limpieza no se persiste necesariamente.

### B2. Compra sin dinero suficiente

**Veredicto: NO (la compra queda bloqueada).**

- Compra directa: `HasCoins(cost)` antes de gastar (`PhoneShopService.cs:291-295`).
- Carrito: `HasCoins((int)total)` antes del cobro único (`PhoneShopService.cs:433-443`).
- Prueba: `PhoneCheckoutTransactionEditModeTests.cs:132-145` (T2) verifica saldo, carrito e inventario intactos.
- **UX parcial:** los botones no se deshabilitan, solo cambian de color (`PhoneUIController.cs:1933-1936` para `Comprar`; `:2380-2381` para `Confirmar compra del carrito`); al pulsarlos el servicio rechaza y muestra toast. No hay pérdida de dinero.

### B3. Carrito que no se vacía tras pagar

**Veredicto: NO (se vacía y se revierte correctamente).**

- En éxito: `PhoneCartService.Clear()` antes de guardar y `save.SaveGame()` (`PhoneShopService.cs:474-486`).
- En fallo de guardado: respaldo `cartBackup` y restauración de líneas, monedas, inventario y pedidos (`:474-516`).
- Pruebas: `PhoneCheckoutTransactionEditModeTests.cs:120` (carrito en 0 tras T1) y `:205-207` (líneas restauradas tras T5).

### B4. Precio mostrado distinto al cobrado

**Veredicto: SÍ (dos casos confirmados; ambos de etiqueta, no de cobro oculto).**

1. `Paquete Buzón (+5)` (`PhoneUIController.cs:1925`) vs cargo real `$1.500` (`PhoneShopModels.cs:60`, `:86`; `PhoneShopService.cs:415-417`).
2. `Acelerar (-15s · 5 monedas)` (`PhoneUIController.cs:2661`) vs cargo real `ExpressAccelerationCost = 1200` (`PhoneShopService.cs:614-615`, cobrado en `:634`, `:654`).

Ambos están reconocidos en `Documentation/PlanLanzamiento/TRAZABILIDAD_WORD_V1.md:87,324` como textos obsoletos de la economía CLP. El total del botón de compra y el total del carrito sí coinciden con lo cobrado; el defecto es que la etiqueta del recargo/acceleración miente sobre el monto.

**Nota menor:** el `25%` se redondea hacia arriba **por línea** (`PhoneShopModels.cs:84-85`), por lo que la suma de recargos puede diferir en unos pesos del 25% exacto del subtotal mostrado en el carrito (`PhoneUIController.cs:2357-2360`). No es un cobro distinto al total mostrado, sino una diferencia entre la etiqueta “25%” y el redondeo.

### B5. Paquete que nunca llega al buzón

**Veredicto: PARCIAL (la lógica de paquete funciona; el buzón físico no existe).**

- La orden `Paquete` se crea con estado `EnCamino` y `availableAtUtc = now + 120` (`PhoneShopService.cs:317-318`, `:447-459`), y `RefreshParcelStates` la pasa a `ListoParaRetirar` al cumplirse el tiempo (`:532-544`; `PhoneShopModels.cs:93-99`).
- El reclamo suma al inventario y guarda con reversión (`PhoneShopService.cs:569-603`), y se puede hacer desde la app Paquetes del teléfono (`PhoneUIController.cs:2647-2658`).
- **Pero no hay buzón físico en el mundo:** `PhoneParcelPickup` (`PhoneParcelPickup.cs:11-22`) no está referenciado por ningún otro script, y su GUID `4c3815bbcfee4e9448d0794a37e54769` no aparece en ninguna escena `.unity` ni prefab `.prefab` del proyecto (búsqueda en `Assets/_Projet/Scenes` y `Assets/_Projet`: 0 coincidencias). Tampoco existe arte `buzon`/`mailbox`. El propio componente se documenta como “OPCIONAL” y “El prefab y arte deben asignarse manualmente” (`PhoneParcelPickup.cs:6-10`).
- Conclusión: el paquete **sí llega** al estado retirable y se puede reclamar desde el teléfono, pero **nunca llega a un buzón exterior** porque ese buzón no fue implementado en la escena.

---

## 4. Hallazgos colaterales (no pedidos, relacionados con la tienda)

1. **Cadena de frío vs tutorial.** La compra directa entrega la variante congelada (`PhoneShopService.cs:306-310`) y emite el evento con el ID base (`:343`). `TutorialManager.TryAdvanceHarvestStepFromPhone` comprueba `InventoryManager.GetItemCount(itemID) > 0` con ese ID base (`TutorialManager.cs:141-147`). Si el inventario solo tiene `ing_*_congelado`, el conteo del ID base es 0 (alias distintos, `InventoryManager.cs:67-71`, `:73-113`): el paso 0 del tutorial podría no avanzar al comprar un perecedero en modo Directo. Riesgo estático; no ejecutado.
2. **Pedidos entregados acumulados.** `ClearDeliveredOrders` (`PhoneShopService.cs:693-703`) no se invoca desde ninguna escena/UI: cada compra directa o paquete reclamado queda en `phoneShopOrders` de forma indefinida, engordando el save y el ordenamiento de `GetOrders` (`:518-523`).
3. **Estados duplicados como productos.** `GetCatalog` carga todo `IngredientSO` comprable (`PhoneShopService.cs:68-82`). Hay variantes del mismo alimento como productos separados: `ing_tomate` (`buyPrice: 6`), `ing_tomate_lavado` (8), `ing_tomate_congelado` (7) e `ing_tomate_picado` (6), todas con `buyPrice` en su línea 38 y `unlockLevel` en la 40. `ing_tomate_picado` es ingrediente de 12 recetas (p. ej. `rec_completo_italiano.asset:30`), por lo que aparece en el catálogo visible; la congelada aparece al tener stock (`PhoneShopService.cs:113-118`).
4. **Carrito:** al pulsar `+` en el máximo de 20 unidades, `SetQuantity` devuelve un mensaje que la UI ignora (`PhoneUIController.cs:2484-2488`; `PhoneCartService.cs:91-95`): el usuario no recibe feedback del límite.
5. **Texto de precio en tarjeta de producto** (`PhoneUIController.cs:2141-2150`) no usa `resizeTextForBestFit`; con insignia de descuento puede requerir dos líneas en un rectángulo de ~27 px y truncarse. No verificable sin ejecutar.
6. **`View.Producto`** existe en el enum (`PhoneUIController.cs:50`) pero no se usa en ningún flujo.

---

## 5. Recomendaciones priorizadas

1. **Definir la fuente de verdad del recargo de paquete:** o se cobra `+5` monedas (R11 y documentación) o se actualiza R11/documentación y la etiqueta a `$1.500`. Hoy código y pruebas dicen `1500`, pero la UI y R11 dicen `+5`.
2. **Corregir la etiqueta de aceleración** a `$1.200` (o cambiar `ExpressAccelerationCost` a 5).
3. **Decidir e implementar el buzón físico** (colocar `PhoneParcelPickup` en escena con arte) o corregir la documentación para indicar que el paquete se retira desde la app Paquetes.
4. **Contar stock por familia entregada** (base + variantes congelada/lavada/picada) o mostrar el stock de la variante que realmente se entrega, para que la tarjeta no diga “Sin stock” tras comprar.
5. **Unificar la fuente de nivel** (nivel efectivo) entre visibilidad y compra, y decidir si el stock debe saltarse el `unlockLevel`.
6. **Reordenar `MatchesCategory`:** evaluar primero categorías explícitas (`Procesado`, `Carnico`, `Aderezo`, etc.) y después las heurísticas por nombre; añadir píldoras `Semillas`/`Decoracion` o mapearlas a una existente.
7. **Deshabilitar visual y funcionalmente** `Comprar` y `Confirmar compra` cuando no alcancen las lukas (hoy solo cambian de color).
8. **Tutorial:** validar la variante entregada o usar el conteo normalizado por familia antes de decidir si el paso 0 avanzó.
9. **Limpiar pedidos entregados** periódicamente (`ClearDeliveredOrders`) para acotar el tamaño del save.

---

## 6. Limitaciones de esta auditoría

- Es **estática**: no se ejecutó Unity, no se compilaron escenas y no se hicieron pruebas de juego. Los defectos visuales (truncado de texto, solapamientos) quedan como riesgo, marcados como tales.
- Los números de línea corresponden al estado del repositorio al **2026-12-20**; informes anteriores citan líneas desplazadas por cambios posteriores.
- No se evaluaron assets serializados del Inspector que no estén en código (p. ej. asignación final de sprites o colliders del buzón), salvo las búsquedas de GUID indicadas.
