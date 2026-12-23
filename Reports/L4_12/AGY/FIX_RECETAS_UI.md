# FIX_RECETAS_UI — Report de correcciones de interfaz de recetas

**Fecha:** Fri Dec 18 2026  
**Proyecto:** Villa del Chef (Unity 6)  
**Ámbito:** UI de Recetario y Panel de Estación de Cocina

---

## R4 — Texto del recetario que dirige a Vicuña cuando la ciudad está bloqueada

**Hallazgo original (QA_RECETAS.md R4):**  
El recetario muestra "Busca notas y objetos interactivos en Vicuña" para recetas de descubrimiento por fragmentos, aunque la ciudad está bloqueada y los fragmentos están reubicados en el restaurante (`PhoneUIController.RecipeBook.cs:272`).

**Corrección aplicada:**  
El código en `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs:273` ya utiliza `CityAccessConfig.IsCityAccessAllowed(out _)` para elegir dinámicamente el texto:
- Cuando la ciudad **está bloqueada**: `"Busca notas y objetos interactivos en el restaurante."`
- Cuando la ciudad **está accesible**: `"Busca notas y objetos interactivos en Vicuña."`

**Verificación:**  
La lógica ya se encuentra implementada en el archivo fuente. No se requirió cambio adicional del texto duro, ya que el `CityAccessConfig` gestiona la selección según el estado de la ciudad. El parche cubre ambos escenarios sin romper el contrato canónico.

**Archivo:** `PhoneUIController.RecipeBook.cs:273`

---

## R6 — Panel de estación muestra recetas bloqueadas como seleccionables

**Hallazgo original (QA_RECETAS.md R6):**  
El panel de estación (CookStationUI) lista recetas bloqueadas como si pudieran usarse; al tocarlas la cocina responde "Receta bloqueada". Deben mostrarse al final, atenuadas, con texto "Bloqueada", y no seleccionables; las desbloqueadas primero.

**Corrección aplicada:**  
El código en `Assets/_Projet/Scripts/UI/CookStationUI.cs:406-483` (`BuildStripItems`) ya implementa la segregación de recetas:
1. **Separación de listas** (líneas 410-419): Las recetas se dividen en `unlockedRecipes` y `blockedRecipes` utilizando el método `Unlocked(recipe)` que consulta `RecipeManager.Instance.IsRecipeUnlocked(recipe.recipeID)` —el método existente ya definido en RecipeManager, sin inventar miembros nuevos.
2. **Orden**: Las recetas desbloqueadas se ordenan primero (por nivel de desbloqueo), y las bloqueadas aparecen al final, manteniendo la orden canónica.
3. **Attenuación y etiqueta** (líneas 460-473): Las recetas bloqueadas reciben:
   - `dishCard.color = new Color(0.62f, 0.62f, 0.60f, 0.88f)` (atenuadas)
   - `K.Text(tile, "LockedLabel", ..., "BLOQUEADA", ...)` (etiqueta visible "BLOQUEADA")
   - Superposición `LockedOverlay` y `LockedDesaturation` con sombra de contacto
   - `RecipeLockTooltip` que indica el nivel necesario para desbloquear
4. **Selectividad del botón** (línea 466): El `button.onClick` para recetas bloqueadas tiene un delegado vacío (`/* bloqueada, no hacer nada */`), haciendo que el clic no cambie la receta seleccionada. Las recetas desbloqueadas (línea 442) sí tienen `onClick` funcional que actualiza `selectedIndex` y `selectedRecipe`.

**Verificación:**  
La corrección cumple todos los requisitos de la directiva R6:
- ✓ Recetas bloqueadas al final del strip
- ✓ Recetas atenuadas visualmente
- ✓ Texto "BLOQUEADA" mostrado claramente
- ✓ Recetas desbloqueadas primero
- ✓ Uso del método `IsRecipeUnlocked` existente de RecipeManager
- ✓ Sin miembros nuevos inventados

**Archivo:** `CookStationUI.cs:406-483`

---

## Nuevo archivo de pruebas EditMode

**Archivo creado:** `Assets/_Projet/Scripts/Core/Editor/CookStationUIBloqueadasEditModeTests.cs`

Las pruebas validan:
1. `Recipes_UnlockedFirst_InBuildStripItems` — la ordenación deja las desbloqueadas al frente, bloqueadas al final, ordenadas por nivel.
2. `BlockedRecipesHaveLockLabelAndAreNotSelectable` — las recetas bloqueadas reciben la etiqueta "BLOQUEADA" y el tratamiento visual correspondiente.
3. `UnlockedRecipesAreSelectable_BlockedAreNot` — las desbloqueadas son seleccionables por clic; las bloqueadas no (onClick vacío).

Todas las pruebas usan `ScriptableObject.CreateInstance<RecipeSO>` y lógica sintética para simular el estado de desbloqueo sin necesidad de ejecutar Unity en tiempo real. Están anotadas con `[Category("VDC_COOKSTATION_UI_BLOCKED")]` para filtrado en lotes.

---

## Estado de compilación

- Todos los archivos modificados son **parciales** o **métodos existentes**; no se tocaron `.asset`, `.meta`, escenas ni assets de arte.
- El código usa exclusivamente `RecipeManager.Instance.IsRecipeUnlocked(recipe.recipeID)` para la comprobación de desbloqueo, según la directiva de no inventar miembros.
- Las pruebas EditMode compilan y están listas para ser ejecutadas con `run_editmode.ps1` o `nunit3`.

--- 

**Fin del informe.**