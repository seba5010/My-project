#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Progression;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("QA_REPUTACION_PROPINAS")]
    public class ReputacionPropinasEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private MockSaveManager mockSave;
        private EconomyManager economy;
        private ProgressionManager progression;

        [SetUp]
        public void SetUp()
        {
            ClearSingletons();

            var saveGo = Track(new GameObject("QA_Rep_MockSaveManager"));
            mockSave = saveGo.AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData
            {
                coins = 0,
                reputation = 0,
                level = 1,
                experience = 0,
                starterItemsGranted = true
            };
            SetStaticPropertyOrField(typeof(SaveManager), "_instance", mockSave);

            var econGo = Track(new GameObject("QA_Rep_EconomyManager"));
            economy = econGo.AddComponent<EconomyManager>();
            SetStaticPropertyOrField(typeof(EconomyManager), "_instance", economy);
            economy.RestoreCoinsSnapshot(0);
            economy.RestoreReputationSnapshot(0);

            var progGo = Track(new GameObject("QA_Rep_ProgressionManager"));
            progression = progGo.AddComponent<ProgressionManager>();
            SetStaticPropertyOrField(typeof(ProgressionManager), "Instance", progression);
        }

        [TearDown]
        public void TearDown()
        {
            ClearSingletons();
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();
        }

        [Test]
        public void TryPayForMeal_DissatisfiedCustomer_PaysBaseDishButNoTips()
        {
            CustomerController customer = CreateCustomer("Dissatisfied", patience: 5f, maxPatience: 60f, tipProb: 1f, tipMult: 2f, repReward: 2, bonusXP: 10);
            RecipeSO recipe = CreateRecipe("rec_test_dissat", 2000, 25);
            customer.orderedDish = recipe;
            SetInstanceField(customer, "manualOrderBonus", true);
            SetInstanceField(customer, "musicListeningSeconds", 12f);

            IngredientSO dressing = Track(ScriptableObject.CreateInstance<IngredientSO>());
            dressing.ingredientName = "Mayonesa Casera";
            DishInstance dish = Track(new GameObject("Dish_Dissat")).AddComponent<DishInstance>();
            dish.recipeData = recipe;
            dish.isCooked = true;
            dish.appliedDressing = dressing;
            dish.dressingTipBonus = 0.25f;
            SetInstanceField(customer, "personalDish", dish);

            object[] args = { false, 0f };
            bool paid = InvokeTryPayForMeal(customer, args);
            float satisfactionRatio = (float)args[1];

            Assert.IsTrue(paid);
            Assert.LessOrEqual(satisfactionRatio, 0.5f);
            Assert.AreEqual(0, economy.Reputation);
            Assert.AreEqual(2000, economy.Coins, "Cliente insatisfecho no debe pagar ninguna propina.");
            Assert.AreEqual(2000, economy.TotalDishSales);
            Assert.AreEqual(0, economy.TotalRegularTips);
            Assert.AreEqual(0, economy.TotalMusicTips);
        }

        [Test]
        public void TryPayForMeal_SatisfiedCustomer_PaysOnceAndGrantsRepAndXP()
        {
            CustomerController customer = CreateCustomer("Satisfied", patience: 55f, maxPatience: 60f, tipProb: 1f, tipMult: 1.5f, repReward: 3, bonusXP: 20);
            RecipeSO recipe = CreateRecipe("rec_test_sat", 2000, 30);
            customer.orderedDish = recipe;

            object[] args = { false, 0f };
            bool firstPay = InvokeTryPayForMeal(customer, args);
            float satisfactionRatio = (float)args[1];

            Assert.IsTrue(firstPay);
            Assert.Greater(satisfactionRatio, 0.6f);
            Assert.Greater(economy.Coins, 2000, "Cliente satisfecho con probabilidad 1 debe dejar propina.");
            Assert.AreEqual(3, economy.Reputation);
            Assert.AreEqual(50, progression.CurrentExperience);

            int coinsAfterFirst = economy.Coins;
            bool secondPay = InvokeTryPayForMeal(customer, new object[] { false, 0f });
            Assert.IsFalse(secondPay, "El mismo cliente no debe pagar dos veces.");
            Assert.AreEqual(coinsAfterFirst, economy.Coins);
            Assert.AreEqual(3, economy.Reputation);
            Assert.AreEqual(50, progression.CurrentExperience);
        }

        [Test]
        public void TryPayForMeal_ZeroMaxPatience_DoesNotProduceNaNOrPayTip()
        {
            CustomerController customer = CreateCustomer("ZeroPatience", patience: 10f, maxPatience: 0f, tipProb: 1f, tipMult: 1f, repReward: 1, bonusXP: 0);
            customer.orderedDish = CreateRecipe("rec_zero_pat", 1500, 10);
            SetInstanceField(customer, "manualOrderBonus", true);

            object[] args = { false, 0f };
            bool paid = InvokeTryPayForMeal(customer, args);
            float satisfactionRatio = (float)args[1];

            Assert.IsTrue(paid);
            Assert.IsFalse(float.IsNaN(satisfactionRatio));
            Assert.IsFalse(float.IsInfinity(satisfactionRatio));
            Assert.AreEqual(0f, satisfactionRatio);
            Assert.AreEqual(1500, economy.Coins);
            Assert.AreEqual(0, economy.TotalRegularTips);
        }

        [Test]
        public void AdvancePatience_TimeoutTriggersOnce_AndReputationClampsAtZero()
        {
            CustomerController customer = CreateCustomer("Timeout", patience: 1f, maxPatience: 60f, tipProb: 0f, tipMult: 1f, repReward: 1, bonusXP: 0);
            customer.currentState = CustomerState.WaitingForFood;

            Assert.IsTrue(customer.AdvancePatience(2f));
            Assert.IsFalse(customer.AdvancePatience(2f), "El timeout de paciencia no debe dispararse dos veces.");

            economy.ModifyReputation(2);
            economy.ModifyReputation(-5);
            Assert.AreEqual(0, economy.Reputation, "La reputación no debe bajar de 0.");
            Assert.AreEqual(0, progression.CurrentExperience, "Cliente que no pagó no debe otorgar XP.");
        }

        [Test]
        public void ProgressionManager_MultiLevelJump_FiresOncePerLevelAndDoesNotRepeatOnReload()
        {
            var leveledUp = new List<int>();
            Action<int> handler = lvl => leveledUp.Add(lvl);
            GameEvents.OnLevelUp += handler;
            try
            {
                // Nivel 1 -> 180 XP, Nivel 2 -> 415 XP (total 595 XP para llegar a Nivel 3).
                economy.AddExperience(700);

                Assert.AreEqual(3, progression.CurrentLevel);
                Assert.AreEqual(105, progression.CurrentExperience);
                CollectionAssert.AreEqual(new[] { 2, 3 }, leveledUp);

                leveledUp.Clear();
                MethodInfo handleLoad = typeof(ProgressionManager).GetMethod("HandleLoadGame", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                Assert.IsNotNull(handleLoad);
                handleLoad.Invoke(progression, new object[] { mockSave.CurrentSave });

                Assert.AreEqual(3, progression.CurrentLevel);
                Assert.AreEqual(105, progression.CurrentExperience);
                Assert.AreEqual(0, leveledUp.Count, "Recargar la partida no debe repetir OnLevelUp.");
            }
            finally
            {
                GameEvents.OnLevelUp -= handler;
            }
        }

        [Test]
        public void CustomerPartyController_EachMemberPaysOnceForOwnDish()
        {
            var members = new List<CustomerController>();
            for (int i = 0; i < 3; i++)
            {
                CustomerController member = CreateCustomer($"PartyMember_{i}", patience: 50f, maxPatience: 60f, tipProb: 0f, tipMult: 1f, repReward: 1, bonusXP: 10);
                member.orderedDish = CreateRecipe($"rec_party_{i}", 2000, 10);
                members.Add(member);
            }

            var partyGo = Track(new GameObject("QA_Party"));
            CustomerPartyController party = partyGo.AddComponent<CustomerPartyController>();
            party.Setup(PartyType.Familia, members);

            for (int i = 0; i < members.Count; i++)
            {
                Assert.IsTrue(InvokeTryPayForMeal(members[i], new object[] { true, 0f }));
                Assert.IsFalse(InvokeTryPayForMeal(members[i], new object[] { true, 0f }));
            }

            Assert.AreEqual(6000, economy.Coins, "Un grupo de 3 debe pagar exactamente 1 vez por persona.");
            Assert.AreEqual(3, economy.Reputation);
        }

        [Test]
        public void ReviewService_ReloadReplacesHistoryAndRestoresDailyCount()
        {
            var service = Track(new GameObject("QA_Reviews")).AddComponent<ReviewService>();
            var data = new SaveData { gameDay = 7, reviews = new List<Review> {
                new Review { reviewId = "rev_a", dayGenerated = 7 },
                new Review { reviewId = "rev_b", dayGenerated = 6 }
            }};
            service.OnLoadGame(data);
            service.OnSaveGame(data);
            service.OnLoadGame(data);
            service.OnLoadGame(data);
            Assert.AreEqual(2, service.GetAllReviews().Count);
            Assert.AreEqual(1, service.GetReviewsGeneratedToday());
            service.OnLoadGame(new SaveData { reviews = null });
            Assert.IsEmpty(service.GetAllReviews());
        }

        [Test]
        public void ReviewService_CustomerWhoAte_DoesNotGenerateNegativeReviewOnLeave()
        {
            var reviewGo = Track(new GameObject("QA_ReviewService"));
            ReviewService reviewService = reviewGo.AddComponent<ReviewService>();
            SetStaticPropertyOrField(typeof(ReviewService), "Instance", reviewService);

            CustomerController customer = CreateCustomer("ServedCustomer", patience: 50f, maxPatience: 60f, tipProb: 0f, tipMult: 1f, repReward: 1, bonusXP: 0);
            CharacterSO appearance = Track(ScriptableObject.CreateInstance<CharacterSO>());
            appearance.characterID = "char_qa_test";
            appearance.displayName = "Tester";
            customer.characterAppearance = appearance;
            customer.HadEatenMeal = true;

            MethodInfo onLeft = typeof(ReviewService).GetMethod("OnCustomerLeftHandler", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(onLeft);
            for (int i = 0; i < 30; i++)
            {
                onLeft.Invoke(reviewService, new object[] { customer });
            }

            Assert.AreEqual(0, reviewService.GetAllReviews().Count, "Un cliente que ya comió no debe generar reseña negativa al salir.");
        }

        private CustomerController CreateCustomer(string name, float patience, float maxPatience, float tipProb, float tipMult, int repReward, int bonusXP)
        {
            var go = Track(new GameObject($"QA_Cust_{name}"));
            CustomerController customer = go.AddComponent<CustomerController>();
            customer.OnSpawnFromPool();

            CustomerSO data = Track(ScriptableObject.CreateInstance<CustomerSO>());
            data.customerID = $"cust_{name}";
            data.tipProbability = tipProb;
            data.tipMultiplier = tipMult;
            data.reputationReward = repReward;
            data.reputationPenalty = 3;
            data.bonusXP = bonusXP;

            customer.customerData = data;
            customer.maxPatience = maxPatience;
            customer.currentPatience = patience;
            return customer;
        }

        private RecipeSO CreateRecipe(string id, int sellPrice, int xpReward)
        {
            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = id;
            recipe.recipeName = id;
            recipe.sellPrice = sellPrice;
            recipe.experienceReward = xpReward;
            return recipe;
        }

        private static bool InvokeTryPayForMeal(CustomerController customer, object[] args)
        {
            MethodInfo method = typeof(CustomerController).GetMethod("TryPayForMeal", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(method, "Debe existir CustomerController.TryPayForMeal.");
            return (bool)method.Invoke(customer, args);
        }

        private static void SetInstanceField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field, $"No se encontró campo '{fieldName}' en {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static void SetStaticPropertyOrField(Type type, string memberName, object value)
        {
            PropertyInfo prop = type.GetProperty(memberName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }
            FieldInfo field = type.GetField(memberName, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
            if (field != null)
            {
                field.SetValue(null, value);
                return;
            }
            FieldInfo backing = type.GetField($"<{memberName}>k__BackingField", BindingFlags.NonPublic | BindingFlags.Static);
            if (backing != null)
            {
                backing.SetValue(null, value);
            }
        }

        private static void ClearSingletons()
        {
            SetStaticPropertyOrField(typeof(SaveManager), "_instance", null);
            SetStaticPropertyOrField(typeof(EconomyManager), "_instance", null);
            SetStaticPropertyOrField(typeof(ProgressionManager), "Instance", null);
            SetStaticPropertyOrField(typeof(ReviewService), "Instance", null);
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            createdObjects.Add(obj);
            return obj;
        }
    }
}
#endif
