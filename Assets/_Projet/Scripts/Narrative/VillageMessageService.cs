using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Customers;
using VillaDelChef.Restaurant;
using VillaDelChef.StoryEpisodes;
using VillaDelChef.Save;
using VillaDelChef.Progression;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Representa un mensaje ficticio offline del entorno de la villa.
    /// Generado por eventos reales del día sin IA en runtime.
    /// </summary>
    [Serializable]
    public struct VillageMessage
    {
        public string messageId;              // ej. "msg_vc_merchant_elena_001_day15"
        public string senderFictionalName;    // ej. "Elena (Mercader del Valle)"
        public SenderRole senderRole;         // Merchant / Neighbor / Friend
        public string text;                   // Texto en es-CL, 2-3 líneas
        public string triggerCondition;       // Condición que lo gatilló (debug/UI)
        public long dayGenerated;             // Día de juego (WorldClockManager.DayOfPlaythrough)
        public bool isRead;
        public string linkedQuestId;          // QuestSO.questID si es un encargo (opcional)
        public bool rewardClaimed;            // Si se reclamó la recompensa del encargo
    }

    public enum SenderRole
    {
        Merchant,     // Comerciante del valle (Elena, Bruno, etc.)
        Neighbor,     // Vecino/a de Vicuña
        Friend        // Amigo del elenco (Alex, Conny, etc.)
    }

    /// <summary>
    /// Servicio singleton para mensajería ficticia offline del pueblo (VC-E20, MX-10, HU-018).
    /// Genera 0-3 mensajes al cierre de turno basados en eventos reales del día.
    /// Plantillas authored offline con variables reales ({recipeName}, {customerName}, {day}, {stars}).
    /// Sin IA runtime. Máximo 10 mensajes en bandeja (FIFO).
    /// </summary>
    public class VillageMessageService : MonoBehaviour
    {
        public static VillageMessageService Instance { get; private set; }

        private const int MAX_MESSAGES = 10;
        private const int MAX_MESSAGES_PER_DAY = 3;

        private List<VillageMessage> _messages = new List<VillageMessage>();
        private int _messagesGeneratedToday = 0;
        private long _currentDayTracked = -1;
        private SaveManager _boundSaveManager;
        private RestaurantOperatingManager _boundOperatingManager;
        private bool _hasHydratedFromSave = false;

        // Plantillas de mensajes por tipo de remitente y condición
        private readonly Dictionary<string, List<string>> _merchantTemplates = new Dictionary<string, List<string>>();
        private readonly Dictionary<string, List<string>> _neighborTemplates = new Dictionary<string, List<string>>();
        private readonly Dictionary<string, List<string>> _friendTemplates = new Dictionary<string, List<string>>();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                if (Application.isPlaying) DontDestroyOnLoad(gameObject);
            }
            else if (Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }
        }

        private void Start()
        {
            InitializeTemplates();
            SubscribeToEvents();
            BindSaveLifecycle();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
            UnbindSaveLifecycle();
            if (Instance == this) Instance = null;
        }

        private void BindSaveLifecycle()
        {
            SaveManager manager = SaveManager.Instance;
            if (_boundSaveManager == manager)
            {
                if (manager != null && manager.CurrentSave != null && !_hasHydratedFromSave && _messages.Count == 0)
                    OnLoadGame(manager.CurrentSave);
                return;
            }

            UnbindSaveLifecycle();
            _boundSaveManager = manager;
            _hasHydratedFromSave = false;
            if (_boundSaveManager == null) return;

            _boundSaveManager.OnSaveGame += OnSaveGame;
            _boundSaveManager.OnLoadGame += OnLoadGame;
            if (_boundSaveManager.CurrentSave != null)
                OnLoadGame(_boundSaveManager.CurrentSave);
        }

        private void UnbindSaveLifecycle()
        {
            if (_boundSaveManager == null) return;
            _boundSaveManager.OnSaveGame -= OnSaveGame;
            _boundSaveManager.OnLoadGame -= OnLoadGame;
            _boundSaveManager = null;
        }

        private void InitializeTemplates()
        {
            // ---- MERCHANT TEMPLATES (Comerciantes del valle) ----
            _merchantTemplates["recipe_mastery"] = new List<string>
            {
                "¡Felicitaciones por dominar el {recipeName} con {stars} estrellas! La calidad de tus platos eleva el estándar de todo el valle. Pasa por mi puesto cuando quieras, tengo ingredientes especiales reservados para ti. — Elena",
                "He probado tu {recipeName} y está a la altura de los mejores cocineros de la región. Tu maestría ({stars}★) no pasa desapercibida. Te guardaré los mejores productos de la cosecha. — Bruno",
                "El {recipeName} que preparaste ayer llegó a oídos del mercado. Con {stars}★ de maestría, te ganaste mi respeto y un descuento permanente en semillas premium. — Marina"
            };

            _merchantTemplates["regular_customer_served"] = new List<string>
            {
                "Vi a {customerName} salir de tu casona con una sonrisa ancha. Los habituales son el alma del negocio; cuídalos y el valle te cuidará a ti. — Elena",
                "Los vecinos comentan que {customerName} ya no come en otra parte. Ese tipo de lealtad no se compra, se cocina. Sigue así. — Bruno",
                "Cuando un cliente habitual como {customerName} vuelve día tras día, significa que tu cocina tiene 'alma'. Eso vale más que cualquier certificado. — Tomás"
            };

            _merchantTemplates["high_reputation"] = new List<string>
            {
                "Tu reputación en Vicuña ha crecido hasta {reputation} puntos. Los comerciantes del paseo hablan de tu casona como referencia. Aquí tienes un anticipo de la cosecha de temporada. — Elena",
                "Con {reputation} de reputación, hasta los turistas preguntan por 'el chef del Elqui'. Mi consejo: no subas los precios, sube la calidad. — Bruno"
            };

            _merchantTemplates["quest_available"] = new List<string>
            {
                "Tengo un encargo que solo tú puedes resolver. Necesito {questItem} para un cliente especial de Santiago. La recompensa vale la pena. Pasa por mi puesto y hablamos. — Elena",
                "Se me presentó una oportunidad única: un pedido grande de {questItem} para la fiesta de la vendimia. Si te interesa, ven a coordinar los detalles. — Bruno"
            };

            // ---- NEIGHBOR TEMPLATES (Vecinos de Vicuña) ----
            _neighborTemplates["dish_praise"] = new List<string>
            {
                "Ayer probé tu {recipeName} y todavía tengo el sabor en los dedos. Mi abuela diría que 'tiene el sazón de la tierra'. Gracias por mantener viva la cocina de acá. — Doña Rosa (calle San Martín)",
                "El aroma de tu {recipeName} cruzó la plaza y llegó a mi cocina. Hacía años no olía un guiso así de honesto. Felicitaciones, vecino. — Don Arturo (Plaza Gabriela Mistral)",
                "Mi nieto no para de hablar del {recipeName} de tu restaurante. Dice que sabe 'a domingo en familia'. Eso es lo que importa, ¿no? — Doña Carmen (calle Gabriela Mistral)"
            };

            _neighborTemplates["seasonal_ingredient"] = new List<string>
            {
                "Vi que usaste {ingredientName} fresco de la huerta comunitaria en tu {recipeName}. Se nota la diferencia: el sabor tiene 'raíz'. Sigue comprando local, vecino. — Don Luis (Huerto Elqui)",
                "Las {ingredientName} de este año están dulces como miel. Tu {recipeName} las honró como corresponde. Un placer oler la cocina del valle desde mi ventana. — Doña Marta (Paseo Peatonal)"
            };

            _neighborTemplates["restaurant_milestone"] = new List<string>
            {
                "Escuché que tu casona cumplió {day} días abierta. En Vicuña sabemos lo que cuesta mantener las puertas abiertas. Brindis por muchos más. — Don Arturo",
                "Dicen que el día {day} abriste las puertas por primera vez. Hoy el aroma de tu cocina es parte del paisaje de la plaza. Gracias por no rendirte. — Doña Rosa"
            };

            // ---- FRIEND TEMPLATES (Elenco social: Alex, Conny, etc.) ----
            _friendTemplates["chef_milestone"] = new List<string>
            {
                "¡{stars} estrellas en {recipeName}! Te lo dije: la práctica hace al maestro. ¿Celebramos con una once en la plaza? — {friendName}",
                "Acabo de ver tu {recipeName} con {stars}★ en el cuaderno. Sabía que lo ibas a lograr. La próxima ronda de mote con huesillos va por mi cuenta. — {friendName}"
            };

            _friendTemplates["shift_summary"] = new List<string>
            {
                "Turno largo ayer, ¿eh? {customersServed} comensales servidos y la cocina intacta. Te vi desde la vereda y pensé: 'ese chef no para'. Orgulloso/a de ti. — {friendName}",
                "Dicen que anoche cerraste tarde y aún así el {recipeName} salió perfecto. Esa constancia es lo que te va a llevar lejos. Descansa hoy, ¿dale? — {friendName}"
            };

            _friendTemplates["review_received"] = new List<string>
            {
                "Vi la reseña de {customerName}: '{reviewText}' — Te lo mereces. A veces uno no se da cuenta del impacto que tiene hasta que lo lee. — {friendName}",
                "Alguien escribió sobre tu {recipeName}: '{reviewText}'. Me emocioné leyéndola. Tu cocina cuenta historias, {friendName}. — {friendName}"
            };
        }

        private void SubscribeToEvents()
        {
            RebindOperatingManager();
            UnityEngine.SceneManagement.SceneManager.sceneLoaded -= HandleSceneLoaded;
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += HandleSceneLoaded;

            // También escuchar cambio de día por si acaso
            GameEvents.OnClockTick -= OnClockTickHandler;
            GameEvents.OnClockTick += OnClockTickHandler;
        }

        private void HandleSceneLoaded(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode)
        {
            RebindOperatingManager();
            BindSaveLifecycle();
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
                _boundOperatingManager.OnOperatingPhaseChanged -= OnOperatingPhaseChanged;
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
        }

        private void OnClockTickHandler(int hour, int minute, string intervalName)
        {
            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
            if (_currentDayTracked != currentDay)
            {
                _currentDayTracked = currentDay;
                _messagesGeneratedToday = 0;
            }
        }

        private void OnOperatingPhaseChanged(RestaurantOperatingState phase)
        {
            // Generar mensajes al cerrar el restaurante (fin de turno)
            if (phase == RestaurantOperatingState.Closed)
            {
                TryGenerateMessagesForDay();
            }
        }

        // ==================== PUBLIC API ====================

        /// <summary>
        /// Encola un mensaje en la bandeja (máx 10, FIFO).
        /// </summary>
        public void QueueMessage(VillageMessage message)
        {
            if (string.IsNullOrEmpty(message.messageId))
            {
                message.messageId = GenerateMessageId(message.senderRole);
            }

            if (_messages.Exists(existing => existing.messageId == message.messageId))
            {
                Debug.LogWarning($"[VillageMessageService] Mensaje duplicado ignorado: {message.messageId}");
                return;
            }

            _messages.Insert(0, message); // Más recientes al principio

            // FIFO: mantener solo los últimos MAX_MESSAGES
            while (_messages.Count > MAX_MESSAGES)
            {
                _messages.RemoveAt(_messages.Count - 1);
            }

            if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
            string preview = message.text ?? string.Empty;
            Debug.Log($"[VillageMessageService] Nuevo mensaje de {message.senderFictionalName}: {preview.Substring(0, Mathf.Min(40, preview.Length))}...");
        }

        /// <summary>
        /// Obtiene mensajes para el teléfono (máx 10, no leídos primero).
        /// </summary>
        public List<VillageMessage> GetMessagesForPhone()
        {
            var result = new List<VillageMessage>(_messages);

            // Ordenar: no leídos primero, luego por día descendente y desempate estable por posición original
            var indices = new Dictionary<VillageMessage, int>(result.Count);
            for (int i = 0; i < result.Count; i++) indices[result[i]] = i;
            result.Sort((a, b) =>
            {
                if (a.isRead != b.isRead) return a.isRead ? 1 : -1;
                int dayCmp = b.dayGenerated.CompareTo(a.dayGenerated);
                if (dayCmp != 0) return dayCmp;
                return indices[a].CompareTo(indices[b]);
            });

            int count = Mathf.Min(result.Count, MAX_MESSAGES);
            return result.GetRange(0, count);
        }

        /// <summary>
        /// Marca un mensaje como leído.
        /// </summary>
        public void MarkAsRead(string messageId)
        {
            for (int i = 0; i < _messages.Count; i++)
            {
                if (_messages[i].messageId == messageId)
                {
                    var msg = _messages[i];
                    msg.isRead = true;
                    _messages[i] = msg;
                    if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
                    Debug.Log($"[VillageMessageService] Mensaje {messageId} marcado como leído.");
                    return;
                }
            }
            Debug.LogWarning($"[VillageMessageService] MarkAsRead: mensaje no encontrado: {messageId}");
        }

        /// <summary>
        /// Elimina un mensaje de la bandeja.
        /// </summary>
        public void DeleteMessage(string messageId)
        {
            int removed = _messages.RemoveAll(m => m.messageId == messageId);
            if (removed > 0)
            {
                if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
                Debug.Log($"[VillageMessageService] Mensaje {messageId} eliminado.");
            }
        }

        /// <summary>
        /// Registra de forma idempotente que el encargo asociado fue aceptado.
        /// El nombre legacy rewardClaimed se conserva para no romper partidas v12+.
        /// </summary>
        public bool MarkQuestAccepted(string messageId)
        {
            for (int i = 0; i < _messages.Count; i++)
            {
                if (_messages[i].messageId != messageId) continue;

                var msg = _messages[i];
                if (msg.rewardClaimed && msg.isRead) return false;
                msg.rewardClaimed = true;
                msg.isRead = true;
                _messages[i] = msg;
                if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
                return true;
            }

            Debug.LogWarning($"[VillageMessageService] MarkQuestAccepted: mensaje no encontrado: {messageId}");
            return false;
        }

        /// <summary>
        /// Genera 0-3 mensajes basados en eventos reales del día.
        /// Llamado al cierre de turno (RestaurantOperatingManager.OnShiftEnd).
        /// </summary>
        public void TryGenerateMessagesForDay()
        {
            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;

            if (_currentDayTracked != currentDay)
            {
                _currentDayTracked = currentDay;
                _messagesGeneratedToday = 0;
            }

            if (_messagesGeneratedToday >= MAX_MESSAGES_PER_DAY) return;

            // Recopilar eventos del día para decidir qué mensajes generar
            var dayEvents = CollectDayEvents();

            int messagesToGenerate = UnityEngine.Random.Range(0, Math.Min(3, MAX_MESSAGES_PER_DAY - _messagesGeneratedToday) + 1);

            for (int i = 0; i < messagesToGenerate && _messagesGeneratedToday < MAX_MESSAGES_PER_DAY; i++)
            {
                VillageMessage? msg = GenerateMessageFromEvents(dayEvents, currentDay);
                if (msg.HasValue)
                {
                    QueueMessage(msg.Value);
                    _messagesGeneratedToday++;
                }
            }
        }

        /// <summary>
        /// Fuerza generación de mensaje de prueba (solo testing).
        /// </summary>
        public void ForceGenerateTestMessage(SenderRole role, string templateKey)
        {
            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
            var msg = CreateMessageFromTemplate(role, templateKey, currentDay, null, "test_manual");
            if (msg.HasValue) QueueMessage(msg.Value);
        }

        // ==================== INTERNAL: GENERACIÓN BASADA EN EVENTOS REALES ====================

        private DayEventsData CollectDayEvents()
        {
            var data = new DayEventsData
            {
                day = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1,
                customersServed = 0,
                regularCustomersServed = 0,
                recipesMasteredToday = new List<string>(),
                questsCompletedToday = new List<string>(),
                reviewsReceived = new List<Review>(),
                highestReputation = 0,
                helperName = ""
            };

            // Clientes servidos hoy (desde CustomerManager o SaveData)
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                data.customersServed = save.customersServedTotal; // Total acumulado, no diario
                // Para clientes habituales, usar RegularCustomerService
                if (RegularCustomerService.Instance != null)
                {
                    foreach (var profile in RegularCustomerService.Instance.GetAllProfiles())
                    {
                        if (profile.Value.lastVisitDay == data.day)
                        {
                            data.regularCustomersServed++;
                        }
                    }
                }
            }

            // Maestrías subidas hoy (desde RecipeMasteryManager)
            if (RecipeMasteryManager.Instance != null)
            {
                foreach (var record in RecipeMasteryManager.Instance.GetAllRecords())
                {
                    // No tenemos timestamp por receta, así que aproximamos:
                    // si la maestría subió recientemente (última sesión), la incluimos
                    if (record.masteryStars > 0)
                    {
                        data.recipesMasteredToday.Add(record.recipeID);
                    }
                }
            }

            // Misiones completadas hoy (desde QuestManager)
            if (QuestManager.Instance != null)
            {
                foreach (var aq in QuestManager.Instance.activeQuests)
                {
                    if (aq.isCompleted && aq.questData != null)
                    {
                        data.questsCompletedToday.Add(aq.questData.questID);
                    }
                }
            }

            // Reseñas de hoy
            if (ReviewService.Instance != null)
            {
                foreach (var review in ReviewService.Instance.GetAllReviews())
                {
                    if (review.dayGenerated == data.day)
                    {
                        data.reviewsReceived.Add(review);
                    }
                }
            }

            // Reputación actual (desde SaveData)
            data.highestReputation = save?.reputation ?? 10;

            // Nombre del ayudante actual
            if (!string.IsNullOrEmpty(save?.selectedHelperCharacterID))
            {
                var helperSO = Resources.Load<CharacterSO>($"Characters/{save.selectedHelperCharacterID}");
                data.helperName = helperSO != null ? helperSO.displayName : save.selectedHelperCharacterID;
            }

            return data;
        }

        private VillageMessage? GenerateMessageFromEvents(DayEventsData events, long currentDay)
        {
            var candidates = new List<MessageCandidate>();

            // 1. MAESTRÍA DE RECETA (Merchant)
            foreach (string recipeId in events.recipesMasteredToday)
            {
                var recipe = (RecipeManager.Instance is var recipeManagerRef && recipeManagerRef != null ? recipeManagerRef.GetRecipeByID(recipeId) : null);
                if (recipe != null)
                {
                    int stars = (RecipeMasteryManager.Instance is var recipeMasteryManagerRef && recipeMasteryManagerRef != null ? recipeMasteryManagerRef.GetStars(recipeId) : 0);
                    if (stars > 0)
                    {
                        candidates.Add(new MessageCandidate
                        {
                            role = SenderRole.Merchant,
                            templateKey = "recipe_mastery",
                            priority = 10,
                            variables = new Dictionary<string, string>
                            {
                                ["{recipeName}"] = recipe.recipeName,
                                ["{stars}"] = stars.ToString()
                            }
                        });
                    }
                }
            }

            // 2. CLIENTES HABITUALES SERVIDOS (Merchant)
            if (events.regularCustomersServed > 0)
            {
                // Obtener nombre de un habitual servido hoy
                string regularName = "un vecino";
                if (RegularCustomerService.Instance != null)
                {
                    foreach (var profile in RegularCustomerService.Instance.GetAllProfiles())
                    {
                        if (profile.Value.lastVisitDay == currentDay)
                        {
                            var charSO = Resources.Load<CharacterSO>($"Characters/{profile.Value.fictionalCustomerId.Replace("vc_ficticio_", "")}");
                            regularName = charSO != null ? charSO.displayName : profile.Value.fictionalCustomerId;
                            break;
                        }
                    }
                }

                candidates.Add(new MessageCandidate
                {
                    role = SenderRole.Merchant,
                    templateKey = "regular_customer_served",
                    priority = 8,
                    variables = new Dictionary<string, string>
                    {
                        ["{customerName}"] = regularName
                    }
                });
            }

            // 3. REPUTACIÓN ALTA (Merchant)
            if (events.highestReputation >= 25 && events.highestReputation % 10 == 0) // Cada 10 puntos
            {
                candidates.Add(new MessageCandidate
                {
                    role = SenderRole.Merchant,
                    templateKey = "high_reputation",
                    priority = 6,
                    variables = new Dictionary<string, string>
                    {
                        ["{reputation}"] = events.highestReputation.ToString()
                    }
                });
            }

            // 4. MISIONES DISPONIBLES (Merchant - encargo)
            if (QuestManager.Instance != null)
            {
                foreach (var quest in QuestManager.Instance.activeQuests)
                {
                    if (quest.questData != null && quest.questData.isPartOfArc && !quest.isAccepted)
                    {
                        candidates.Add(new MessageCandidate
                        {
                            role = SenderRole.Merchant,
                            templateKey = "quest_available",
                            priority = 9,
                            variables = new Dictionary<string, string>
                            {
                                ["{questItem}"] = quest.questData.title // Usar title en lugar de questName
                            },
                            linkedQuestId = quest.questData.questID
                        });
                        break; // Solo uno
                    }
                }
            }

            // 5. ELOGIO A PLATO (Neighbor)
            if (events.customersServed > 5) // Umbral arbitrario
            {
                // Buscar plato más servido hoy (simplificación: usar receta del día)
                string dishName = "tu plato del día";
                if (WorldClockManager.Instance != null && WorldClockManager.Instance.dailyMenuSpecials.Count > 0)
                {
                    var recipe = (RecipeManager.Instance is var recipeManagerRef2 && recipeManagerRef2 != null ? recipeManagerRef2.GetRecipeByID(WorldClockManager.Instance.dailyMenuSpecials[0]) : null);
                    if (recipe != null) dishName = recipe.recipeName;
                }

                candidates.Add(new MessageCandidate
                {
                    role = SenderRole.Neighbor,
                    templateKey = "dish_praise",
                    priority = 7,
                    variables = new Dictionary<string, string>
                    {
                        ["{recipeName}"] = dishName
                    }
                });
            }

            // 6. INGREDIENTE DE TEMPORADA (Neighbor)
            if (SeasonManager.Instance != null)
            {
                string seasonalIngredient = GetSeasonalIngredientName();
                if (!string.IsNullOrEmpty(seasonalIngredient))
                {
                    candidates.Add(new MessageCandidate
                    {
                        role = SenderRole.Neighbor,
                        templateKey = "seasonal_ingredient",
                        priority = 5,
                        variables = new Dictionary<string, string>
                        {
                            ["{ingredientName}"] = seasonalIngredient,
                            ["{recipeName}"] = "tu plato de temporada"
                        }
                    });
                }
            }

            // 7. HITO DE DÍAS ABIERTO (Neighbor)
            if (events.day % 7 == 0 || events.day % 30 == 0) // Semanal o mensual
            {
                candidates.Add(new MessageCandidate
                {
                    role = SenderRole.Neighbor,
                    templateKey = "restaurant_milestone",
                    priority = 4,
                    variables = new Dictionary<string, string>
                    {
                        ["{day}"] = events.day.ToString()
                    }
                });
            }

            // 8. HITO DE CHEF - MAESTRÍA (Friend)
            if (events.recipesMasteredToday.Count > 0)
            {
                string recipeId = events.recipesMasteredToday[0];
                var recipe = (RecipeManager.Instance is var recipeManagerRef3 && recipeManagerRef3 != null ? recipeManagerRef3.GetRecipeByID(recipeId) : null);
                int stars = (RecipeMasteryManager.Instance is var recipeMasteryManagerRef2 && recipeMasteryManagerRef2 != null ? recipeMasteryManagerRef2.GetStars(recipeId) : 0);
                string friendName = events.helperName;
                if (string.IsNullOrEmpty(friendName)) friendName = "Tu ayudante";

                if (recipe != null && stars > 0)
                {
                    candidates.Add(new MessageCandidate
                    {
                        role = SenderRole.Friend,
                        templateKey = "chef_milestone",
                        priority = 9,
                        variables = new Dictionary<string, string>
                        {
                            ["{recipeName}"] = recipe.recipeName,
                            ["{stars}"] = stars.ToString(),
                            ["{friendName}"] = friendName
                        }
                    });
                }
            }

            // 9. RESUMEN DE TURNO (Friend)
            if (events.customersServed > 0)
            {
                string friendName = events.helperName;
                if (string.IsNullOrEmpty(friendName)) friendName = "Tu ayudante";
                string dishName = "plato del día";
                if (WorldClockManager.Instance != null && WorldClockManager.Instance.dailyMenuSpecials.Count > 0)
                {
                    var recipe = (RecipeManager.Instance is var recipeManagerRef4 && recipeManagerRef4 != null ? recipeManagerRef4.GetRecipeByID(WorldClockManager.Instance.dailyMenuSpecials[0]) : null);
                    if (recipe != null) dishName = recipe.recipeName;
                }

                candidates.Add(new MessageCandidate
                {
                    role = SenderRole.Friend,
                    templateKey = "shift_summary",
                    priority = 6,
                    variables = new Dictionary<string, string>
                    {
                        ["{customersServed}"] = events.customersServed.ToString(),
                        ["{recipeName}"] = dishName,
                        ["{friendName}"] = friendName
                    }
                });
            }

            // 10. RESEÑA RECIBIDA (Friend)
            if (events.reviewsReceived.Count > 0)
            {
                var review = events.reviewsReceived[0]; // La más reciente
                string friendName = events.helperName;
                if (string.IsNullOrEmpty(friendName)) friendName = "Tu ayudante";

                candidates.Add(new MessageCandidate
                {
                    role = SenderRole.Friend,
                    templateKey = "review_received",
                    priority = 8,
                    variables = new Dictionary<string, string>
                    {
                        ["{customerName}"] = review.authorFictionalName,
                        ["{reviewText}"] = review.text,
                        ["{friendName}"] = friendName
                    }
                });
            }

            // Seleccionar candidato con mayor prioridad (y algo de aleatoriedad)
            if (candidates.Count == 0) return null;

            candidates.Sort((a, b) => b.priority.CompareTo(a.priority));
            // Tomar de los top 3 con peso
            int pickIndex = UnityEngine.Random.Range(0, Mathf.Min(3, candidates.Count));
            var chosen = candidates[pickIndex];

            return CreateMessageFromTemplate(chosen.role, chosen.templateKey, currentDay, chosen.variables, chosen.linkedQuestId);
        }

        private VillageMessage? CreateMessageFromTemplate(SenderRole role, string templateKey, long day, Dictionary<string, string> variables = null, string linkedQuestId = null)
        {
            Dictionary<string, List<string>> templateDict = role switch
            {
                SenderRole.Merchant => _merchantTemplates,
                SenderRole.Neighbor => _neighborTemplates,
                SenderRole.Friend => _friendTemplates,
                _ => null
            };

            if (templateDict == null || !templateDict.TryGetValue(templateKey, out var templates) || templates.Count == 0)
            {
                return null;
            }

            string template = templates[UnityEngine.Random.Range(0, templates.Count)];

            // Reemplazar variables
            if (variables != null)
            {
                foreach (var kvp in variables)
                {
                    template = template.Replace(kvp.Key, kvp.Value);
                }
            }

            // Nombre ficticio del remitente
            string senderName = role switch
            {
                SenderRole.Merchant => GetRandomMerchantName(),
                SenderRole.Neighbor => GetRandomNeighborName(),
                SenderRole.Friend => GetRandomFriendName(),
                _ => "Vecino"
            };

            var message = new VillageMessage
            {
                messageId = GenerateMessageId(role),
                senderFictionalName = senderName,
                senderRole = role,
                text = template,
                triggerCondition = templateKey,
                dayGenerated = day,
                isRead = false,
                linkedQuestId = linkedQuestId ?? "",
                rewardClaimed = false
            };

            return message;
        }

        private string GenerateMessageId(SenderRole role)
        {
            string prefix = role switch
            {
                SenderRole.Merchant => "msg_merchant",
                SenderRole.Neighbor => "msg_neighbor",
                SenderRole.Friend => "msg_friend",
                _ => "msg"
            };
            return $"{prefix}_{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}_{UnityEngine.Random.Range(1000, 9999)}";
        }

        private string GetRandomMerchantName()
        {
            string[] names = { "Elena (Mercader del Valle)", "Bruno (Proveedor Elqui)", "Marina (Pescadería Costa)", "Tomás (Carnicería Tradicional)", "Amelia (Panadería Mistral)" };
            return names[UnityEngine.Random.Range(0, names.Length)];
        }

        private string GetRandomNeighborName()
        {
            string[] names = { "Doña Rosa (Calle San Martín)", "Don Arturo (Plaza Gabriela Mistral)", "Doña Carmen (Calle Gabriela Mistral)", "Don Luis (Huerto Elqui)", "Doña Marta (Paseo Peatonal)" };
            return names[UnityEngine.Random.Range(0, names.Length)];
        }

        private string GetRandomFriendName()
        {
            string[] names = { "Alex", "Conny", "Marco", "Sofía", "Lucas", "Elena" };
            return names[UnityEngine.Random.Range(0, names.Length)];
        }

        private string GetSeasonalIngredientName()
        {
            if (SeasonManager.Instance == null) return null;

            string season = (SeasonManager.Instance.CurrentSeason is var seasonSORef && seasonSORef != null ? seasonSORef.seasonID : null) ?? "";
            return season switch
            {
                "spring" => "espárragos y guisantes",
                "summer" => "tomates y choclos",
                "autumn" => "calabazas y castañas",
                "winter" => "porotos y acelgas",
                _ => "ingredientes de estación"
            };
        }

        // ==================== SAVE/LOAD CALLBACKS ====================

        public void OnSaveGame(SaveData data)
        {
            if (data == null) return;

            if (data.villageMessages == null)
                data.villageMessages = new List<VillageMessage>();

            data.villageMessages.Clear();
            data.villageMessages.AddRange(_messages);
        }

        public void OnLoadGame(SaveData data)
        {
            if (data == null) return;

            // Migración v11: inicializar villageMessages si es null
            if (data.saveVersion < 11)
            {
                if (data.villageMessages == null)
                {
                    data.villageMessages = new List<VillageMessage>();
                }
            }

            _messages.Clear();
            _hasHydratedFromSave = true;
            if (data.villageMessages != null)
            {
                var knownIds = new HashSet<string>();
                foreach (VillageMessage loaded in data.villageMessages)
                {
                    VillageMessage message = loaded;
                    if (string.IsNullOrEmpty(message.messageId))
                        message.messageId = GenerateMessageId(message.senderRole);
                    if (!knownIds.Add(message.messageId)) continue;
                    _messages.Add(message);
                    if (_messages.Count >= MAX_MESSAGES) break;
                }
            }

            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
            _currentDayTracked = currentDay;
            _messagesGeneratedToday = 0;
            foreach (var m in _messages)
            {
                if (m.dayGenerated == currentDay) _messagesGeneratedToday++;
            }

            Debug.Log($"[VillageMessageService] Hidratados {_messages.Count} mensajes. Hoy generados: {_messagesGeneratedToday}");
        }

        // ==================== HELPER CLASSES ====================

        private class DayEventsData
        {
            public long day;
            public int customersServed;
            public int regularCustomersServed;
            public List<string> recipesMasteredToday = new List<string>();
            public List<string> questsCompletedToday = new List<string>();
            public List<Review> reviewsReceived = new List<Review>();
            public int highestReputation;
            public string helperName;
        }

        private class MessageCandidate
        {
            public SenderRole role;
            public string templateKey;
            public int priority;
            public Dictionary<string, string> variables;
            public string linkedQuestId;
        }
    }
}
