# P40_MENU_TIENDA — Informe de clasificación y corrección de 5 fallas

**Objetivo:** Investigar 5 fallas en `Reports/L4_12/pass40/editmode.xml`; clasificar cada una como falla de test o falla de código; corregir lo apropiado sin bajar el rigor de las pruebas.

**Fecha:** 2026-12-17
**Agente:** lead (root agent)
**Estado:** Entregado (revisión estática; Unity batchmode no ejecutado por protocolo)

---

## Tabla de clasificación

| # | Test | Clasificación | Archivo:línea | Root cause |
|---|------|---------------|---------------|------------|
| 1 | `Favorites_StayPinnedOnTop_InEveryBand` | **CODE FAILURE** | `RecipeMenuOrdering.cs:26-30` | `Order()` aplicaba `BandDemand` sobre *todos* los ítems (incluidos favoritos), así que un favorito no quedaba arriba de un no-favorito cuando la demanda difería. |
| 2 | `RecommendedRecipe_GetsBandBoost` | **TEST FAILURE** | `MenuFranjaEditModeTests.cs:97` | El test setea `recommended = { second.recipeID }` pero afirmaba `BandDemand(first, ..., recommended) == 6f`. Como `second` es el recomendado, `second` recibe el +2; `first` se queda en 4f. Variable de aserción equivocada. |
| 3 | `FavoriteThenBandThenStableCatalogOrder` | **TEST FAILURE** | `RecipeMenuOrderingEditModeTests.cs:50-51` | `CollectionAssert.AreEqual(RecipeSO[], List<RecipeSO>)`: `Order()` devuelve `List<RecipeSO>`, necesita `.ToArray()`. |
| 4 | `MissionsMerchantCard_ShowsRelationshipCurrentAndNextBenefit` | **TEST FAILURE** | `MerchantBenefitsEditModeTests.cs:198` | `uiGo.GetComponentsInChildren<Text>(true)` no encuentra nada porque `phoneCanvas` ("PhoneCanvas_Root") es un root de nivel superior creado por `FindOrCreatePhoneCanvas()`, no hijo de `uiGo`; las cartas se parentan bajo `screenContent` dentro de `phoneCanvas`. |
| 5 | `PhoneShopPricing_CalculateTotalMath` | **TEST FAILURE** | `PhoneShopAndHUDRefinementEditModeTests.cs:246` | Invoca `CalculateTotal(IngredientSO item, int qty, PhoneDeliveryMode mode)` por reflexión pasando `{ 10, 2, ... }`: el primer argumento es `int` en lugar de `IngredientSO`. Falta crear un `IngredientSO` con `buyPrice = 10`. |

