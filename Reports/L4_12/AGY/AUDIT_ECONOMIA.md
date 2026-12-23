# Auditoria Economica — Villa del Chef

**Entregable unico:** `Reports/L4_12/AGY/AUDIT_ECONOMIA.md`
**Ambito:** Sistema de precios, economia de monedas (CLP), telefonia, misiones y margen de recetas.
**Regla de trabajo:** SOLO LECTURA. No se ejecuta Unity, no se modifica codigo, no se toca git, no se borran archivos.
**Ruta base:** `D:\escritorio\juego creado\My project`
**Codigo:** `Assets/_Projet/Scripts/`  |  **Datos:** `Assets/_Projet/Resources/`

Todas las referencias usan el formato `archivo:línea`. Los montos son en CLP (pesos chilenos), salvo que se indique lo contrario.

---

## 1. Resumen ejecutivo

El sistema de precios de Villa del Chef se aplica en tiempo de ejecución mediante `ChileEconomyPrices.ApplyToLoadedResources()`, disparado en `RuntimeInitializeLoadType.BeforeSceneLoad`. Este mecanismo **sobrescribe** los precios de los assets ScriptableObject (ingredientes, recetas de cliente, muebles, cultivos, expansiones, trabajadores y catalogo telefonico) antes de que las tiendas carguen sus catalogos. No se mutan saldos guardados.

La economia se basa en una escala CLP 2026 con capital inicial de 250.000 CLP. Los ingredientes se compran a `buyPrice` y se venden a `buyPrice / 3` (sin arbitraje posible). Los platos de cliente se venden a `max(DishMenuPrices[id], costo_insumos × 1,7 + 40)` redondeado a centenas, lo que en la práctica siempre resuelve al valor del diccionario `DishMenuPrices` (es decir, asset sellPrice × 10). Los muebles se compran a `cost` y se venden a `cost / 2`.

Se identificaron **dos hallazgos de severidad Alta** (reventa de muebles sin control y `RestoreCoinsSnapshot` sin validacion), **uno de severidad Media** (telefonia: Paquete flat 1.500 CLP vs Directo +25% recargo sin limite claro de abuso) y varios hallazgos de severidad Baja/Informativa.

---

## 2. Mecanismo de precios en runtime

### 2.1 Punto de entrada y alcance

- `ChileEconomyPrices.cs` — clase estática `VillaDelChef.Economy.ChileEconomyPrices`, archivo: `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs`.
- `ApplyToLoadedResources()` se declara en la línea **337** y se ejecuta automaticamente en `BeforeSceneLoad` (líneas **407-408**).
- `InitialWorkingCapital = 250000` (línea **17**); `CatalogYear = 2026` (línea **18**); `SuggestedTipPercent = 10` (línea **19**).

### 2.2 Ingredientes (líneas 339-344)

Cada `IngredientSO` cargado de `Resources/Ingredients`:

- `buyPrice = GetIngredientPortionPrice(ingredientID, buyPrice)` — línea **342**.
- `sellPrice = Mathf.Min(buyPrice / 3, buyPrice - 1)` — línea **343**. Siempre menor que `buyPrice`, por lo que **no hay arbitraje** compra-venta de ingredientes.

### 2.3 Recetas / platos de cliente (líneas 345-348)

Solo las recetas **sin** `outputIngredient` son sobreescritas:

- `recipe.sellPrice = GetDishPrice(recipe)` — línea **347**.
- `GetDishPrice` (líneas **308-334**): si `recipe.outputIngredient != null` o el ID empieza con `prep_`, conserva `recipe.sellPrice` del asset (líneas **311-312**). Para recetas `rec_*`, busca en `DishMenuPrices[id]` (línea **315**); si falta, usa un fallback por categoria (Bebida 1200, Postre 1600, Acompanamiento 1500, default 3400, líneas **317-323**). Luego calcula un piso `costo_insumos × 1,7 + 40` redondeado a centenas (líneas **326-333**) y devuelve `Mathf.Max(target, RoundTo100(floor))` (línea **333**).

### 2.4 Muebles (líneas 349-354)

