using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Customers;
using VillaDelChef.StoryEpisodes;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Titular de radio local (MX-12, VC-E21).
    /// Estructura de datos serializable para persistencia en SaveData.
    /// </summary>
    [Serializable]
    public struct RadioHeadline
    {
        public string headlineId;         // ej. "radio_hd_mastery_5stars_completo_day15"
        public string text;               // Texto es-CL, 1-2 líneas
        public string[] triggerFlags;     // Flags que gatillaron este titular
        public long dayGenerated;         // Día de juego (WorldClockManager.DayOfPlaythrough)
        public bool isHeard;              // Si el jugador ya lo escuchó en UI
    }

    /// <summary>
    /// Radio Local del Valle (MX-12, VC-E21).
    /// Genera titulares narrativos al cierre de turno basados en eventos reales del día.
    /// Plantillas authored offline en español chileno (es-CL), sin IA en runtime.
    /// Persiste en SaveData (v13+). Cacheado offline.
    /// </summary>
    public class CustomRadioManager : MonoBehaviour
    {
        public static CustomRadioManager Instance { get; private set; }

        private const int MAX_HEADLINES = 20;          // Capacidad total de caché
        private const int MAX_PER_SHIFT = 2;           // 0-2 titulares por turno
        private List<RadioHeadline> _headlines = new List<RadioHeadline>();

        private long _lastGenerationDay = -1;
        private int _generatedThisShift = 0;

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

        private RestaurantOperatingManager _boundOperatingManager;

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
            if (Instance == this) Instance = null;
        }

        private void SubscribeToEvents()
        {
            RebindOperatingManager();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;

            // También escuchar cambio de día
            GameEvents.OnClockTick -= OnClockTickHandler;
            GameEvents.OnClockTick += OnClockTickHandler;

            // Registrar callbacks de guardado/carga
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSaveGame -= OnSaveGame;
                SaveManager.Instance.OnSaveGame += OnSaveGame;
                SaveManager.Instance.OnLoadGame -= OnLoadGame;
                SaveManager.Instance.OnLoadGame += OnLoadGame;
            }
        }

        private void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            RebindOperatingManager();
        }

        private void RebindOperatingManager()
        {
            if (_boundOperatingManager != null)
            {
                _boundOperatingManager.OnOperatingPhaseChanged -= OnOperatingPhaseChanged;
                _boundOperatingManager = null;
            }
            if (RestaurantOperatingManager.Instance != null)
            {
                _boundOperatingManager = RestaurantOperatingManager.Instance;
                _boundOperatingManager.OnOperatingPhaseChanged += OnOperatingPhaseChanged;
            }
        }

        private void UnsubscribeFromEvents()
        {
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (_boundOperatingManager != null)
            {
                _boundOperatingManager.OnOperatingPhaseChanged -= OnOperatingPhaseChanged;
                _boundOperatingManager = null;
            }
            else if (RestaurantOperatingManager.Instance != null)
            {
                RestaurantOperatingManager.Instance.OnOperatingPhaseChanged -= OnOperatingPhaseChanged;
            }
            GameEvents.OnClockTick -= OnClockTickHandler;

            var saveMgr = SaveManager.ExistingInstance;
            if (saveMgr != null)
            {
                saveMgr.OnSaveGame -= OnSaveGame;
                saveMgr.OnLoadGame -= OnLoadGame;
            }
        }

        private void OnClockTickHandler(int hour, int minute, string intervalName)
        {
            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
            if (_lastGenerationDay != currentDay)
            {
                _lastGenerationDay = currentDay;
                _generatedThisShift = 0;
            }
        }

        private void OnOperatingPhaseChanged(RestaurantOperatingState phase)
        {
            // Generar titulares al cerrar el restaurante (fin de turno)
            if (phase == RestaurantOperatingState.Closed)
            {
                GenerateHeadlinesForShift();
            }
        }

        private void HydrateFromSave()
        {
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save == null) return;

            // Migración v12 → v13: inicializar radioHeadlines si no existe
            if (save.saveVersion < 13)
            {
                if (save.radioHeadlines == null)
                {
                    save.radioHeadlines = new List<RadioHeadline>();
                }
                Debug.Log("[CustomRadioManager] Migración v13: radioHeadlines inicializado.");
            }

            if (save.radioHeadlines != null)
            {
                _headlines = new List<RadioHeadline>(save.radioHeadlines);
            }

            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
            _lastGenerationDay = currentDay;
            _generatedThisShift = 0;
            foreach (var h in _headlines)
            {
                if (h.dayGenerated == currentDay) _generatedThisShift++;
            }

            Debug.Log($"[CustomRadioManager] Hidratados {_headlines.Count} titulares. Hoy generados: {_generatedThisShift}");
        }

        // ==================== PUBLIC API ====================

        /// <summary>
        /// Genera 0-2 titulares basados en flags reales del turno recién cerrado.
        /// Llamado automáticamente al cierre de turno (RestaurantOperatingManager.OnShiftEnd).
        /// </summary>
        public void GenerateHeadlinesForShift()
        {
            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;

            if (_lastGenerationDay != currentDay)
            {
                _lastGenerationDay = currentDay;
                _generatedThisShift = 0;
            }

            if (_generatedThisShift >= MAX_PER_SHIFT) return;

            // Recopilar eventos del turno para decidir qué titulares generar
            var shiftEvents = CollectShiftEvents();

            var candidates = new List<HeadlineCandidate>();

            // 1. PRIMERA RECETA DE HORNO / ESTACIÓN ESPECIAL
            if (shiftEvents.firstOvenRecipeUsed)
            {
                candidates.Add(new HeadlineCandidate
                {
                    templateKey = "first_oven_recipe",
                    priority = 10,
                    variables = new Dictionary<string, string>
                    {
                        ["{recipeName}"] = shiftEvents.firstOvenRecipeName
                    },
                    triggerFlags = new[] { "first_dish_served", "station_oven_used" }
                });
            }

            // 2. MAESTRÍA 5 ESTRELLAS ALCANZADA
            foreach (string recipeId in shiftEvents.recipesMastered5StarsToday)
            {
                var recipe = (RecipeManager.Instance is var recipeManagerRef && recipeManagerRef != null ? recipeManagerRef.GetRecipeByID(recipeId) : null);
                if (recipe != null)
                {
                    candidates.Add(new HeadlineCandidate
                    {
                        templateKey = "mastery_5stars",
                        priority = 10,
                        variables = new Dictionary<string, string>
                        {
                            ["{recipeName}"] = recipe.recipeName
                        },
                        triggerFlags = new[] { "mastery_5stars_recipe" }
                    });
                }
            }

            // 3. NUEVA IDENTIDAD DE RESTAURANTE DESBLOQUEADA
            if (shiftEvents.newIdentityUnlocked)
            {
                candidates.Add(new HeadlineCandidate
                {
                    templateKey = "identity_unlocked",
                    priority = 9,
                    variables = new Dictionary<string, string>
                    {
                        ["{identityTitle}"] = shiftEvents.newIdentityTitle,
                        ["{identityStyle}"] = shiftEvents.newIdentityStyle
                    },
                    triggerFlags = new[] { "identity_unlocked_" + shiftEvents.newIdentityStyle.ToLower() }
                });
            }

            // 4. ARCO DE COMERCIANTE COMPLETADO
            if (shiftEvents.merchantArcCompleted)
            {
                candidates.Add(new HeadlineCandidate
                {
                    templateKey = "merchant_arc_completed",
                    priority = 9,
                    variables = new Dictionary<string, string>
                    {
                        ["{merchantName}"] = shiftEvents.completedMerchantName
                    },
                    triggerFlags = new[] { "quest_merchant_arc_completed" }
                });
            }

            // 5. PRIMER PLATO SERVIDO (inicio de partida)
            if (shiftEvents.firstDishServedEver)
            {
                candidates.Add(new HeadlineCandidate
                {
                    templateKey = "first_dish_served",
                    priority = 8,
                    variables = new Dictionary<string, string>
                    {
                        ["{recipeName}"] = shiftEvents.firstDishName
                    },
                    triggerFlags = new[] { "first_dish_served" }
                });
            }

            // 6. CLIENTE HABITUAL 3+ VISITAS
            foreach (var regular in shiftEvents.regularsReached3Visits)
            {
                // Obtener nombre de display desde CharacterSO
                string charId = regular.fictionalCustomerId?.Replace("vc_ficticio_", "") ?? "";
                var charSO = Resources.Load<CharacterSO>($"Characters/{charId}");
                string displayName = charSO != null ? charSO.displayName : regular.fictionalCustomerId;

                candidates.Add(new HeadlineCandidate
                {
                    templateKey = "regular_3visits",
                    priority = 7,
                    variables = new Dictionary<string, string>
                    {
                        ["{customerName}"] = displayName
                    },
                    triggerFlags = new[] { "customer_regular_3visits" }
                });
            }

            // 7. EXPANSIÓN TERRITORIAL DESBLOQUEADA
            if (shiftEvents.expansionUnlocked)
            {
                candidates.Add(new HeadlineCandidate
                {
                    templateKey = "expansion_unlocked",
                    priority = 8,
                    variables = new Dictionary<string, string>
                    {
                        ["{expansionName}"] = shiftEvents.expansionName
                    },
                    triggerFlags = new[] { "expansion_unlocked_" + shiftEvents.expansionId }
                });
            }

            // 8. RECETA TRADICIONAL SERVIDA POR PRIMERA VEZ
            foreach (string recipeId in shiftEvents.firstTraditionalRecipeServed)
            {
                var recipe = (RecipeManager.Instance is var recipeManagerRef2 && recipeManagerRef2 != null ? recipeManagerRef2.GetRecipeByID(recipeId) : null);
                if (recipe != null)
                {
                    candidates.Add(new HeadlineCandidate
                    {
                        templateKey = "first_traditional_recipe",
                        priority = 6,
                        variables = new Dictionary<string, string>
                        {
                            ["{recipeName}"] = recipe.recipeName
                        },
                        triggerFlags = new[] { "first_traditional_served" }
                    });
                }
            }

            // 9. TURNO COMUNITARIO (5+ habituales)
            if (shiftEvents.communityShiftCompleted)
            {
                candidates.Add(new HeadlineCandidate
                {
                    templateKey = "community_shift",
                    priority = 8,
                    variables = new Dictionary<string, string>
                    {
                        ["{count}"] = shiftEvents.regularsServedToday.ToString()
                    },
                    triggerFlags = new[] { "community_shift_completed" }
                });
            }

            // Seleccionar hasta MAX_PER_SHIFT titulares (prioridad + aleatoriedad)
            if (candidates.Count == 0) return;

            candidates.Sort((a, b) => b.priority.CompareTo(a.priority));

            int toGenerate = Math.Min(MAX_PER_SHIFT - _generatedThisShift, Math.Min(3, candidates.Count));
            for (int i = 0; i < toGenerate; i++)
            {
                // Peso: top 1 = 50%, top 2 = 30%, top 3 = 20%
                float roll = UnityEngine.Random.value;
                int pickIndex = 0;
                if (candidates.Count >= 3)
                {
                    if (roll < 0.5f) pickIndex = 0;
                    else if (roll < 0.8f) pickIndex = 1;
                    else pickIndex = 2;
                }
                else if (candidates.Count == 2)
                {
                    pickIndex = roll < 0.6f ? 0 : 1;
                }

                var chosen = candidates[pickIndex];
                var headline = CreateHeadlineFromTemplate(chosen, currentDay);
                if (headline.HasValue)
                {
                    QueueHeadline(headline.Value);
                    _generatedThisShift++;
                }

                candidates.RemoveAt(pickIndex);
            }
        }

        /// <summary>
        /// Obtiene titulares no escuchados para la UI de Radio.
        /// </summary>
        public List<RadioHeadline> GetUnheardHeadlines()
        {
            var result = new List<RadioHeadline>();
            foreach (var h in _headlines)
            {
                if (!h.isHeard) result.Add(h);
            }
            return result;
        }

        /// <summary>
        /// Obtiene todos los titulares (para UI completa).
        /// </summary>
        public List<RadioHeadline> GetAllHeadlines()
        {
            return new List<RadioHeadline>(_headlines);
        }

        /// <summary>
        /// Marca un titular como escuchado.
        /// </summary>
        public void MarkAsHeard(string headlineId)
        {
            for (int i = 0; i < _headlines.Count; i++)
            {
                if (_headlines[i].headlineId == headlineId)
                {
                    var h = _headlines[i];
                    h.isHeard = true;
                    _headlines[i] = h;
                    if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
                    Debug.Log($"[CustomRadioManager] Titular {headlineId} marcado como escuchado.");
                    return;
                }
            }
            Debug.LogWarning($"[CustomRadioManager] MarkAsHeard: titular no encontrado: {headlineId}");
        }

        /// <summary>
        /// Fuerza generación de titular de prueba (solo testing).
        /// </summary>
        public void ForceGenerateTestHeadline(string templateKey)
        {
            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
            var candidate = new HeadlineCandidate
            {
                templateKey = templateKey,
                priority = 10,
                variables = new Dictionary<string, string>
                {
                    ["{recipeName}"] = "Completo Italiano",
                    ["{identityTitle}"] = "Casona Gastronómica de Vicuña",
                    ["{identityStyle}"] = "Tradicional",
                    ["{merchantName}"] = "Elena",
                    ["{customerName}"] = "Doña Rosa",
                    ["{expansionName}"] = "Terraza del Elqui",
                    ["{count}"] = "5"
                },
                triggerFlags = new[] { "test_" + templateKey }
            };
            var headline = CreateHeadlineFromTemplate(candidate, currentDay);
            if (headline.HasValue) QueueHeadline(headline.Value);
        }

        // ==================== INTERNAL: GENERACIÓN BASADA EN EVENTOS REALES ====================

        private ShiftEventsData CollectShiftEvents()
        {
            var data = new ShiftEventsData
            {
                day = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1,
            };

            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            var mastery = RecipeMasteryManager.Instance;
            var identity = RestaurantIdentityEvaluator.Instance;
            var questMgr = QuestManager.Instance;
            var regulars = RegularCustomerService.Instance;
            var expansionMgr = ExpansionManager.Instance;
            var storyEpisodes = StoryEpisodeService.Instance;

            // 1. Primera receta de horno usada este turno
            // Verificar si alguna estación de horno cocinó algo (simplificación: buscar recetas que requieren horno)
            data.firstOvenRecipeUsed = false;
            data.firstOvenRecipeName = "";
            if (mastery != null)
            {
                var records = mastery.GetAllRecords();
                foreach (var rec in records)
                {
                    var recipeSO = (RecipeManager.Instance is var recipeManagerRef && recipeManagerRef != null ? recipeManagerRef.GetRecipeByID(rec.recipeID) : null);
                    if (recipeSO != null && recipeSO.requiredStation == StationType.Horno)
                    {
                        if (rec.successfulServings > 0)
                        {
                            data.firstOvenRecipeUsed = true;
                            data.firstOvenRecipeName = recipeSO.recipeName;
                            break;
                        }
                    }
                }
            }

            // 2. Maestrías 5★ alcanzadas hoy
            if (mastery != null)
            {
                data.recipesMastered5StarsToday = new List<string>();
                foreach (var rec in mastery.GetAllRecords())
                {
                    if (rec.masteryStars >= 5 && rec.successfulServings > 0)
                    {
                        // Verificar si alcanzó 5★ en este turno (aprox: si se completó hoy)
                        // Usamos un flag en SaveData para rastrear maestrías notificadas
                        string flagKey = $"radio_notified_mastery5_{rec.recipeID}";
                        bool alreadyNotified = save != null && save.radioNotifiedFlags != null && save.radioNotifiedFlags.Contains(flagKey);
                        if (!alreadyNotified)
                        {
                            data.recipesMastered5StarsToday.Add(rec.recipeID);
                        }
                    }
                }
            }

            // 3. Nueva identidad desbloqueada
            data.newIdentityUnlocked = false;
            if (identity != null)
            {
                var currentIdentity = identity.GetIdentity();
                string flagKey = $"radio_notified_identity_{currentIdentity.dominantStyle}";
                bool alreadyNotified = save != null && save.radioNotifiedFlags != null && save.radioNotifiedFlags.Contains(flagKey);
                if (!alreadyNotified && currentIdentity.dominantStyle != RestaurantStyle.Mixto)
                {
                    data.newIdentityUnlocked = true;
                    data.newIdentityTitle = currentIdentity.title;
                    data.newIdentityStyle = currentIdentity.dominantStyle.ToString();
                }
            }

            // 4. Arco de comerciante completado hoy
            data.merchantArcCompleted = false;
            if (questMgr != null)
            {
                string[] merchants = { "elena", "bruno", "marina", "tomas", "amelia", "lucas", "sofia" };
                foreach (string m in merchants)
                {
                    int chapter = questMgr.GetMerchantStoryChapter(m);
                    string flagKey = $"radio_notified_arc_{m}_{chapter}";
                    bool alreadyNotified = save != null && save.radioNotifiedFlags != null && save.radioNotifiedFlags.Contains(flagKey);
                    if (chapter >= 3 && !alreadyNotified)
                    {
                        data.merchantArcCompleted = true;
                        data.completedMerchantName = char.ToUpper(m[0]) + m.Substring(1);
                        break; // Solo uno por turno
                    }
                }
            }

            // 5. Primer plato servido nunca
            data.firstDishServedEver = false;
            if (save != null && save.customersServedTotal > 0)
            {
                string flagKey = "radio_notified_first_dish";
                bool alreadyNotified = save.radioNotifiedFlags != null && save.radioNotifiedFlags.Contains(flagKey);
                if (!alreadyNotified)
                {
                    data.firstDishServedEver = true;
                    // Buscar primer plato servido (simplificación: usar la receta con más servicios)
                    if (mastery != null)
                    {
                        int maxServings = 0;
                        foreach (var rec in mastery.GetAllRecords())
                        {
                            if (rec.successfulServings > maxServings)
                            {
                                maxServings = rec.successfulServings;
                                var recipeSO = (RecipeManager.Instance is var recipeManagerRef2 && recipeManagerRef2 != null ? recipeManagerRef2.GetRecipeByID(rec.recipeID) : null);
                                data.firstDishName = (recipeSO != null ? recipeSO.recipeName : null) ?? rec.recipeID;
                            }
                        }
                    }
                }
            }

            // 6. Clientes habituales que alcanzaron 3 visitas hoy
            data.regularsReached3Visits = new List<RegularCustomerProfile>();
            if (regulars != null)
            {
                foreach (var profile in regulars.GetAllProfiles())
                {
                    if (profile.Value.visitCount == 3 && profile.Value.lastVisitDay == data.day)
                    {
                        data.regularsReached3Visits.Add(profile.Value);
                    }
                }
            }

            // 7. Expansión desbloqueada hoy
            data.expansionUnlocked = false;
            if (expansionMgr != null && save != null)
            {
                foreach (string expId in save.unlockedExpansions)
                {
                    string flagKey = $"radio_notified_expansion_{expId}";
                    bool alreadyNotified = save.radioNotifiedFlags != null && save.radioNotifiedFlags.Contains(flagKey);
                    if (!alreadyNotified)
                    {
                        var expSO = expansionMgr.GetAllExpansions().Find(e => e != null && e.expansionID == expId);
                        if (expSO != null)
                        {
                            data.expansionUnlocked = true;
                            data.expansionId = expId;
                            data.expansionName = expSO.displayName;
                            break;
                        }
                    }
                }
            }

            // 8. Primera receta tradicional servida
            data.firstTraditionalRecipeServed = new List<string>();
            if (mastery != null)
            {
                string[] traditionalRecipes = { "rec_cazuela", "rec_cazuela_vacuno", "rec_pastel_choclo", "rec_charquican", "rec_porotos_granados", "rec_carbonada", "rec_lentejas_con_longaniza", "rec_asado_parrillero", "rec_costillar_de_cerdo" };
                foreach (string id in traditionalRecipes)
                {
                    var rec = mastery.GetAllRecords().Find(r => r.recipeID == id);
                    if (rec != null && rec.successfulServings > 0)
                    {
                        string flagKey = $"radio_notified_traditional_{id}";
                        bool alreadyNotified = save != null && save.radioNotifiedFlags != null && save.radioNotifiedFlags.Contains(flagKey);
                        if (!alreadyNotified)
                        {
                            data.firstTraditionalRecipeServed.Add(id);
                        }
                    }
                }
            }

            // 9. Turno comunitario completado (5+ habituales servidos hoy)
            data.communityShiftCompleted = false;
            data.regularsServedToday = 0;
            if (regulars != null)
            {
                foreach (var profile in regulars.GetAllProfiles())
                {
                    if (profile.Value.lastVisitDay == data.day && profile.Value.IsRecognized)
                    {
                        data.regularsServedToday++;
                    }
                }
                if (data.regularsServedToday >= 5)
                {
                    string flagKey = "radio_notified_community_shift";
                    bool alreadyNotified = save != null && save.radioNotifiedFlags != null && save.radioNotifiedFlags.Contains(flagKey);
                    if (!alreadyNotified)
                    {
                        data.communityShiftCompleted = true;
                    }
                }
            }

            return data;
        }

        private RadioHeadline? CreateHeadlineFromTemplate(HeadlineCandidate candidate, long day)
        {
            Dictionary<string, List<string>> templates = GetTemplates();

            if (!templates.TryGetValue(candidate.templateKey, out var templateList) || templateList.Count == 0)
            {
                Debug.LogWarning($"[CustomRadioManager] Plantilla no encontrada: {candidate.templateKey}");
                return null;
            }

            string template = templateList[UnityEngine.Random.Range(0, templateList.Count)];

            // Reemplazar variables
            if (candidate.variables != null)
            {
                foreach (var kvp in candidate.variables)
                {
                    template = template.Replace(kvp.Key, kvp.Value);
                }
            }

            string headlineId = $"radio_hd_{candidate.templateKey}_{day}_{UnityEngine.Random.Range(1000, 9999)}";

            var headline = new RadioHeadline
            {
                headlineId = headlineId,
                text = template,
                triggerFlags = candidate.triggerFlags,
                dayGenerated = day,
                isHeard = false
            };

            return headline;
        }

        private void QueueHeadline(RadioHeadline headline)
        {
            _headlines.Insert(0, headline); // Más recientes al principio

            // Mantener solo los últimos MAX_HEADLINES
            while (_headlines.Count > MAX_HEADLINES)
            {
                _headlines.RemoveAt(_headlines.Count - 1);
            }

            // Marcar flags como notificados para no repetir
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                if (save.radioNotifiedFlags == null) save.radioNotifiedFlags = new List<string>();
                foreach (string flag in headline.triggerFlags)
                {
                    if (!save.radioNotifiedFlags.Contains(flag))
                        save.radioNotifiedFlags.Add(flag);
                }
            }

            if (SaveManager.Instance is var saveManagerRef2 && saveManagerRef2 != null) saveManagerRef2.MarkDirty();
            Debug.Log($"[CustomRadioManager] Nuevo titular: {headline.text.Substring(0, Math.Min(50, headline.text.Length))}...");
        }

        private Dictionary<string, List<string>> GetTemplates()
        {
            var templates = new Dictionary<string, List<string>>();

            // PLANTILLAS OFFLINE AUTHORED (es-CL, 1-2 líneas)
            templates["first_oven_recipe"] = new List<string>
            {
                "Hoy el restaurante estrenó su horno con un {recipeName} dorado y humeante. El aroma cruzó la plaza y llegó hasta la torre Bauer.",
                "Primera hornada del día: {recipeName}. Los vecinos dicen que se olía desde el huerto comunal. ¡Así se cocina en Vicuña!"
            };

            templates["mastery_5stars"] = new List<string>
            {
                "¡Maestría total! El {recipeName} del chef alcanzó las 5 estrellas. Cuarenta servicios perfeccionando el punto exacto. El valle entero lo celebra.",
                "Quinta estrella para el {recipeName}. Ya no es receta, es memoria muscular. Los comensales habituales aplauden en la mesa."
            };

            templates["identity_unlocked"] = new List<string>
            {
                "La casona del Elqui ya tiene su sello: \"{identityTitle}\". Estilo {identityStyle} reconocido por los vecinos. Las decoraciones nuevas ya adornan la vereda.",
                "Identidad confirmada: {identityTitle}. Cuando la cocina habla con acento propio, el pueblo escucha. ¡Felicitaciones, chef!"
            };

            templates["merchant_arc_completed"] = new List<string>
            {
                "Historia cerrada con {merchantName}. Tres encargos, tres lecciones, una amistad forjada en el fuego de la cocina. El comerciante ya tiene su sitio en la mesa.",
                "{merchantName} completó su arco de encargos. La recompensa no son monedas: es el respeto del valle. Pasa por su puesto, te espera con lo mejor."
            };

            templates["first_dish_served"] = new List<string>
            {
                "Primer plato servido en la casona: {recipeName}. Un viajero de paso probó y dijo: \"Esto sabe a casa\". El viaje del chef empieza hoy.",
                "La primera bandeja cruzó la puerta: {recipeName}. Nervios, fuego, sal justa. El comensal cerró los ojos y sonrió. Así comienza la leyenda."
            };

            templates["regular_3visits"] = new List<string>
            {
                "{customerName} cumplió tres visitas. Ya no es cliente, es vecino de mesa. Su pedido favorito lo sabemos de memoria. La lealtad se cocina a fuego lento.",
                "Tercera vez que {customerName} elige nuestra cocina. Los habituales son el pulso del restaurante. Gracias por volver, siempre."
            };

            templates["expansion_unlocked"] = new List<string>
            {
                "Nuevas puertas abiertas: {expansionName}. La casona crece hacia el huerto, la terraza, el futuro. Más mesas, más historias, más valle.",
                "Expansión confirmada: {expansionName}. Donde antes había muro, ahora hay comensales. El Elqui cabe entero en nuestra cocina."
            };

            templates["first_traditional_recipe"] = new List<string>
            {
                "Primera vez que sale de nuestra olla un {recipeName}. Receta del abuelo, manos nuevas. El sabor del valle no se olvida, se hereda.",
                "Debut del {recipeName} en la carta. Choclo, zapallo, cariño y tiempo. Los mayores asienten: \"Así es, así sabe el Elqui\"."
            };

            templates["community_shift"] = new List<string>
            {
                "Turno comunitario cerrado: {count} habituales en una tarde. Conny, Tomás, la pareja del jueves, Alex... La casona late al ritmo del pueblo.",
                "{count} vecinos fieles compartieron mesa hoy. No hay reseña que valga más que una silla ocupada por quien ya conoce tu sazón."
            };

            return templates;
        }

        // ==================== SAVE/LOAD CALLBACKS ====================

        public void OnSaveGame(SaveData data)
        {
            if (data == null) return;

            if (data.radioHeadlines == null)
                data.radioHeadlines = new List<RadioHeadline>();

            data.radioHeadlines.Clear();
            data.radioHeadlines.AddRange(_headlines);
        }

        public void OnLoadGame(SaveData data)
        {
            if (data == null) return;

            // Migración v12 → v13: inicializar radioHeadlines y radioNotifiedFlags
            if (data.saveVersion < 13)
            {
                if (data.radioHeadlines == null)
                    data.radioHeadlines = new List<RadioHeadline>();
                if (data.radioNotifiedFlags == null)
                    data.radioNotifiedFlags = new List<string>();
                Debug.Log("[CustomRadioManager] Migración v13 completada en OnLoadGame.");
            }

            HydrateFromSave();
        }

        // ==================== HELPER CLASSES ====================

        private class ShiftEventsData
        {
            public long day;
            public bool firstOvenRecipeUsed;
            public string firstOvenRecipeName;
            public List<string> recipesMastered5StarsToday = new List<string>();
            public bool newIdentityUnlocked;
            public string newIdentityTitle;
            public string newIdentityStyle;
            public bool merchantArcCompleted;
            public string completedMerchantName;
            public bool firstDishServedEver;
            public string firstDishName;
            public List<RegularCustomerProfile> regularsReached3Visits = new List<RegularCustomerProfile>();
            public bool expansionUnlocked;
            public string expansionId;
            public string expansionName;
            public List<string> firstTraditionalRecipeServed = new List<string>();
            public bool communityShiftCompleted;
            public int regularsServedToday;
        }

        private class HeadlineCandidate
        {
            public string templateKey;
            public int priority;
            public Dictionary<string, string> variables;
            public string[] triggerFlags;
        }
    }
}