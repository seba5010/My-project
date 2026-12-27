#if UNITY_EDITOR
using System;
using System.Collections;
using static VillaDelChef.EditorTools.RestaurantPlayModeBatch;
using System.Linq;
using UnityEditor;

using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Core;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.NPC;
using VillaDelChef.Phone;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTools
{
    public static class FirstSessionSoloRestaurantePlayModeRunner
    {
        const string Story = "story_01_abrir";
        static CustomerController diner;
        static bool paid;
        static string purchased;

        [MenuItem("Tools/Villa del Chef/QA/Primera sesión solo restaurante (PlayMode)")]
        public static void RunFromBatch() => Launch(false);

        internal static void Unsubscribe()
        {
            GameEvents.OnCustomerServed -= Served;
            GameEvents.OnPhoneShopPurchased -= Purchased;
        }

        static void Purchased(string id, int amount) => purchased = amount == 1 ? id : null;
        static void Served(object customer, bool satisfied)
        {
            if (ReferenceEquals(customer, diner)) paid = satisfied;
        }

        static ActiveQuest InitialQuest() => QuestManager.Instance.activeQuests
            .FirstOrDefault(q => q?.questData != null && q.questData.questID == Story);

        internal static IEnumerator Run()
        {
            int firstFrame = Time.frameCount;
            while (Time.frameCount < firstFrame + 3 || Missing().Any()) yield return null;
            var tutorial = TutorialManager.Instance;
            var save = SaveManager.ExistingInstance.CurrentSave;
            var shop = PhoneShopService.Instance;
            var eco = EconomyManager.Instance;
            var customers = CustomerManager.Instance;
            var quests = QuestManager.Instance;
            Check(SceneManager.GetActiveScene().name == "02_Restaurant" && SaveManager.InMemoryFirstSession &&
                  TutorialUI.Instance != null && TutorialUI.Instance.isActiveAndEnabled &&
                  save != null && !save.tutorialCompleted && save.tutorialStep == 0 &&
                  tutorial.isTutorialActive && tutorial.currentStep == TutorialStep.Bienvenida &&
                  !QuestManager.IsCropsExpansionUnlocked() && CityAccessConfig.Instance.mode == CityAccessMode.Bloqueada,
                  "02_Restaurant, partida nueva, ciudad y huerto bloqueados");

            Begin("Bienvenida y movimiento");
            TutorialUI.Instance.nextButton.onClick.Invoke();
            Check(tutorial.currentStep == TutorialStep.Moverse, "avanza a Moverse");
            tutorial.AdvanceStep(TutorialStep.AbrirRestaurante);

            var phone = PhoneUIController.Instance;
            purchased = null;
            GameEvents.OnPhoneShopPurchased += Purchased;
            GameEvents.OnCustomerServed += Served;
            string message = null;
            int before;

            Begin("Apertura");
            customers.maxSimultaneousCustomers = 1;
            RestaurantOperatingManager.Instance.OpenRestaurant();
            Check(RestaurantOperatingManager.Instance.IsOpen);
            int service = 0;
            do
            {
                Begin($"Comanda {++service}");
                paid = false;
                diner = null;
                if (customers.ActiveCustomerCount == 0) customers.SpawnCustomer();
                while (diner == null)
                {
                    diner = customers.activeCustomers.FirstOrDefault(c => c != null && c.isActiveAndEnabled &&
                        (c.currentState == CustomerState.WaitingForOrderTaking || c.currentState == CustomerState.WaitingForFood));
                    yield return null;
                }
                if (diner.currentState == CustomerState.WaitingForOrderTaking) diner.ConfirmOrderTaken(null);
                while (diner.currentState != CustomerState.WaitingForFood) yield return null;
                var recipe = diner.orderedDish;
                Check(recipe != null && diner.assignedTable != null, recipe?.recipeID);

                Begin($"Preparación {service}");
                foreach (var req in recipe.requiredIngredients)
                {
                    string id = req.ingredient.ingredientID;
                    int missing = req.amount - InventoryManager.Instance.GetItemCountNormalized(id);
                    if (missing <= 0) continue;
                    var ingredient = shop.GetCatalog().FirstOrDefault(i => i.ingredientID == id);
                    if (ingredient == null || !shop.TryOrder(ingredient, missing, PhoneDeliveryMode.Directo, out message))
                        throw new InvalidOperationException("Falta " + id + " " + message);
                }
                var actor = KitchenActor.DefaultActor;
                var station = CookingStation.allActiveStations.FirstOrDefault(s => s != null &&
                    s.isActiveAndEnabled && !s.AwaitingSurface && s.CanCook(recipe, out _));
                Check(station != null && actor.RequestCook(station, recipe), recipe.recipeID);
                Begin($"Cocción {service}");
                while (station.currentState == StationState.Preparing)
                {
                    if (station.IsPreparingAtStation) station.AdvancePreparation(station.PreparationStep);
                    yield return null;
                }
                while (station.currentState == StationState.Cooking) yield return null;
                Check(station.currentState == StationState.DishReady &&
                      (service > 1 || tutorial.currentStep >= TutorialStep.CookFirstDish));

                Begin($"Mesón {service}");
                if (!actor.RequestCollect(station)) throw new InvalidOperationException("Retiro rechazado");
                while (actor.IsBusy) yield return null;
                Check(DeliveryCounter.Instance.FindMatchingDish(recipe) != null);
                Begin($"Entrega {service}");
                before = eco.Coins;
                if (!actor.RequestServeTable(diner.assignedTable)) throw new InvalidOperationException("Entrega rechazada");
                while (diner.currentState == CustomerState.WaitingForFood) yield return null;
                Check(diner.currentState == CustomerState.Eating || paid);
                Begin($"Cobro {service}");
                while (!paid) yield return null;
                Check(eco.Coins > before, $"+{eco.Coins - before}");
                if (service == 1)
                {
                    Begin("Compra directa en ComprarIngredientes");
                    Check(tutorial.currentStep == TutorialStep.ComprarIngredientes, "pasa a ComprarIngredientes tras el pago");
                    phone.OpenToView(PhoneUIController.View.Tienda);
                    Check(phone.IsOpenForTests, "tienda abierta");
                    var item = shop.GetCatalog().Where(i => i.unlockLevel <= save.level && i.buyPrice > 0)
                        .OrderBy(i => i.buyPrice).First();
                    before = eco.Coins;
                    bool bought = shop.TryOrder(item, 1, PhoneDeliveryMode.Directo, out message);
                    Check(bought && purchased == item.ingredientID && eco.Coins < before &&
                          tutorial.currentStep == TutorialStep.ExplainQuestsAndFinish &&
                          save.tutorialStep == (int)TutorialStep.ExplainQuestsAndFinish, message);
                    phone.ForceClosePhone();

                    Begin("Explicación de misiones y fin del tutorial");
                    TutorialUI.Instance.nextButton.onClick.Invoke();
                    Check(!tutorial.isTutorialActive && save.tutorialCompleted && InitialQuest() != null);
                }
                Begin("Progreso " + Story);
                Check(InitialQuest().currentProgress == service);
            } while (!quests.IsReadyToClaim(InitialQuest()));

            Begin("Recompensa " + Story);
            var quest = InitialQuest();
            phone.OpenToView(PhoneUIController.View.Misiones);
            var claim = GameObject.Find("QuestCard_" + Story + "/PillBtn_Cobrar")
                ?.GetComponent<UnityEngine.UI.Button>();
            Check(phone.IsOpenForTests && PhoneUIController.GetClaimableMissionsCount(quests) > 0 &&
                  claim != null && claim.isActiveAndEnabled && claim.IsInteractable(), "disponible en Misiones");
            before = eco.Coins;
            claim.onClick.Invoke();
            Check(quests.IsQuestCompleted(Story) && eco.Coins >= before + quest.questData.rewardCoins &&
                  save.quests.Any(q => q.questID == Story && q.isCompleted), "acreditada");
            phone.ForceClosePhone();

            Begin("Entrance_DoubleDoors");
            var door = GameObject.Find("Entrance_DoubleDoors").GetComponent<RestaurantExitDoorTrigger>();
            string expected = CityAccessConfig.Instance.BlockedMessage;
            Check(door.isActiveAndEnabled && !door.TryExitToVicuna(out string reason) && reason == expected &&
                  UnityEngine.Object.FindObjectsByType<FloatingText>().Any(t =>
                      t.textComponent != null && t.textComponent.isActiveAndEnabled && t.textComponent.text == expected), expected);
            int frame = Time.frameCount;
            while (Time.frameCount <= frame + 1) yield return null;
            Check(SceneManager.GetActiveScene().name == "02_Restaurant", "permanece en restaurante");
        }
    }
}
#endif