- `furniture.cost = GetFurniturePrice(furnitureID, category)` — línea **352**.
- `furniture.sellPrice = Mathf.Min(cost / 2, cost - 1)` — línea **353**. Ratio de reventa fijo del 50%.

### 2.5 Trabajadores (líneas 367-368)

- `worker.hireCost = 29300` — línea **368** (cargo de incorporacion, no sueldo diario).

### 2.6 Cultivos (líneas 355-360)

- `seedCost = RoundTo50(Mathf.Max(300, Ceil(harvestPrice × harvestAmount × 0,4)))` — línea **359**, donde `harvestPrice = Max(100, harvestIngredient.buyPrice)` o 250 por defecto (línea **358**).

### 2.7 Expansiones (líneas 361-366)

- `expansion.costGold` se asigna desde `ExpansionPrices[id]` cuando existe (líneas **364-365**).

### 2.8 Catalogo telefonico / proveedores (líneas 369-389)

Cada `VendorItemEntry` con `buyPrice > 0`:
- Si es item de inventario: `buyPrice = GetIngredientPortionPrice(itemID, buyPrice)` (línea **376**).
- Si es equipo: se resuelve a `FurniturePrices` (líneas **379-383**) o a `GetFurniturePrice(..., Decoracion)` para puertas/muros/suelos/plantas (líneas **384-386**); si no coincide, `Mathf.Max(25000, buyPrice * 500)` (línea **387**).

### 2.9 Misiones (líneas 391-404)

- Misiones `EarnCoins` con `requiredAmount < 15000` se fuerzan a `25000` (líneas **395-397**); `quest_earn_coins` reescribe su descripcion (líneas **398-399**).
- `ApplyQuestRewardBands(quests)` — línea **404**: reescala recompensas por banda con piso universal de 8.000 CLP (lineas **22**, **236**).

---

## 3. Diccionarios de precios base

### 3.1 IngredientUnitPrices (líneas 58-83)

Precios por porcion (CLP) usados por `GetIngredientPortionPrice`. Ejemplos relevantes para las recetas auditadas:

| ID | Precio (CLP) | ID | Precio (CLP) |
|---|---|---|---|
| flour | 140 | dough | 200 |
| sauce | 200 | cheese | 160 |
| bread | 80 | vienesa_cocida | 150 |
| chucrut | 80 | mayonesa | 50 |
| vacuno_frito | 480 | palta_molida | 100 |
| tomate_picado | 60 | cebolla_picada | 190 |
| aji_chileno | 100 | pollo_desmenuzado | 400 |
| cerdo_cocido | 520 | chancaca | 120 |
| flour_con_polvo | 140 | zapallo_lavado | 120 |

`GetIngredientPortionPrice` (líneas **150-168**): busca el ID normalizado (quita prefijo `ing_`, linea **150-148**); si no esta, intenta sufijos higienicos (`_congelada`, `_picada`, etc.) con `root × 1,1` redondeado a 50 (líneas **157-164**); fallback fijo de **650** para IDs no catalogados (línea **167**).

### 3.2 DishMenuPrices (líneas 84-106)

Precios de menu de platos de cliente (CLP). Ejemplos:

| ID (sin prefijo rec_) | Precio (CLP) |
|---|---|
| pan_amasado | 900 |
| pizza | 2200 |
| completo_completo | 1400 |
| as_italiano | 3050 |
| pebre | 1100 |
| ave_palta | 1950 |
| barros_jarpa | 2850 |
| sopaipillas | 800 |
| sopaipillas_pasadas | 1150 |

### 3.3 FurniturePrices (líneas 107-126)

Ejemplos:

| ID | Precio (CLP) |
|---|---|
| chair_wood | 18900 |
| counter_delivery | 36000 |
| table_wood | 36000 |
| table_dining_white | 36000 |
| stove_01 | 105000 |
| station_refrigerador | 105000 |
| grill_01 | 100000 |

`GetFurniturePrice` (líneas **288-306**): busca el diccionario; si no, prefijos especiales (`decor_tuliluffy` → 18200, `plant_`/`floor_` → 11700, `wall_` → 15600, líneas **292-294**); si no, fallback por categoria (Cocina 108000, Silla 22800, Mesa 36000, MesaEntrega 36000, Sembradero 29300, Decoracion 16300, default 26000, líneas **297-305**).

