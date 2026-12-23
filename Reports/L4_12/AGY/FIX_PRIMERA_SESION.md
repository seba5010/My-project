# Fix Primera Sesión (Riesgos 1 y 2 + Auditoría de Recetas Pedibles)

**Fecha:** 2026-12-22  
**Estado:** Entregada para revisión (sin ejecutar Unity ni `git`).

---

## Tarea 1 — Desajuste Starter Pack vs. Paso 1 del Tutorial (Riesgo 2)

- **Diagnóstico verificado:**
  - `TutorialManager.cs` (`GetMessageForStep`, paso `CookFirstDish`) indica tocar la **Cocina a Gas** y `TutorialTargetIndicator.cs` (`UpdateTargetForStep`) apunta a `StationType.Cocina` (`stove_01`).
  - `RestaurantBootstrap.cs:1104-1109` entregaba únicamente `ing_meat`, `ing_bread`, `ing_cheese`, `ing_strawberry` e `ing_potato` (`×5` c/u), ninguno de los cuales permite preparar una receta de plato de nivel 1 de `StationType.Cocina` (`rec_ensalada_chilena`, `rec_ramen`, `rec_sushi`, `rec_waffle`).
- **Decisión y justificación:**
  - Se eligió ampliar el starter pack en `RestaurantBootstrap.cs` con los ingredientes exactos para **2 platos** de `rec_ensalada_chilena` ("Ensalada Chilena Fresca", nivel 1, `StationType.Cocina`, `Automatico`, `!hiddenInV1`):
    - `ing_tomate_picado` ×4 (`2` por plato)
    - `ing_cebolla_picada` ×2 (`1` por plato)
  - Es la corrección más pequeña y coherente: mantiene el tutorial apuntando a la **Cocina a Gas**, conserva intactos los 5 ítems previos del starter pack y los precios, y permite completar el Paso 1 inmediatamente con un plato chileno de nivel 1.

---

## Tarea 2 — Auditoría `rec_dulce_papaya_elqui` / `ing_papaya_almibar`

- **Verificación de datos (`.asset`):**
  - `ing_papaya_almibar.asset` tiene `buyPrice: 0` **por diseño**, porque es un ingrediente intermedio elaborado en 3 pasos desde `ing_papaya_entera.asset` (`buyPrice: 70`, `unlockLevel: 4`):
    1. `ing_papaya_entera` (`buyPrice: 70`) → `prep_partir_papaya.asset` (`StationType.MesaPreparacion` = `5`) → `ing_papaya_partida`
    2. `ing_papaya_partida` → `prep_cortar_papaya.asset` (`StationType.MesaPreparacion` = `5`) → `ing_papaya_cortada` (`buyPrice: 0`)
    3. `ing_papaya_cortada` + `ing_azucar` (`buyPrice: 8`) + `ing_agua_potable` (`buyPrice: 4`) → `prep_almibar_papaya.asset` (`StationType.Cocina` = `0`) → `ing_papaya_almibar` (`buyPrice: 0`)
  - Luego `rec_dulce_papaya_elqui.asset` (`unlockLevel: 5`, `StationType.Cocina`) usa `ing_papaya_almibar` + `ing_lemon` (`buyPrice: 10`).
  - Por lo tanto, el hallazgo F1 de `AUDIT_RECETAS_PEDIBLES.md` sobre `rec_dulce_papaya_elqui` en sí es un **falso positivo** respecto a que sea imposible de abastecer (el script de auditoría exigió `buyPrice > 0` directo sin seguir la cadena de elaboración).
- **Corrección real aplicada en el filtro de recetas pedibles:**
  - `RecipeManager.IsRecipeOrderable` (y por extensión `GetAvailableMenuRecipes`, `ChooseOrderRecipe`, `GetRandomUnlockedRecipe` y `CustomerController`) **no comprobaba** si los ingredientes o intermedios de una receta eran comprables, estaban en inventario o tenían una estación/receta de elaboración activa.
  - Se añadieron `AreIngredientsObtainable` y `CanObtainOrProduceIngredient` en `RecipeManager.cs` (con protección contra ciclos) para verificar recursivamente que cada ingrediente requerido cumpla al menos una condición:
    1. Comprable (`buyPrice > 0` y no `PreservationState.Descompuesto`).
    2. Stock suficiente en `InventoryManager.Instance`.
    3. Producible mediante una `RecipeSO` de elaboración desbloqueada (`outputIngredient != null`) con estación activa (`HasAvailableStationFor`).
    4. Producible mediante una `CraftingRecipeSO` válida (`CraftOutputKind.Ingredient`) aceptada por un `ApplianceWorkstation` activo.
  - Así, `rec_dulce_papaya_elqui` sigue siendo pedible cuando `Cocina` y `MesaPreparacion` están activas, y se bloquea automáticamente si falta la estación intermedia o si cualquier otra receta depende de un insumo sin compra ni producción posible.

---

## Tarea 3 — Aviso de Modalidad `Paquete` en Paso 0 (Riesgo 1)

- **Cambios de solo texto (sin alterar precios, tiempos ni lógica):**
  - `TutorialManager.cs`: `HarvestPhoneShopMessage` actualizado para indicar explícitamente: `"Con Paquete, espera 2 minutos y recógelo en la app Paquetes del teléfono."`
  - `PhoneShopService.cs`: mensajes de confirmación de compra unitaria (`TryOrder`) y de carrito (`TryCheckoutCart`) en modo `Paquete` actualizados para indicar `"Recógelo(s) en la app Paquetes del teléfono en 2 minutos"` (eliminando referencias ambiguas al buzón físico).
  - `PhoneUIController.cs`: texto de confirmación en `ShowOrderResult` y etiquetas de selección de `Paquete` en tienda/carrito actualizados a `"app Paquetes"` y `"2 minutos"`.

---

## Archivos Tocados y Pruebas

- `Assets/_Projet/Scripts/Core/RestaurantBootstrap.cs`
- `Assets/_Projet/Scripts/Managers/RecipeManager.cs`
- `Assets/_Projet/Scripts/Managers/TutorialManager.cs`
- `Assets/_Projet/Scripts/Phone/PhoneShopService.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs`
- `Assets/_Projet/Scripts/Core/Editor/PrimeraSesionFixEditModeTests.cs` (nuevo)
- `Reports/L4_12/AGY/FIX_PRIMERA_SESION.md` (nuevo)
- `Assets/_Projet/Documentation/AI_SESSION_LOG.md` (entrada agregada al final)
- **Unity EditMode/PlayMode:** `NOT_RUN` (prohibición explícita de ejecutar Unity).
