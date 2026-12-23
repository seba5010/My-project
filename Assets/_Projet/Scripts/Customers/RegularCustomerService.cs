using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.StoryEpisodes;

namespace VillaDelChef.Customers
{
    /// <summary>
    /// Perfil de un cliente habitual (regular).
    /// Persistido en SaveData.regularCustomers (clave = fictionalCustomerId "vc_ficticio_*").
    /// </summary>
    [Serializable]
    public class RegularCustomerProfile
    {
        public string fictionalCustomerId;         // ej. "vc_ficticio_alex_001"
        public List<string> preferredRecipeIds = new List<string>(); // Recetas que más pide
        public int visitCount = 0;                 // Total de visitas completadas (servido + pagado)
        public long lastVisitDay = 0;              // gameDay de la última visita
        public List<float> satisfactionHistory = new List<float>(); // Últimas 5 ratios de satisfacción (paciencia/max)
        public List<string> unlockedDialogueVariants = new List<string>(); // Variantes R1-R9 ya vistas (anti-repeat)
        public CustomerArchetype baseArchetype = CustomerArchetype.Normal; // Arquetipo base del CustomerSO original

        /// <summary>
        /// Indica si el cliente debe ser reconocido (visitCount >= 2).
        /// </summary>
        public bool IsRecognized => visitCount >= 2;

        /// <summary>
        /// Calcula la satisfacción media de las últimas visitas.
        /// </summary>
        public float AverageSatisfaction
        {
            get
            {
                if (satisfactionHistory == null || satisfactionHistory.Count == 0) return 1f;
                float sum = 0f;
                foreach (var s in satisfactionHistory) sum += s;
                return sum / satisfactionHistory.Count;
            }
        }

        /// <summary>
        /// Añade una nueva visita y actualiza satisfacción.
        /// </summary>
        public void RecordVisit(float satisfactionRatio, long gameDay, string recipeId = null)
        {
            visitCount++;
            lastVisitDay = gameDay;
            
            if (satisfactionHistory == null) satisfactionHistory = new List<float>();
            satisfactionHistory.Add(Mathf.Clamp01(satisfactionRatio));
            // Mantener solo últimas 5
            while (satisfactionHistory.Count > 5) satisfactionHistory.RemoveAt(0);

            if (!string.IsNullOrEmpty(recipeId))
            {
                if (preferredRecipeIds == null) preferredRecipeIds = new List<string>();
                if (!preferredRecipeIds.Contains(recipeId)) preferredRecipeIds.Add(recipeId);
                // Mantener top 5 recetas preferidas (las más recientes al final)
                while (preferredRecipeIds.Count > 5) preferredRecipeIds.RemoveAt(0);
            }
        }

        /// <summary>
        /// Marca una variante de diálogo como ya usada (anti-repeat R1-R9).
        /// </summary>
        public void MarkDialogueVariantUsed(string variantId)
        {
            if (unlockedDialogueVariants == null) unlockedDialogueVariants = new List<string>();
            if (!unlockedDialogueVariants.Contains(variantId))
                unlockedDialogueVariants.Add(variantId);
        }

        /// <summary>
        /// Verifica si una variante ya fue usada.
        /// </summary>
        public bool IsDialogueVariantUsed(string variantId)
        {
            return unlockedDialogueVariants != null && unlockedDialogueVariants.Contains(variantId);
        }
    }

    /// <summary>
    /// Servicio singleton para gestionar clientes habituales (regulares).
    /// Escucha OnCustomerServed, actualiza perfiles, y provee variantes de diálogo no repetidas.
    /// </summary>
    public class RegularCustomerService : MonoBehaviour
    {
        public static RegularCustomerService Instance { get; private set; }

