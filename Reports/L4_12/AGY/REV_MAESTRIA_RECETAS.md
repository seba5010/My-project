# REV_MAESTRIA_RECETAS

## Alcance revisado
- `Assets/_Projet/Scripts/Managers/RecipeMasteryManager.cs`
- `Assets/_Projet/Scripts/Managers/RecipeManager.cs`
- `Assets/_Projet/Scripts/UI/RecipeMasteryUI.cs`

Solo edité esos 3 archivos (más la prueba EditMode nueva). No toqué Cooking/, CookStationUI, Customers/, Table, Chair, Building/, Input/, Phone/, QuestManager, Workers/, arte, escenas, SaveData ni fórmulas de precios/tiempos. No ejecuté Unity. No hice git commit/push.

## Hallazgos verificados y corrección

### 1) Falso anuncio de receta nueva al sincronizar carga (corregido)
- **Evidencia:** `RecipeMasteryManager.LoadFromSaveData` llamaba `RecipeManager.EvaluateMasteryUnlocks()` al rehidratar (`Assets/_Projet/Scripts/Managers/RecipeMasteryManager.cs:119-130` antes del cambio). `RecipeManager.EvaluateMasteryUnlocks()` mostraba popup `📖 ¡Nueva Receta Desbloqueada!` cada vez que desbloqueaba una receta automática por maestría (`Assets/_Projet/Scripts/Managers/RecipeManager.cs:273-299` antes del cambio). En carga, ambos managers se suscriben a `OnLoadGame` (`RecipeMasteryManager.BindSaveManager` / `RecipeManager.BindSaveManager`) y el orden de handlers no está garantizado; además RecipeManager recarga su lista de desbloqueos en `HandleSaveLoaded` (`RecipeManager.cs:121-126`).
- **Riesgo real:** durante la carga/sincronización podía aparecer un popup de “nueva receta” para una receta ya conocida o ya desbloqueable por datos guardados, dependiendo del orden de carga. Encaja con “una receta ya conocida no se anuncia como nueva”.
- **Corrección mínima:** `EvaluateMasteryUnlocks` ahora recibe `bool announce = true` (compatibilidad hacia atrás; no hay usos en `Assets/_Projet/Scripts/Core/Editor/`) y solo muestra popup cuando `announce` es `true` (`RecipeManager.cs:273-302`). `LoadFromSaveData` de maestría llama `EvaluateMasteryUnlocks(false)` para sincronizar desbloqueos dependientes de maestría sin anunciar (`RecipeMasteryManager.cs:119-131`). También se agregó guarda `if (!IsInitialized) return;` en `EvaluateMasteryUnlocks` para evitar reevaluaciones tempranas antes de que RecipeManager termine su carga inicial.
- **No cambié firmas incompatibles:** solo parámetro opcional con valor por defecto.

## Verificaciones sin bug (no cambiadas)

- **Estrellas por plato servido se suman una vez:** `RecipeMasteryManager.RecordSuccessfulServing` deduplica por `transactionToken` y registra solo una vez (`RecipeMasteryManager.cs:319-356`). El caller real en gameplay pasa token de sesión (`CustomerController.cs:1947`, verificado por grep; fuera de alcance de edición).
- **Persistencia al guardar/cargar:** `PopulateSaveData` serializa `successfulServings` y `masteryStars` (`RecipeMasteryManager.cs:405-424`); `LoadFromSaveData/ReadRecords` rehidrata, conserva progreso máximo ante filas duplicadas y recalcula estrellas (`RecipeMasteryManager.cs:119-157`). `SyncToSave` marca dirty (`RecipeMasteryManager.cs:426-433`).
- **Desbloqueo por nivel/requiredLevel:** `CanUnlockRecipe` bloquea por `unlockLevel` efectivo y también por prerrequisitos de maestría (`RecipeManager.cs:174-209`). `OnPlayerLevelUp` y `LoadUnlockedRecipes` desbloquean recetas automáticas que cumplen requisitos (`RecipeManager.cs:143-173`, `211-231`).
- **Recetas no pedibles por falta de estación/ingredientes:** `IsRecipeOrderable` exige receta desbloqueada/no oculta/no intermedia y luego estación disponible o plato listo en mostrador, además de ingredientes obtenibles/comprables/producibles (`RecipeManager.cs:349-438`, `518-548`). `GetAvailableMenuRecipes` usa este filtro (`RecipeManager.cs:349-361`). No cambié la regla existente que considera ingredientes comprables como obtenibles (comentario de diseño en código).
- **Experimentación (botón Experimentar) sin consumir de más:** la lógica está en `Assets/_Projet/Scripts/Discovery/RecipeExperimentService.cs` / UI de cocina (fuera de alcance). Verifiqué por lectura que el servicio valida estación/técnica y `HasIngredients` antes de consumir, consume una sola vez y solo desbloquea al descubrir (`RecipeExperimentService.cs:154-244`). No vi bug que requiera cambio en los 3 archivos permitidos.
- **Historias que dan estrellas (ej. Historia 11) sincronizan bien:** al subir estrellas, `RecipeMasteryManager` emite `ReachRecipeStars`, `ReachTotalMasteryStars` y `MasterRecipe` (`RecipeMasteryManager.cs:366-390`), y expone `GetTotalMasteryStars/TotalStarsForSave` (`RecipeMasteryManager.cs:159-167,230-243`) usados por QuestManager. `story_11_maestria.asset` usa `ReachTotalMasteryStars` (5). Existe cobertura previa `PendientesB2B7EditModeTests` para Historia 11; no toqué QuestManager.

## Prueba EditMode agregada
- `Assets/_Projet/Scripts/Core/Editor/RecipeMasteryUnlockSyncEditModeTests.cs`
  - `EvaluateMasteryUnlocks_Silencioso_SincronizaSinMarcarRecetaConocidaComoNueva`: carga maestría y confirma desbloqueo dependiente por maestría sin necesidad de anuncio; la receta ya conocida permanece desbloqueada.
  - `EvaluateMasteryUnlocks_NoAnunciaNiDesbloqueaAntesDeInicializar`: evita reevaluación temprana antes de inicializar RecipeManager.
  - `RecordSuccessfulServing_PersisteYSeRehidrataSinDuplicarToken`: verifica dedupe por token y persistencia/rehidratación de servicios/estrellas.
  - `IsRecipeOrderable_ExcluyeSinEstacionOPreparacionYPermiteCuandoHayEstacion`: confirma que sin estación no es pedible y con estación sí.

## Validación
- No ejecuté pruebas/Unity (pedido explícito). Compilación/tests quedan para ejecución local en Unity por el usuario/Claude.
- Riesgo residual: no pude observar visualmente el popup en runtime; la corrección se verificó por inspección de flujo y por prueba EditMode de sincronización/estado.
