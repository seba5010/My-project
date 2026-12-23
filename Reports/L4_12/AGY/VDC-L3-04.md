# VDC-L3-04 · Relación con comerciantes con beneficios visibles

- **Agente**: subq (SubQ Savant 1.4 Free, vía opencode)
- **Fecha**: 2026-12-17
- **Estado**: `ENTREGADA_PARA_REVISION`
- **Ámbito**: beneficios de comerciantes en la tienda del teléfono, la app Misiones y VendorUI. Sin escenas, arte, `.meta`, `SaveData.cs` ni Git.

## 1. Lo que ya existía (verificado antes de tocar nada)

- `QuestManager.merchantRelationships` (0-10) y `merchantStoryChapters` (0-3) con persistencia en `SaveData.merchantRelationships` / `SaveData.merchantStoryChapters` (`SaveData.cs:293-294`). **No hizo falta persistir nada nuevo.**
- `VendorController.CalculateRelationshipDiscountPercent` (5% por nivel, tope 20%) y `ApplyRelationshipDiscount` (`VendorController.cs:72-87`), ya usados en compras de VendorUI.
- `VendorUI` mostraba relación, descuento y capítulo (`VendorUI.cs:635-641`) y `QuestManager.CompleteQuest` desbloqueaba `unlockedRecipeReward` al cobrar (`QuestManager.cs:1197-1200`) con aviso de esquina del cierre de arco (`QuestManager.cs:1240-1291`).
- La app Misiones del teléfono ya listaba ofertas de arco y misiones, pero **no mostraba la ficha de relación/beneficios** y la tienda del teléfono **no aplicaba ningún descuento de comerciante**.

No se duplicó el sistema de relación ni el de arcos: se completó la capa que faltaba.

## 2. Cambios

### 2.1 Fuente única de beneficios

- **NUEVO `Assets/_Projet/Scripts/NPC/MerchantBenefitsService.cs`**
  - `GetRelationshipLevel` lee `QuestManager` y, si no existe, `SaveData.merchantRelationships`.
  - `GetStoryChapter` hace lo propio con los capítulos.
  - `ResolveMerchantForItem` indexa los catálogos de los `VendorSO` de `Resources/Vendors` (mismo dato que usa VendorUI). Si varios comerciantes venden el producto gana el de mayor relación (mejor precio) con desempate ordinal, documentado en el código.
  - `ApplyDiscountToPrice` aplica el descuento de `VendorController` al precio recibido.
  - `GetBenefitInfo` reúne nivel, descuento actual, siguiente nivel, tope, capítulo, receta e ingrediente del cierre de arco.
  - Textos visibles: `FormatBenefitTitle`, `FormatCurrentBenefit`, `FormatNextBenefit`, `FormatArcBenefit`.

- **`QuestManager.cs:457-465`**: nuevo `GetArcClosingQuest(merchantID)` (mínimo cambio) que devuelve la última misión del arco ordenado, reutilizando el orden privado existente.

### 2.2 Tienda del teléfono

- **NUEVO `Assets/_Projet/Scripts/Phone/PhoneMerchantPricing.cs`**: precio unitario = Milagros (`PhoneShopPricing`) y después descuento de relación; `GetDiscountBadge` produce la etiqueta `−N% Comerciante`.
- **`PhoneShopService.cs:132` y `:256`**: el cobro real (compra directa y carrito) usa `PhoneMerchantPricing.GetEffectiveUnitPrice`.
- **`PhoneCartService.cs:158`**: la previsualización del total del carrito usa el mismo precio.
- **`PhoneUIController.cs`**:
  - `1749` y `2139-2144`: totales de la tarjeta seleccionada y del carrito.
  - `1800-1805` y `2000-2004`: precio unitario mostrado con etiqueta de descuento en la tarjeta destacada y en la grilla de productos.
  - `2212`: subtotal del carrito.
  - `2299-2304`: precio unitario y total por línea del carrito.

### 2.3 App Misiones del teléfono

