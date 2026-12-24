# AUDIT_CONGELAR_8 — Auditoría: ¿bloquea cocinar al congelar los 8 ingredientes?

- **Fecha**: 2026-12-24
- **Alcance (solo lectura)**: 8 ingredientes comprables originales y sus variantes de congelado/descongelado/lavado. Verificación de datos (`IngredientSO`) y de código de aceptación de variantes (`InventoryManager.NormalizeItemID`, `GetItemCountNormalized`, `HasIngredients`, `CookingStation.CanCook`).
- **Restricciones respetadas**: Sin modificar SO, scripts, `SaveData`, `QuestSO`, arte ni escenas. Sin `git commit/push`. Todo reside en `Assets/_Projet/`.
- **Origen**: `Reports/L4_12/AGY/QA_CADENA_FRIO.md`.
- **Destino (este archivo)**: `Reports/L4_12/AGY/AUDIT_CONGELAR_8.md`.

---

## 1. Resumen Ejecutivo

Se auditan los 8 ingredientes comprables cuyos ciclos `congelar -> descongelar` mutan el `ingredientID` (documentados en `QA_CADENA_FRIO.md`, sección 3.1). Todos tienen `buyPrice > 0` y todos descongelan a un ID distinto del original.

**Veredicto por ingrediente (¿bloquea cocinar al congelar?):**

| Original | buyPrice | Congelado | Descongelado (thawedVariant) | ¿Bloquea cocinar? | Motivo |
|:---|:---|:---|:---|:---|:---|
| `ing_cebolla` | 5 | `ing_cebolla_congelada` | `ing_cebolla_lavada` | **SÍ** (permanente) | `cebolla_lavada` ≠ `cebolla`; no hay ruta de vuelta a `cebolla`. |
| `ing_choclo` | 8 | `ing_choclo_congelado` | `ing_choclo_lavado` | **SÍ** (permanente) | `choclo_lavado` ≠ `choclo`; no hay ruta de vuelta a `choclo`. |
| `ing_lettuce_cosechada` | 6 | `ing_lettuce_congelada` | `ing_lettuce_lavada` | **SÍ** (permanente) | `lettuce_lavada` ≠ `lettuce_cosechada`. Sin recetas encontradas que pidan `ing_lettuce_cosechada`, pero el mecanismo bloquea si existieran. |
| `ing_meat` | 18 | `ing_vacuno_congelado` | `ing_carne_vacuno` | **NO** (recuperable) | Congelado `vacuno_congelado` ≠ `meat`, pero descongelado `carne_vacuno` → alias `meat` ≡ `ing_meat`. Al descongelar se recupera la capacidad de cocinar. |
| `ing_palta` | 10 | `ing_palta_congelada` | `ing_palta_lavada` | **SÍ** (permanente) | `palta_lavada` ≠ `palta`. Sin `RecipeSO` para palta (solo crafts), pero el mecanismo bloquea. |
| `ing_papa_lavada` | 7 | `ing_papa_congelada` | `ing_potato` | **SÍ** (permanente) | `potato` ≠ `papa_lavada`. No hay recetas encontradas que pidan `ing_papa_lavada`, pero el mecanismo bloquea. |
| `ing_tomate` | 6 | `ing_tomate_congelado` | `ing_tomate_lavado` | **SÍ** (permanente) | `tomate_lavado` ≠ `tomate`. |
| `ing_zapallo` | 24 | `ing_zapallo_congelado` | `ing_zapallo_lavado` | **SÍ** (permanente) | `zapallo_lavado` ≠ `zapallo`. |

**Resultado global**: 7 de 8 ingredientes bloquean la cocina de forma permanente al congelarse (el descongelado es un `_lavado`/`_lavada` que nunca coincide con el fresco). `ing_meat` es la excepción: su descongelado `ing_carne_vacuno` pasa por el alias `carne_vacuno → meat` y satisface recetas de `ing_meat`, por lo que solo bloquea temporalmente hasta descongelar.

---

## 2. Método y evidencia de código

### 2.1 Normalización de IDs — `InventoryManager.NormalizeItemID` (línea 122)

