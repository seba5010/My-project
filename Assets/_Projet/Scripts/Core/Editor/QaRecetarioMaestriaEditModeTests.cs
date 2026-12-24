#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_RECETARIO_MAESTRIA: Pruebas EditMode para recetario del teléfono y pantalla de maestría
    /// usando SaveManager en memoria (sin tocar el save real en disco).
    /// </summary>
    [Category("VDC_QA_RECETARIO_MAESTRIA")]
    public class QaRecetarioMaestriaEditModeTests
    {
        private sealed class MemorySaveManager : SaveManager
        {
            private SaveData data = new SaveData { saveVersion = CURRENT_SAVE_VERSION };
            public string LastJson { get; private set; }

            public override SaveData CurrentSave { get => data; set => data = value; }
            public override SaveData SaveData => data;
            public override void MarkDirty() => isSaveDirty = true;
            public override bool SaveGame()
            {
                LastJson = JsonUtility.ToJson(data);
                return true;
            }

            public SaveData RoundTripFromJson()
            {
                SaveGame();
                var read = typeof(SaveManager).GetMethod("ReadSave", BindingFlags.NonPublic | BindingFlags.Static);
                Assert.NotNull(read);
                data = (SaveData)read.Invoke(null, new object[] { LastJson });
                data.NormalizeCollections();
                return data;
            }
        }

        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        private object prevSave, prevRecipeMgr, prevMasteryMgr, prevPhone, prevMasteryUI;
        private MemorySaveManager saveMgr;
        private RecipeManager recipeMgr;
        private RecipeMasteryManager masteryMgr;

        [SetUp]
        public void SetUp()
        {
            var saveGO = new GameObject("QaRM_Save");
            created.Add(saveGO);
            saveMgr = saveGO.AddComponent<MemorySaveManager>();
            prevSave = SetStaticField(typeof(SaveManager), "_instance", saveMgr);

            prevRecipeMgr = SetStaticField(typeof(RecipeManager), "_instance", null);
            var rmGO = new GameObject("QaRM_RecipeMgr");
            created.Add(rmGO);
            recipeMgr = rmGO.AddComponent<RecipeManager>();
            typeof(RecipeManager).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(recipeMgr, null);
            recipeMgr.allRecipes = new List<RecipeSO>();
            typeof(RecipeManager).GetProperty("IsInitialized").SetValue(recipeMgr, true);

            var mmGO = new GameObject("QaRM_MasteryMgr");
            created.Add(mmGO);
            masteryMgr = mmGO.AddComponent<RecipeMasteryManager>();
            prevMasteryMgr = SetStaticField(typeof(RecipeMasteryManager), "_instance", masteryMgr);

            prevPhone = GetStaticField(typeof(PhoneUIController), "active");
            prevMasteryUI = GetStaticField(typeof(RecipeMasteryUI), "_instance");
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            var currentMasteryUI = GetStaticField(typeof(RecipeMasteryUI), "_instance") as RecipeMasteryUI;
            if (currentMasteryUI != null)
                typeof(RecipeMasteryUI).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(currentMasteryUI, null);
            if (recipeMgr != null)
                typeof(RecipeManager).GetMethod("OnDestroy", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(recipeMgr, null);

            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null) UnityEngine.Object.DestroyImmediate(created[i]);
            }
            created.Clear();

            SetStaticField(typeof(RecipeMasteryUI), "_instance", prevMasteryUI);
            SetStaticField(typeof(PhoneUIController), "active", prevPhone);
            SetStaticField(typeof(RecipeMasteryManager), "_instance", prevMasteryMgr);
            SetStaticField(typeof(RecipeManager), "_instance", prevRecipeMgr);
            SetStaticField(typeof(SaveManager), "_instance", prevSave);
        }

        private static object GetStaticField(Type type, string name)
        {
            FieldInfo f = type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic);
            return f != null ? f.GetValue(null) : null;
        }

        private static object SetStaticField(Type type, string name, object value)
        {
            FieldInfo f = type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic);
            Assert.NotNull(f, $"No se encontró campo estático {type.Name}.{name}");
            object prev = f.GetValue(null);
            f.SetValue(null, value);
            return prev;
        }

        private RecipeSO MakeDish(string id, string name, int unlockLevel = 1, StationType station = StationType.Cocina,
            RecipeDiscoveryMode mode = RecipeDiscoveryMode.Automatico)
        {
            var r = ScriptableObject.CreateInstance<RecipeSO>();
            r.recipeID = id;
            r.recipeName = name;
            r.sellPrice = 1500;
            r.cookTimeSeconds = 5f;
            r.unlockLevel = unlockLevel;
            r.requiredStation = station;
            r.discoveryMode = mode;
            r.requiredIngredients = new List<IngredientRequirement>();
            created.Add(r);
            return r;
        }

        private RecipeMasteryUI CreateMasteryUI()
        {
            var canvasGO = new GameObject("QaRM_Canvas", typeof(Canvas));
            created.Add(canvasGO);
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var uiGO = new GameObject("QaRM_MasteryUI", typeof(RectTransform));
            uiGO.transform.SetParent(canvasGO.transform, false);
            created.Add(uiGO);
            var ui = uiGO.AddComponent<RecipeMasteryUI>();
            ui.panelRoot = uiGO;

            var listGO = new GameObject("List", typeof(RectTransform));
            listGO.transform.SetParent(uiGO.transform, false);
            ui.listContainer = listGO.transform;

            var starsGO = new GameObject("TotalStars", typeof(RectTransform), typeof(Text));
            starsGO.transform.SetParent(uiGO.transform, false);
            ui.totalStarsText = starsGO.GetComponent<Text>();

            SetStaticField(typeof(RecipeMasteryUI), "_instance", null);
            typeof(RecipeMasteryUI).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)?.Invoke(ui, null);
            return ui;
        }

        private PhoneUIController CreatePhoneUI()
        {
            var phoneGO = new GameObject("QaRM_Phone");
            created.Add(phoneGO);
            var phone = phoneGO.AddComponent<PhoneUIController>();
            SetStaticField(typeof(PhoneUIController), "active", phone);
            phone.EnsureUIBuilt();
            return phone;
        }

        [Test]
        public void RecetasBloqueadas_MuestranNivelOEstacionFaltante_EnMaestriaYRecetario()
        {
            var unlocked = MakeDish("rec_tea", "Té con Limón", 1, StationType.Cocina);
            var lockedLevel = MakeDish("rec_pastel", "Pastel de Choclo", 4, StationType.HornoIndustrial);
            recipeMgr.allRecipes = new List<RecipeSO> { unlocked, lockedLevel };
            recipeMgr.UnlockRecipe(unlocked.recipeID);

            var ui = CreateMasteryUI();
            ui.SwitchTab(RecipeMasteryUI.MasteryTab.PistasDescubrimiento);
            Transform clueCard = ui.listContainer.Find("ClueCard_" + lockedLevel.recipeID);
            Assert.NotNull(clueCard);
            string clueText = clueCard.Find("Clue").GetComponent<Text>().text;
            Assert.IsTrue(clueText.Contains("Nivel 4"), $"Se esperaba Nivel 4 en: {clueText}");
            Assert.IsTrue(clueText.Contains("Horno industrial"), $"Se esperaba Horno industrial en: {clueText}");

            var phone = CreatePhoneUI();
            phone.ShowRecipeBook();
            var content = (Transform)typeof(PhoneUIController)
                .GetField("screenContent", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(phone);
            Transform row = content.Find("RecipeBook_" + lockedLevel.recipeID);
            Assert.NotNull(row);
            Text[] labels = row.GetComponentsInChildren<Text>(true);
            string joined = string.Join(" | ", Array.ConvertAll(labels, t => t.text));
            Assert.IsTrue(joined.Contains("Nivel 4"), $"Falta Nivel 4 en recetario: {joined}");
            Assert.IsTrue(joined.Contains("Horno industrial"), $"Falta Horno industrial en recetario: {joined}");
        }

        [Test]
        public void Estrellas_SubenConPlatosServidos_YNoConPreparacionesSinServir()
        {
            var dish = MakeDish("rec_completo", "Completo Italiano", 1, StationType.Cocina);
            recipeMgr.allRecipes = new List<RecipeSO> { dish };
            recipeMgr.UnlockRecipe(dish.recipeID);

            for (int i = 0; i < 6; i++)
            {
                recipeMgr.RecordProductionBatch(dish.recipeID);
            }
            Assert.AreEqual(0, masteryMgr.GetServings(dish.recipeID));
            Assert.AreEqual(0, masteryMgr.GetStars(dish.recipeID));

            SaveData reloaded = saveMgr.RoundTripFromJson();
            masteryMgr.LoadFromSaveData(reloaded);
            Assert.AreEqual(0, masteryMgr.GetServings(dish.recipeID));
            Assert.AreEqual(0, masteryMgr.GetStars(dish.recipeID));

            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(masteryMgr.RecordSuccessfulServing(dish.recipeID, "tok_" + i));
            }
            Assert.AreEqual(3, masteryMgr.GetServings(dish.recipeID));
            Assert.AreEqual(1, masteryMgr.GetStars(dish.recipeID));
        }

        [Test]
        public void NumerosEnPantalla_CoincidenConLoGuardadoTrasCargar()
        {
            var dish = MakeDish("rec_cazuela", "Cazuela de Vacuno", 1, StationType.Cocina);
            recipeMgr.allRecipes = new List<RecipeSO> { dish };
            recipeMgr.UnlockRecipe(dish.recipeID);

            saveMgr.CurrentSave.recipeMastery.Add(new RecipeMasteryEntry
            {
                recipeID = dish.recipeID,
                successfulServings = 8,
                completedBatches = 10,
                preparationCount = 10
            });
            SaveData reloaded = saveMgr.RoundTripFromJson();
            masteryMgr.LoadFromSaveData(reloaded);

            var ui = CreateMasteryUI();
            ui.RefreshUI();
            Assert.IsTrue(ui.totalStarsText.text.Contains(">2<"), ui.totalStarsText.text);

            Transform card = ui.listContainer.Find("MasteryCard_" + dish.recipeID);
            Assert.NotNull(card);
            string title = card.Find("Title").GetComponent<Text>().text;
            string detail = card.Find("Detail").GetComponent<Text>().text;
            Assert.IsTrue(title.Contains("★★☆☆☆"), title);
            Assert.IsTrue(detail.Contains(">8</color> / 15"), detail);
            Assert.IsTrue(detail.Contains("(10 tandas)"), detail);

            var phone = CreatePhoneUI();
            phone.ShowRecipeBook();
            var content = (Transform)typeof(PhoneUIController)
                .GetField("screenContent", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(phone);
            Transform row = content.Find("RecipeBook_" + dish.recipeID);
            Assert.NotNull(row);
            string rowTexts = string.Join(" | ", Array.ConvertAll(row.GetComponentsInChildren<Text>(true), t => t.text));
            Assert.IsTrue(rowTexts.Contains("★★☆☆☆"), rowTexts);
        }

        [Test]
        public void RecetaDesbloqueadaAlSubirDeNivel_ApareceSinReiniciar()
        {
            LogAssert.ignoreFailingMessages = true;
            var r1 = MakeDish("rec_pan", "Pan Amasado", 1);
            var r2 = MakeDish("rec_humita", "Humita", 2);
            recipeMgr.allRecipes = new List<RecipeSO> { r1, r2 };
            recipeMgr.UnlockRecipe(r1.recipeID);

            var ui = CreateMasteryUI();
            ui.RefreshUI();
            Assert.IsNull(ui.listContainer.Find("MasteryCard_" + r2.recipeID));

            var phone = CreatePhoneUI();
            if (!phone.IsOpenForTests) phone.TogglePhone();
            phone.ShowRecipeBook();

            saveMgr.CurrentSave.level = 2;
            GameEvents.TriggerLevelUp(2);

            Assert.IsTrue(recipeMgr.IsRecipeUnlocked(r2.recipeID));
            Assert.NotNull(ui.listContainer.Find("MasteryCard_" + r2.recipeID), "Debe aparecer en Maestría sin reiniciar.");

            var content = (Transform)typeof(PhoneUIController)
                .GetField("screenContent", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(phone);
            Transform bookRow = content.Find("RecipeBook_" + r2.recipeID);
            Assert.NotNull(bookRow);
            string rowTexts = string.Join(" | ", Array.ConvertAll(bookRow.GetComponentsInChildren<Text>(true), t => t.text));
            Assert.IsTrue(rowTexts.Contains("Aprendida"), $"Debe actualizarse a Aprendida sin reiniciar: {rowTexts}");
        }

        [Test]
        public void TextosMovil_Minimo14PtYAlturasSuficientesSinTruncar()
        {
            LogAssert.ignoreFailingMessages = true;
            var r1 = MakeDish("rec_largo", "Cazuela de Vacuno Tradicional del Valle", 1, StationType.Cocina);
            var r2 = MakeDish("rec_bloq", "Pastel de Choclo en Paila de Greda", 5, StationType.HornoIndustrial);
            recipeMgr.allRecipes = new List<RecipeSO> { r1, r2 };
            recipeMgr.UnlockRecipe(r1.recipeID);

            var ui = CreateMasteryUI();
            ui.RefreshUI();
            foreach (Text t in ui.listContainer.GetComponentsInChildren<Text>(true))
            {
                Assert.GreaterOrEqual(t.fontSize, 14, $"Texto menor a 14pt en Maestría: {t.name}");
            }
            RectTransform masteryCard = ui.listContainer.Find("MasteryCard_" + r1.recipeID) as RectTransform;
            Assert.GreaterOrEqual(masteryCard.sizeDelta.y, 128f);

            ui.SwitchTab(RecipeMasteryUI.MasteryTab.PistasDescubrimiento);
            foreach (Text t in ui.listContainer.GetComponentsInChildren<Text>(true))
            {
                Assert.GreaterOrEqual(t.fontSize, 14, $"Texto menor a 14pt en Pistas: {t.name}");
            }
            RectTransform clueCard = ui.listContainer.Find("ClueCard_" + r2.recipeID) as RectTransform;
            Assert.GreaterOrEqual(clueCard.sizeDelta.y, 112f);

            var phone = CreatePhoneUI();
            phone.ShowRecipeBook();
            var content = (Transform)typeof(PhoneUIController)
                .GetField("screenContent", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(phone);
            foreach (Text t in content.GetComponentsInChildren<Text>(true))
            {
                Assert.GreaterOrEqual(t.fontSize, 14, $"Texto menor a 14pt en Recetario: {t.name}");
            }
            RectTransform bookRow = content.Find("RecipeBook_" + r2.recipeID) as RectTransform;
            Assert.GreaterOrEqual(bookRow.GetComponent<LayoutElement>().preferredHeight, 128f);
        }
    }
}
#endif
