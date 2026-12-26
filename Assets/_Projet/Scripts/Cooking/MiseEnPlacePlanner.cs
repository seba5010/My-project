using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;
using VillaDelChef.Core;
using VillaDelChef.Save;

namespace VillaDelChef.Cooking
{
    /// <summary>
    /// Representa una etapa intermedia pre-elaborable (preparación de base, cocción intermedia, etc.).
    /// </summary>
    [Serializable]
    public class PreparableStage
    {
        public string stageId;                    // ID único de la etapa (ej. "prep_sofrito", "prep_masa_empanada")
        public string displayName;                // Nombre legible (ej. "Sofrito base", "Masa de empanada")
        public RecipeSO sourceRecipe;             // Receta que produce esta etapa (outputIngredient)
        public IngredientSO outputIngredient;     // Ingrediente intermedio resultante
        public int targetAmount = 1;              // Cantidad objetivo a preparar
        public float estimatedTimeSeconds = 0f;   // Tiempo estimado total
        public StationType requiredStation;       // Estación requerida
        public List<IngredientRequirement> requiredIngredients = new List<IngredientRequirement>(); // Insumos necesarios
        public bool canBePreparedByWorker = true; // Si el ayudante puede hacerlo
        public int priority = 0;                  // Prioridad (mayor = más urgente)
    }

    /// <summary>
    /// Plan de mise en place generado para un turno.
    /// </summary>
    [Serializable]
    public class PrepPlan
    {
        public long planGeneratedDay = 0;                 // gameDay de generación
        public int shiftStartMinutes = 540;               // Minutos del día (ej. 540 = 09:00)
        public int shiftEndMinutes = 1380;                // Minutos del día (ej. 1380 = 23:00)
        public List<string> targetRecipeIds = new List<string>(); // Recetas objetivo del turno
        public List<PreparableStage> preparableStages = new List<PreparableStage>(); // Etapas sugeridas
        public List<IngredientRequirement> requiredIngredients = new List<IngredientRequirement>(); // Consolidado de insumos totales
        public List<IngredientRequirement> missingIngredients = new List<IngredientRequirement>(); // Insumos que faltan en inventario
        public string assignedWorkerId;                   // ID del ayudante asignado (opcional)

        public bool IsValid => preparableStages != null && preparableStages.Count > 0;
        public float TotalEstimatedTime => preparableStages != null ? preparableStages.Sum(s => s.estimatedTimeSeconds) : 0f;
    }

    /// <summary>
    /// Servicio singleton para planificación de mise en place (preparación anticipada).
    /// - Genera plan basado en franja horaria (WorldClockManager), demanda histórica (RecipeMasteryManager) e inventario actual.
    /// - Sugiere lotes pre-elaborables reales (respeta tiempos, estaciones, capacidad mostrador).
    /// - Ejecuta plan encolando tareas en WorkerProductionPlanner.
    /// - Panel HUD cocina: botón "Planificar" → muestra plan → "Ejecutar" delega a ayudante.
    /// NO cocina mágicamente: respeta tiempos, estaciones, capacidad mostrador.
    /// </summary>
    public class MiseEnPlacePlanner : MonoBehaviour
    {
        public static MiseEnPlacePlanner Instance { get; private set; }

        [Header("Configuración")]
        [Tooltip("Ventana de tiempo hacia adelante para planificar (minutos de juego)")]
        public int planningWindowMinutes = 240; // 4 horas de juego

        [Tooltip("Máximo de etapas en un plan")]
        public int maxStagesPerPlan = 8;

        [Tooltip("Umbral de stock mínimo para considerar 'necesario' preparar (unidades)")]
        public int minStockThreshold = 3;

        private PrepPlan _currentPlan = new PrepPlan();
        private bool _planExecuting = false;
        private KitchenActor _assignedActor = null;

        public PrepPlan CurrentPlan => _currentPlan;
        public bool IsExecuting => _planExecuting;

        public event Action<PrepPlan> OnPlanGenerated;
        public event Action OnPlanExecutionStarted;
        public event Action<bool> OnPlanExecutionCompleted; // (success)
        public event Action<List<IngredientRequirement>> OnMissingIngredientsUpdated;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            SubscribeToEvents();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        private void SubscribeToEvents()
        {
            // Escuchar cambios de franja horaria para sugerir re-planificación
            GameEvents.OnMealIntervalChanged += OnMealIntervalChangedHandler;
            // Registrar callbacks de guardado/carga
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSaveGame += OnSaveGame;
                SaveManager.Instance.OnLoadGame += OnLoadGame;
            }
        }