### 3.4 ExpansionPrices (líneas 127-130)

| Expansión | Precio (CLP) |
|---|---|
| exp_crafting | 220300 |
| exp_crops | 300000 |
| exp_kitchen | 476300 |
| exp_market | 551600 |
| exp_terrace | 359100 |

### 3.5 Bandas de recompensa de misiones (líneas 21-28, 193-213)

| Banda | Min (CLP) | Max (CLP) | Clasificacion |
|---|---|---|---|
| Diaria | 8000 | 20000 | `daily_` / categoria Diaria |
| Comerciante | 10000 | 30000 | categoria Comerciante / merchantID / isPartOfArc |
| Historia | 15000 | 45000 | `quest_hist_` / categoria Historia |
| Ninguna (piso) | 8000 | 8000 | `story_` y resto |

`ApplyQuestRewardBands` (líneas **224-253**) conserva el orden relativo dentro de cada banda; `story_` no cambia (solo piso y redondeo a 500, línea **236**).

---

## 4. Clientes y flujo de ingresos

- El cliente paga `orderedDish.sellPrice` en `CustomerController.cs:1595`.
- `EconomyManager.cs`:
  - `AddCoins(int amount, CoinSource source)` — líneas **193-212**. Bloquea `<= 0` (línea **195**), protege contra desbordamiento de `int` (línea **198**), persiste en `CurrentSave.coins` (líneas **200-203**), dispara `GameEvents.TriggerCoinsChanged` (línea **204**) y `RaiseCoinsEarned` salvo que `suppressEarnedBroadcast` (línea **205**).
  - `RecordServiceIncome(dishSale, regularTip, musicTip, otherBonuses, source)` — líneas **218-249**. Suma contadores de desglose, acumula total con proteccion de overflow (líneas **230-232**), suprime el evento consolidado de `AddCoins` para no duplicar ingresos (líneas **236-244**, comentario VDC-L3-03-DATA en **234**), y lanza eventos desglosados por origen (líneas **246-248**).
  - `RestoreCoinsSnapshot(int snapshotCoins)` — líneas **296-304**. Setea `coins = Mathf.Max(0, snapshotCoins)` **sin validar contra una transacción real**, persiste en el save y dispara el evento. Es un mecanismo de rollback sin comprobacion de integridad.
- Callers de `RestoreCoinsSnapshot`: `PhoneShopService.cs:325,337,514,666`; `SaveManager.cs:1199`; `MoteCartVendor.cs:118`; `VillaChefAuditMcpBridge.cs:1034,1050`.
- `AddCoins` excluye de progreso de mision `EarnCoins` las fuentes `Recompensa`, `Reembolso` y `VentaMueble` (línea **208**).

---

## 5. Telefonía — precios, descargos y recargos

### 5.1 PhoneShopModels.cs (líneas 59-60, 78-91)

- `DirectSurchargePercent = 25` — línea **59**.
- `ParcelFlatFee = 1500` — línea **60**.
- `DeliverySeconds = 120`, `MaxQuantity = 20`.
- `TryGetTotal`: entrega **Directo** = subtotal + 25% recargo; entrega **Paquete** (buzón) = subtotal + 1.500 CLP flat (líneas **78-91**).

### 5.2 PhoneMerchantPricing.cs (líneas 27-32)

Precio unitario final:
1. `miraclePrice = PhoneShopPricing.GetEffectiveUnitPrice(item.buyPrice)` — línea **30**.
2. `return MerchantBenefitsService.ApplyDiscountToPrice(item.ingredientID, miraclePrice)` — línea **31**.

### 5.3 MerchantBenefitsService.cs (descuento por relacion)

- Fuente unica de beneficios por relacion con comerciantes (VDC-L3-04), archivo: `Assets/_Projet/Scripts/NPC/MerchantBenefitsService.cs`.
- `MaxRelationshipLevel = 10` (línea **44**); `MaxDiscountPercent = VendorController.MaxRelationshipDiscountPercent` (línea **45**).
- `GetDiscountPercent(merchantID)` = `VendorController.CalculateRelationshipDiscountPercent(GetRelationshipLevel(merchantID))` — líneas **102-105**: **5% por nivel de relacion, tope 20%** (nivel 4).
- `ResolveMerchantForItem(itemID)` resuelve el comerciante dueño del producto desde los `VendorSO` de `Resources/Vendors` (líneas **202-225**); si varios lo venden, gana el de mayor relacion (mejor descuento para el jugador) y se desempata por ID (líneas **211-223**).
- `ApplyDiscountToPrice(itemID, basePrice)` devuelve el precio base intacto si no hay comerciante asociado (líneas **237-243**).