Solo **quita prefijos** (`ing_`, `ingredient_`, `ingrediente_`) y aplica **alias limitados**:
- `papa → potato`
- `carne_vacuno` / `vacuno → meat`
- `viena → vienesa`, `pan → bread`

**No quita sufijos** (`_congelado`, `_congelada`, `_lavado`, `_lavada`).

### 2.2 Conteo de inventario — `GetItemCountNormalized` (línea 164)

Normaliza el ID solicitado y recorre **todas** las entradas del inventario, normalizando cada clave almacenada y comparando por igualdad de normalizados. Una entrada cuya clave normalizada difiere del solicitado no cuenta.

### 2.3 Aceptación de ingredientes — `HasIngredients` (línea 252)

Normaliza cada `ingredientID` requerido y compara contra `GetItemCountNormalized`. Si el normalizado del requisito no coincide con el normalizado de nada en inventario, la receta no se considera disponible.

### 2.4 Puerta de cocina — `CookingStation.CanCook` (línea 282)

Línea 290:
```csharp
else if (InventoryManager.Instance == null || !InventoryManager.Instance.HasIngredients(recipe.requiredIngredients)) reason = "Faltan ingredientes";
```

`CanCook` rechaza con `"Faltan ingredientes"` cuando `HasIngredients` devuelve `false`. Por tanto, cualquier variante cuyo ID normalizado no coincida con el normalizado del ingrediente requerido hace que la estación no pueda cocinar esa receta.

### 2.5 Consecuencia directa

Para una receta que pide el fresco (p. ej. `ing_cebolla` → `cebolla`):
- `ing_cebolla_congelada` → `cebolla_congelada` ≠ `cebolla` ✗
- `ing_cebolla_lavada` → `cebolla_lavada` ≠ `cebolla` ✗

Ni el congelado ni el descongelado/lavado satisfacen la receta. Salvo carne (alias `meat`), no hay conversión implícita que devuelva el ID fresco.

---

## 3. Detalle por ingrediente

### 3.1 `ing_cebolla` (buyPrice 5) — BLOQUEA (permanente)

- Fresco: `ing_cebolla` → `cebolla`
- Congelado: `ing_cebolla_congelada` → `cebolla_congelada` ✗
- Descongelado: `ing_cebolla_lavada` → `cebolla_lavada` ✗
- No existe sufijo-stripping, ni `cebolla_lavada` es alias de `cebolla`.
- Impacto: cebolla participa en varias recetas (ver QA_CADENA_FRIO: `craft_caldo`, `craft_cebolla_picada`, `craft_lavar_cebolla` y recetas de cocina). Congelar la cebolla disponible impide cocinar esas recetas hasta recuperar cebolla fresca por otro medio.

### 3.2 `ing_choclo` (buyPrice 8) — BLOQUEA (permanente)

- Fresco: `ing_choclo` → `choclo`
- Congelado: `ing_choclo_congelado` → `choclo_congelado` ✗
- Descongelado: `ing_choclo_lavado` → `choclo_lavado` ✗
- Impacto: choclo participa en recetas (`craft_choclo_pastelera`, `craft_lavar_choclo`, etc.).

### 3.3 `ing_lettuce_cosechada` (buyPrice 6) — BLOQUEA (permanente); sin recetas confirmadas

- Fresco: `ing_lettuce_cosechada` → `lettuce_cosechada`
- Congelado: `ing_lettuce_congelada` → `lettuce_congelada` ✗
- Descongelado: `ing_lettuce_lavada` → `lettuce_lavada` ✗
- Nota: no se encontró `RecipeSO` que pida `ing_lettuce_cosechada` por su GUID en la recolección previa. El mecanismo de bloqueo sí aplica, pero el impacto práctico en recetas de cocina es 0 mientras no exista tal receta.

### 3.4 `ing_meat` (buyPrice 18) — NO bloquea (recuperable al descongelar)