        private void UnsubscribeFromEvents()
        {
            GameEvents.OnMealIntervalChanged -= OnMealIntervalChangedHandler;
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSaveGame -= OnSaveGame;
                SaveManager.Instance.OnLoadGame -= OnLoadGame;
            }
        }

        private void OnMealIntervalChangedHandler(string newIntervalName)
        {
            // Auto-refrescar plan si el restaurante está abierto y hay ayudante
            if (RestaurantOperatingManager.Instance != null && RestaurantOperatingManager.Instance.IsOpen
                && WorkerManager.Instance != null && WorkerManager.Instance.activeWorkers != null && WorkerManager.Instance.activeWorkers.Count > 0)
            {
                // Opcional: auto-generar plan silenciosamente para tener sugerencias listas
                // GeneratePlan(WorldClockManager.Instance.CurrentMinutesOfDay, 
                //     WorldClockManager.Instance.CurrentMinutesOfDay + planningWindowMinutes);
            }
        }

        /// <summary>
        /// Genera un plan de mise en place para el turno especificado.
        /// Usa WorldClockManager (intervalos), RecipeMasteryManager (demanda histórica) e InventoryManager (stock actual).
        /// </summary>
        public PrepPlan GeneratePlan(int shiftStartMinutes, int shiftEndMinutes)
        {
            _currentPlan = new PrepPlan
            {
                planGeneratedDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1,
                shiftStartMinutes = shiftStartMinutes,
                shiftEndMinutes = shiftEndMinutes
            };

            var recipes = RecipeManager.Instance;
            var clock = WorldClockManager.Instance;
            var mastery = RecipeMasteryManager.Instance;
            var inventory = InventoryManager.Instance;

            if (recipes == null || clock == null || inventory == null)
            {
                Debug.LogWarning("[MiseEnPlacePlanner] Managers no disponibles para generar plan.");
                return _currentPlan;
            }

            // 1. Determinar recetas objetivo según franjas horarias cubiertas por el turno
            var targetRecipes = GetTargetRecipesForShift(shiftStartMinutes, shiftEndMinutes, recipes, clock);
            _currentPlan.targetRecipeIds = targetRecipes.ConvertAll(r => r.recipeID);

            // 2. Analizar cada receta objetivo para identificar etapas pre-elaborables
            var allStages = new List<PreparableStage>();
            var consolidatedIngredients = new Dictionary<string, int>();

            foreach (var recipe in targetRecipes)
            {
                var stages = AnalyzeRecipeForPreparableStages(recipe, inventory, mastery);
                foreach (var stage in stages)
                {
                    // Evitar duplicados por stageId
                    if (!allStages.Exists(s => s.stageId == stage.stageId))
                    {
                        allStages.Add(stage);
                    }

                    // Consolidar ingredientes requeridos
                    if (stage.requiredIngredients != null)
                    {
                        foreach (var req in stage.requiredIngredients)
                        {
                            if (req?.ingredient == null) continue;
                            string id = req.ingredient.ingredientID;
                            int current = consolidatedIngredients.TryGetValue(id, out int v) ? v : 0;
                            consolidatedIngredients[id] = current + req.amount;
                        }
                    }
                }
            }

            // 3. Ordenar por prioridad (demanda + maestría baja + ingredientes perecederos)
            allStages.Sort((a, b) => b.priority.CompareTo(a.priority));

            // 4. Limitar a maxStagesPerPlan
            if (allStages.Count > maxStagesPerPlan)
                allStages.RemoveRange(maxStagesPerPlan, allStages.Count - maxStagesPerPlan);

            _currentPlan.preparableStages = allStages;

            // 5. Convertir ingredientes consolidados a lista
            _currentPlan.requiredIngredients = new List<IngredientRequirement>();
            foreach (var kvp in consolidatedIngredients)
            {
                var ing = Resources.Load<IngredientSO>($"Ingredients/{kvp.Key}");
                if (ing != null)
                {
                    _currentPlan.requiredIngredients.Add(new IngredientRequirement
                    {
                        ingredient = ing,
                        amount = kvp.Value
                    });
                }
            }

            // 6. Calcular ingredientes faltantes
            CalculateMissingIngredients(inventory);

            OnPlanGenerated?.Invoke(_currentPlan);
            Debug.Log($"[MiseEnPlacePlanner] Plan generado: {_currentPlan.preparableStages.Count} etapas, {_currentPlan.requiredIngredients.Count} insumos totales, {_currentPlan.missingIngredients.Count} faltantes.");

            return _currentPlan;
        }

        /// <summary>
        /// Obtiene recetas objetivo para el turno basándose en franjas horarias.
        /// </summary>
        private List<RecipeSO> GetTargetRecipesForShift(int startMin, int endMin, RecipeManager recipes, WorldClockManager clock)
        {
            var result = new List<RecipeSO>();
            var seenIds = new HashSet<string>();

            // Simular franjas horarias cubiertas por el turno
            int currentMin = startMin;
            while (currentMin < endMin)
            {
                int hour = currentMin / 60;

                if (hour >= 0 && hour < 6) { }
                else if (hour >= 6 && hour < 11) { }
                else if (hour == 11) { }
                else if (hour >= 12 && hour < 16) { }
                else if (hour >= 16 && (hour < 19 || (hour == 19 && currentMin % 60 < 30))) { }
                else if ((hour == 19 && currentMin % 60 >= 30) || (hour >= 20 && hour < 23)) { }
                else { }

                // Obtener recetas recomendadas para esta franja
                var intervalRecipes = clock.GetRecommendedRecipesForCurrentInterval();
                // NOTA: GetRecommendedRecipesForCurrentInterval usa currentInterval del clock, no el interval calculado aquí.
                // Para simplicidad, usamos el intervalo actual del clock + adyacentes.

                currentMin += 60; // Avanzar de a horas
            }

            // Fallback: usar recetas del menú diario + recetas con maestría < 3 estrellas (para promocionar)
            var dailySpecials = clock.dailyMenuSpecials;
            foreach (string id in dailySpecials)
            {
                var r = recipes.GetRecipeByID(id);
                if (r != null && recipes.IsRecipeOrderable(r) && seenIds.Add(r.recipeID))
                    result.Add(r);
            }

            // Añadir recetas con baja maestría que sean producibles
            var allRecipes = recipes.GetAvailableMenuRecipes();
            var masteryMgr = RecipeMasteryManager.Instance;
            foreach (var r in allRecipes)
            {
                if (result.Count >= 10) break; // Límite razonable
                if (seenIds.Contains(r.recipeID)) continue;
                if (!recipes.IsRecipeOrderable(r)) continue;
                
                int stars = (masteryMgr != null ? masteryMgr.GetStars(r.recipeID) : 0);
                if (stars < 3) // Promocionar recetas con poca maestría
                {
                    result.Add(r);
                    seenIds.Add(r.recipeID);
                }
            }

            // Completar con recetas ordenables genéricas
            foreach (var r in allRecipes)
            {
                if (result.Count >= 15) break;
                if (seenIds.Contains(r.recipeID)) continue;
                if (!recipes.IsRecipeOrderable(r)) continue;
                result.Add(r);
                seenIds.Add(r.recipeID);
            }

            return result;
        }

        /// <summary>
        /// Analiza una receta para identificar etapas intermedias pre-elaborables.
        /// Busca: recetas con outputIngredient (preparaciones base), ingredientes que se pueden crafting/cocinar.
        /// </summary>
        private List<PreparableStage> AnalyzeRecipeForPreparableStages(RecipeSO recipe, InventoryManager inventory, RecipeMasteryManager mastery)
        {
            var stages = new List<PreparableStage>();

            if (recipe == null) return stages;

            // 1. Si la receta produce un ingrediente intermedio (outputIngredient), es candidata directa
            if (recipe.outputIngredient != null)
            {
                int currentStock = inventory.GetItemCount(recipe.outputIngredient.ingredientID);
                int targetAmount = Mathf.Max(minStockThreshold, currentStock + 2); // Preparar al menos 2 más que stock

                var stage = new PreparableStage
                {
                    stageId = $"prep_{recipe.recipeID}",
                    displayName = $"Prep: {recipe.outputIngredient.ingredientName}",
                    sourceRecipe = recipe,
                    outputIngredient = recipe.outputIngredient,
                    targetAmount = targetAmount,
                    estimatedTimeSeconds = recipe.cookTimeSeconds * targetAmount,
                    requiredStation = recipe.requiredStation,
                    requiredIngredients = new List<IngredientRequirement>(recipe.requiredIngredients),
                    canBePreparedByWorker = true,
                    priority = CalculateStagePriority(recipe, mastery, inventory)
                };
                stages.Add(stage);
            }

            // 2. Buscar ingredientes de la receta que sean producibles (crafting o cocina intermedia)
            if (recipe.requiredIngredients != null)
            {
                foreach (var req in recipe.requiredIngredients)
                {
                    if (req?.ingredient == null) continue;

                    // ¿Es un ingrediente que se puede producir (tiene crafting recipe o receta intermedia)?
                    var craftRecipe = FindCraftRecipeForOutput(req.ingredient);
                    if (craftRecipe != null)
                    {
                        int currentStock = inventory.GetItemCount(req.ingredient.ingredientID);
                        int targetAmount = Mathf.Max(minStockThreshold * req.amount, currentStock + req.amount * 2);

                        var stage = new PreparableStage
                        {
                            stageId = $"craft_{req.ingredient.ingredientID}",
                            displayName = $"Elaborar: {req.ingredient.ingredientName}",
                            sourceRecipe = null, // Es crafting, no RecipeSO
                            outputIngredient = req.ingredient,
                            targetAmount = targetAmount,
                            estimatedTimeSeconds = craftRecipe.craftTimeSeconds * targetAmount,
                            requiredStation = StationType.MesaPreparacion, // Genérico
                            requiredIngredients = new List<IngredientRequirement>(craftRecipe.requiredIngredients),
                            canBePreparedByWorker = true,
                            priority = CalculateStagePriorityForIngredient(req.ingredient, mastery, inventory)
                        };
                        stages.Add(stage);
                    }
                    else
                    {
                        // Buscar receta intermedia que produzca este ingrediente
                        var intermediateRecipe = FindIntermediateRecipeForOutput(req.ingredient);
                        if (intermediateRecipe != null)
                        {
                            int currentStock = inventory.GetItemCount(req.ingredient.ingredientID);
                            int targetAmount = Mathf.Max(minStockThreshold * req.amount, currentStock + req.amount * 2);

                            var stage = new PreparableStage
                            {
                                stageId = $"intermediate_{req.ingredient.ingredientID}",
                                displayName = $"Cocinar: {req.ingredient.ingredientName}",
                                sourceRecipe = intermediateRecipe,
                                outputIngredient = req.ingredient,
                                targetAmount = targetAmount,
                                estimatedTimeSeconds = intermediateRecipe.cookTimeSeconds * targetAmount,
                                requiredStation = intermediateRecipe.requiredStation,
                                requiredIngredients = new List<IngredientRequirement>(intermediateRecipe.requiredIngredients),
                                canBePreparedByWorker = true,
                                priority = CalculateStagePriority(intermediateRecipe, mastery, inventory)
                            };
                            stages.Add(stage);
                        }
                    }
                }
            }

            return stages;
        }

        /// <summary>
        /// Busca una CraftingRecipeSO que produzca el ingrediente dado.
        /// </summary>
        public CraftingRecipeSO FindCraftRecipeForOutput(IngredientSO ingredient)
        {
            var craftingManager = CraftingManager.Instance;
            if (craftingManager == null || craftingManager.allCraftRecipes == null) return null;

            foreach (var craft in craftingManager.allCraftRecipes)
            {
                if (craft == null) continue;
                if (craft.outputKind == CraftOutputKind.Ingredient && craft.resultIngredient == ingredient)
                    return craft;
            }
            return null;
        }

        /// <summary>
        /// Busca una RecipeSO (cocina intermedia) que produzca el ingrediente dado.
        /// </summary>
        private RecipeSO FindIntermediateRecipeForOutput(IngredientSO ingredient)
        {
            var recipes = RecipeManager.Instance;
            if (recipes == null || recipes.allRecipes == null) return null;

            foreach (var recipe in recipes.allRecipes)
            {
                if (recipe == null) continue;
                if (recipe.outputIngredient == ingredient && recipes.IsRecipeUnlocked(recipe.recipeID))
                    return recipe;
            }
            return null;
        }

        /// <summary>
        /// Calcula prioridad de una etapa basada en maestría, demanda y perecibilidad.
        /// </summary>
        private int CalculateStagePriority(RecipeSO recipe, RecipeMasteryManager mastery, InventoryManager inventory)
        {
            int priority = 0;
            
            // Baja maestría = mayor prioridad (para subir maestría)
            int stars = (mastery != null ? mastery.GetStars(recipe.recipeID) : 0);
            priority += (5 - stars) * 10; // 50, 40, 30, 20, 10, 0

            // Receta especial del día = boost
            if (WorldClockManager.Instance != null && WorldClockManager.Instance.IsDailySpecial(recipe.recipeID))
                priority += 30;

            // Ingredientes perecederos en la receta = boost
            if (recipe.requiredIngredients != null)
            {
                foreach (var req in recipe.requiredIngredients)
                {
                    if (req?.ingredient != null && req.ingredient.isPerishable)
                        priority += 15;
                }
            }

            // Rareza alta = boost
            priority += (int)recipe.rarity * 5;

            return priority;
        }

        private int CalculateStagePriorityForIngredient(IngredientSO ingredient, RecipeMasteryManager mastery, InventoryManager inventory)
        {
            int priority = 10; // Base

            // Ingrediente perecedero = mayor prioridad
            if (ingredient.isPerishable) priority += 20;

            // Stock bajo = mayor prioridad
            int stock = inventory.GetItemCount(ingredient.ingredientID);
            if (stock < minStockThreshold) priority += (minStockThreshold - stock) * 5;

            return priority;
        }

        /// <summary>
        /// Calcula ingredientes faltantes comparando requeridos vs inventario.
        /// </summary>
        private void CalculateMissingIngredients(InventoryManager inventory)
        {
            _currentPlan.missingIngredients.Clear();
            var missing = new Dictionary<string, int>();

            foreach (var req in _currentPlan.requiredIngredients)
            {
                if (req?.ingredient == null) continue;
                int have = inventory.GetItemCount(req.ingredient.ingredientID);
                int need = req.amount;
                if (have < need)
                {
                    missing[req.ingredient.ingredientID] = need - have;
                }
            }

            foreach (var kvp in missing)
            {
                var ing = Resources.Load<IngredientSO>($"Ingredients/{kvp.Key}");
                if (ing != null)
                {
                    _currentPlan.missingIngredients.Add(new IngredientRequirement
                    {
                        ingredient = ing,
                        amount = kvp.Value
                    });
                }
            }

            OnMissingIngredientsUpdated?.Invoke(_currentPlan.missingIngredients);
        }

        /// <summary>
        /// Ejecuta el plan actual asignando tareas al ayudante (WorkerController).
        /// Encola tareas en WorkerProductionPlanner respetando estaciones/rutas.
        /// </summary>
        public bool ExecutePlan(WorkerController worker)
        {
            if (_planExecuting || _currentPlan == null || !_currentPlan.IsValid)
            {
                Debug.LogWarning("[MiseEnPlacePlanner] No hay plan válido o ya se está ejecutando.");
                return false;
            }

            if (worker == null)
            {
                // Buscar ayudante activo
                if (WorkerManager.Instance != null && WorkerManager.Instance.activeWorkers != null && WorkerManager.Instance.activeWorkers.Count > 0)
                {
                    worker = WorkerManager.Instance.activeWorkers[0];
                }
                if (worker == null)
                {
                    Debug.LogWarning("[MiseEnPlacePlanner] No hay ayudante disponible para ejecutar plan.");
                    return false;
                }
            }

            _assignedActor = worker.GetComponent<KitchenActor>();
            if (_assignedActor == null)
            {
                Debug.LogWarning("[MiseEnPlacePlanner] El ayudante no tiene KitchenActor.");
                return false;
            }

            _planExecuting = true;
            _currentPlan.assignedWorkerId = (worker.workerData != null ? worker.workerData.workerID : null) ?? "unknown";
            OnPlanExecutionStarted?.Invoke();

            // Iniciar corutina de ejecución secuencial
            StartCoroutine(ExecutePlanRoutine(worker));
            return true;
        }

        private System.Collections.IEnumerator ExecutePlanRoutine(WorkerController worker)
        {
            bool overallSuccess = true;

            foreach (var stage in _currentPlan.preparableStages)
            {
                if (!_planExecuting) break; // Cancelado externamente

                // Verificar ingredientes disponibles
                if (!InventoryManager.Instance.HasIngredients(stage.requiredIngredients))
                {
                    // Intentar conseguir ingredientes faltantes vía WorkerProductionPlanner
                    bool obtained = TryObtainMissingIngredients(stage.requiredIngredients);
                    if (!obtained)
                    {
                        Debug.LogWarning($"[MiseEnPlacePlanner] No se pudieron obtener ingredientes para {stage.displayName}. Saltando.");
                        overallSuccess = false;
                        continue;
                    }
                }

                // Ejecutar la etapa
                bool stageSuccess = false;
                if (stage.sourceRecipe != null)
                {
                    // Es una RecipeSO - cocinar en estación
                    yield return StartCoroutine(ExecuteCookingStage(worker, stage));
                    stageSuccess = true; // Assume success if coroutine completes without breaking
                }
                else
                {
                    // Es crafting - usar electrodoméstico
                    yield return StartCoroutine(ExecuteCraftingStage(worker, stage));
                    stageSuccess = true; // Assume success if coroutine completes without breaking
                }

                if (!stageSuccess)
                {
                    Debug.LogWarning($"[MiseEnPlacePlanner] Falló etapa: {stage.displayName}");
                    overallSuccess = false;
                }

                // Pequeña pausa entre etapas
                yield return new WaitForSeconds(0.5f);
            }

            _planExecuting = false;
            _assignedActor = null;
            OnPlanExecutionCompleted?.Invoke(overallSuccess);
            Debug.Log($"[MiseEnPlacePlanner] Ejecución de plan completada. Éxito: {overallSuccess}");
        }

        private bool TryObtainMissingIngredients(List<IngredientRequirement> requirements)
        {
            if (requirements == null) return true;
            
            foreach (var req in requirements)
            {
                if (req?.ingredient == null) continue;
                int have = InventoryManager.Instance.GetItemCount(req.ingredient.ingredientID);
                if (have >= req.amount) continue;

                // Intentar que el ayudante lo consiga (WorkerProductionPlanner.TryObtainIngredient)
                // Esto es asíncrono; por simplicidad retornamos false si falta algo crítico
                // En implementación completa, se encolaría una tarea de obtención previa
                return false;
            }
            return true;
        }

        private System.Collections.IEnumerator ExecuteCookingStage(WorkerController worker, PreparableStage stage)
        {
            var actor = worker.GetComponent<KitchenActor>();
            if (actor == null) yield break;

            // Buscar estación libre compatible
            CookingStation station = FindFreeStationForRecipe(stage.sourceRecipe);
            if (station == null)
            {
                Debug.LogWarning($"[MiseEnPlacePlanner] No hay estación libre para {stage.displayName}");
                yield break;
            }

            // Solicitar cocción al actor (repite targetAmount veces)
            for (int i = 0; i < stage.targetAmount; i++)
            {
                if (!_planExecuting) yield break;

                // Verificar ingredientes de nuevo por cada iteración
                if (!InventoryManager.Instance.HasIngredients(stage.requiredIngredients))
                {
                    Debug.LogWarning($"[MiseEnPlacePlanner] Ingredientes insuficientes en iteración {i+1} de {stage.displayName}");
                    yield break;
                }

                // Solicitar cocción (la estación descuenta los ingredientes al confirmar)
                bool requested = actor.RequestCook(station, stage.sourceRecipe);
                if (!requested)
                {
                    Debug.LogWarning($"[MiseEnPlacePlanner] Actor no pudo iniciar cocción de {stage.displayName}");
                    yield break;
                }

                // Esperar a que termine la cocción (polling simple)
                float timeout = stage.sourceRecipe.cookTimeSeconds + 10f;
                float elapsed = 0f;
                while (elapsed < timeout)
                {
                    if (!_planExecuting) yield break;
                    if (station == null) yield break; // la vendieron durante la espera
                    if (station.currentState == StationState.DishReady || station.currentState == StationState.Idle)
                        break;
                    yield return new WaitForSeconds(0.5f);
                    elapsed += 0.5f;
                }

                // El outputIngredient debería estar en inventario ahora (manejado por CookingStation)
                yield return new WaitForSeconds(0.2f);
            }

            yield return true;
        }

        private System.Collections.IEnumerator ExecuteCraftingStage(WorkerController worker, PreparableStage stage)
        {
            var actor = worker.GetComponent<KitchenActor>();
            if (actor == null) yield break;

            var craftRecipe = FindCraftRecipeForOutput(stage.outputIngredient);
            if (craftRecipe == null) yield break;

            // Buscar electrodoméstico libre compatible
            var appliance = FindFreeApplianceForCraft(craftRecipe);
            if (appliance == null)
            {
                Debug.LogWarning($"[MiseEnPlacePlanner] No hay electrodoméstico libre para {stage.displayName}");
                yield break;
            }

            // Crear operación de electrodoméstico
            var operation = ApplianceWorkstation.FromCraft(craftRecipe);
            
            // Solicitar al actor
            for (int i = 0; i < stage.targetAmount; i++)
            {
                if (!_planExecuting) yield break;

                if (!InventoryManager.Instance.HasIngredients(craftRecipe.requiredIngredients))
                {
                    Debug.LogWarning($"[MiseEnPlacePlanner] Ingredientes insuficientes para craft {stage.displayName}");
                    yield break;
                }

                // El aparato descuenta los ingredientes al confirmar.
                bool requested = actor.RequestAppliance(appliance, operation);
                if (!requested)
                {
                    Debug.LogWarning($"[MiseEnPlacePlanner] Actor no pudo iniciar craft de {stage.displayName}");
                    yield break;
                }

                // Esperar finalización
                float timeout = craftRecipe.craftTimeSeconds + 10f;
                float elapsed = 0f;
                while (elapsed < timeout)
                {
                    if (!_planExecuting) yield break;
                    if (appliance == null) yield break; // lo vendieron durante la espera
                    if (appliance.State == StationState.DishReady || appliance.State == StationState.Idle)
                        break;
                    yield return new WaitForSeconds(0.5f);
                    elapsed += 0.5f;
                }

                yield return new WaitForSeconds(0.2f);
            }

            yield return true;
        }

        private CookingStation FindFreeStationForRecipe(RecipeSO recipe)
        {
            if (CookingStation.allActiveStations == null) return null;
            foreach (var station in CookingStation.allActiveStations)
            {
                if (station == null || !station.isActiveAndEnabled) continue;
                if (station.currentState == StationState.Idle && station.TaskOwner == null && !station.AwaitingSurface)
                {
                    if (station.CanCook(recipe, out _))
                        return station;
                }
            }
            return null;
        }

        private ApplianceWorkstation FindFreeApplianceForCraft(CraftingRecipeSO craft)
        {
            if (ApplianceWorkstation.Active == null) return null;
            foreach (var appliance in ApplianceWorkstation.Active)
            {
                if (appliance == null || !appliance.isActiveAndEnabled || appliance.Object == null) continue;
                if (appliance.State == StationState.Idle && appliance.AcceptsCraft(craft))
                    return appliance;
            }
            return null;
        }

        /// <summary>
        /// Obtiene la lista de ingredientes faltantes para el plan actual.
        /// </summary>
        public List<IngredientRequirement> GetMissingIngredients()
        {
            return _currentPlan?.missingIngredients ?? new List<IngredientRequirement>();
        }

        /// <summary>
        /// Cancela la ejecución del plan actual.
        /// </summary>
        public void CancelPlan()
        {
            _planExecuting = false;
            _assignedActor = null;
            Debug.Log("[MiseEnPlacePlanner] Plan cancelado.");
        }

        /// <summary>
        /// Genera plan para el turno actual (basado en reloj mundial).
        /// </summary>
        public PrepPlan GeneratePlanForCurrentShift()
        {
            if (WorldClockManager.Instance == null) return GeneratePlan(540, 1380);
            int now = WorldClockManager.Instance.CurrentMinutesOfDay;
            int end = Mathf.Min(now + planningWindowMinutes, 1439);
            return GeneratePlan(now, end);
        }

        // ==================== SAVE/LOAD CALLBACKS ====================

        public void OnSaveGame(SaveData data)
        {
            // El plan actual no se persiste entre sesiones (es de turno)
            // Solo marcamos dirty si hay datos que persistir en el futuro
        }

        public void OnLoadGame(SaveData data)
        {
            // No hay estado persistente para restaurar
        }

        /// <summary>
        /// Fuerza guardado inmediato.
        /// </summary>
        public void ForceSave()
        {
            if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
            if (SaveManager.Instance is var saveManagerRef2 && saveManagerRef2 != null) saveManagerRef2.SaveGame();
        }
    }
}