**Implicacion:** un jugador con relacion maxima (nivel 10, tope 20% descuento) paga un 20% menos en el telefono para los items de ese comerciante. Combinado con entrega Paquete (flat 1.500 CLP), el telefono puede ser un canal de abastecimiento barato para compras al por mayor (MaxQuantity 20).

---

## 6. Tabla de margen receta por receta (runtime)

Todos los precios abajo son **valores de runtime** tras `ApplyToLoadedResources()`: `sellPrice = DishMenuPrices[id]` (= asset sellPrice × 10), y el costo de insumos usa precios de porcion (`IngredientUnitPrices`, = asset buyPrice × 10).

`floor = RoundTo100(costo × 1,7 + 40)` (líneas 331-332). En todos los casos `DishMenuPrices > floor`, por lo que `sellPrice = DishMenuPrices`.

| Receta | Asset sellPrice | sellPrice runtime | Costo insumos (runtime) | Margen bruto (CLP) | Margen % |
|---|---|---|---|---|---|
| rec_pan_amasado | 90 | 900 | flour 140 + dough 200 = 340 | 560 | 62,2% |
| rec_pizza | 220 | 2200 | dough 200 + sauce 200 + cheese 2×160 = 720 | 1480 | 67,3% |
| rec_completo_completo | 140 | 1400 | bread 80 + vienesa_cocida 150 + chucrut 80 + mayonesa 2×50 = 410 | 990 | 70,7% |
| rec_as_italiano | 305 | 3050 | bread 80 + vacuno_frito 480 + palta_molida 100 + tomate_picado 60 + mayonesa 50 = 770 | 2280 | 74,8% |
| rec_pebre | 110 | 1100 | tomate_picado 60 + cebolla_picada 190 + aji_chileno 100 = 350 | 750 | 68,2% |
| rec_ave_palta | 195 | 1950 | bread 80 + pollo_desmenuzado 400 + palta_molida 100 + mayonesa 50 = 630 | 1320 | 67,7% |
| rec_barros_jarpa | 285 | 2850 | bread 80 + cerdo_cocido 520 + cheese 2×160 = 920 | 1930 | 67,7% |
| rec_sopaipillas | 80 | 800 | flour_con_polvo 140 + zapallo_lavado 120 = 260 | 540 | 67,5% |
| rec_sopaipillas_pasadas | 115 | 1150 | 260 + chancaca 120 = 380 | 770 | 67,0% |

**Observacion:** el piso de margen `costo × 1,7 + 40` nunca es vinculante porque `DishMenuPrices` lo supera en todas las recetas auditadas. El margen bruto oscila entre **62,2%** (pan_amasado) y **74,8%** (as_italiano). El costo de mano de obra, combustible y mermas no esta incluido en `costo_insumos` (solo se menciona el margen en el comentario de la línea **325**).

---

## 7. Ingredientes leídos (buy/sell en asset, buy×10 = precio economia)

Todos verificados: `sellPrice = buyPrice / 3`, siempre `< buyPrice` → **sin arbitraje**.

| ID | buy (asset) | sell (asset) | buyPrice runtime (×10) |
|---|---|---|---|
| ing_cheese | 16 | 5 | 160 |
| ing_mayonesa | 5 | 1 | 50 |
| ing_palta_molida | 10 | 3 | 100 |
| ing_bread | 8 | 2 | 80 |
| ing_cerdo_cocido | 52 | 17 | 520 |
| ing_cebolla_picada | 19 | 6 | 190 |

---

## 8. Muebles leídos (cost / sell = ratio 1/2, consistente)

