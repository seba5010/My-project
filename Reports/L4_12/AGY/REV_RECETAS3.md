# REV_RECETAS3 — Revisión estática de FIX_RECETAS2

**Fecha:** 2026-12-19  
**Alcance revisado (solo lectura):** `Assets/_Projet/Scripts/Managers/RecipeManager.cs`, `Assets/_Projet/Scripts/Cooking/ProductionContracts.cs`, `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs`, `Assets/_Projet/Scripts/UI/PhoneUIController.cs` (usos de recetas/estación), pruebas relacionadas `Assets/_Projet/Scripts/Core/Editor/Recetas2EditModeTests.cs`.  
**Restricciones respetadas:** sin git, sin borrar/mover, sin instalar paquetes, sin ejecutar Unity, sin editar escenas/.meta/arte/.asset. Solo se genera este informe.

## Evidencia de cambios revisados

- `RecipeManager.cs:92-106` define `GetEffectivePlayerLevel()` (máximo entre `SaveManager.CurrentSave.level` y `ProgressionManager.Instance.CurrentLevel`).
- `RecipeManager.cs:143` usa `GetEffectivePlayerLevel()` en `CanUnlockRecipe`.
- `RecipeManager.cs:336` usa `GetEffectivePlayerLevel()` en `IsRecipeOrderable` (corrige R8/QG-13 citado por FIX_RECETAS2).
- `ProductionContracts.cs:16-27` declara `ProductionProfiles.IsCraftApplianceStation(StationType)`.
- `ProductionContracts.cs:28-39` declara `ProductionProfiles.TryGetCraftApplianceType(StationType, out CraftingStationType)`.
- `PhoneUIController.RecipeBook.cs:9` incluye `using VillaDelChef.Cooking;`; `PhoneUIController.RecipeBook.cs:257-272` usa `IsCraftApplianceStation` para diferenciar texto de electrodoméstico vs estación.
- `PhoneUIController.cs:12` incluye `using VillaDelChef.Cooking;`; `PhoneUIController.cs:1506-1509,1532-1535` usa `IsCraftApplianceStation` para la ficha de plato.

## 1) Compilación (revisión estática)

**Veredicto: COMPILA = SÍ (por revisión estática; no se ejecutó compilación Unity por prohibición).**

No se detectaron errores de compilación en los cambios revisados:

- Los símbolos nuevos/usados existen: `ProductionProfiles.IsCraftApplianceStation` (`ProductionContracts.cs:16`) y `ProductionProfiles.TryGetCraftApplianceType` (`ProductionContracts.cs:28`).
- `GetEffectivePlayerLevel()` existe y es accesible dentro de `RecipeManager` (`RecipeManager.cs:97-106`).
- `IsRecipeOrderable` usa tipos/miembros presentes: `CookingStation.allActiveStations`/`AwaitingSurface` (`RecipeManager.cs:327-328`, `CookingStation.cs:17` hereda `GridObject`; `GridObject` define `AwaitingSurface`), `ApplianceWorkstation.Active/Object/Craft/AcceptsCraft` (`RecipeManager.cs:332-343`, `ApplianceWorkstation.cs:20,22-23,187`), `CraftingManager.Instance.allCraftRecipes` (`RecipeManager.cs:334`, `CraftingManager.cs:26`), `ProductionRecipeValidation.Valid` (`ProductionContracts.cs:92`), `CraftOutputKind.PreparedDish` (`CraftingRecipeSO.cs:22`).
- UI de recetas tiene `using VillaDelChef.Cooking;` donde usa `ProductionProfiles` (`PhoneUIController.RecipeBook.cs:9`, `PhoneUIController.cs:12`).
- La prueba existente cubre el contrato esperado de los métodos nuevos (`Recetas2EditModeTests.cs:343-361`).

## 2) Lógica solicitada

### A. "Un cliente de nivel 1 no debe pedir una receta cuya estación el jugador no tiene"

**Resultado: CUMPLE en el flujo normal de pedido.**

