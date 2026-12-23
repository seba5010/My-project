# FIX UI Iconos (R27) — Hallazgos 1, 2, 4, 7, 10 y 11

- Fecha: 2026-12-22
- Regla aplicada: `AGENTS.md` R27 ("Blindaje contra Placeholders": si el sprite resuelto es nulo, `Image.enabled = false`; fallback canónico `Resources.Load<IngredientSO>("Ingredients/" + id).icon` cuando aplica).
- Auditoría de origen: `Reports/L4_12/AGY/AUDIT_UI_PLACEHOLDERS.md`.
- Alcance: únicamente los 5 archivos autorizados bajo `Assets/_Projet/Scripts/UI/`.
- Verificación: lectura y contraste en código contra el patrón canónico `PhoneUIController.ApplyShopIcon` (`PhoneUIController.cs:2069-2081`); búsqueda previa en `Assets/_Projet/Scripts/Core/Editor/` para comprobar que ninguna firma pública/privada invocada por tests cambia. **No se ejecutó Unity** (según instrucción). No se modificaron arte, escenas, `SaveData`, `QuestSO`, precios ni tiempos.

## Cambios aplicados

| Hallazgo | Archivo | Cambio mínimo |
| :--- | :--- | :--- |
| 1 | `InventoryUI.cs` (`CreateItemCard`) | `ing.icon` → si es nulo y `ingredientID` no está vacío, fallback canónico `Resources.Load<IngredientSO>("Ingredients/" + ing.ingredientID)?.icon`; si sigue nulo, `iconImg.enabled = false`. |
| 2 | `InventoryUI.cs` (`CreateFurnitureCard`) | `iconImg.sprite = furn.shopIcon; iconImg.enabled = iconImg.sprite != null;` (no aplica `IngredientSO`: es `FurnitureSO`). |
| 4 | `MarketUI.cs` (`CreateMarketCard`) | `ing.icon` → fallback canónico `Resources.Load<IngredientSO>("Ingredients/" + ing.ingredientID)?.icon`; si sigue nulo, `iconImg.enabled = false`. |
| 7 | `BuildUI.cs` (`PopulateCatalog`, tarjeta programática) | Se conserva `mysterySprite` primero y luego `item.shopIcon`; se añade `iconImg.enabled = iconImg.sprite != null` (no aplica `IngredientSO`: es `FurnitureSO`). |
| 10 | `QuestUI.cs` (`CreateQuestCard`) | `aq.questData.icon` → fallback canónico acotado a `QuestType.CollectIngredients` con `targetID` no vacío (`Resources.Load<IngredientSO>("Ingredients/" + targetID)?.icon`); si sigue nulo, `iconImg.enabled = false`. Para el resto de tipos de misión `targetID` puede ser `recipeID`, `cropID`, `miracleID`, etc., por lo que no se aplica un `IngredientSO` genérico. |
| 11 | `RecipeMasteryUI.cs` (`CreateRecipeMasteryCard`, `CreateRecipeClueCard`) | Nuevo helper privado estático `ResolveRecipeIcon(RecipeSO)`: `recipe.icon` → fallback canónico `Resources.Load<IngredientSO>("Ingredients/" + recipe.outputIngredient.ingredientID)?.icon` si existe salida intermedia → `recipe.finishedDishSprite`. En ambas tarjetas `img.sprite = ResolveRecipeIcon(recipe); img.enabled = img.sprite != null;`. |

Notas de seguridad:
- En ningún caso queda un `Image` habilitado con `sprite == null`.
- No se cambiaron firmas de métodos; los tests en `Assets/_Projet/Scripts/Core/Editor/` que referencian estas UIs (`AllInterfacesVerificationTest`, `HUDFixEditModeTests`, `MobilePassL403EditModeTests`, `BuildSystemEditModeTests`, `UatP0RegressionTests`, etc.) conservan sus expectativas (tamaños de fuente, `CreateQuestCard` por reflexión, `CreateFallbackModal`, `IsServableDish`).

## Hallazgos de ancho de texto (3, 5, 8) — no corregidos por no bastar el cambio mínimo solicitado

La instrucción autorizaba corregirlos **solo si bastaba con fijar un ancho mínimo de 250 px en el código que construye la fila**. Verificado en código: no basta, porque las tarjetas son más estrechas que 250 px y un texto de 250 px desbordaría la tarjeta y solaparía celdas vecinas:

- Hallazgo 3 (`InventoryUI.cs`): tarjetas de `145x160` (mueble, nombre `135x24`) y `140x150` (insumo, nombre `130x30`).
- Hallazgo 5 (`MarketUI.cs`): tarjeta `170x190`, nombre y stock de `150 px`.
- Hallazgo 8 (`BuildUI.cs`): tarjeta programática `130x130`, nombre anclado a todo el ancho de la tarjeta (`0..1`).

Corregirlos exigiría rediseñar el ancho de las tarjetas y de la grilla (`GridLayoutGroup`/layout del panel), fuera del ajuste mínimo autorizado. **Quedan pendientes** para una revisión de layout autorizada explícitamente.

## Otros hallazgos fuera de la tarea (pendientes / sin cambio)

- Hallazgo 6 (`BuildUI.cs`: `RectMask2D`/`ScrollRect` en `itemsContainer`) y hallazgo 9 (`PhoneUIController.cs`, archivo no permitido): no incluidos entre los hallazgos a corregir; documentados como pendientes.
- Hallazgos 12 y comprobaciones sin defecto: sin acción requerida según la auditoría.

## Estado

- 6/6 hallazgos asignados corregidos en código (1, 2, 4, 7, 10, 11).
- Pendiente validación visual/en Editor por parte del usuario (Unity no ejecutado en esta sesión).