| ID | cost (asset) | sell (asset) |
|---|---|---|
| table_wood | 5140 | 2570 |
| table_dining_white | 8710 | 4355 |
| chair_wood | 1890 | 945 |
| counter_delivery | 8130 | 4065 |
| stove_01 | 31240 | 15620 |
| station_refrigerador | 35790 | 17895 |

Nota: estos son los valores de los assets. En runtime, `ApplyToLoadedResources` los reemplaza por `GetFurniturePrice` (líneas 352-353), que para la mayoria de muebles de mesa/silla da 36000/18900 (diccionario FurniturePrices), no los valores de asset mostrados arriba. Esto indica que **los assets de mobiliario colocados en escena pueden tener costes distintos a los del diccionario de economia** hasta que se aplica la sobreescritura en runtime.

---

## 9. Recetas con outputIngredient (prep_*)

`GetDishPrice` (líneas **311-312**): si `recipe.outputIngredient != null` o el ID empieza con `prep_`, se **conserva `recipe.sellPrice` del asset** y no se aplica `DishMenuPrices` ni el piso de margen. Estas no son platos de cliente (son preparaciones intermedias), por lo que su precio de venta es el del asset original.

---

## 10. Hallazgos y severidad

### H-01 — Venta de mueble sin EarnCoins ni validacion (ALTA)

- **Archivo:línea:** `Economy/EconomyManager.cs:208` (exclusion de `VentaMueble` del progreso de mision), `Economy/EconomyManager.cs:296-304` (`RestoreCoinsSnapshot` sin validacion), `ScriptableObjects/FurnitureSO.cs:84-85` (costo por defecto 100, venta 50).
- **Descripcion:** Vender un mueble no registra ingreso ganado (`CoinSource.VentaMueble` esta excluido del progreso `EarnCoins`), y `RestoreCoinsSnapshot` puede reajustar el saldo arbitrariamente. Combinado, permite reventa repetitiva de muebles sin control de integridad.
- **Numeros:** `FurnitureSO` por defecto cost=100, sellPrice=50. En runtime, `sellPrice = cost / 2` (EconomyManager/ChileEconomyPrices línea 353).
- **Severidad:** Alta.
- **Recomendacion:** validar `RestoreCoinsSnapshot` contra una transacimiento origen y reconsiderar si `VentaMueble` debe contar para progreso de mision.

### H-02 — RestoreCoinsSnapshot setea saldo sin validar (ALTA)

- **Archivo:línea:** `Economy/EconomyManager.cs:296-304`.
- **Descripcion:** `coins = Mathf.Max(0, snapshotCoins)` sin comprobar que el snapshot corresponda a una transaccion real. Permite rollback/manipulacion de monedas.
- **Callers:** `PhoneShopService.cs:325,337,514,666`; `SaveManager.cs:1199`; `MoteCartVendor.cs:118`; `VillaChefAuditMcpBridge.cs:1034,1050`.
- **Severidad:** Alta.
- **Recomendacion:** agregar validacion de integridad (firma, transaccion origen o rango permitido) antes de sobreescribir el saldo.

### H-03 — Telefonía: Paquete flat 1.500 CLP vs Directo +25% sin límite claro de abuso (MEDIA)

- **Archivo:línea:** `Phone/PhoneShopModels.cs:59-60` (`DirectSurchargePercent = 25`, `ParcelFlatFee = 1500`), `Phone/PhoneShopModels.cs:78-91` (`TryGetTotal`), `Phone/PhoneMerchantPricing.cs:27-32` (precio final con descuento de relacion).
- **Descripcion:** Para subtotales mayores a 6.000 CLP, la entrega Paquete (flat 1.500) es mas barata que Directo (25% proporcional). No hay limite claro de frecuencia ni de monto acumulado; el unico tope es `MaxQuantity = 20` por entrada. Con descuento de relacion (tope 20%, `MerchantBenefitsService.cs:45,102-105`) el abuso se amplifica.
- **Severidad:** Media.
- **Recomendacion:** definir un tope de uso del canal Paquete y/o un recargo minimo proporcionado.

### H-04 — GetIngredientPortionPrice fallback fijo 650 para IDs no catalogados (BAJA)