- **`PhoneUIController.Missions.cs:291-296`**: con la pestaña Comerciantes activa se dibuja la sección de fichas.
- **`PhoneUIController.Missions.cs:544-586`**: `CreateMerchantBenefitsSection` crea una ficha por comerciante con:
  - nivel de relación (`Relación N/10`),
  - descuento actual (`Descuento actual: N% en su tienda`),
  - siguiente beneficio (`Siguiente (nivel N+1): M%`, con aviso de tope),
  - receta e ingrediente del cierre de arco (`Al cerrar su arco: …` o `¡Arco completo! …`).

### 2.4 VendorUI (ciudad)

- **`VendorUI.cs:558-576` y `586-595`**: relación y capítulo se leen de `MerchantBenefitsService` (misma fuente que el teléfono); la línea de vínculo ahora también muestra el beneficio del arco en una segunda línea (`38 px` de alto en `383`).
- **`VendorController.cs:117-123`**: `GetActiveRelationshipLevel` delega en `MerchantBenefitsService`, por lo que los precios de compra del puesto y de la UI usan la misma relación.

### 2.5 Herramientas de QA existentes

- **`Protocol26Uat.cs:789`** y **`VillaChefAuditMcpBridge.cs:1030`**: el costo esperado de la compra del teléfono se calcula con `PhoneMerchantPricing` para que la auditoría siga coincidiendo con el cobro real.

## 3. Supuestos

- **Producto → comerciante**: se resuelve por el catálogo `VendorSO` (`Resources/Vendors`). Los insumos que ningún `VendorSO` ofrece no reciben descuento y mantienen su precio base. Es la única atribución verificable sin inventar datos.
- **Empates**: si varios comerciantes venden el mismo insumo, se aplica el mejor descuento disponible (mayor relación) con desempate ordinal.
- **Ingrediente exclusivo**: no existe un campo dedicado. Se deriva de `QuestSO.targetID` de la misión de cierre cuando resuelve a un `IngredientSO`, igual que el mensaje de esquina existente (`QuestManager.BuildArcCompletionCornerMessage`). Se muestra como beneficio, **no** se regala ni se bloquea su venta.
- **Receta**: la entrega la hace el flujo existente de `CompleteQuest` + `RecipeManager.UnlockRecipe`; la prueba verifica que ocurra una sola vez.

## 4. Pendientes

- **Ingrediente exclusivo real**: para entregarlo o restringirlo haría falta un campo nuevo en `QuestSO` y persistencia adicional. `SaveData.cs` está fuera de alcance; queda descrito y no implementado.
- **No se ejecutó Unity ni la suite EditMode** (regla del encargo): compilación y corrida quedan para la revisión de Claude.
- El arte no se tocó; si falta algún icono para la ficha, lo hace Codex.

## 5. Tests (EditMode, nuevos)

`Assets/_Projet/Scripts/Core/Editor/MerchantBenefitsEditModeTests.cs` (categoría `VDC_L3_04_MERCHANT_BENEFITS`):

1. `PhoneShop_RelationshipDiscount_ChangesChargedPrice`: sin relación se cobra 125 (100 + 25% directo); con relación 2 (10%) el unitario baja a 90 y el cobro es 113; el guardado registra ambos `totalPaid`.
2. `MissionsMerchantCard_ShowsRelationshipCurrentAndNextBenefit`: relación 3 → la ficha muestra `Relación 3/10`, `Descuento actual: 15%` y `Siguiente (nivel 4): 20%`.
3. `ArcClosingQuest_DeliversRecipeExactlyOnce_AndShowsExclusiveBenefit`: al cobrar la misión de cierre se desbloquea la receta, se emiten una sola vez los eventos de completada y de recompensa, el guardado la contiene una sola vez y el segundo cobro no duplica nada; la ficha muestra `¡Arco completo!` con receta e ingrediente.

**Resultado**: `NOT_RUN` en esta sesión (sin Unity ni compilador). Verificación estática: relectura completa de cada archivo editado, `#if` cerrados, llaves balanceadas y solo tipos/métodos existentes (comprobados en el código).