        private Dictionary<string, RegularCustomerProfile> _profiles = new Dictionary<string, RegularCustomerProfile>();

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
            GameEvents.OnCustomerServed += OnCustomerServedHandler;
            // Registrar callbacks de guardado/carga
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSaveGame += OnSaveGame;
                SaveManager.Instance.OnLoadGame += OnLoadGame;
            }
        }

        private void UnsubscribeFromEvents()
        {
            GameEvents.OnCustomerServed -= OnCustomerServedHandler;
            if (SaveManager.Instance != null)
            {
                SaveManager.Instance.OnSaveGame -= OnSaveGame;
                SaveManager.Instance.OnLoadGame -= OnLoadGame;
            }
        }

        private void HydrateFromSave()
        {
            _profiles.Clear();

            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null && save.regularCustomers != null)
            {
                foreach (var kvp in save.regularCustomers)
                {
                    if (!string.IsNullOrEmpty(kvp.Key) && kvp.Value != null)
                    {
                        _profiles[kvp.Key] = kvp.Value;
                    }
                }
            }
            Debug.Log($"[RegularCustomerService] Hidratados {_profiles.Count} perfiles de clientes habituales desde SaveData.");
        }

        /// <summary>
        /// Obtiene o crea el perfil para un cliente (basado en su CharacterSO.characterID).
        /// </summary>
        public RegularCustomerProfile GetOrCreateProfile(CustomerController customer)
        {
            if (customer == null || customer.characterAppearance == null) return null;
            return GetOrCreateProfile(customer.characterAppearance.characterID, (customer.customerData != null ? customer.customerData.archetype : CustomerArchetype.Normal));
        }

        /// <summary>
        /// Obtiene o crea el perfil por characterID (ej. "alex", "conny").
        /// </summary>
        public RegularCustomerProfile GetOrCreateProfile(string characterId, CustomerArchetype archetype = CustomerArchetype.Normal)
        {
            if (string.IsNullOrEmpty(characterId)) return null;

            string fictionalId = $"vc_ficticio_{characterId}";
            
            if (!_profiles.TryGetValue(fictionalId, out var profile))
            {
                profile = new RegularCustomerProfile
                {
                    fictionalCustomerId = fictionalId,
                    baseArchetype = archetype
                };
                _profiles[fictionalId] = profile;
                if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
            }
            return profile;
        }

        /// <summary>
        /// Actualiza el perfil cuando un cliente es servido (éxito o fallo).
        /// </summary>
        private void OnCustomerServedHandler(object customerObj, bool satisfied)
        {
            if (customerObj is CustomerController customer && customer.characterAppearance != null)
            {
                var profile = GetOrCreateProfile(customer);
                if (profile == null) return;

                // Calcular ratio de satisfacción (paciencia restante / paciencia max)
                float satisfactionRatio = customer.maxPatience > 0f ? customer.currentPatience / customer.maxPatience : 0f;
                if (!satisfied) satisfactionRatio = 0f;

                long gameDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
                string recipeId = (customer.orderedDish != null ? customer.orderedDish.recipeID : null);

                profile.RecordVisit(satisfactionRatio, gameDay, recipeId);

                // Si es cliente reconocido y el servicio fue satisfactorio, chance de desbloquear variante de diálogo
                if (profile.IsRecognized && satisfied && UnityEngine.Random.value < 0.3f)
                {
                    // La variante se desbloqueará la próxima vez que se pida vía GetDialogueVariant
                }

                if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
            }
        }

        /// <summary>
        /// Verifica si un cliente debe ser reconocido (visitCount >= 2).
        /// </summary>
        public bool ShouldRecognizeCustomer(CustomerController customer)
        {
            if (customer == null || customer.characterAppearance == null) return false;
            var profile = GetOrCreateProfile(customer);
            return profile != null && profile.IsRecognized;
        }

        /// <summary>
        /// Verifica si un perfil debe ser reconocido.
        /// </summary>
        public bool ShouldRecognizeProfile(RegularCustomerProfile profile)
        {
            return profile != null && profile.IsRecognized;
        }

        /// <summary>
        /// Obtiene una variante de diálogo no repetida para el arquetipo y momento.
        /// Implementa anti-repeat R1-R9 (VDC-ORD-006).
        /// Retorna null si no hay variantes disponibles o todas ya usadas.
        /// </summary>
        public string GetDialogueVariant(CustomerArchetype archetype, DialogueMoment moment, RegularCustomerProfile profile = null)
        {
            // Pool de variantes por arquetipo y momento (R1-R9 = 9 variantes base)
            var variants = GetVariantPool(archetype, moment);
            if (variants == null || variants.Count == 0) return null;

            // Filtrar las no usadas
            var available = new List<string>();
            foreach (var v in variants)
            {
                bool used = profile != null && profile.IsDialogueVariantUsed(v);
                if (!used) available.Add(v);
            }

            // Si todas usadas, resetear (permite ciclos tras completar todas)
            if (available.Count == 0)
            {
                available.AddRange(variants);
                if (profile != null) profile.unlockedDialogueVariants.Clear();
            }

            // Elegir aleatoria de las disponibles
            string chosen = available[UnityEngine.Random.Range(0, available.Count)];
            
            // Marcar como usada
            profile?.MarkDialogueVariantUsed(chosen);
            if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();

            return chosen;
        }

        /// <summary>
        /// Pool de variantes de diálogo por arquetipo y momento (9 variantes R1-R9).
        /// En producción estos vendrían de ScriptableObjects o JSON; aquí hardcodeados como fallback.
        /// </summary>
        private List<string> GetVariantPool(CustomerArchetype archetype, DialogueMoment moment)
        {
            var pool = new List<string>();

            switch (moment)
            {
                case DialogueMoment.Introduction:
                    switch (archetype)
                    {
                        case CustomerArchetype.Normal:
                            pool.Add("R1: ¡Hola! Qué rico huele todo aquí.");
                            pool.Add("R2: Buenas, vengo a comer algo rico.");
                            pool.Add("R3: ¡Qué lindo día para almorzar afuera!");
                            pool.Add("R4: Tengo hambre, a ver qué hay.");
                            pool.Add("R5: Me dijeron que acá se come bien.");
                            pool.Add("R6: ¡Hola chef! ¿Qué me recomienda?");
                            pool.Add("R7: Vengo caminando desde la plaza, con ganas de comer.");
                            pool.Add("R8: Qué buena pinta tiene todo.");
                            pool.Add("R9: Un rato libre y se me antojó pasar.");
                            break;
                        case CustomerArchetype.Gourmet:
                            pool.Add("R1: Busco algo con buena técnica y producto fresco.");
                            pool.Add("R2: Espero que la cocina esté a la altura.");
                            pool.Add("R3: He oído cosas interesantes de este lugar.");
                            pool.Add("R4: La presentación importa tanto como el sabor.");
                            pool.Add("R5: ¿Tienen algo de autor hoy?");
                            pool.Add("R6: Vengo con expectativas altas.");
                            pool.Add("R7: Un buen plato empieza por el respeto al ingrediente.");
                            pool.Add("R8: Me gusta probar la especialidad de la casa.");
                            pool.Add("R9: La carta promete, a ver la ejecución.");
                            break;
                        case CustomerArchetype.VIP:
                            pool.Add("R1: ¡Mi mesa de siempre, por favor!");
                            pool.Add("R2: Qué gusto volver a verte por aquí.");
                            pool.Add("R3: Este es mi rinconcito favorito.");
                            pool.Add("R4: Sabes cómo me gusta el trato.");
                            pool.Add("R5: La costumbre no falla nunca.");
                            pool.Add("R6: Mis amigos me esperan con lo de siempre.");
                            pool.Add("R7: Un VIP no elige, confía.");
                            pool.Add("R8: La excelencia se nota en los detalles.");
                            pool.Add("R9: Hoy quiero consentirme bien.");
                            break;
                        case CustomerArchetype.Familia:
                            pool.Add("R1: ¡Vamos familia, a comer rico!");
                            pool.Add("R2: Los niños eligieron este lugar hoy.");
                            pool.Add("R3: Buscamos algo para todos los gustos.");
                            pool.Add("R4: Que haya opciones para los peques.");
                            pool.Add("R5: Comer juntos es lo mejor del día.");
                            pool.Add("R6: ¡Mira qué linda la terraza!");
                            pool.Add("R7: Papá paga, nosotros disfrutamos.");
                            pool.Add("R8: Qué rico huele a casa.");
                            pool.Add("R9: Una salida familiar bienvenida.");
                            break;
                        default:
                            pool.Add("R1: ¡Hola! Qué rico huele todo aquí.");
                            pool.Add("R2: Buenas, vengo a comer algo rico.");
                            pool.Add("R3: ¡Qué lindo día para almorzar afuera!");
                            pool.Add("R4: Tengo hambre, a ver qué hay.");
                            pool.Add("R5: Me dijeron que acá se come bien.");
                            pool.Add("R6: ¡Hola chef! ¿Qué me recomienda?");
                            pool.Add("R7: Vengo caminando desde la plaza, con ganas de comer.");
                            pool.Add("R8: Qué buena pinta tiene todo.");
                            pool.Add("R9: Un rato libre y se me antojó pasar.");
                            break;
                    }
                    break;

                case DialogueMoment.Preparation60:
                case DialogueMoment.Preparation30:
                case DialogueMoment.Preparation10:
                    // Variantes de espera/preparación
                    switch (archetype)
                    {
                        case CustomerArchetype.Normal:
                            pool.Add("R1: Se ve que la cocina está movida.");
                            pool.Add("R2: Paciencia, que lo bueno cuesta.");
                            pool.Add("R3: Aprovecho de mirar el menú de nuevo.");
                            pool.Add("R4: Qué buen aroma sale de la cocina.");
                            pool.Add("R5: Tranquilo, no tengo apuro.");
                            pool.Add("R6: Se nota que cocinan con dedicación.");
                            pool.Add("R7: El hambre abre el apetito.");
                            pool.Add("R8: A veces la espera vale la pena.");
                            pool.Add("R9: Aquí se respira buen ambiente.");
                            break;
                        case CustomerArchetype.Impaciente:
                            pool.Add("R1: ¿Cuánto falta todavía?");
                            pool.Add("R2: El reloj no se detiene...");
                            pool.Add("R3: Tengo cosas que hacer, eh.");
                            pool.Add("R4: La paciencia no es mi fuerte.");
                            pool.Add("R5: Espero que valga la pena la demora.");
                            pool.Add("R6: ¡Camarero! Un poco de velocidad.");
                            pool.Add("R7: Mi estómago no entiende de tiempos.");
                            pool.Add("R8: ¿Es siempre tan lento?");
                            pool.Add("R9: Apuren nomás, por favor.");
                            break;
                        case CustomerArchetype.Gourmet:
                            pool.Add("R1: Los buenos tiempos de cocción se respetan.");
                            pool.Add("R2: La maillard no se apura, se cuida.");
                            pool.Add("R3: Un plato apurado es un plato arruinado.");
                            pool.Add("R4: Observo la técnica desde aquí.");
                            pool.Add("R5: El punto exacto requiere su tiempo.");
                            pool.Add("R6: La cocina honesta no tiene atajos.");
                            pool.Add("R7: Aroma a fondo bien hecho.");
                            pool.Add("R8: Paciencia, que la excelencia llega.");
                            pool.Add("R9: Se nota mano de oficio.");
                            break;
                        default:
                            pool.Add("R1: Se ve que la cocina está movida.");
                            pool.Add("R2: Paciencia, que lo bueno cuesta.");
                            pool.Add("R3: Aprovecho de mirar el menú de nuevo.");
                            pool.Add("R4: Qué buen aroma sale de la cocina.");
                            pool.Add("R5: Tranquilo, no tengo apuro.");
                            pool.Add("R6: Se nota que cocinan con dedicación.");
                            pool.Add("R7: El hambre abre el apetito.");
                            pool.Add("R8: A veces la espera vale la pena.");
                            pool.Add("R9: Aquí se respira buen ambiente.");
                            break;
                    }
                    break;

                case DialogueMoment.Success:
                    switch (archetype)
                    {
                        case CustomerArchetype.Normal:
                            pool.Add("R1: ¡Estaba delicioso! Volveré.");
                            pool.Add("R2: Qué rico estaba todo, gracias.");
                            pool.Add("R3: Justo lo que necesitaba hoy.");
                            pool.Add("R4: Se nota el cariño en la cocina.");
                            pool.Add("R5: Me voy feliz y satisfecho.");
                            pool.Add("R6: 10 de 10, sin duda.");
                            pool.Add("R7: El mejor almuerzo de la semana.");
                            pool.Add("R8: ¡Felicitaciones al chef!");
                            pool.Add("R9: Una experiencia redonda.");
                            break;
                        case CustomerArchetype.Generoso:
                            pool.Add("R1: ¡Espectacular! Aquí tienes extra.");
                            pool.Add("R2: Te ganaste la propina grande.");
                            pool.Add("R3: Comer bien no tiene precio.");
                            pool.Add("R4: La generosidad se premia sola.");
                            pool.Add("R5: ¡Qué mano tan buena tienes!");
                            pool.Add("R6: Disfruté cada bocado de verdad.");
                            pool.Add("R7: Esto merece un reconocimiento.");
                            pool.Add("R8: Volveré y traeré amigos.");
                            pool.Add("R9: La felicidad se comparte.");
                            break;
                        case CustomerArchetype.CriticoGastronomico:
                            pool.Add("R1: Técnicamente impecable. Felicitaciones.");
                            pool.Add("R2: Ejecución precisa, sabor honesto.");
                            pool.Add("R3: Un plato que respeta la materia prima.");
                            pool.Add("R4: Cocina con oficio y criterio.");
                            pool.Add("R5: Merece mención en mi columna.");
                            pool.Add("R6: El equilibrio de sabores es notable.");
                            pool.Add("R7: Poco hay que objetar aquí.");
                            pool.Add("R8: Una carta bien resuelta.");
                            pool.Add("R9: Volveré a probar el resto.");
                            break;
                        default:
                            pool.Add("R1: ¡Estaba delicioso! Volveré.");
                            pool.Add("R2: Qué rico estaba todo, gracias.");
                            pool.Add("R3: Justo lo que necesitaba hoy.");
                            pool.Add("R4: Se nota el cariño en la cocina.");
                            pool.Add("R5: Me voy feliz y satisfecho.");
                            pool.Add("R6: 10 de 10, sin duda.");
                            pool.Add("R7: El mejor almuerzo de la semana.");
                            pool.Add("R8: ¡Felicitaciones al chef!");
                            pool.Add("R9: Una experiencia redonda.");
                            break;
                    }
                    break;

                case DialogueMoment.Failure:
                    switch (archetype)
                    {
                        case CustomerArchetype.Normal:
                            pool.Add("R1: Una lástima, tenía ganas.");
                            pool.Add("R2: Otro día será, suerte.");
                            pool.Add("R3: Se ve que andan muy liados.");
                            pool.Add("R4: No me voy enojado, solo con hambre.");
                            pool.Add("R5: Espero que organicen mejor la cocina.");
                            pool.Add("R6: La paciencia tiene límite.");
                            pool.Add("R7: Una pena, el lugar prometía.");
                            pool.Add("R8: Quizás en otra ocasión.");
                            pool.Add("R9: Me voy sin comer, qué le vamos a hacer.");
                            break;
                        case CustomerArchetype.Impaciente:
                            pool.Add("R1: ¡Inaceptable! Me voy.");
                            pool.Add("R2: No vuelvo a perder el tiempo aquí.");
                            pool.Add("R3: Cero estrellas, servicio nulo.");
                            pool.Add("R4: Mi tiempo vale oro.");
                            pool.Add("R5: Aprendan a organizar los pedidos.");
                            pool.Add("R6: ¡Nunca más pongo un pie acá!");
                            pool.Add("R7: Peor experiencia en meses.");
                            pool.Add("R8: Decepcionante, de verdad.");
                            pool.Add("R9: Cholito, a mejorar la gestión.");
                            break;
                        default:
                            pool.Add("R1: Una lástima, tenía ganas.");
                            pool.Add("R2: Otro día será, suerte.");
                            pool.Add("R3: Se ve que andan muy liados.");
                            pool.Add("R4: No me voy enojado, solo con hambre.");
                            pool.Add("R5: Espero que organicen mejor la cocina.");
                            pool.Add("R6: La paciencia tiene límite.");
                            pool.Add("R7: Una pena, el lugar prometía.");
                            pool.Add("R8: Quizás en otra ocasión.");
                            pool.Add("R9: Me voy sin comer, qué le vamos a hacer.");
                            break;
                    }
                    break;

                case DialogueMoment.Recovery:
                    // Cuando un cliente habitual vuelve tras una mala experiencia
                    pool.Add("R1: Vamos a darle otra oportunidad.");
                    pool.Add("R2: Todos tienen días malos.");
                    pool.Add("R3: Volví porque me gusta el lugar.");
                    pool.Add("R4: Espero que hoy esté mejor.");
                    pool.Add("R5: La fe se recupera con hechos.");
                    pool.Add("R6: Segunda vuelta, a ver qué tal.");
                    pool.Add("R7: No guardo rencor, solo hambre.");
                    pool.Add("R8: A ver si hoy la cocina brilla.");
                    pool.Add("R9: Una nueva oportunidad para todos.");
                    break;
            }

            return pool;
        }

        // ==================== SAVE/LOAD CALLBACKS ====================

        public void OnSaveGame(SaveData data)
        {
            if (data == null) return;

            if (data.regularCustomers == null)
                data.regularCustomers = new Dictionary<string, VillaDelChef.Customers.RegularCustomerProfile>();

            data.regularCustomers.Clear();
            foreach (var kvp in _profiles)
            {
                data.regularCustomers[kvp.Key] = kvp.Value;
            }
            Debug.Log($"[RegularCustomerService] OnSaveGame: {data.regularCustomers.Count} perfiles serializados.");
        }

        public void OnLoadGame(SaveData data)
        {
            if (data == null) return;

            // Migración v7→v8: inicializar regularCustomers si es null
            if (data.saveVersion < 8)
            {
                if (data.regularCustomers == null)
                {
                    data.regularCustomers = new Dictionary<string, VillaDelChef.Customers.RegularCustomerProfile>();
                }
            }

            HydrateFromSave();
        }

        /// <summary>
        /// Obtiene todos los perfiles para debug/UI.
        /// </summary>
        public IReadOnlyDictionary<string, VillaDelChef.Customers.RegularCustomerProfile> GetAllProfiles()
        {
            return _profiles;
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