- Fresco: `ing_meat` → `meat`
- Congelado: `ing_vacuno_congelado` → `vacuno_congelado` ✗ (el congelado en sí no satisface `ing_meat`)
- Descongelado: `ing_carne_vacuno` → `carne_vacuno` → alias `meat` ✓ ≡ `ing_meat`
- El descongelado de carne **sí** satisface recetas de `ing_meat` (`craft_caldo`, `craft_pino`, etc.). Por tanto congelar carne solo bloquea temporalmente; al descongelar se recupera la capacidad de cocinar.

### 3.5 `ing_palta` (buyPrice 10) — BLOQUEA (permanente); solo crafts

- Fresco: `ing_palta` → `palta`
- Congelado: `ing_palta_congelada` → `palta_congelada` ✗
- Descongelado: `ing_palta_lavada` → `palta_lavada` ✗
- Nota: no se encontró `RecipeSO` para palta, solo `CraftingRecipeSO` (p. ej. `craft_lavar_palta`, `craft_preparar_ing_palta_lavada`). El mecanismo bloquea, pero no afecta recetas de estación de cocina (no hay).

### 3.6 `ing_papa_lavada` (buyPrice 7) — BLOQUEA (permanente); sin recetas confirmadas

- Fresco: `ing_papa_lavada` → `papa_lavada`
- Congelado: `ing_papa_congelada` → `papa_congelada` ✗
- Descongelado: `ing_potato` → `potato` ✗ (el alias `papa → potato` solo aplica cuando la clave entera es `papa`; `papa_lavada` no califica, y `potato` ≠ `papa_lavada`)
- Nota: no se encontró `RecipeSO` que pida `ing_papa_lavada` por su GUID. El mecanismo bloquea, pero el impacto práctico en recetas de cocina es 0 mientras no exista tal receta.

### 3.7 `ing_tomate` (buyPrice 6) — BLOQUEA (permanente)

- Fresco: `ing_tomate` → `tomate`
- Congelado: `ing_tomate_congelado` → `tomate_congelado` ✗
- Descongelado: `ing_tomate_lavado` → `tomate_lavado` ✗
- Impacto: tomate participa en muchas recetas (`craft_aji_chileno`, `craft_ketchup`, `craft_lavar_tomate`, `craft_tomate_picado`, etc.).

### 3.8 `ing_zapallo` (buyPrice 24) — BLOQUEA (permanente)

- Fresco: `ing_zapallo` → `zapallo`
- Congelado: `ing_zapallo_congelado` → `zapallo_congelado` ✗
- Descongelado: `ing_zapallo_lavado` → `zapallo_lavado` ✗
- Impacto: zapallo participa en recetas (y cosecha de `crop_zapallo`).

---

## 4. Corrección de nombres de archivo (assets reales)

Los assets reales usan ortografía española:
- `ing_tomate_congelado.asset`, `ing_zapallo_congelado.asset`
- `ing_tomate_lavado.asset`, `ing_zapallo_lavado.asset`

(No `tomato` ni `zapallo_congelada`.)

---

## 5. Conclusión

De los 8 ingredientes auditados, **7 bloquean la cocina de forma permanente al congelarse** porque su descongelado es una variante `_lavado`/`_lavada` cuyo ID normalizado nunca coincide con el fresco requerido, y `NormalizeItemID` no elimina sufijos. El único que no bloquea de forma permanente es `ing_meat`, cuyo descongelado `ing_carne_vacuno` resuelve por alias a `meat` y satisface las recetas de `ing_meat` una vez descongelado.

Ingredientes que bloquean cocinar al congelar: `ing_cebolla`, `ing_choclo`, `ing_lettuce_cosechada`, `ing_palta`, `ing_papa_lavada`, `ing_tomate`, `ing_zapallo`.
Ingrediente que NO bloquea (recuperable): `ing_meat`.

**Nota de alcance**: este reporte evalúa el mecanismo de aceptación de variantes en código y datos SO. No modifica nada. Los casos `ing_lettuce_cosechada` y `ing_papa_lavada` se marcan como bloqueantes por mecanismo, aunque no se les haya encontrado `RecipeSO` consumidora en la recolección previa.