- **Archivo:línea:** `Economy/ChileEconomyPrices.cs:167`.
- **Descripcion:** Cualquier ingrediente no presente en `IngredientUnitPrices` recibe precio fijo 650, lo que puede generar precios incoherentes o inflacion por doble inicializacion (el comentorio de la linea 167 busca evitarla, pero el valor fijo es arbitrario).
- **Severidad:** Baja.

### H-05 — Fallbacks por categoria en GetFurniturePrice pueden no coincidir con el asset (BAJA)

- **Archivo:línea:** `Economy/ChileEconomyPrices.cs:296-305`.
- **Descripcion:** Muebles sin entrada en `FurniturePrices` reciben valores fijos por categoria (Cocina 108000, Silla 22800, Mesa 36000, etc.) que pueden diferir del costo del asset y generar inconsistencias entre el catalogo visual y el precio pagado.
- **Severidad:** Baja.

### H-06 — Recetas de cliente: piso de margen nunca vinculante (INFORMATIVA)

- **Archivo:línea:** `Economy/ChileEconomyPrices.cs:308-334`.
- **Descripcion:** `sellPrice = max(DishMenuPrices[id], RoundTo100(costo × 1,7 + 40))`. En las 9 recetas auditadas, `DishMenuPrices` domina siempre, por lo que el diseno de margen bruto para operacion, mermas y salarios (comentario linea 325) no se aplica en la práctica.
- **Numeros:** margen bruto real 62,2% - 74,8% (seccion 6).
- **Severidad:** Informativa (diseno intencional).

### H-07 — Sin arbitraje de ingredientes (INFORMATIVA / positivo)

- **Archivo:línea:** `Economy/ChileEconomyPrices.cs:343` (`sellPrice = buyPrice / 3`, acotado a `buyPrice - 1`).
- **Descripcion:** `sellPrice` siempre es estrictamente menor que `buyPrice`; no es posible comprar y revender ingredientes con ganancia.
- **Severidad:** Informativa (control adecuado).

### H-08 — Misiones EarnCoins forzado a 25.000 CLP y piso universal 8.000 (INFORMATIVA)

- **Archivo:línea:** `Economy/ChileEconomyPrices.cs:395-399` (forzado a 25.000), líneas **22-28** y **234-237** (bandas y piso).
- **Descripcion:** Cualquier mision `EarnCoins` con `requiredAmount < 15000` se reescala a 25.000; `ApplyQuestRewardBands` aplica piso universal de 8.000 y bandas Diaria/Comerciante/Historia.
- **Severidad:** Informativa.

---

## 12. Conclusión

La economia de Villa del Chef esta centralizada en `ChileEconomyPrices.cs` y se aplica determinísticamente en `BeforeSceneLoad` (línea 407-408), sobrescribiendo precios de assets sin mutar saldos. Los controles de venta (ingredientes a /3, muebles a /2) son consistentes y evitan arbitraje. Los puntos críticos de integridad son `RestoreCoinsSnapshot` (EconomyManager.cs:296-304, sin validacion) y la reventa de muebles excluida de `EarnCoins` (EconomyManager.cs:208), ambos de severidad Alta. La telefonía presenta un incentivo estructural al canal Paquete (flat 1.500 CLP vs +25% Directo) que, sin límites de uso, merita revisión (severidad Media).

---

**Referencias de ruta para el reporte**
- Reporte: `Reports/L4_12/AGY/AUDIT_ECONOMIA.md`
- Precios: `Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs`
- Venta cliente: `Assets/_Projet/Scripts/Customers/CustomerController.cs:1595`
- Economia: `Assets/_Projet/Scripts/Economy/EconomyManager.cs`
- Telefonía: `Assets/_Projet/Scripts/Phone/PhoneShopModels.cs:59-60`, `Assets/_Projet/Scripts/Phone/PhoneMerchantPricing.cs:27-32`, `Assets/_Projet/Scripts/Phone/PhoneShopService.cs:325,337,514,666`
- Beneficios comerciante: `Assets/_Projet/Scripts/NPC/MerchantBenefitsService.cs`
- Recetas: `Assets/_Projet/Resources/Recipes/*.asset`
- Ingredientes: `Assets/_Projet/Resources/Ingredients/*.asset`
- Muebles: `Assets/_Projet/Resources/Furniture/*.asset`
