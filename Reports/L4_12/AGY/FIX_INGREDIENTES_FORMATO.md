# FIX_INGREDIENTES_FORMATO — Migración de campos YAML en 4 IngredientSO

- **Fecha**: 2026-12-23
- **Autorización**: Dueño (2026-12-23), restringido exclusivamente a los 4 archivos `.asset` detectados en `Reports/L4_12/AGY/QA_DATOS_RECETAS.md` sección 2.
- **Nota de ejecución**: No se ejecutó Unity ni se modificaron archivos `.meta`, sprites, escenas ni `SaveData`.

---

## 1. Verificación de esquema en `IngredientSO.cs` y `ChileEconomyPrices.cs`

1. **`Assets/_Projet/Scripts/ScriptableObjects/IngredientSO.cs` (líneas 109–112)**:
   Los nombres exactos de los campos serializados de economía son:
   - `public int buyPrice = 5;`
   - `public int sellPrice = 2;`
   - `public int unlockLevel = 1;`

2. **`Assets/_Projet/Scripts/Economy/ChileEconomyPrices.cs` (líneas 56–77, 150–167, 353–359, 415)**:
   - **SÍ sobrescribe los precios en tiempo de ejecución (`RuntimeInitializeOnLoadMethod(BeforeSceneLoad)` → `ApplyToLoadedResources()`)**:
     - `ChileEconomyPrices.IngredientUnitPrices` contiene entradas explícitas para los 4 ingredientes (normalizando el prefijo `ing_`):
       - `sal_mar: 80` → `buyPrice = 80`, `sellPrice = 26` (`Mathf.Min(Mathf.Max(0, 80 / 3), 79)`)
       - `aji_color: 200` → `buyPrice = 200`, `sellPrice = 66`
       - `comino_molido: 180` → `buyPrice = 180`, `sellPrice = 60`
       - `oregano_elqui: 150` → `buyPrice = 150`, `sellPrice = 50`
     - `ApplyToLoadedResources()` aplica `GetIngredientPortionPrice(ingredient.ingredientID, ingredient.buyPrice)` siempre que `ingredient.buyPrice > 0`.
     - Por lo tanto, en **EditMode / Inspector** ahora se leen los valores reales del `.asset` (`8/2`, `20/10`, `18/9`, `15/7`) en lugar de los valores por defecto de C# (`5/2`), mientras que en **runtime** `ChileEconomyPrices` continúa sobrescribiéndolos con los precios CLP 2026 (`80/26`, `200/66`, `180/60`, `150/50`).

3. **`Assets/_Projet/Scripts/Core/Editor/QaDatosRecetasEditModeTests.cs`**:
   - Se inspeccionaron las 431 líneas del archivo. Ninguno de los 4 ingredientes (`ing_sal_mar`, `ing_aji_color`, `ing_comino_molido`, `ing_oregano_elqui`) figuraba en ninguna lista de excepciones dentro de `QaDatosRecetasEditModeTests.cs`, por lo que no fue necesario modificar el archivo de pruebas.

---

## 2. Cambios realizados (Antes y Después)

### `Assets/_Projet/Resources/Ingredients/ing_sal_mar.asset`

**Antes:**
```yaml
  baseBuyPrice: 8
  baseSellPrice: 2
```

**Después:**
```yaml
  buyPrice: 8
  sellPrice: 2
```

### `Assets/_Projet/Resources/Ingredients/ing_aji_color.asset`

**Antes:**
```yaml
  baseBuyPrice: 20
  baseSellPrice: 10
```

**Después:**
```yaml
  buyPrice: 20
  sellPrice: 10
```

### `Assets/_Projet/Resources/Ingredients/ing_comino_molido.asset`

**Antes:**
```yaml
  baseBuyPrice: 18
  baseSellPrice: 9
```

**Después:**
```yaml
  buyPrice: 18
  sellPrice: 9
```

### `Assets/_Projet/Resources/Ingredients/ing_oregano_elqui.asset`

**Antes:**
```yaml
  baseBuyPrice: 15
  baseSellPrice: 7
```

**Después:**
```yaml
  buyPrice: 15
  sellPrice: 7
```
