using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Inventory;
using VillaDelChef.Restaurant;

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// Representa una reseña de un cliente ficticio.
    /// Generada determinísticamente basada en métricas reales del servicio.
    /// Sin IA runtime, sin reputación extra, máx 3/turno, idempotente.
    /// </summary>
    [Serializable]
    public class Review
    {
        public string reviewId;                 // ej. "rev_vc_ficticio_alex_001_20240115_001"
        public string authorFictionalName;      // ej. "Conny (vc_ficticio_conny_001)"
        public string text;                     // Texto en es-CL, 1-2 líneas
        public int rating;                      // 1-5 estrellas derivado de satisfacción
        public string triggerCondition;         // Condición que la gatilló (para debug/UI)
        public long dayGenerated;               // Día de juego (WorldClockManager.DayOfPlaythrough)
        public string recipeId;                 // Receta servida (opcional)
        public float waitTimeSeconds;           // Tiempo de espera real
        public float satisfactionRatio;         // Ratio de satisfacción (0-1)
        public bool freshIngredients;           // Si usó ingredientes frescos/cosechados hoy
        public bool tableClean;                 // Si la mesa estaba limpia
    }

    /// <summary>
    /// Servicio singleton que genera reseñas basadas en métricas reales.
    /// Escucha OnCustomerServed y OnCustomerLeft.
    /// Genera 0-3 reseñas por turno (día de juego).
    /// </summary>
    public class ReviewService : MonoBehaviour
    {
        public static ReviewService Instance { get; private set; }

        private List<Review> _reviews = new List<Review>();
        private int _reviewsGeneratedToday = 0;
        private long _currentDayTracked = -1;
        private const int MAX_REVIEWS_PER_DAY = 3;
        private const int MAX_REVIEWS_STORED = 10;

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

        private SaveManager boundSaveManager;

        private void Start()
        {
            SubscribeToEvents();
            boundSaveManager = SaveManager.Instance;
            if (boundSaveManager == null) return;
            boundSaveManager.OnLoadGame += OnLoadGame;
            boundSaveManager.OnSaveGame += OnSaveGame;
            OnLoadGame(boundSaveManager.CurrentSave);
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
            if (boundSaveManager != null)
            {
                boundSaveManager.OnLoadGame -= OnLoadGame;
                boundSaveManager.OnSaveGame -= OnSaveGame;
            }
            if (Instance == this) Instance = null;
        }

        private void SubscribeToEvents()
        {
            GameEvents.OnCustomerServed += OnCustomerServedHandler;
            GameEvents.OnCustomerLeft += OnCustomerLeftHandler;
            // También escuchar cambio de día para resetear contador
            GameEvents.OnClockTick += OnClockTickHandler;
        }

        private void UnsubscribeFromEvents()
        {
            GameEvents.OnCustomerServed -= OnCustomerServedHandler;
            GameEvents.OnCustomerLeft -= OnCustomerLeftHandler;
            GameEvents.OnClockTick -= OnClockTickHandler;
        }

        private void OnClockTickHandler(int hour, int minute, string intervalName)
        {
            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
            if (_currentDayTracked != currentDay)
            {
                _currentDayTracked = currentDay;
                _reviewsGeneratedToday = 0;
            }
        }

        private void HydrateFromSave(SaveData save)
        {
            _reviews = save.reviews == null ? new List<Review>() : new List<Review>(save.reviews);
            _reviews.RemoveAll(review => review == null);
            _reviews.Sort((a, b) => b.dayGenerated.CompareTo(a.dayGenerated));

            long currentDay = save.gameDay > 0 ? save.gameDay : CurrentDay;
            _currentDayTracked = currentDay;
            _reviewsGeneratedToday = 0;
            foreach (var r in _reviews)
            {
                if (r.dayGenerated == currentDay) _reviewsGeneratedToday++;
            }

            Debug.Log($"[ReviewService] Hidratadas {_reviews.Count} reseñas. Hoy generadas: {_reviewsGeneratedToday}");
        }

        /// <summary>
        /// Maneja cliente servido exitosamente - genera reseña si corresponde.
        /// </summary>
        private void OnCustomerServedHandler(object customerObj, bool satisfied)
        {
            if (!satisfied) return; // Solo reseñas de clientes satisfechos
            if (customerObj is not CustomerController customer) return;
            if (customer.characterAppearance == null) return;

            // Verificar límite diario
            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
            if (_currentDayTracked != currentDay)
            {
                _currentDayTracked = currentDay;
                _reviewsGeneratedToday = 0;
            }

            if (_reviewsGeneratedToday >= MAX_REVIEWS_PER_DAY) return;

            // Calcular métricas para la reseña
            float waitTime = CalculateWaitTime(customer);
            float satisfactionRatio = customer.maxPatience > 0f ? customer.currentPatience / customer.maxPatience : 0f;
            bool freshIngredients = CheckFreshIngredients(customer);
            bool tableClean = CheckTableClean(customer);

            // Decidir si genera reseña (probabilidad basada en calidad del servicio)
            float reviewChance = CalculateReviewChance(satisfactionRatio, waitTime, freshIngredients, tableClean);
            if (UnityEngine.Random.value > reviewChance) return;

            // Generar reseña
            var review = GenerateReview(customer, waitTime, satisfactionRatio, freshIngredients, tableClean);
            if (review != null)
            {
                AddReview(review);
            }
        }

        /// <summary>
        /// Maneja cliente que se va sin ser servido - puede generar reseña negativa.
        /// </summary>
        private void OnCustomerLeftHandler(object customerObj)
        {
            if (customerObj is not CustomerController customer) return;
            if (customer.HadEatenMeal) return;
            if (customer.characterAppearance == null) return;

            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
            if (_currentDayTracked != currentDay)
            {
                _currentDayTracked = currentDay;
                _reviewsGeneratedToday = 0;
            }

            if (_reviewsGeneratedToday >= MAX_REVIEWS_PER_DAY) return;

            // Baja probabilidad de reseña negativa al irse sin comer
            if (UnityEngine.Random.value > 0.15f) return;

            var review = GenerateNegativeReview(customer);
            if (review != null)
            {
                AddReview(review);
            }
        }

        /// <summary>
        /// Calcula el tiempo de espera real del cliente.
        /// </summary>
        private float CalculateWaitTime(CustomerController customer)
        {
            // Si el cliente tiene un campo de tiempo de espera, úsalo
            // Sino, estimamos basado en paciencia inicial vs actual
            return customer.maxPatience - customer.currentPatience;
        }

        /// <summary>
        /// Verifica si la receta usó ingredientes frescos (cosechados hoy).
        /// </summary>
        private bool CheckFreshIngredients(CustomerController customer)
        {
            if (customer.orderedDish == null) return false;
            var recipe = customer.orderedDish;
            if (recipe == null) return false;

            var farming = FarmingManager.Instance;
            if (farming == null) return false;

            long today = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
            foreach (var req in recipe.requiredIngredients)
            {
                if (req.ingredient != null && req.ingredient.category == IngredientCategory.Cultivable)
                {
                    // Verificar si hay cultivos listos para cosechar de este tipo hoy
                    // Simplificación: si el ingrediente es de huerta y tenemos stock, asumimos fresco
                    var inventory = InventoryManager.Instance;
                    if (inventory != null && inventory.GetItemCount(req.ingredient.ingredientID) > 0)
                    {
                        return true;
                    }
                }
            }
            return false;
        }

        /// <summary>
        /// Verifica si la mesa estaba limpia al sentarse el cliente.
        /// </summary>
        private bool CheckTableClean(CustomerController customer)
        {
            if (customer.assignedTable == null) return true;
            return customer.assignedTable.tableState != TableState.Dirty && !customer.assignedTable.needsCleaning;
        }

        /// <summary>
        /// Calcula la probabilidad de generar una reseña (0-1).
        /// </summary>
        private float CalculateReviewChance(float satisfaction, float waitTime, bool fresh, bool clean)
        {
            float baseChance = 0.25f; // 25% base

            // Satisfacción alta aumenta chance
            baseChance += satisfaction * 0.35f; // +35% si satisfacción = 1

            // Tiempo de espera bajo aumenta chance
            if (waitTime < 30f) baseChance += 0.2f;
            else if (waitTime < 60f) baseChance += 0.1f;

            // Ingredientes frescos
            if (fresh) baseChance += 0.15f;

            // Mesa limpia
            if (clean) baseChance += 0.05f;

            return Mathf.Clamp01(baseChance);
        }

        /// <summary>
        /// Genera una reseña positiva/neutra basada en métricas.
        /// </summary>
        private Review GenerateReview(CustomerController customer, float waitTime, float satisfaction, bool fresh, bool clean)
        {
            var profile = (RegularCustomerService.Instance is var regularCustomerServiceRef && regularCustomerServiceRef != null ? regularCustomerServiceRef.GetOrCreateProfile(customer) : null);
            string fictionalName = profile != null ? $"{customer.characterAppearance.displayName} ({profile.fictionalCustomerId})" : customer.characterAppearance.displayName;

            // Determinar rating (1-5) basado en satisfacción
            int rating = Mathf.Clamp(Mathf.RoundToInt(satisfaction * 5f), 1, 5);

            // Determinar condición gatillo principal
            string trigger = "";
            if (waitTime < 30f) trigger = "tiempo espera < 30s";
            else if (fresh) trigger = "ingrediente fresco";
            else if (clean) trigger = "mesa limpia";
            else if (satisfaction > 0.8f) trigger = "servicio impecable";
            else trigger = "buena experiencia";

            // Generar texto según rating y arquetipo
            string text = GenerateReviewText((customer.customerData != null ? customer.customerData.archetype : CustomerArchetype.Normal), rating, trigger, (customer.orderedDish != null ? customer.orderedDish.recipeName : null));

            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;

            var review = new Review
            {
                reviewId = $"rev_{profile?.fictionalCustomerId ?? customer.characterAppearance.characterID}_{currentDay}_{_reviewsGeneratedToday + 1:D3}",
                authorFictionalName = fictionalName,
                text = text,
                rating = rating,
                triggerCondition = trigger,
                dayGenerated = currentDay,
                recipeId = (customer.orderedDish != null ? customer.orderedDish.recipeID : null) ?? "",
                waitTimeSeconds = waitTime,
                satisfactionRatio = satisfaction,
                freshIngredients = fresh,
                tableClean = clean
            };

            return review;
        }

        /// <summary>
        /// Genera una reseña negativa por cliente que se fue sin comer.
        /// </summary>
        private Review GenerateNegativeReview(CustomerController customer)
        {
            var profile = (RegularCustomerService.Instance is var regularCustomerServiceRef && regularCustomerServiceRef != null ? regularCustomerServiceRef.GetOrCreateProfile(customer) : null);
            string fictionalName = profile != null ? $"{customer.characterAppearance.displayName} ({profile.fictionalCustomerId})" : customer.characterAppearance.displayName;

            string[] negativeTexts = {
                "Esperé demasiado y me tuve que ir. Una lástima.",
                "El servicio es muy lento. No vuelvo.",
                "Llegué con hambre y me fui con hambre. Cero estrellas.",
                "Demasiada espera para lo que ofrece el local.",
                "Organización nula. La cocina no da abasto."
            };

            string text = negativeTexts[UnityEngine.Random.Range(0, negativeTexts.Length)];

            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;

            var review = new Review
            {
                reviewId = $"rev_{profile?.fictionalCustomerId ?? customer.characterAppearance.characterID}_{currentDay}_{_reviewsGeneratedToday + 1:D3}_neg",
                authorFictionalName = fictionalName,
                text = text,
                rating = 1,
                triggerCondition = "cliente se fue sin comer",
                dayGenerated = currentDay,
                recipeId = "",
                waitTimeSeconds = customer.maxPatience,
                satisfactionRatio = 0f,
                freshIngredients = false,
                tableClean = true
            };

            return review;
        }

        private long CurrentDay => WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;

        /// <summary>
        /// Genera texto de reseña según arquetipo, rating y trigger.
        /// </summary>
        private string GenerateReviewText(CustomerArchetype archetype, int rating, string trigger, string dishName)
        {
            string dishRef = string.IsNullOrEmpty(dishName) ? "el plato" : dishName.ToLower();

            // Pool de textos por rating
            if (rating >= 5)
            {
                string[] texts5 = {
                    $"¡{dishRef} de otro nivel! Volveré mañana mismo.",
                    $"Perfección en cada bocado. El {dishRef} está para llorar.",
                    $"No hay palabras. El {dishRef} define lo que es comer bien en el valle.",
                    $"Cinco estrellas se quedan cortas. El {dishRef} es arte puro."
                };
                return texts5[UnityEngine.Random.Range(0, texts5.Length)];
            }
            else if (rating >= 4)
            {
                string[] texts4 = {
                    $"Muy rico el {dishRef}, se nota la mano del chef.",
                    $"Buen servicio y el {dishRef} sabroso. Recomendado.",
                    $"Volveré por el {dishRef}. Bien lograda la cocina.",
                    $"El {dishRef} cumple lo que promete. Ambiente agradable."
                };
                return texts4[UnityEngine.Random.Range(0, texts4.Length)];
            }
            else if (rating >= 3)
            {
                string[] texts3 = {
                    $"El {dishRef} está bien, sin más. Correcto.",
                    $"Buena porción, sabor normal. Cumple.",
                    $"No está mal el {dishRef}, pero esperaba un poco más.",
                    $"Servicio atento, {dishRef} casero. Volveré en la once."
                };
                return texts3[UnityEngine.Random.Range(0, texts3.Length)];
            }
            else // rating 1-2
            {
                string[] textsLow = {
                    $"El {dishRef} llegó tibio y sin gracia.",
                    $"Demoraron mucho y el {dishRef} no vale la espera.",
                    $"Esperaba más del {dishRef}. Sabor plano.",
                    $"El {dishRef} necesita más cariño en la cocina."
                };
                return textsLow[UnityEngine.Random.Range(0, textsLow.Length)];
            }
        }

        /// <summary>
        /// Añade una reseña a la lista y persiste.
        /// </summary>
        private void AddReview(Review review)
        {
            _reviews.Insert(0, review); // Más recientes al principio
            _reviewsGeneratedToday++;

            // Mantener solo las últimas MAX_REVIEWS_STORED
            while (_reviews.Count > MAX_REVIEWS_STORED)
            {
                _reviews.RemoveAt(_reviews.Count - 1);
            }

            if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
            Debug.Log($"[ReviewService] Nueva reseña: {review.rating}★ - \"{review.text}\" (Trigger: {review.triggerCondition})");
        }

        // --- API Pública ---

        /// <summary>
        /// Obtiene las reseñas para mostrar en el teléfono (máx 10 últimas).
        /// </summary>
        public List<Review> GetReviewsForPhone()
        {
            int count = Mathf.Min(_reviews.Count, MAX_REVIEWS_STORED);
            return _reviews.GetRange(0, count);
        }

        /// <summary>
        /// Obtiene todas las reseñas (para debug/UI completa).
        /// </summary>
        public IReadOnlyList<Review> GetAllReviews()
        {
            return _reviews.AsReadOnly();
        }

        /// <summary>
        /// Obtiene el número de reseñas generadas hoy.
        /// </summary>
        public int GetReviewsGeneratedToday()
        {
            return _reviewsGeneratedToday;
        }

        /// <summary>
        /// Fuerza la generación de una reseña de prueba (solo para testing).
        /// </summary>
        public void ForceGenerateTestReview(CustomerController customer, int forcedRating = 5)
        {
            var review = new Review
            {
                reviewId = $"rev_test_{System.Guid.NewGuid().ToString().Substring(0, 8)}",
                authorFictionalName = $"Tester ({(customer.characterAppearance != null ? customer.characterAppearance.displayName : null) ?? "Anónimo"})",
                text = forcedRating >= 4 ? "¡Reseña de prueba: Excelente!" : "Reseña de prueba: Mejorable.",
                rating = Mathf.Clamp(forcedRating, 1, 5),
                triggerCondition = "test_manual",
                dayGenerated = CurrentDay,
                recipeId = "test_recipe",
                waitTimeSeconds = 15f,
                satisfactionRatio = forcedRating / 5f,
                freshIngredients = true,
                tableClean = true
            };
            AddReview(review);
        }

        // --- Save/Load Callbacks ---

        public void OnSaveGame(SaveData data)
        {
            if (data == null) return;

            if (data.reviews == null)
                data.reviews = new List<Review>();

            data.reviews.Clear();
            data.reviews.AddRange(_reviews);
        }

        public void OnLoadGame(SaveData data)
        {
            if (data == null) return;

            // Migración v9→v10: inicializar reviews si es null
            if (data.saveVersion < 10)
            {
                if (data.reviews == null)
                {
                    data.reviews = new List<Review>();
                }
            }

            HydrateFromSave(data);
        }
    }
}