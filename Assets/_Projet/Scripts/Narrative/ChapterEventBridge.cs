using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using CoreGameEvents = VillaDelChef.Core.GameEvents;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Puente entre los eventos reales del juego (VillaDelChef.Core.GameEvents) y el bus
    /// narrativo que escuchan los capitulos (VillaDelChef.Narrative.GameEvents).
    ///
    /// Regla de oro: este componente SOLO traduce. No crea una segunda fuente de verdad,
    /// no altera economia, inventario ni progreso, y no inventa datos: si un evento real
    /// no ocurre, el capitulo simplemente no avanza.
    ///
    /// Se instancia desde RestaurantBootstrap junto a ChaptersInitializer.
    /// </summary>
    [DisallowMultipleComponent]
    public class ChapterEventBridge : MonoBehaviour
    {
        public static ChapterEventBridge Instance { get; private set; }

        // Adaptadores estables QuestSO -> MissionSO para el bus narrativo de CH13.
        // Son datos de traduccion: no conceden recompensas ni crean una segunda fuente de verdad.
        private readonly Dictionary<string, MissionSO> missionAdapters = new Dictionary<string, MissionSO>();

        // Misiones reales ya vistas como activas, para no duplicar el conteo de CH13
        // al recargar escena o reabrir la partida (la lista activa se recarga del save).
        private readonly HashSet<string> knownActiveQuestIDs = new HashSet<string>();
        private bool activeQuestBaselineSeeded;
        private bool subscribed;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                Subscribe();
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void Subscribe()
        {
            if (subscribed) return;
            subscribed = true;

            CoreGameEvents.OnCoinsChanged += HandleCoinsChanged;
            CoreGameEvents.OnLevelUp += HandleLevelUp;
            CoreGameEvents.OnExperienceGained += HandleExperienceGained;
            CoreGameEvents.OnFrenzyModeChanged += HandleFrenzyChanged;
            CoreGameEvents.OnCustomerServed += HandleCustomerServed;
            CoreGameEvents.OnDishAccepted += HandleDishAccepted;
            CoreGameEvents.OnCustomerOrdered += HandleCustomerOrdered;
            CoreGameEvents.OnCustomerLeft += HandleCustomerLeft;
            CoreGameEvents.OnCookingStarted += HandleCookingStarted;
            CoreGameEvents.OnDishReady += HandleDishReady;
            CoreGameEvents.OnRecipeMasteryUpgraded += HandleMasteryUpgraded;
            CoreGameEvents.OnInventoryUpdated += HandleInventoryUpdated;
            CoreGameEvents.OnQuestCompleted += HandleQuestCompleted;
            CoreGameEvents.OnClockTick += HandleClockTick;
            CoreGameEvents.OnMealIntervalChanged += HandleMealIntervalChanged;
            CoreGameEvents.OnChapterUnlocked += HandleChapterUnlocked;
            QuestManager.OnQuestsChanged += HandleQuestsChanged;

            // Si el diario ya cargó del save antes de este bridge, sembrar la línea base
            // de inmediato para no recontar misiones activas en el siguiente cambio.
            SeedActiveQuestBaselineIfLoaded();
        }

        private void SeedActiveQuestBaselineIfLoaded()
        {
            var manager = QuestManager.Instance;
            if (manager == null || !manager.QuestsLoaded || manager.activeQuests == null) return;

            foreach (var active in manager.activeQuests)
            {
                if (active == null || active.questData == null || !active.isAccepted || active.isCompleted) continue;
                if (string.IsNullOrEmpty(active.questData.questID)) continue;
                knownActiveQuestIDs.Add(active.questData.questID);
            }
            activeQuestBaselineSeeded = true;
        }

        private void Unsubscribe()
        {
            if (!subscribed) return;
            subscribed = false;

            CoreGameEvents.OnCoinsChanged -= HandleCoinsChanged;
            CoreGameEvents.OnLevelUp -= HandleLevelUp;
            CoreGameEvents.OnExperienceGained -= HandleExperienceGained;
            CoreGameEvents.OnFrenzyModeChanged -= HandleFrenzyChanged;
            CoreGameEvents.OnCustomerServed -= HandleCustomerServed;
            CoreGameEvents.OnDishAccepted -= HandleDishAccepted;
            CoreGameEvents.OnCustomerOrdered -= HandleCustomerOrdered;
            CoreGameEvents.OnCustomerLeft -= HandleCustomerLeft;
            CoreGameEvents.OnCookingStarted -= HandleCookingStarted;
            CoreGameEvents.OnDishReady -= HandleDishReady;
            CoreGameEvents.OnRecipeMasteryUpgraded -= HandleMasteryUpgraded;
            CoreGameEvents.OnInventoryUpdated -= HandleInventoryUpdated;
            CoreGameEvents.OnQuestCompleted -= HandleQuestCompleted;
            CoreGameEvents.OnClockTick -= HandleClockTick;
            CoreGameEvents.OnMealIntervalChanged -= HandleMealIntervalChanged;
            CoreGameEvents.OnChapterUnlocked -= HandleChapterUnlocked;
            QuestManager.OnQuestsChanged -= HandleQuestsChanged;
        }

        private void OnDestroy()
        {
            Unsubscribe();
            foreach (var adapter in missionAdapters.Values)
            {
                if (adapter == null) continue;
#if UNITY_EDITOR
                // En EditMode (pruebas) Destroy no es válido; en juego se difiere normal.
                if (!Application.isPlaying) DestroyImmediate(adapter);
                else Destroy(adapter);
#else
                Destroy(adapter);
#endif
            }
            missionAdapters.Clear();
            knownActiveQuestIDs.Clear();
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------ traducciones

        private void HandleCoinsChanged(int currentCoins)
        {
            ChapterGameEvents.TriggerGoldChanged(currentCoins);
        }

        private void HandleLevelUp(int newLevel)
        {
            ChapterGameEvents.TriggerLevelUp(newLevel);
        }

        private void HandleExperienceGained(int amount)
        {
            ChapterGameEvents.TriggerExperienceGained(amount);
        }

        private void HandleFrenzyChanged(bool isActive, float duration)
        {
            ChapterGameEvents.TriggerFrenzyModeChanged(isActive, duration);
        }

        private void HandleDishAccepted(CustomerSO customer, Workers.WorkerController server)
        {
            if (customer == null) return;
            var manager = WorkerManager.Instance;
            var saves = Save.SaveManager.ExistingInstance;
            bool wasHelper = server != null && manager != null && saves != null &&
                manager.GetActiveHelper(saves.CurrentSave) == server;
            ChapterGameEvents.TriggerOrderServed(customer, wasHelper);
        }

        private void HandleCustomerServed(object customer, bool satisfied)
        {
            CustomerSO data = ResolveCustomerData(customer);
            if (data == null) return;
            ChapterGameEvents.TriggerCustomerServed(data);
            var servedController = customer as CustomerController;
            RecipeSO servedRecipe = servedController != null ? servedController.orderedDish : null;
            if (servedRecipe != null)
            {
                ChapterGameEvents.TriggerCustomerServedWithRecipe(data, servedRecipe);
                ChapterGameEvents.TriggerOrderCompletedWithResult(data, servedRecipe, satisfied);
            }
        }

        private void HandleCustomerOrdered(object customer)
        {
            CustomerSO data = ResolveCustomerData(customer);
            if (data == null) return;
            var controller = customer as CustomerController;
            RecipeSO recipe = controller != null ? controller.orderedDish : null;
            if (recipe != null)
            {
                ChapterGameEvents.TriggerOrderStarted(data, recipe);
            }
        }

        private void HandleCustomerLeft(object customer)
        {
            // Un cliente que abandona no genera pedido completado ni reseña.
            // Los capitulos reaccionan al evento de forma individual si lo necesitan.
        }

        private void HandleCookingStarted(object station, RecipeSO recipe)
        {
            if (recipe != null) ChapterGameEvents.TriggerRecipeStarted(recipe);
        }

        private void HandleDishReady(object dishInstance)
        {
            var dish = dishInstance as Cooking.DishInstance;
            if (dish != null && dish.recipeData != null)
            {
                ChapterGameEvents.TriggerRecipeCooked(dish.recipeData);
            }
        }

        private void HandleMasteryUpgraded(string recipeID, int newStars)
        {
            ChapterGameEvents.TriggerRecipeMasteryUpgraded(recipeID, newStars);
        }

        private void HandleInventoryUpdated(string itemID, int count)
        {
            var changes = new Dictionary<string, int> { { itemID, count } };
            ChapterGameEvents.TriggerInventoryChanged(changes);
        }

        private void HandleQuestCompleted(QuestSO quest)
        {
            if (quest == null) return;
            // Las misiones de ciudad bloqueadas (CityAccessConfig) no pueden completarse
            // en el lanzamiento solo-restaurante y no deben sumar a CH13.
            if (IsCityLockedQuest(quest)) return;

            MissionSO mission = ResolveMissionAdapter(quest);
            if (mission == null) return;
            // La recompensa real ya la otorgó QuestManager antes de este evento:
            // se propaga 0 para que ningún suscriptor pueda pagarla dos veces.
            ChapterGameEvents.TriggerMissionCompleted(mission, 0);
        }

        /// <summary>
        /// Sincroniza las misiones reales activas del diario de QuestManager con CH13.
        /// En la primera lectura (carga de partida o recarga de escena) solo siembra la
        /// linea base: CH13 ya restauro su conteo desde el save y no debe duplicarlo.
        /// </summary>
        private void HandleQuestsChanged()
        {
            var manager = QuestManager.Instance;
            if (manager == null || manager.activeQuests == null) return;

            var allActive = new Dictionary<string, QuestSO>();
            foreach (var active in manager.activeQuests)
            {
                if (active == null || active.questData == null || !active.isAccepted || active.isCompleted) continue;
                QuestSO quest = active.questData;
                if (string.IsNullOrEmpty(quest.questID)) continue;
                allActive[quest.questID] = quest;
            }

            if (!activeQuestBaselineSeeded)
            {
                activeQuestBaselineSeeded = true;
                knownActiveQuestIDs.UnionWith(allActive.Keys);
                return;
            }

            foreach (var pair in allActive)
            {
                // Se marca como vista incluso si la ciudad la bloquea: al abrirse
                // no debe recontarse como si recién hubiera empezado.
                if (!knownActiveQuestIDs.Add(pair.Key)) continue;
                if (IsCityLockedQuest(pair.Value)) continue;

                MissionSO mission = ResolveMissionAdapter(pair.Value);
                if (mission != null) ChapterGameEvents.TriggerMissionStarted(mission);
            }
            // El set es monotónico a propósito: una misión abandonada y re-aceptada
            // no debe volver a sumar al conteo de activas de CH13.
        }

        /// <summary>
        /// Mision de ciudad bloqueada segun la clasificacion canonica de QuestManager.
        /// Las misiones de arco normales se aceptan por telefono y no se excluyen.
        /// </summary>
        private static bool IsCityLockedQuest(QuestSO quest)
        {
            return QuestManager.IsCityBoundDailyQuest(quest)
                && !CityAccessConfig.IsCityAccessAllowed(out _);
        }

        /// <summary>
        /// Devuelve un MissionSO estable (por questID) que representa una mision real
        /// para el bus narrativo. Es solo un adaptador de datos: recompensa y estado
        /// siguen siendo propiedad de QuestManager.
        /// </summary>
        private MissionSO ResolveMissionAdapter(QuestSO quest)
        {
            if (quest == null) return null;
            string id = !string.IsNullOrEmpty(quest.questID) ? quest.questID : quest.title;
            if (string.IsNullOrEmpty(id)) return null;

            if (!missionAdapters.TryGetValue(id, out MissionSO mission) || mission == null)
            {
                mission = ScriptableObject.CreateInstance<MissionSO>();
                mission.hideFlags = HideFlags.HideAndDontSave;
                mission.name = "QuestAdapter_" + id;
                mission.missionID = id;
                mission.nombreMision = string.IsNullOrEmpty(quest.title) ? id : quest.title;
                mission.descripcionMision = quest.description;
                mission.recompensaOro = quest.rewardCoins;
                mission.recompensaXP = quest.rewardXP;
                missionAdapters[id] = mission;
            }
            return mission;
        }

        private void HandleClockTick(int hour, int minute, string intervalName)
        {
            ChapterGameEvents.TriggerGameMinuteChanged(minute);
        }

        private void HandleMealIntervalChanged(string newIntervalName)
        {
            // La estacion narrativa se calcula de forma independiente en CH15 a partir de la
            // fecha del sistema; aqui solo se notifica el cambio de franja.
        }

        private void HandleChapterUnlocked(string chapterID, string chapterName)
        {
            ChapterGameEvents.TriggerChapterUnlocked(chapterID, chapterName);
        }

        /// <summary>
        /// Resuelve el CustomerSO a partir del objeto emitido por el juego.
        /// Acepta tanto un CustomerSO directo como un CustomerController (que expone customerData).
        /// </summary>
        private static CustomerSO ResolveCustomerData(object customer)
        {
            if (customer == null) return null;
            if (customer is CustomerSO data) return data;
            var controller = customer as CustomerController;
            return controller != null ? controller.customerData : null;
        }
    }
}
