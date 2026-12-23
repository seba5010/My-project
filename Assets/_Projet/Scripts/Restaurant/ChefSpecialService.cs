using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Save;
using VillaDelChef.Inventory;
using VillaDelChef.Cooking;

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// Estado persistente del Especial del Chef.
    /// </summary>
    [Serializable]
    public class ChefSpecialState
    {
        public string selectedRecipeId;              // ID de la receta elegida (null = ninguno)
        public long selectionDay = 0;                // gameDay en que se seleccionó
        public List<string> autoHighlightedRecipeIds = new List<string>(); // 1-3 recetas sugeridas por el reloj

        public bool HasSpecial => !string.IsNullOrEmpty(selectedRecipeId);
        public bool IsCurrentDaySpecial(long currentGameDay) => HasSpecial && selectionDay == currentGameDay;
    }

    /// <summary>
    /// Servicio singleton para gestionar el "Especial del Chef".
    /// - El jugador puede elegir UNA receta como especial (reversible, sin moneda extra).
    /// - El sistema sugiere 1-3 recetas según franja horaria (WorldClockManager) + maestría (RecipeMasteryManager).
    /// - Se integra en OrderBoardUI (pestaña "Especial") y HUD cocina.
    /// - Se limpia al cerrar turno (RestaurantOperatingManager.Closed).
    /// </summary>
    public class ChefSpecialService : MonoBehaviour
    {
        public static ChefSpecialService Instance { get; private set; }

        [Header("Configuración")]
        [Tooltip("Máximo de recetas sugeridas automáticamente (1-3)")]
        public int maxAutoHighlights = 3;

        private ChefSpecialState _state = new ChefSpecialState();

        public ChefSpecialState State => _state;
        public RecipeSO CurrentSpecialRecipe => GetCurrentSpecialRecipe();

        public event Action<string> OnSpecialSelected;      // (recipeId)
        public event Action OnSpecialCleared;
        public event Action<List<string>> OnAutoHighlightsUpdated; // (recipeIds)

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
            HydrateFromSave();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        private void SubscribeToEvents()
        {
            // Escuchar cambios de franja horaria para actualizar sugerencias
            GameEvents.OnMealIntervalChanged += OnMealIntervalChangedHandler;
            // Escuchar apertura/cierre de restaurante
            if (RestaurantOperatingManager.Instance != null)
            {
                RestaurantOperatingManager.Instance.OnOperatingStateChanged += OnRestaurantOperatingStateChanged;
            }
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
            if (RestaurantOperatingManager.Instance != null)
            {
                RestaurantOperatingManager.Instance.OnOperatingStateChanged -= OnRestaurantOperatingStateChanged;
            }
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSaveGame -= OnSaveGame;
                SaveManager.Instance.OnLoadGame -= OnLoadGame;
            }
        }

        private void HydrateFromSave()
        {
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            // El estado se guarda en SaveData vía OnSaveGame callback
            // No hay campo dedicado en SaveData, usamos el evento OnLoadGame para restaurar
            RefreshAutoHighlights();
            Debug.Log($"[ChefSpecialService] Hidratado. Especial actual: {(_state.HasSpecial ? _state.selectedRecipeId : "ninguno")}");
        }

        private void OnRestaurantOperatingStateChanged(bool isOpen)
        {
            if (!isOpen)
            {
                // Al cerrar el restaurante, limpiar el especial del día
                ClearSpecial();
            }
            else
            {
                // Al abrir, refrescar sugerencias automáticas
                RefreshAutoHighlights();
            }
        }

        private void OnMealIntervalChangedHandler(string newIntervalName)
        {
            // Actualizar sugerencias automáticas cuando cambia la franja horaria
            if (RestaurantOperatingManager.Instance != null && RestaurantOperatingManager.Instance.IsOpen)
            {
                RefreshAutoHighlights();
            }
        }

        /// <summary>
        /// Selecciona una receta como Especial del Chef.
        /// Valida: desbloqueada, producible, estación disponible, ingredientes en inventario.
        /// </summary>
        public bool SelectSpecial(string recipeId)
        {
            if (string.IsNullOrEmpty(recipeId)) return false;

            var recipe = (RecipeManager.Instance is var recipeManagerRef && recipeManagerRef != null ? recipeManagerRef.GetRecipeByID(recipeId) : null);
            if (recipe == null)
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.LogWarning($"[ChefSpecialService] Receta no encontrada: {recipeId}");
#endif
                return false;
            }

            // Validaciones
            if (!RecipeManager.Instance.IsRecipeOrderable(recipe))
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.LogWarning($"[ChefSpecialService] Receta no ordenable: {recipeId}");
#endif
                return false;
            }

            // Verificar estación disponible
            if (!HasAvailableStationFor(recipe))
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.LogWarning($"[ChefSpecialService] No hay estación disponible para: {recipeId}");
#endif
                return false;
            }

            // Verificar ingredientes en inventario (al menos para 1 porción)
            if (!InventoryManager.Instance.HasIngredients(recipe.requiredIngredients))
            {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                Debug.LogWarning($"[ChefSpecialService] Ingredientes insuficientes para: {recipeId}");
#endif
                return false;
            }

            // Validación pasada - asignar
            _state.selectedRecipeId = recipeId;
            _state.selectionDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;

            if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
            OnSpecialSelected?.Invoke(recipeId);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            Debug.Log($"[ChefSpecialService] Especial seleccionado: {recipe.recipeName} ({recipeId})");
