# QA_RECETARIO_MAESTRIA

Revisión estática y pruebas EditMode del 23 de diciembre de 2026 sobre `RecipeMasteryUI`, recetario del teléfono (`PhoneUIController.RecipeBook`), `RecipeManager` y `RecipeMasteryManager`, tras los cambios de `Reports/L4_12/AGY/QA_GUARDADO_IDA_VUELTA.md`.

## Resumen de casos revisados

| Caso | Estado | Hallazgo y resolución |
|---|---|---|
| 1. Recetas bloqueadas muestran nivel o estación faltante en vez de cuadro vacío | Corregido | En `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs` (`CreateRecipeClueCard`), las recetas automáticas con `unlockLevel <= 1` bloqueadas por maestría caían en el texto genérico de explorar la villa y omitían la estación. Se integró `RecipeManager.Instance.CanUnlockRecipe(recipe, out lockReason)` junto con `FormatStationName(recipe.requiredStation)`. En `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs` (`CreateBookRecipeRow`), cuando `CanUnlockRecipe` devuelve un motivo específico distinto al nivel, se muestra ese requisito junto a `DishStationName(recipe.requiredStation)`. |
| 2. Las estrellas suben con platos servidos y no con preparaciones sin servir | Verificado sin bugs | `RecipeMasteryManager.RecordDishPrepared` no acredita progreso, `RecordSuccessfulServing` incrementa `successfulServings` y recalcula `masteryStars`, y `ReadRecords` mantiene `0` servicios cuando `completedBatches > 0` y `successfulServings == 0`. `RecipeMasteryUI` y `PhoneUIController.RecipeBook` (`BookStars`) leen `GetStars` / `GetServings` de `RecipeMasteryManager`. |
| 3. Números de pantalla coinciden con lo guardado tras cargar | Verificado sin bugs | `RecipeMasteryManager.HydrateRecords` / `LoadFromSaveData` restaura `successfulServings` y `masteryStars` y `RecipeManager.HandleSaveLoaded` sincroniza antes de reconstruir `unlockedRecipeIDs`. `RecipeMasteryUI.RefreshUI` y `PhoneUIController.ShowRecipeBook` leen los valores hidratados. |
| 4. Receta nueva desbloqueada al subir de nivel aparece sin reiniciar | Corregido | `RecipeManager` se suscribía a `GameEvents.OnLevelUp` en `Start()`, después de `RecipeMasteryUI.Awake()`, por lo que `RecipeMasteryUI.HandleLevelUp` refrescaba antes de que `unlockedRecipeIDs` se actualizara. Además, `PhoneUIController` no refrescaba `View.Recetario` ni `View.Carta` al desbloquear recetas. Se movió la suscripción de `RecipeManager` a `Awake()` (manteniendo idempotencia en `Start()`) y se añadió `NotifyRecipeCatalogChanged()` para refrescar `RecipeMasteryUI` y `PhoneUIController.RefreshRecipeViewsIfOpen()`. |
| 5. Textos no truncados en móvil (mínimo 14 pt) | Corregido | Todos los textos usan `>= 14 pt` (`14 pt` mínimo en `RecipeMasteryUI` y `15 pt` vía `Mathf.Max(15, size)` en `PhoneUIController.AddLabel`). Se ampliaron alturas de tarjeta y etiquetas para evitar truncamiento con `VerticalWrapMode.Truncate` y escala grande (`VDC_TextScale`): en `RecipeMasteryUI`, `MasteryCard` pasó de `114` a `132`, `ClueCard` de `100` a `116` y `Summary` de `26` a `36`; en `PhoneUIController.RecipeBook`, `CreateBookRecipeRow` amplió `rowHeight` (`112`/`132`/`168`) y `preferredHeight` de título (`48`), detalle (`54`/`36`) y estación (`44`). |

## Archivos modificados y agregados

- `Assets/_Projet/Scripts/Managers/RecipeManager.cs`
- `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.cs`
- `Assets/_Projet/Scripts/UI/PhoneUIController.RecipeBook.cs`
- `Assets/_Projet/Scripts/Core/Editor/QaRecetarioMaestriaEditModeTests.cs` (nuevo)

No se modificaron `SaveData`, fórmulas de estrellas/economía, recompensas, escenas, arte, `NightVariantController`, `WindowLightController`, `StallVisualStateController`, `QuestManager` ni `SaveManager`.

## Pruebas EditMode y verificación

Se agregó `Assets/_Projet/Scripts/Core/Editor/QaRecetarioMaestriaEditModeTests.cs` (`[Category("VDC_QA_RECETARIO_MAESTRIA")]`) con un `MemorySaveManager` en memoria que serializa/deserializa JSON sin tocar rutas de disco ni el save real:

1. `RecetasBloqueadas_MuestranNivelOEstacionFaltante_EnMaestriaYRecetario`
2. `Estrellas_SubenConPlatosServidos_YNoConPreparacionesSinServir`
3. `NumerosEnPantalla_CoincidenConLoGuardadoTrasCargar`
4. `RecetaDesbloqueadaAlSubirDeNivel_ApareceSinReiniciar`
5. `TextosMovil_Minimo14PtYAlturasSuficientesSinTruncar`

Compilación verificada sin Unity mediante `python Reports/Dispatch/precompila.py` (código de salida `0`):
- `Assembly-CSharp`: 0 errores
- `Assembly-CSharp-Editor`: 0 errores
- `Jugador-PC`: 0 errores
- `Jugador-Android`: 0 errores

Unity no fue ejecutado por instrucción expresa; las pruebas EditMode quedan compiladas y listas para ejecutarse en el Test Runner de Unity.
