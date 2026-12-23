using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Customers;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Representa una página del cuaderno narrativo del jugador.
    /// Persistida en SaveData.notebookPages.
    /// </summary>
    [Serializable]
    public class NotebookPage
    {
        public string pageId;                 // ej. "vc_nota_01"
        public string title;                  // Título visible en UI
        public string content;                // Texto narrativo (FICTION)
        public string unlockCondition;        // Descripción legible de la condición
        public long unlockedDay = 0;          // Día de juego en que se desbloqueó (WorldClockManager.DayOfPlaythrough)
        public bool isUnlocked = false;       // Estado actual
        public string illustrationSpritePath = ""; // Ruta opcional a sprite de ilustración (Resources)
    }

    /// <summary>
    /// Servicio singleton que gestiona el cuaderno narrativo sin portada.
    /// Escucha eventos de maestría, misiones y clientes para desbloquear páginas narrativas.
    /// 5 páginas base alineadas con VDC-EXP-006-DEL.
    /// </summary>
    public class NotebookService : MonoBehaviour
    {
        public static NotebookService Instance { get; private set; }

        private Dictionary<string, NotebookPage> _pages = new Dictionary<string, NotebookPage>();
        private bool _initialized = false;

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
            InitializePages();
            SubscribeToEvents();
            HydrateFromSave();
        }

        private void OnDestroy()
        {
            UnsubscribeFromEvents();
        }

        /// <summary>
        /// Inicializa las 5 páginas base del cuaderno.
        /// </summary>
        private void InitializePages()
        {
            _pages.Clear();

            // Página 01: Primera compra a Elena (proveedora)
            _pages["vc_nota_01"] = new NotebookPage
            {
                pageId = "vc_nota_01",
                title = "El Primer Acuerdo",
                content = "Elena llegó al amanecer con su carreta cargada de choclos frescos y palta de la huerta. \"Para empezar, esto es lo mejor del valle,\" dijo apoyando las cajas en el umbral. Su mano curtida rozó la mía al entregarme la factura: 150 monedas, precio de amiga. Esa noche serví mi primer pastel de choclo con ingredientes que aún olían a tierra. El comensal, un viajero de paso, cerró los ojos al primer bocado y murmuró: \"Esto sabe a casa.\"",
                unlockCondition = "Primera compra a Elena (merchantRelationships[\"elena\"] > 0)",
                illustrationSpritePath = "Art/UI/Notebook/ill_elena_first_deal"
            };

            // Página 02: Primera receta regional servida
            _pages["vc_nota_02"] = new NotebookPage
            {
                pageId = "vc_nota_02",
                title = "Sabores del Valle",
                content = "La cazuela humeaba en la paila de greda. Choclo, zapallo, porotos, zanahoria, carne de vacuno cocida hasta deshacerse. Un chorrito de ají de color y cilantro fresco picado arriba. La serví en la mesa junto a la ventana, donde la luz del Elqui dibuja sombras largas al mediodía. El primer cliente que la probó —un arriero de ojos cansados— tardó un instante en hablar. \"Así la hacía mi abuela,\" dijo. \"Así sabe el valle.\"",
                unlockCondition = "Primera receta regional servida (rec_cazuela, rec_cazuela_vacuno, rec_pastel_choclo, rec_charquican, rec_porotos_granados, rec_carbonada)",
                illustrationSpritePath = "Art/UI/Notebook/ill_first_regional"
            };

            // Página 03: Arco Bruno completado
            _pages["vc_nota_03"] = new NotebookPage
            {
                pageId = "vc_nota_03",
                title = "El Forjador de Cucharas",
                content = "Bruno golpeaba el cobre en su fragua cuando lo encontré. \"Una cuchara de palo no respeta el calor,\" gruñó sin levantar la vista. \"El metal sí. El metal recuerda.\" Tres misiones después, me entregó el cucharón de cobre martillado a mano, con el mango curvado justo para mi agarre. \"Para que no se te queme el guiso,\" dijo. Esa noche, al remover el charquicán, sentí el peso de generaciones en mis dedos. El valle no se cocina con prisa. Se forja.",
                unlockCondition = "Arco Bruno completado (merchantStoryChapters[\"bruno\"] >= 3)",
                illustrationSpritePath = "Art/UI/Notebook/ill_bruno_copper"
            };

            // Página 04: Turno comunitario cerrado (clientes habituales)
            _pages["vc_nota_04"] = new NotebookPage
            {
                pageId = "vc_nota_04",
                title = "La Mesa de los Habituales",
                content = "Cerré la caja y miré las sillas vacías. Conny, la maestra jubilada, siempre pide la misma mesa junto a la pared. Tomás, el cartero, llega a la una en punto y pide sopaipillas con pebre. La pareja de novios del jueves comparte un completo italiano y se toman de la mano bajo la mesa. Alex, el niño que viene solo los sábados, dibuja en las servilletas mientras espera su pastel de choclo. No son clientes. Son el pulso del restaurante. Mañana volverán. Yo estaré aquí.",
                unlockCondition = "Turno comunitario cerrado (5+ clientes habituales servidos en un mismo día)",
                illustrationSpritePath = "Art/UI/Notebook/ill_regulars_table"
            };

            // Página 05: Receta maestra 5★ alcanzada
            _pages["vc_nota_05"] = new NotebookPage
            {
                pageId = "vc_nota_05",
                title = "La Quinta Estrella",
                content = "Cuarenta servicios. Cuarenta veces midiendo el punto exacto del choclo, el hervor preciso del caldo, el reposo paciente de la masa. La maestría no es un certificado en la pared. Es la memoria muscular que sabe cuándo el guiso pide sal sin probarlo. Es el olor que te avisa que el asado está listo antes de verlo. Hoy, al servir el completó italiano perfecto —pan tibio, palta madura, mayo casera, tomate firme, chucrut crujiente— vi el reflejo de la quinta estrella en el brillo de la bandeja. El valle entero cabe en este plato.",
                unlockCondition = "Primera receta en alcanzar 5★ de maestría (RecipeMasteryManager.GetStars(recipeID) >= 5)",
                illustrationSpritePath = "Art/UI/Notebook/ill_fifth_star"
            };

            _initialized = true;
            Debug.Log($"[NotebookService] Inicializadas {_pages.Count} páginas base del cuaderno.");
        }

        /// <summary>
        /// Suscribe a eventos de juego para detectar condiciones de desbloqueo.
        /// </summary>
        private void SubscribeToEvents()
        {
            GameEvents.OnRecipeMasteryUpgraded += OnRecipeMasteryUpgraded;
            GameEvents.OnQuestCompleted += OnQuestCompleted;
            GameEvents.OnCustomerServed += OnCustomerServed;
            GameEvents.OnMerchantRelationshipChanged += OnMerchantRelationshipChanged;
            GameEvents.OnCharacterStoryProgressed += OnCharacterStoryProgressed;
        }

        private void UnsubscribeFromEvents()
        {
            GameEvents.OnRecipeMasteryUpgraded -= OnRecipeMasteryUpgraded;
            GameEvents.OnQuestCompleted -= OnQuestCompleted;
            GameEvents.OnCustomerServed -= OnCustomerServed;
            GameEvents.OnMerchantRelationshipChanged -= OnMerchantRelationshipChanged;
            GameEvents.OnCharacterStoryProgressed -= OnCharacterStoryProgressed;
        }

        /// <summary>
        /// Hidrata las páginas desde SaveData.
        /// </summary>
        private void HydrateFromSave()
        {
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save == null) return;

            if (save.notebookPages != null)
            {
                foreach (var kvp in save.notebookPages)
                {
                    if (_pages.TryGetValue(kvp.Key, out var page) && kvp.Value != null)
                    {
                        page.isUnlocked = kvp.Value.isUnlocked;
                        page.unlockedDay = kvp.Value.unlockedDay;
                    }
                }
            }

            // Verificar condiciones retroactivas para partidas existentes
            TryUnlockPages();
            Debug.Log($"[NotebookService] Cuaderno hidratado. Páginas desbloqueadas: {GetUnlockedPages().Count}");
        }

        /// <summary>
        /// Intenta desbloquear todas las páginas cuyas condiciones se cumplan.
        /// Idempotente: solo desbloquea si no lo estaba ya.
        /// </summary>
        public void TryUnlockPages()
        {
            if (!_initialized) return;

            long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;

            // vc_nota_01: Primera compra a Elena (relación > 0)
            TryUnlock("vc_nota_01", () =>
            {
                var qm = QuestManager.Instance;
                return qm != null && qm.GetMerchantRelationship("elena") > 0;
            }, currentDay);

            // vc_nota_02: Primera receta regional servida
            TryUnlock("vc_nota_02", () =>
            {
                var mastery = RecipeMasteryManager.Instance;
                if (mastery == null) return false;
                string[] regionalRecipes = { "rec_cazuela", "rec_cazuela_vacuno", "rec_pastel_choclo", "rec_charquican", "rec_porotos_granados", "rec_carbonada" };
                foreach (string id in regionalRecipes)
                {
                    if (mastery.GetServings(id) > 0) return true;
                }
                return false;
            }, currentDay);

            // vc_nota_03: Arco Bruno completado
            TryUnlock("vc_nota_03", () =>
            {
                var qm = QuestManager.Instance;
                return qm != null && qm.GetMerchantStoryChapter("bruno") >= 3;
            }, currentDay);

            // vc_nota_04: Turno comunitario (5+ habituales servidos en el día actual)
            // Nota: Esta se verifica en OnCustomerServed acumulando un contador diario
            // Aquí solo la marco si ya se cumplió (persistido en SaveData como flag temporal)
            TryUnlock("vc_nota_04", () =>
            {
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save == null) return false;
                // Usamos un flag en SaveData para marcar que se cumplió hoy
                // La lógica real de conteo está en OnCustomerServedHandler
                return save.communityShiftCompletedDay == currentDay;
            }, currentDay);

            // vc_nota_05: Primera receta 5★
            TryUnlock("vc_nota_05", () =>
            {
                var mastery = RecipeMasteryManager.Instance;
                if (mastery == null) return false;
                var records = mastery.GetAllRecords();
                foreach (var rec in records)
                {
                    if (rec.masteryStars >= 5) return true;
                }
                return false;
            }, currentDay);
        }

        /// <summary>
        /// Intenta desbloquear una página específica si se cumple la condición.
        /// </summary>
        private void TryUnlock(string pageId, Func<bool> condition, long currentDay)
        {
            if (!_pages.TryGetValue(pageId, out var page)) return;
            if (page.isUnlocked) return;

            if (condition())
            {
                page.isUnlocked = true;
                page.unlockedDay = currentDay;
                if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
                Debug.Log($"[NotebookService] 📖 Página desbloqueada: {page.title} (Día {currentDay})");

                // Feedback visual
                if (VillaDelChef.UI.FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show(
                    $"📖 Nueva página: {page.title}",
                    Vector3.up * 2f,
                    new Color(0.9f, 0.7f, 0.2f)
                );
            }
        }

        // --- Event Handlers ---

        private void OnRecipeMasteryUpgraded(string recipeID, int newStars)
        {
            TryUnlockPages();
        }

        private void OnQuestCompleted(QuestSO quest)
        {
            TryUnlockPages();
        }

        private void OnCustomerServed(object customerObj, bool satisfied)
        {
            // Contar clientes habituales servidos hoy para vc_nota_04
            if (satisfied && customerObj is CustomerController customer && customer.characterAppearance != null)
            {
                var profile = (RegularCustomerService.Instance is var regularCustomerServiceRef && regularCustomerServiceRef != null ? regularCustomerServiceRef.GetOrCreateProfile(customer) : null);
                if (profile != null && profile.IsRecognized)
                {
                    var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                    if (save != null)
                    {
                        long today = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
                        if (save.communityShiftCountDay != today)
                        {
                            save.communityShiftCountDay = today;
                            save.communityShiftServedToday = 0;
                        }
                        save.communityShiftServedToday++;
                        if (save.communityShiftServedToday >= 5)
                        {
                            save.communityShiftCompletedDay = today;
                        }
                        if (SaveManager.Instance is var saveManagerRef2 && saveManagerRef2 != null) saveManagerRef2.MarkDirty();
                    }
                }
            }
            TryUnlockPages();
        }

        private void OnMerchantRelationshipChanged(string merchantID, int newLevel)
        {
            TryUnlockPages();
        }

        private void OnCharacterStoryProgressed(string characterID, int newChapter)
        {
            TryUnlockPages();
        }

        // --- API Pública ---

        /// <summary>
        /// Obtiene todas las páginas desbloqueadas.
        /// </summary>
        public List<NotebookPage> GetUnlockedPages()
        {
            var result = new List<NotebookPage>();
            foreach (var kvp in _pages)
            {
                if (kvp.Value.isUnlocked)
                    result.Add(kvp.Value);
            }
            // Ordenar por pageId para consistencia
            result.Sort((a, b) => string.CompareOrdinal(a.pageId, b.pageId));
            return result;
        }

        /// <summary>
        /// Obtiene el contenido de una página (null si no desbloqueada).
        /// </summary>
        public NotebookPage GetPageContent(string pageId)
        {
            if (_pages.TryGetValue(pageId, out var page) && page.isUnlocked)
                return page;
            return null;
        }

        /// <summary>
        /// Verifica si una página está desbloqueada.
        /// </summary>
        public bool IsPageUnlocked(string pageId)
        {
            return _pages.TryGetValue(pageId, out var page) && page.isUnlocked;
        }

        /// <summary>
        /// Desbloquea una página manualmente (para testing o eventos especiales).
        /// </summary>
        public void UnlockPage(string pageId)
        {
            if (_pages.TryGetValue(pageId, out var page) && !page.isUnlocked)
            {
                long currentDay = WorldClockManager.Instance != null ? WorldClockManager.Instance.DayOfPlaythrough : 1;
                page.isUnlocked = true;
                page.unlockedDay = currentDay;
                if (SaveManager.Instance is var saveManagerRef && saveManagerRef != null) saveManagerRef.MarkDirty();
            }
        }

        /// <summary>
        /// Obtiene todas las páginas (para UI de debug/editor).
        /// </summary>
        public IReadOnlyDictionary<string, NotebookPage> GetAllPages()
        {
            return _pages;
        }

        // --- Save/Load Callbacks ---

        public void OnSaveGame(SaveData data)
        {
            if (data == null) return;

            if (data.notebookPages == null)
                data.notebookPages = new Dictionary<string, NotebookPage>();

            data.notebookPages.Clear();
            foreach (var kvp in _pages)
            {
                data.notebookPages[kvp.Key] = kvp.Value;
            }
        }

        public void OnLoadGame(SaveData data)
        {
            if (data == null) return;

            // Migración v9→v10: inicializar notebookPages si es null
            if (data.saveVersion < 10)
            {
                if (data.notebookPages == null)
                {
                    data.notebookPages = new Dictionary<string, NotebookPage>();
                }
            }

            HydrateFromSave();
        }
    }
}