#endif
            return true;
        }

        /// <summary>
        /// Obtiene la receta del especial actual si es válida para hoy.
        /// </summary>
        public RecipeSO GetSpecial()
        {
            if (!_state.HasSpecial) return null;

            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
            if (!_state.IsCurrentDaySpecial(currentDay))
            {
                // Especial de día anterior - limpiarlo
                ClearSpecial();
                return null;
            }

            return (RecipeManager.Instance is var recipeManagerRef && recipeManagerRef != null ? recipeManagerRef.GetRecipeByID(_state.selectedRecipeId) : null);
        }

        /// <summary>
        /// Obtiene la receta del especial actual sin validar día (para UI).
        /// </summary>
        private RecipeSO GetCurrentSpecialRecipe()
        {
            if (!_state.HasSpecial)
            {
                // Recuperación perezosa: si el restaurante ya abrió pero la
                // sugerencia no pudo adoptarse en Start (por ejemplo, porque
                // las estaciones aún no estaban listas), el primer consumidor
                // de la pizarra vuelve a intentarlo con el estado actual.
                if (_state.autoHighlightedRecipeIds == null || _state.autoHighlightedRecipeIds.Count == 0)
                    RefreshAutoHighlights();
                else
                    TryAdoptDefaultHighlight(new List<string>(_state.autoHighlightedRecipeIds));
            }
            if (!_state.HasSpecial) return null;
            return (RecipeManager.Instance is var recipeManagerRef && recipeManagerRef != null ? recipeManagerRef.GetRecipeByID(_state.selectedRecipeId) : null);
        }

        /// <summary>
        /// Obtiene las 1-3 recetas destacadas automáticamente según reloj + maestría.
        /// </summary>
        public List<string> GetAutoHighlights()
        {
            if (_state.autoHighlightedRecipeIds == null) _state.autoHighlightedRecipeIds = new List<string>();
            return new List<string>(_state.autoHighlightedRecipeIds);
        }

        /// <summary>
        /// Refresca las sugerencias automáticas basadas en franja horaria y maestría.
        /// </summary>
        public void RefreshAutoHighlights()
        {
            var highlights = CalculateAutoHighlights();
            
            bool changed = _state.autoHighlightedRecipeIds == null || _state.autoHighlightedRecipeIds.Count != highlights.Count;
            if (!changed)
            {
                for (int i = 0; i < highlights.Count; i++)
                {
                    if (_state.autoHighlightedRecipeIds[i] != highlights[i])
                    {
                        changed = true;
                        break;
                    }
                }
            }

            if (changed)
            {
                _state.autoHighlightedRecipeIds = highlights;
                if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
                OnAutoHighlightsUpdated?.Invoke(highlights);
                Debug.Log($"[ChefSpecialService] Auto-highlights actualizados: {string.Join(", ", highlights)}");
            }

            // Adoptar la primera sugerencia válida como especial por defecto.
            // El jugador puede cambiarla después, pero la pizarra y el servicio
            // nunca deben quedar anunciando un especial que no existe.
            TryAdoptDefaultHighlight(highlights);
        }

        private bool TryAdoptDefaultHighlight(List<string> highlights)
        {
            if (_state.HasSpecial) return true;
            if (highlights == null || highlights.Count == 0) return false;
            foreach (string recipeId in highlights)
            {
                if (SelectSpecial(recipeId)) return true;
            }
            return false;
        }

        private List<string> CalculateAutoHighlights()
        {
            var result = new List<string>();
            var recipes = RecipeManager.Instance;
            var clock = WorldClockManager.Instance;
            var mastery = RecipeMasteryManager.Instance;
            var inventory = InventoryManager.Instance;

            if (recipes == null || clock == null || inventory == null) return result;

            // 1. Recetas recomendadas para la franja horaria actual
            var intervalRecipes = clock.GetRecommendedRecipesForCurrentInterval();
            
            // 2. Filtrar: desbloqueadas, ordenables, con ingredientes, estación disponible
            var candidates = new List<RecipeSO>();
            foreach (string id in intervalRecipes)
            {
                var r = recipes.GetRecipeByID(id);
                if (r == null) continue;
                if (!recipes.IsRecipeOrderable(r)) continue;
                if (!HasAvailableStationFor(r)) continue;
                if (!inventory.HasIngredients(r.requiredIngredients)) continue;
                candidates.Add(r);
            }

            // 3. Ordenar por maestría (menos estrellas = más prioridad para promocionar)
            // y por rareza (especiales/gourmet primero)
            candidates.Sort((a, b) =>
            {
                int starsA = (mastery != null ? mastery.GetStars(a.recipeID) : 0);
                int starsB = (mastery != null ? mastery.GetStars(b.recipeID) : 0);
                if (starsA != starsB) return starsA.CompareTo(starsB); // Menos estrellas primero
                return ((int)b.rarity).CompareTo((int)a.rarity); // Mayor rareza primero
            });

            // 4. Tomar hasta maxAutoHighlights
            for (int i = 0; i < Mathf.Min(maxAutoHighlights, candidates.Count); i++)
            {
                result.Add(candidates[i].recipeID);
            }

            // 5. Si no hay suficientes, completar con recetas del menú diario
            if (result.Count < maxAutoHighlights)
            {
                foreach (var r in recipes.GetAvailableMenuRecipes())
                {
                    if (result.Count >= maxAutoHighlights) break;
                    if (result.Contains(r.recipeID)) continue;
                    if (!recipes.IsRecipeOrderable(r)) continue;
                    if (!HasAvailableStationFor(r)) continue;
                    if (!inventory.HasIngredients(r.requiredIngredients)) continue;
                    result.Add(r.recipeID);
                }
            }

            return result;
        }

        /// <summary>
        /// Verifica si hay al menos una estación libre/compatible para la receta.
        /// </summary>
        private bool HasAvailableStationFor(RecipeSO recipe)
        {
            if (CookingStation.allActiveStations == null) return false;
            foreach (var station in CookingStation.allActiveStations)
            {
                if (station == null || !station.isActiveAndEnabled) continue;
                if (station.currentState == StationState.Idle && station.CanCook(recipe, out _))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Limpia el especial actual (al cerrar turno o por decisión del jugador).
        /// </summary>
        public void ClearSpecial()
        {
            if (!_state.HasSpecial) return;
            _state.selectedRecipeId = null;
            _state.selectionDay = 0;
            if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
            OnSpecialCleared?.Invoke();
            Debug.Log("[ChefSpecialService] Especial limpiado.");
        }

        /// <summary>
        /// Verifica si una receta es el especial actual.
        /// </summary>
        public bool IsSpecial(string recipeId)
        {
            return _state.HasSpecial && _state.selectedRecipeId == recipeId;
        }

        /// <summary>
        /// Verifica si una receta está en los auto-highlights.
        /// </summary>
        public bool IsAutoHighlighted(string recipeId)
        {
            return _state.autoHighlightedRecipeIds != null && _state.autoHighlightedRecipeIds.Contains(recipeId);
        }

        // ==================== SAVE/LOAD CALLBACKS ====================

        public void OnSaveGame(SaveData data)
        {
            // El estado se serializa implícitamente via SaveManager.OnSaveGame event
            // No hay campo dedicado en SaveData; el estado vive en esta instancia singleton
            // Pero marcamos dirty para que se guarde la referencia si fuera necesario
        }

        public void OnLoadGame(SaveData data)
        {
            // Restaurar estado desde SaveData si se añade campo dedicado en el futuro
            // Por ahora, el singleton persiste via DontDestroyOnLoad y se rehidrata en Start
            RefreshAutoHighlights();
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