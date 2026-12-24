#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Discovery;
using VillaDelChef.Managers;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Tests EditMode de la ronda Recetas 2:
    /// - R8/QG-13: desbloqueo automático por nivel efectivo (save vs ProgressionManager) y
    ///   reevaluación de recetas dependientes de maestría al cargar la partida.
    /// - R5: recompensa de misión con receta hiddenInV1 se redirige a su gemela visible.
    /// - R9: con la ciudad bloqueada las pistas reubicadas ignoran misión/amistad/horario,
    ///   manteniendo el nivel mínimo.
    /// - R10: recetas de electrodomésticos de craft se identifican y tienen receta de craft válida.
    /// </summary>
    [Category("VDC_RECETAS2")]
    public sealed class Recetas2EditModeTests
    {
        /// <summary>Mock en memoria (R19): nunca toca el save real del jugador.</summary>
        private sealed class MockSaveManager : SaveManager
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

        private MockSaveManager saveManager;
        private ProgressionManager progressionManager;
        private RecipeManager recipeManager;
        private RecipeMasteryManager masteryManager;
        private QuestManager questManager;

        [SetUp]
        public void SetUp()
        {
            TearDown();
            CityAccessConfig.ClearOverrideForTests();

            var saveGo = Track(new GameObject("Recetas2_MockSaveManager"));
            saveGo.SetActive(false);
            saveManager = saveGo.AddComponent<MockSaveManager>();
            SaveData initial = new SaveData { saveVersion = SaveManager.CURRENT_SAVE_VERSION, level = 1 };
            initial.NormalizeCollections();
            saveManager.CurrentSave = initial;
            SetSingleton(typeof(SaveManager), "_instance", saveManager);

            var progGo = Track(new GameObject("Recetas2_ProgressionManager"));
            progGo.SetActive(false);
            progressionManager = progGo.AddComponent<ProgressionManager>();
            SetPrivateField(progressionManager, "currentLevel", 1);
            SetSingleton(typeof(ProgressionManager), "Instance", progressionManager);

            var recipeGo = Track(new GameObject("Recetas2_RecipeManager"));
            recipeGo.SetActive(false);
            recipeManager = recipeGo.AddComponent<RecipeManager>();
            recipeManager.allRecipes = new List<RecipeSO>();
            SetSingleton(typeof(RecipeManager), "_instance", recipeManager);

            var masteryGo = Track(new GameObject("Recetas2_RecipeMasteryManager"));
            masteryGo.SetActive(false);
            masteryManager = masteryGo.AddComponent<RecipeMasteryManager>();
            SetSingleton(typeof(RecipeMasteryManager), "_instance", masteryManager);

            var questGo = Track(new GameObject("Recetas2_QuestManager"));
            questGo.SetActive(false);
            questManager = questGo.AddComponent<QuestManager>();
            questManager.allQuests = new List<QuestSO>();
            questManager.activeQuests = new List<ActiveQuest>();
            questManager.merchantRelationships = new Dictionary<string, int>();
            questManager.merchantStoryChapters = new Dictionary<string, int>();
            SetSingleton(typeof(QuestManager), "Instance", questManager);
        }

        [TearDown]
        public void TearDown()
        {
            if (recipeManager != null) InvokePrivate(recipeManager, "OnDestroy");
            if (masteryManager != null) InvokePrivate(masteryManager, "OnDestroy");

            CityAccessConfig.ClearOverrideForTests();

            SetSingleton(typeof(RecipeManager), "_instance", null);
            SetSingleton(typeof(RecipeMasteryManager), "_instance", null);
            SetSingleton(typeof(QuestManager), "Instance", null);
            SetSingleton(typeof(ProgressionManager), "Instance", null);
            SetSingleton(typeof(SaveManager), "_instance", null);

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            saveManager = null;
            progressionManager = null;
            recipeManager = null;
            masteryManager = null;
            questManager = null;
        }

        // ============================================================
        // R8 / QG-13: desbloqueo por nivel y maestría al cargar
        // ============================================================

        [Test]
        public void R8_LoadUnlockedRecipes_UsesMaxOfSaveAndProgressionLevel()
        {
            SaveData save = saveManager.CurrentSave;
            save.level = 15;
            SetPrivateField(progressionManager, "currentLevel", 1);

            RecipeSO levelTwelve = MakeRecipe("rec_r8_nivel12", "Receta Nivel 12", 12, RecipeDiscoveryMode.Automatico);
            RecipeSO levelTwenty = MakeRecipe("rec_r8_nivel20", "Receta Nivel 20", 20, RecipeDiscoveryMode.Automatico);
            recipeManager.allRecipes = new List<RecipeSO> { levelTwelve, levelTwenty };

            InvokePrivate(recipeManager, "LoadUnlockedRecipes");

            Assert.IsTrue(recipeManager.IsRecipeUnlocked(levelTwelve.recipeID),
                "Con save nivel 15 y ProgressionManager nivel 1 debe desbloquear la receta de nivel 12.");
            Assert.IsFalse(recipeManager.IsRecipeUnlocked(levelTwenty.recipeID),
                "La receta de nivel 20 no debe desbloquearse con nivel efectivo 15.");
        }

        [Test]
        public void QG13_LoadFromSaveData_ReevaluatesMasteryUnlocksAfterHydratingStars()
        {
            SaveData save = saveManager.CurrentSave;
            save.level = 1;
            save.recipeMastery = new List<RecipeMasteryEntry>
            {
                new RecipeMasteryEntry { recipeID = "rec_qg13_base", successfulServings = 3, masteryStars = 0 }
            };

            RecipeSO baseRecipe = MakeRecipe("rec_qg13_base", "Receta Base", 1, RecipeDiscoveryMode.Automatico);
            RecipeSO dependent = MakeRecipe("rec_qg13_dependiente", "Receta Dependiente", 1, RecipeDiscoveryMode.Automatico);
            dependent.requiredMasteryRecipeID = baseRecipe.recipeID;
            dependent.requiredMasteryStars = 1;
            recipeManager.allRecipes = new List<RecipeSO> { baseRecipe, dependent };

            // Start de RecipeManager ocurre antes de que maestría hidrate sus estrellas.
            InvokePrivate(recipeManager, "LoadUnlockedRecipes");
            Assert.IsTrue(recipeManager.IsRecipeUnlocked(baseRecipe.recipeID));
            Assert.IsFalse(recipeManager.IsRecipeUnlocked(dependent.recipeID),
                "Sin estrellas hidratadas aún, la receta dependiente no puede desbloquearse.");

            masteryManager.LoadFromSaveData(save);

            Assert.AreEqual(1, masteryManager.GetStars(baseRecipe.recipeID), "3 servicios equivalen a 1★.");
            Assert.IsTrue(recipeManager.IsRecipeUnlocked(dependent.recipeID),
                "Tras hidratar maestría debe reevaluarse y desbloquear la receta dependiente.");
        }

        [TestCase(false)]
        [TestCase(true)]
        public void QG13_OnLoadGame_RehydratesManagersAndReevaluatesUnlocks(bool masteryFirst)
        {
            SaveData initial = saveManager.CurrentSave;
            initial.level = 1;

            RecipeSO baseRecipe = MakeRecipe("rec_qg13_evento_base", "Base Evento", 1, RecipeDiscoveryMode.Automatico);
            RecipeSO dependent = MakeRecipe("rec_qg13_evento_dep", "Dependiente Evento", 1, RecipeDiscoveryMode.Automatico);
            dependent.requiredMasteryRecipeID = baseRecipe.recipeID;
            dependent.requiredMasteryStars = 1;
            RecipeSO levelNine = MakeRecipe("rec_qg13_evento_nivel9", "Nivel 9 Evento", 9, RecipeDiscoveryMode.Automatico);
            recipeManager.allRecipes = new List<RecipeSO> { baseRecipe, dependent, levelNine };

            if (masteryFirst) InvokePrivate(masteryManager, "Start");
            InvokePrivate(recipeManager, "Start");
            if (!masteryFirst) InvokePrivate(masteryManager, "Start");
            recipeManager.UnlockRecipe("rec_solo_anterior");

            Assert.IsFalse(recipeManager.IsRecipeUnlocked(dependent.recipeID));
            Assert.IsFalse(recipeManager.IsRecipeUnlocked(levelNine.recipeID));

            SaveData loaded = new SaveData { saveVersion = SaveManager.CURRENT_SAVE_VERSION, level = 10 };
            loaded.NormalizeCollections();
            loaded.unlockedRecipes.Add("rec_solo_entrante");
            loaded.recipeMastery = new List<RecipeMasteryEntry>
            {
                new RecipeMasteryEntry { recipeID = baseRecipe.recipeID, successfulServings = 3 }
            };
            saveManager.CurrentSave = loaded;

            InvokePrivate(saveManager, "NotifyLoadGame", loaded);
            CollectionAssert.Contains(loaded.unlockedRecipes, "rec_solo_entrante");
            CollectionAssert.DoesNotContain(loaded.unlockedRecipes, "rec_solo_anterior");

            Assert.AreEqual(1, masteryManager.GetStars(baseRecipe.recipeID),
                "OnLoadGame debe rehidratar las estrellas desde la partida cargada.");
            Assert.IsTrue(recipeManager.IsRecipeUnlocked(levelNine.recipeID),
                "OnLoadGame debe desbloquear recetas automáticas según el nivel de la partida cargada.");
            Assert.IsTrue(recipeManager.IsRecipeUnlocked(dependent.recipeID),
                "OnLoadGame debe reevaluar recetas dependientes tras hidratar maestría.");

            var empty = new SaveData { level = 1 };
            empty.NormalizeCollections();
            saveManager.CurrentSave = empty;
            InvokePrivate(saveManager, "NotifyLoadGame", empty);
            Assert.IsFalse(recipeManager.IsRecipeUnlocked(dependent.recipeID));
        }

        // ============================================================
        // R5: recompensa de misión nunca entrega una receta oculta V1
        // ============================================================

        [Test]
        public void R5_ResolveVisibleRecipeReward_RedirectsHiddenTwinToVisibleRecipe()
        {
            RecipeSO hidden = Resources.Load<RecipeSO>("Recipes/rec_mote_con_huesillos");
            RecipeSO visible = Resources.Load<RecipeSO>("Recipes/rec_mote_huesillos");
            Assert.IsNotNull(hidden, "Debe existir Resources/Recipes/rec_mote_con_huesillos.");
            Assert.IsNotNull(visible, "Debe existir Resources/Recipes/rec_mote_huesillos.");
            Assert.IsTrue(hidden.hiddenInV1, "rec_mote_con_huesillos debe permanecer oculta en V1.");
            Assert.IsFalse(visible.hiddenInV1, "rec_mote_huesillos debe ser visible.");

            RecipeSO resolved = QuestManager.ResolveVisibleRecipeReward(hidden);
            Assert.IsNotNull(resolved);
            Assert.AreEqual(visible.recipeID, resolved.recipeID,
                "La recompensa oculta debe resolverse a su gemela visible rec_mote_huesillos.");
            Assert.IsFalse(resolved.hiddenInV1);
            Assert.AreSame(visible, QuestManager.ResolveVisibleRecipeReward(visible),
                "Una recompensa ya visible no debe alterarse.");
            Assert.IsNull(QuestManager.ResolveVisibleRecipeReward(null));
        }

        [Test]
        public void R5_CompleteQuest_UnlocksVisibleRecipeInsteadOfHiddenReward()
        {
            var hiddenReward = TrackAsset(ScriptableObject.CreateInstance<RecipeSO>());
            hiddenReward.recipeID = "rec_mote_con_huesillos";
            hiddenReward.recipeName = "Mote con Huesillos Helado";
            hiddenReward.hiddenInV1 = true;

            var quest = TrackAsset(ScriptableObject.CreateInstance<QuestSO>());
            quest.questID = "quest_recetas2_r5";
            quest.title = "Recompensa visible R5";
            quest.questType = QuestType.CookDishes;
            quest.requiredAmount = 1;
            quest.rewardCoins = 0;
            quest.rewardXP = 0;
            quest.rewardReputation = 0;
            quest.unlockedRecipeReward = hiddenReward;
            quest.category = QuestCategory.Comerciante;
            quest.isPartOfArc = false;
            quest.prerequisiteQuestIDs = new string[0];

            var active = new ActiveQuest
            {
                questData = quest,
                currentProgress = 1,
                isAccepted = true,
                isCompleted = false,
                merchantID = "",
                relationshipChange = 0
            };
            questManager.activeQuests.Add(active);

            questManager.CompleteQuest(active);

            Assert.IsFalse(recipeManager.IsRecipeUnlocked("rec_mote_con_huesillos"),
                "La misión no debe desbloquear la receta oculta en V1.");
            Assert.IsTrue(recipeManager.IsRecipeUnlocked("rec_mote_huesillos"),
                "La misión debe desbloquear la receta visible gemela.");
            CollectionAssert.DoesNotContain(saveManager.CurrentSave.unlockedRecipes, "rec_mote_con_huesillos");
            CollectionAssert.Contains(saveManager.CurrentSave.unlockedRecipes, "rec_mote_huesillos");

            quest.storySpeakerName = "Amelia";
            string message = QuestManager.BuildArcCompletionCornerMessage(quest, "amelia");
            StringAssert.Contains("Mote con Huesillos Helado", message);
            StringAssert.DoesNotContain("rec_mote_con_huesillos", message);
        }

        // ============================================================
        // R9: pistas alcanzables con la ciudad bloqueada
        // ============================================================

        [Test]
        public void R9_SecretRecipeGate_BlockedCity_IgnoresQuestRelationshipAndSchedule_ButKeepsLevel()
        {
            Assert.IsTrue(SecretRecipeGate.CanCollect(
                0, "quest_no_completada", "elena", 3, true, 9, 19,
                1, false, 0, 23, false, out string ignoredReason),
                "Con ciudad bloqueada la pista no depende de misión, amistad ni horario.");
            Assert.AreEqual("", ignoredReason);

            Assert.IsFalse(SecretRecipeGate.CanCollect(
                5, "", "elena", 0, false, 9, 19,
                1, true, 10, 12, false, out string levelReason),
                "El nivel mínimo sigue siendo obligatorio con ciudad bloqueada.");
            StringAssert.Contains("nivel 5", levelReason);

            // La firma anterior conserva su comportamiento estricto (ciudad accesible).
            Assert.IsFalse(SecretRecipeGate.CanCollect(
                0, "quest_no_completada", "", 0, false, 9, 19,
                1, false, 0, 12, out _));
        }

        [Test]
        public void R9_RealClues_AreCollectibleWhenCityBlocked_AndRestrictedWhenOpen()
        {
            SaveData save = saveManager.CurrentSave;
            save.level = 20;
            SetPrivateField(progressionManager, "currentLevel", 1);

            SecretRecipeClueSO clue02 = Resources.Load<SecretRecipeClueSO>("RecipeDiscovery/Clues/clue_02_atril_elena");
            SecretRecipeClueSO clue03 = Resources.Load<SecretRecipeClueSO>("RecipeDiscovery/Clues/clue_03_tarro_elena");
            Assert.IsNotNull(clue02);
            Assert.IsNotNull(clue03);

            var blocked = TrackAsset(ScriptableObject.CreateInstance<CityAccessConfig>());
            blocked.mode = CityAccessMode.Bloqueada;
            CityAccessConfig.SetOverrideForTests(blocked);
            Assert.IsTrue(clue02.MeetsRequirements(out string reason02), reason02);
            Assert.IsTrue(clue03.MeetsRequirements(out string reason03), reason03);

            var open = TrackAsset(ScriptableObject.CreateInstance<CityAccessConfig>());
            open.mode = CityAccessMode.Abierta;
            CityAccessConfig.SetOverrideForTests(open);
            Assert.IsFalse(clue02.MeetsRequirements(out _),
                "Con la ciudad abierta, clue_02 sigue exigiendo quest_elena_03.");
            Assert.IsFalse(clue03.MeetsRequirements(out _),
                "Con la ciudad abierta, clue_03 sigue exigiendo amistad y horario.");
        }

        // ============================================================
        // R10: recetas de electrodomésticos de craft
        // ============================================================

        [Test]
        public void R10_ProductionProfiles_IdentifiesCraftApplianceStations()
        {
            Assert.IsTrue(ProductionProfiles.IsCraftApplianceStation(StationType.Cafetera));
            Assert.IsTrue(ProductionProfiles.IsCraftApplianceStation(StationType.Hervidor));
            Assert.IsTrue(ProductionProfiles.IsCraftApplianceStation(StationType.Tostadora));
            Assert.IsTrue(ProductionProfiles.IsCraftApplianceStation(StationType.Juguera));
            Assert.IsTrue(ProductionProfiles.IsCraftApplianceStation(StationType.Batidora));
            Assert.IsFalse(ProductionProfiles.IsCraftApplianceStation(StationType.Cocina));
            Assert.IsFalse(ProductionProfiles.IsCraftApplianceStation(StationType.Parrilla));

            Assert.IsTrue(ProductionProfiles.TryGetCraftApplianceType(StationType.Cafetera, out CraftingStationType cafe));
            Assert.AreEqual(CraftingStationType.Cafetera, cafe);
            Assert.IsTrue(ProductionProfiles.TryGetCraftApplianceType(StationType.Hervidor, out CraftingStationType hervidor));
            Assert.AreEqual(CraftingStationType.Hervidor, hervidor);
            Assert.IsTrue(ProductionProfiles.TryGetCraftApplianceType(StationType.Tostadora, out CraftingStationType tostadora));
            Assert.AreEqual(CraftingStationType.Tostadora, tostadora);
            Assert.IsTrue(ProductionProfiles.TryGetCraftApplianceType(StationType.Juguera, out CraftingStationType juguera));
            Assert.AreEqual(CraftingStationType.Juguera, juguera);
            Assert.IsTrue(ProductionProfiles.TryGetCraftApplianceType(StationType.Batidora, out CraftingStationType batidora));
            Assert.AreEqual(CraftingStationType.Batidora, batidora);
            Assert.IsFalse(ProductionProfiles.TryGetCraftApplianceType(StationType.Cocina, out _));
        }

        [Test]
        public void R10_CraftApplianceRecipes_HaveValidCraftRecipeForPreparedDish()
        {
            string[] recipeIDs =
            {
                "rec_cafe",
                "rec_te",
                "rec_tostadas",
                "rec_bebida_frutilla",
                "rec_bebida_mandarina",
                "rec_bebida_manzana"
            };
            CraftingRecipeSO[] crafts = Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes");
            Assert.Greater(crafts.Length, 0, "Deben existir recetas de craft en Resources/CraftingRecipes.");

            foreach (string recipeID in recipeIDs)
            {
                RecipeSO recipe = Resources.Load<RecipeSO>("Recipes/" + recipeID);
                Assert.IsNotNull(recipe, "Falta Resources/Recipes/" + recipeID + ".");
                Assert.IsTrue(ProductionProfiles.IsCraftApplianceStation(recipe.requiredStation),
                    recipeID + " debe declarar un electrodoméstico de craft.");
                Assert.IsTrue(ProductionProfiles.TryGetCraftApplianceType(recipe.requiredStation, out CraftingStationType requiredCraft),
                    recipeID + " debe mapear a un CraftingStationType.");

                CraftingRecipeSO match = null;
                foreach (CraftingRecipeSO craft in crafts)
                {
                    if (craft == null || craft.outputKind != CraftOutputKind.PreparedDish) continue;
                    if (craft.resultDish == null || craft.resultDish.recipeID != recipe.recipeID) continue;
                    if (craft.requiredStation != requiredCraft) continue;
                    if (!ProductionRecipeValidation.Valid(craft)) continue;
                    match = craft;
                    break;
                }
                Assert.IsNotNull(match,
                    recipeID + " debe tener una CraftingRecipeSO válida para " + requiredCraft + " con resultDish.");
            }
        }

        // ============================================================
        // Helpers
        // ============================================================

        private RecipeSO MakeRecipe(string id, string displayName, int level, RecipeDiscoveryMode mode)
        {
            var recipe = TrackAsset(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = id;
            recipe.recipeName = displayName;
            recipe.unlockLevel = level;
            recipe.discoveryMode = mode;
            recipe.requiredStation = StationType.Cocina;
            recipe.cookTimeSeconds = 10f;
            return recipe;
        }

        private T Track<T>(T createdObject) where T : UnityEngine.Object
        {
            createdObjects.Add(createdObject);
            return createdObject;
        }

        private T TrackAsset<T>(T createdObject) where T : UnityEngine.Object
        {
            return Track(createdObject);
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (method == null && target is SaveManager)
            {
                method = typeof(SaveManager).GetMethod(methodName,
                    BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            }
            Assert.IsNotNull(method, "No se encontró el método " + methodName + " en " + target.GetType().Name + ".");
            method.Invoke(target, args);
        }

        private static void SetSingleton(Type type, string memberName, object value)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo field = type.GetField(memberName, flags);
            if (field != null)
            {
                field.SetValue(null, value);
                return;
            }
            PropertyInfo property = type.GetProperty(memberName, flags);
            if (property != null && property.CanWrite)
            {
                property.SetValue(null, value);
                return;
            }

            Assert.Fail($"SetSingleton: no se encontró campo ni propiedad escribible '{memberName}' en {type.Name}.");
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, "No se encontró el campo interno " + fieldName + ".");
            field.SetValue(target, value);
        }
    }
}
#endif