- Los pedidos usan `RecipeManager` (`CustomerController.cs:1347,1351,1355,2055,2075,2097,2108,2115,2121,2144,2176` llaman `GetRandomUnlockedRecipe/ChooseOrderRecipe/IsRecipeOrderable`).
- `IsRecipeOrderable` exige receta desbloqueada/no oculta/final (`RecipeManager.cs:321`) y solo devuelve `true` por estación/aparato si existe una estación física activa compatible y no en espera (`RecipeManager.cs:327-328`) o un `ApplianceWorkstation` activo que acepte una `CraftingRecipeSO` válida del plato (`RecipeManager.cs:332-345`). Sin estación/aparato no hay retorno `true` por esa vía.
- Para jugador nivel 1, el nivel efectivo se toma con `GetEffectivePlayerLevel()` (`RecipeManager.cs:97-106,336`), evitando el race Start/guardado del R8.

**Observación (baja, caso borde):** `RecipeManager.cs:322-325` devuelve `true` si ya hay un plato cocinado coincidente en el `DeliveryCounter`, aunque la estación ya no exista. No rompe "prepararlo" (ya está preparado) pero puede permitir servir/pedir algo ya listo sin estación presente.

### B. "`rec_cafe`, `rec_te`, `rec_tostadas` y `rec_bebida_*` deben poder prepararse o no ofrecerse"

**Resultado: CUMPLE con la data actual revisada.**

- Las recetas objetivo son finales, nivel 1 y usan estaciones craft: `rec_cafe` (`Recipes/rec_cafe.asset`: `recipeID rec_cafe`, `requiredStation 4`, `unlockLevel 1`, `outputIngredient` vacío), `rec_te` (`rec_te.asset`: `requiredStation 15`), `rec_tostadas` (`rec_tostadas.asset`: `requiredStation 14`), `rec_bebida_frutilla` (`rec_bebida_frutilla.asset`: `requiredStation 13`; análogo `rec_bebida_mandarina`, `rec_bebida_manzana` presentes en Resources).
- Existen `CraftingRecipeSO` válidas que producen esos platos: `craft_cafe.asset` (`requiredStation 10` Cafetera craft, `outputKind 1`, `resultDish -> rec_cafe`, `availableInRecipeBook 1`, `requiredPlayerLevel 1`), `craft_te.asset` (`requiredStation 11`, resultDish `rec_te`), `craft_tostadas.asset` (`requiredStation 9`, resultDish `rec_tostadas`), `craft_bebida_frutilla/mandarina/manzana.asset` (`requiredStation 8`, `outputKind 1`, resultDish correspondiente).
- Con esto, `IsRecipeOrderable` puede ofrecerlas cuando hay electrodoméstico craft activo que acepte la receta (`RecipeManager.cs:332-345`); si no hay electrodoméstico, no las ofrece. Esto coincide con lo pedido.
- La UI de recetas ya no las presenta como estación de cocina genérica: muestra "Se prepara en el electrodoméstico..." (`PhoneUIController.RecipeBook.cs:257-272`, `PhoneUIController.cs:1506-1509,1532-1535`).

## 3) Bugs / riesgos encontrados

1. **[Bajo] Bypass por plato ya listo en mostrador sin estación.** `RecipeManager.cs:322-325` retorna `true` si existe un plato cocinado listo en `DeliveryCounter` para la receta, antes de validar estación/aparato. Impacto: caso borde donde se puede considerar pedible/servable una receta cuyo aparato ya no está. No afecta la preparabilidad real (el plato ya existe).
2. **[Bajo/Preexistente] `UnlockRecipe` no valida reglas.** `RecipeManager.cs:274-283` desbloquea por ID sin comprobar `CanUnlockRecipe`/nivel/maestría/modo de descubrimiento. No es introducido por este fix, pero puede dejar recetas desbloqueadas que luego dependen de otros filtros.
3. **[Info] Verificación limitada a estática.** No se ejecutó compilación Unity ni tests en Play/EditMode por restricción del encargo; la conclusión de compilación se basa en inspección de símbolos, usos y tests existentes.

## 4) Conclusión

- **COMPILA:** **SÍ (estático)**.
- **Bloqueantes de compilación en cambios revisados:** ninguno detectado.
- **Lógica objetivo:** cumple para nivel 1 / ausencia de estación y para `rec_cafe`, `rec_te`, `rec_tostadas`, `rec_bebida_*` según código + data revisada, con una observación menor de borde (plato ya listo en mostrador).