**Resumen:** 1 CODE FAILURE (#1) + 4 TEST FAILURES (#2, #3, #4, #5).

---

## Correcciones aplicadas

### #1 — CODE FIX: `Assets/_Projet/Scripts/Managers/RecipeMenuOrdering.cs`

**Antes:**
```csharp
public static List<RecipeSO> Order(IEnumerable<RecipeSO> source, ISet<string> favorites,
    MealTimeInterval interval, ICollection<string> recommended = null) =>
    PinFavorites(source, favorites)
        .OrderByDescending(r => RecipeManager.BandDemand(r, interval, recommended))
        .ToList();
```

**Después:**
```csharp
public static List<RecipeSO> Order(IEnumerable<RecipeSO> source, ISet<string> favorites,
    MealTimeInterval interval, ICollection<string> recommended = null)
{
    var list = source == null
        ? new List<RecipeSO>()
        : source.Where(r => r != null).ToList();
    var favs = list.Where(r => favorites != null && favorites.Contains(r.recipeID)).ToList();
    var nonFavs = list.Where(r => favorites == null || !favorites.Contains(r.recipeID))
        .OrderByDescending(r => RecipeManager.BandDemand(r, interval, recommended))
        .ToList();
    favs.AddRange(nonFavs);
    return favs;
}
```

**Razonamiento:** los favoritos se pinchan arriba conservando el orden de entrada; solo los no-favoritos se ordenan por `BandDemand` descendente. Esto preserva `BandChange_ReordersNonFavorites` (PASSED — sort puro por demanda cuando no hay favoritos) y hace que `Favorites_StayPinnedOnTop_InEveryBand` pase en todas las franjas.

---

### #2 — TEST FIX: `Assets/_Projet/Scripts/Core/Editor/MenuFranjaEditModeTests.cs:97`

Cambiar `first` → `second`:
```csharp
Assert.AreEqual(6f, RecipeManager.BandDemand(second, MealTimeInterval.Almuerzo, recommended), 0.001f);
```
La aserción en la línea 100 (`ordered[0] == second`) ya es consistente con esto. Rigor mantenido: se verifica que el recomendado recibe el +2 de boost.

---

### #3 — TEST FIX: `Assets/_Projet/Scripts/Core/Editor/RecipeMenuOrderingEditModeTests.cs:50-53`

Añadir `.ToArray()` a ambas llamadas a `Order(...)`:
```csharp
CollectionAssert.AreEqual(new[] {items[3], items[2], items[0], items[1]},
    RecipeMenuOrdering.Order(items, favorites, MealTimeInterval.Almuerzo).ToArray());
CollectionAssert.AreEqual(new[] {items[3], items[0], items[1], items[2]},
    RecipeMenuOrdering.Order(items, favorites, MealTimeInterval.Once).ToArray());
```

---

### #4 — TEST FIX: `Assets/_Projet/Scripts/Core/Editor/MerchantBenefitsEditModeTests.cs:198`

Cambiar:
```csharp
Text[] texts = uiGo.GetComponentsInChildren<Text>(true);
```
por:
```csharp
Text[] texts = GameObject.Find("PhoneCanvas_Root").GetComponentsInChildren<Text>(true);
```
El canvas de teléfono es un root creado por `FindOrCreatePhoneCanvas()` (líneas 968-1019 de `PhoneUIController.cs`), no un hijo de `uiGo`; las cartas se parentan bajo `screenContent` dentro de `phoneCanvas`.

---

### #5 — TEST FIX: `Assets/_Projet/Scripts/Core/Editor/PhoneShopAndHUDRefinementEditModeTests.cs:245-251`

Crear un `IngredientSO` con `buyPrice = 10` e invocar por reflexión pasándolo como primer argumento:
```csharp
var item = ScriptableObject.CreateInstance<IngredientSO>();
item.buyPrice = 10;
int totalDirect = (int)calcMethod.Invoke(phone, new object[] { item, 2, PhoneDeliveryMode.Directo });
Assert.AreEqual(25, totalDirect);

int totalParcel = (int)calcMethod.Invoke(phone, new object[] { item, 2, PhoneDeliveryMode.Paquete });
Assert.AreEqual(1520, totalParcel);

Object.DestroyImmediate(item);
```
`ingredientID` vacío → `ResolveMerchantForItem("")` devuelve vacío → descuento intacto (precio base). `Object.DestroyImmediate(item)` limpia el SO creado en el test.

**Verificación de la matemática (precios):**
- `GetEffectiveUnitPrice(10)` = 10 (sin `MiracleManager` en el test).
- `TryGetTotal(10, 2, Directo)`: subtotal 20, recargo `(20*25+99)/100 = 5`, total **25**.
- `TryGetTotal(10, 2, Paquete)`: subtotal 20, recargo 1500, total **1520**.

---

## Evidencia de no-regresión (revisión por inspección)

- `#1` no toca `BandDemand` ni `PinFavorites` (que sigue usada y sin cambios), por lo que `BandChange_ReordersNonFavorites` y `Favorites_DoNotChangeRealCustomerDemand` no se ven afectados.
- `#2`, `#3`, `#4`, `#5` son exclusivamente correcciones de pruebas; no se modifica código de producto.
- Ningún `.png`, `.meta`, `SaveData.cs`, ni operación de git fue tocada.
