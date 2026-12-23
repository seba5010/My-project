using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Customers;

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// Estilo dominante de identidad del restaurante.
    /// </summary>
    public enum RestaurantStyle
    {
        Familiar,           // Enfoque en familias, grupos, mesas grandes, platos compartidos
        Tradicional,        // Recetas patrimoniales del valle (cazuelas, pasteles, charquicán)
        Agil,               // Servicio rápido, platos de 1-2 personas, once/completos
        HuertoRegional,     // Ingredientes de huerta propia, frescura, farm-to-table
        Mixto               // Equilibrio sin estilo claramente dominante
    }

    /// <summary>
    /// Perfil de identidad del restaurante calculado dinámicamente.
    /// Persistido en SaveData.restaurantIdentity.
    /// Se recalcula al cerrar turno.
    /// </summary>
    [Serializable]
    public class IdentityProfile : ISerializationCallbackReceiver
    {
        public RestaurantStyle dominantStyle = RestaurantStyle.Mixto;
        [NonSerialized]
        public Dictionary<string, float> metrics = new Dictionary<string, float>();
        public string title = "Casona Gastronómica de Vicuña"; // Título narrativo
        public List<string> unlockedDecorIds = new List<string>(); // IDs de decoraciones desbloqueadas por identidad

        [SerializeField]
        private List<SerializedDictStringFloatEntry> serializedMetrics = new List<SerializedDictStringFloatEntry>();

        public void OnBeforeSerialize()
        {
            if (serializedMetrics == null) serializedMetrics = new List<SerializedDictStringFloatEntry>();
            serializedMetrics.Clear();
            if (metrics == null) return;
            foreach (var kvp in metrics)
            {
                serializedMetrics.Add(new SerializedDictStringFloatEntry(kvp.Key, kvp.Value));
            }
        }

        public void OnAfterDeserialize()
        {
            if (metrics == null) metrics = new Dictionary<string, float>();
            metrics.Clear();
            if (serializedMetrics == null) return;
            foreach (var entry in serializedMetrics)
            {
                metrics[entry.key] = entry.value;
            }
        }

        // Métricas clave (valores normalizados 0-1 o conteos)
        // "traditionalRecipesRatio" - % de recetas tradicionales servidas
        // "fastRecipesRatio" - % de recetas rápidas (once/completos) servidas
        // "gardenRecipesRatio" - % de recetas con ingredientes de huerta
        // "regionalRecipesRatio" - % de recetas regionales del valle
        // "avgServiceTimeMinutes" - Tiempo promedio de servicio (minutos)
        // "tableCompletionRate" - % mesas completadas vs abandonadas
        // "regularCustomerRate" - % clientes habituales vs nuevos
        // "totalDishesServed" - Total platos servidos en el turno
        // "uniqueRecipesServed" - Variedad de recetas distintas servidas
    }

    /// <summary>
    /// Evaluador de la identidad/memoria del restaurante.
    /// Analiza RecipeMasteryManager, ProgressionManager, RegularCustomerService, SaveData
    /// para asignar un estilo dominante + título narrativo.
    /// Se recalcula al cerrar turno (RestaurantOperatingManager.OnOperatingPhaseChanged -> Closing).
    /// </summary>
    public class RestaurantIdentityEvaluator : MonoBehaviour
    {
        public static RestaurantIdentityEvaluator Instance { get; private set; }

        private IdentityProfile _currentIdentity = new IdentityProfile();
        private bool _evaluatedThisShift = false;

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
            // Escuchar cierre de turno para re-evaluar
            if (Managers.RestaurantOperatingManager.Instance != null)
            {
                Managers.RestaurantOperatingManager.Instance.OnOperatingPhaseChanged += OnOperatingPhaseChanged;
            }
            // También escuchar guardado para persistir
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSaveGame += OnSaveGame;
                SaveManager.Instance.OnLoadGame += OnLoadGame;
            }
        }

        private void UnsubscribeFromEvents()
        {
            if (Managers.RestaurantOperatingManager.Instance != null)
            {
                Managers.RestaurantOperatingManager.Instance.OnOperatingPhaseChanged -= OnOperatingPhaseChanged;
            }
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSaveGame -= OnSaveGame;
                SaveManager.Instance.OnLoadGame -= OnLoadGame;
            }
        }

        private void OnOperatingPhaseChanged(Managers.RestaurantOperatingState newState)
        {
            if (newState == Managers.RestaurantOperatingState.Closing && !_evaluatedThisShift)
            {
                Evaluate();
                _evaluatedThisShift = true;
            }
            else if (newState == Managers.RestaurantOperatingState.Open)
            {
                _evaluatedThisShift = false; // Reset para nuevo turno
            }
        }

        private void HydrateFromSave()
        {
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save == null) return;

            if (save.restaurantIdentity != null)
            {
                _currentIdentity = save.restaurantIdentity;
            }

            // Migración v9→v10
            if (save.saveVersion < 10)
            {
                if (_currentIdentity.metrics == null) _currentIdentity.metrics = new Dictionary<string, float>();
                if (_currentIdentity.unlockedDecorIds == null) _currentIdentity.unlockedDecorIds = new List<string>();
            }

            Debug.Log($"[RestaurantIdentityEvaluator] Identidad hidratada: {_currentIdentity.dominantStyle} - \"{_currentIdentity.title}\"");
        }

        /// <summary>
        /// Evalúa la identidad del restaurante basándose en métricas del turno actual.
        /// </summary>
        public IdentityProfile Evaluate()
        {
            var profile = new IdentityProfile
            {
                metrics = new Dictionary<string, float>(),
                unlockedDecorIds = new List<string>(_currentIdentity.unlockedDecorIds) // Preservar decoraciones ya desbloqueadas
            };

            // Recopilar métricas
            CollectMetrics(profile);

            // Determinar estilo dominante
            profile.dominantStyle = DetermineDominantStyle(profile.metrics);

            // Generar título narrativo
            profile.title = GenerateTitle(profile.dominantStyle, profile.metrics);

            // Determinar decoraciones desbloqueadas por identidad
            UpdateUnlockedDecor(profile);

            _currentIdentity = profile;
            if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();

            Debug.Log($"[RestaurantIdentityEvaluator] 🏷️ Identidad evaluada: {profile.dominantStyle} - \"{profile.title}\"");
            Debug.Log($"  Métricas: Trad={profile.metrics.GetValueOrDefault("traditionalRecipesRatio"):P0}, " +
                      $"Rap={profile.metrics.GetValueOrDefault("fastRecipesRatio"):P0}, " +
                      $"Huerto={profile.metrics.GetValueOrDefault("gardenRecipesRatio"):P0}, " +
                      $"Reg={profile.metrics.GetValueOrDefault("regionalRecipesRatio"):P0}, " +
                      $"Tiempo={profile.metrics.GetValueOrDefault("avgServiceTimeMinutes"):F1}min, " +
                      $"Complet={profile.metrics.GetValueOrDefault("tableCompletionRate"):P0}, " +
                      $"Habit={profile.metrics.GetValueOrDefault("regularCustomerRate"):P0}");

            return _currentIdentity;
        }

        /// <summary>
        /// Recopila métricas de los distintos sistemas.
        /// </summary>
        private void CollectMetrics(IdentityProfile profile)
        {
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            var mastery = RecipeMasteryManager.Instance;
            var regulars = RegularCustomerService.Instance;
            var progression = ProgressionManager.Instance;
            var worldClock = WorldClockManager.Instance;

            int totalDishes = 0;
            int traditionalCount = 0;
            int fastCount = 0;
            int gardenCount = 0;
            int regionalCount = 0;
            float totalServiceTime = 0f;
            int serviceCount = 0;

            // Recetas tradicionales del valle (platos de olla, guisos)
            string[] traditionalRecipes = { "rec_cazuela", "rec_cazuela_vacuno", "rec_pastel_choclo", "rec_charquican", "rec_porotos_granados", "rec_carbonada", "rec_lentejas_con_longaniza", "rec_asado_parrillero", "rec_costillar_de_cerdo" };
            // Recetas rápidas (once, completos, sándwiches, empanadas)
            string[] fastRecipes = { "rec_completo_italiano", "rec_completo_clasico", "rec_churrasco_italiano", "rec_churrasco_clasico", "rec_empanada_pino", "rec_empanada_queso", "rec_sopaipillas", "rec_mote_huesillos", "rec_pan_amasado", "rec_hallulla", "rec_dobladitas", "rec_ave_palta" };
            // Recetas que usan ingredientes de huerta (cultivos)
            string[] gardenIngredientRecipes = { "rec_pastel_choclo", "rec_porotos_granados", "rec_charquican", "rec_cazuela", "rec_cazuela_vacuno", "rec_carbonada", "rec_ensalada_chilena", "rec_pebre", "rec_chancho_piedra" };
            // Recetas regionales específicas del Valle del Elqui
            string[] regionalRecipes = { "rec_pastel_choclo", "rec_cazuela", "rec_cazuela_vacuno", "rec_charquican", "rec_porotos_granados", "rec_carbonada", "rec_chupe_locos", "rec_pisco_sour_elqui", "rec_dulce_papaya_elqui" };

            if (mastery != null)
            {
                var records = mastery.GetAllRecords();
                foreach (var rec in records)
                {
                    if (rec.successfulServings <= 0) continue;

                    totalDishes += rec.successfulServings;
                    serviceCount += rec.successfulServings;

                    // Tiempo de servicio estimado basado en cookTime de la receta
                    var recipeSO = (RecipeManager.Instance is var recipeManagerRef && recipeManagerRef != null ? recipeManagerRef.GetRecipeByID(rec.recipeID) : null);
                    if (recipeSO != null)
                    {
                        totalServiceTime += recipeSO.cookTimeSeconds * rec.successfulServings;
                    }

                    // Clasificar receta
                    if (Array.Exists(traditionalRecipes, r => r == rec.recipeID)) traditionalCount += rec.successfulServings;
                    if (Array.Exists(fastRecipes, r => r == rec.recipeID)) fastCount += rec.successfulServings;
                    if (Array.Exists(gardenIngredientRecipes, r => r == rec.recipeID)) gardenCount += rec.successfulServings;
                    if (Array.Exists(regionalRecipes, r => r == rec.recipeID)) regionalCount += rec.successfulServings;
                }
            }

            // Métricas de ratios (normalizadas 0-1)
            if (totalDishes > 0)
            {
                profile.metrics["traditionalRecipesRatio"] = (float)traditionalCount / totalDishes;
                profile.metrics["fastRecipesRatio"] = (float)fastCount / totalDishes;
                profile.metrics["gardenRecipesRatio"] = (float)gardenCount / totalDishes;
                profile.metrics["regionalRecipesRatio"] = (float)regionalCount / totalDishes;
                profile.metrics["avgServiceTimeMinutes"] = (totalServiceTime / serviceCount) / 60f;
            }
            else
            {
                profile.metrics["traditionalRecipesRatio"] = 0f;
                profile.metrics["fastRecipesRatio"] = 0f;
                profile.metrics["gardenRecipesRatio"] = 0f;
                profile.metrics["regionalRecipesRatio"] = 0f;
                profile.metrics["avgServiceTimeMinutes"] = 0f;
            }

            // Total platos servidos en el turno (desde SaveData.customersServedTotal delta)
            // Como no tenemos el delta directo, usamos el total acumulado como proxy
            profile.metrics["totalDishesServed"] = totalDishes;

            // Variedad de recetas distintas servidas
            int uniqueRecipes = 0;
            if (mastery != null)
            {
                var records = mastery.GetAllRecords();
                foreach (var rec in records)
                {
                    if (rec.successfulServings > 0) uniqueRecipes++;
                }
            }
            profile.metrics["uniqueRecipesServed"] = uniqueRecipes;

            // Tasa de completación de mesas (clientes servidos vs llegados)
            // Estimación: si tenemos SaveData, podemos calcular aproximado
            int served = save?.customersServedTotal ?? 0;
            // No tenemos "llegados" persistido, pero podemos estimar desde CustomerManager
            var custMgr = VillaDelChef.Managers.CustomerManager.Instance;
            if (custMgr != null)
            {
                // No hay campo público de total llegados, usamos servidos como base
                profile.metrics["tableCompletionRate"] = served > 0 ? 0.85f : 0f; // Estimación conservadora
            }
            else
            {
                profile.metrics["tableCompletionRate"] = served > 0 ? 0.8f : 0f;
            }

            // Tasa de clientes habituales
            int regularServed = 0;
            int totalRegularVisits = 0;
            if (regulars != null)
            {
                var profiles = regulars.GetAllProfiles();
                foreach (var kvp in profiles)
                {
                    if (kvp.Value.IsRecognized)
                    {
                        regularServed += kvp.Value.visitCount;
                    }
                    totalRegularVisits += kvp.Value.visitCount;
                }
            }
            profile.metrics["regularCustomerRate"] = totalRegularVisits > 0 ? (float)regularServed / totalRegularVisits : 0f;

            // Métricas adicionales
            profile.metrics["currentLevel"] = (progression != null ? progression.CurrentLevel : (save?.level ?? 1));
            profile.metrics["currentDay"] = (worldClock != null ? worldClock.DayOfPlaythrough : (save?.currentDay ?? 1));
            profile.metrics["totalMasteryStars"] = (mastery != null ? mastery.GetTotalMasteryStars() : 0);
            profile.metrics["masteredRecipesCount"] = (mastery != null ? mastery.GetMasteredRecipesCount() : 0);
        }

        /// <summary>
        /// Determina el estilo dominante basado en las métricas.
        /// </summary>
        private RestaurantStyle DetermineDominantStyle(Dictionary<string, float> metrics)
        {
            float traditional = metrics.GetValueOrDefault("traditionalRecipesRatio");
            float fast = metrics.GetValueOrDefault("fastRecipesRatio");
            float garden = metrics.GetValueOrDefault("gardenRecipesRatio");
            float regional = metrics.GetValueOrDefault("regionalRecipesRatio");
            float avgTime = metrics.GetValueOrDefault("avgServiceTimeMinutes");
            float completion = metrics.GetValueOrDefault("tableCompletionRate");
            float regulars = metrics.GetValueOrDefault("regularCustomerRate");
            float uniqueRecipes = metrics.GetValueOrDefault("uniqueRecipesServed");

            // Umbrales para considerar un estilo "dominante"
            const float DOMINANT_THRESHOLD = 0.4f; // 40% de los platos
            const float STRONG_THRESHOLD = 0.55f;  // 55% clara dominancia

            // Verificar dominancias claras
            bool isTraditional = traditional >= STRONG_THRESHOLD || (traditional >= DOMINANT_THRESHOLD && traditional > fast && traditional > garden);
            bool isFast = fast >= STRONG_THRESHOLD || (fast >= DOMINANT_THRESHOLD && fast > traditional && fast > garden);
            bool isGarden = garden >= STRONG_THRESHOLD || (garden >= DOMINANT_THRESHOLD && garden > traditional && garden > fast);
            bool isRegional = regional >= STRONG_THRESHOLD || (regional >= DOMINANT_THRESHOLD && regional > fast);

            // Prioridad: Tradicional y Regional suelen ir juntos en este juego
            // Si hay mucha tradición Y regionalidad -> Tradicional
            // Si hay mucha huerta Y regionalidad -> HuertoRegional
            // Si hay rapidez -> Agil
            // Si hay muchos habituales Y buena completación -> Familiar

            // Familia: alta tasa de habituales + buena completación + variedad moderada
            if (regulars >= 0.4f && completion >= 0.75f && uniqueRecipes >= 5)
            {
                return RestaurantStyle.Familiar;
            }

            // Tradicional: platos de olla, guisos, recetas patrimoniales
            if (isTraditional && (traditional + regional) >= 0.5f)
            {
                return RestaurantStyle.Tradicional;
            }

            // Huerto Regional: ingredientes frescos de huerta + recetas regionales
            if (isGarden && (garden + regional) >= 0.5f)
            {
                return RestaurantStyle.HuertoRegional;
            }

            // Ágil: servicio rápido, platos de once/completos, tiempo bajo
            if (isFast && avgTime <= 5f) // 5 min promedio
            {
                return RestaurantStyle.Agil;
            }

            // Si hay dominancia de rápido pero tiempo no tan bajo -> aún Ágil
            if (isFast)
            {
                return RestaurantStyle.Agil;
            }

            // Si hay dominancia de tradicional -> Tradicional
            if (isTraditional)
            {
                return RestaurantStyle.Tradicional;
            }

            // Si hay dominancia de huerta -> HuertoRegional
            if (isGarden)
            {
                return RestaurantStyle.HuertoRegional;
            }

            return RestaurantStyle.Mixto;
        }

        /// <summary>
        /// Genera un título narrativo basado en el estilo y métricas.
        /// </summary>
        private string GenerateTitle(RestaurantStyle style, Dictionary<string, float> metrics)
        {
            int level = Mathf.RoundToInt(metrics.GetValueOrDefault("currentLevel"));
            int day = Mathf.RoundToInt(metrics.GetValueOrDefault("currentDay"));
            int stars = Mathf.RoundToInt(metrics.GetValueOrDefault("totalMasteryStars"));

            switch (style)
            {
                case RestaurantStyle.Familiar:
                    float regularsRate = metrics.GetValueOrDefault("regularCustomerRate");
                    if (regularsRate >= 0.6f) return "El Rincón de los Habituales";
                    if (level >= 20) return "La Gran Mesa del Valle";
                    return "Casona Familiar del Elqui";

                case RestaurantStyle.Tradicional:
                    if (stars >= 30) return "Guardiana de la Tradición Elquina";
                    if (metrics.GetValueOrDefault("regionalRecipesRatio") >= 0.6f) return "La Olla del Abuelo";
                    return "Sabores Ancestrales de Vicuña";

                case RestaurantStyle.Agil:
                    if (metrics.GetValueOrDefault("avgServiceTimeMinutes") <= 3f) return "El Relámpago de la Once";
                    if (metrics.GetValueOrDefault("fastRecipesRatio") >= 0.7f) return "Esquina Rápida del Elqui";
                    return "Servicio Expreso Vicuña";

                case RestaurantStyle.HuertoRegional:
                    if (metrics.GetValueOrDefault("gardenRecipesRatio") >= 0.6f) return "De la Huerta a la Mesa";
                    if (day >= 30) return "Cosecha Propia del Valle";
                    return "Cocina de Huerta Elquina";

                case RestaurantStyle.Mixto:
                default:
                    if (level >= 25) return "Casona Gastronómica de Vicuña";
                    if (level >= 15) return "Restaurante del Buen Comer";
                    if (level >= 8) return "Mesón del Camino";
                    return "Casona Inicial del Elqui";
            }
        }

        /// <summary>
        /// Actualiza decoraciones desbloqueadas según la identidad.
        /// </summary>
        private void UpdateUnlockedDecor(IdentityProfile profile)
        {
            var newDecor = new List<string>();

            switch (profile.dominantStyle)
            {
                case RestaurantStyle.Familiar:
                    newDecor.Add("decor_familiar_banner");      // Bandera "Familias Bienvenidas"
                    newDecor.Add("decor_kids_corner");          // Rincón infantil
                    newDecor.Add("decor_large_table_set");      // Set mesa familiar grande
                    break;

                case RestaurantStyle.Tradicional:
                    newDecor.Add("decor_clay_pot_display");     // Exhibición de pailas de greda
                    newDecor.Add("decor_wooden_spoon_wall");    // Pared de cucharas de palo
                    newDecor.Add("decor_traditional_chalkboard"); // Pizarra menú tiza
                    break;

                case RestaurantStyle.Agil:
                    newDecor.Add("decor_speed_bell");           // Campana "Listo en 5 min"
                    newDecor.Add("decor_counter_stools");       // Taburetes de mostrador
                    newDecor.Add("decor_chalkboard_express");   // Pizarra exprés
                    break;

                case RestaurantStyle.HuertoRegional:
                    newDecor.Add("decor_herb_drying_rack");     // Secadero de hierbas
                    newDecor.Add("decor_seed_shelf");           // Estantería de semillas
                    newDecor.Add("decor_farmers_basket");       // Canasta de agricultor
                    break;

                case RestaurantStyle.Mixto:
                    newDecor.Add("decor_welcome_sign");         // Letrero bienvenida genérico
                    break;
            }

            // Añadir solo las nuevas (evitar duplicados)
            foreach (string decorId in newDecor)
            {
                if (!profile.unlockedDecorIds.Contains(decorId))
                {
                    profile.unlockedDecorIds.Add(decorId);
                }
            }
        }

        // --- API Pública ---

        /// <summary>
        /// Obtiene el perfil de identidad actual (recalcula si es necesario).
        /// </summary>
        public IdentityProfile GetIdentity()
        {
            // Si no se ha evaluado nunca, evaluar ahora
            if (_currentIdentity.metrics == null || _currentIdentity.metrics.Count == 0)
            {
                return Evaluate();
            }
            return _currentIdentity;
        }

        /// <summary>
        /// Fuerza una re-evaluación inmediata (para UI o testing).
        /// </summary>
        public IdentityProfile ForceReevaluate()
        {
            return Evaluate();
        }

        /// <summary>
        /// Obtiene el estilo dominante actual.
        /// </summary>
        public RestaurantStyle GetDominantStyle()
        {
            return GetIdentity().dominantStyle;
        }

        /// <summary>
        /// Obtiene el título narrativo actual.
        /// </summary>
        public string GetTitle()
        {
            return GetIdentity().title;
        }

        /// <summary>
        /// Obtiene decoraciones desbloqueadas por identidad.
        /// </summary>
        public List<string> GetUnlockedDecorIds()
        {
            return new List<string>(GetIdentity().unlockedDecorIds);
        }

        /// <summary>
        /// Verifica si una decoración específica está desbloqueada por identidad.
        /// </summary>
        public bool IsDecorUnlocked(string decorId)
        {
            return GetIdentity().unlockedDecorIds.Contains(decorId);
        }

        // --- Save/Load Callbacks ---

        public void OnSaveGame(SaveData data)
        {
            if (data == null) return;

            data.restaurantIdentity = _currentIdentity;
        }

        public void OnLoadGame(SaveData data)
        {
            if (data == null) return;

            // Migración v9→v10: inicializar restaurantIdentity si es null
            if (data.saveVersion < 10)
            {
                if (data.restaurantIdentity == null)
                {
                    data.restaurantIdentity = new IdentityProfile();
                }
            }

            HydrateFromSave();
        }
    }
}