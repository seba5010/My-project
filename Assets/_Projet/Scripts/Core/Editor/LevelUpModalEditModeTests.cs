#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Tests EditMode para VDC-L2-08: celebración de cobro/nivel y LevelUpModalUI.
    /// Verifica el texto "Desbloqueaste: … / En nivel N+1: …", que el modal quede
    /// anclado en la esquina superior derecha (R14, nunca modal central), la higiene
    /// de raycasts de AGENTS §4.6.1 y el blindaje R27 (Image habilitada siempre con sprite).
    /// </summary>
    [Category("VDC_L2_CELEBRATION")]
    public class LevelUpModalEditModeTests
    {
        /// <summary>
        /// Mock polimórfico de SaveManager en memoria según R19 de AGENTS.md.
        /// No escribe ni corrompe el archivo real villadelchef_save.json.
        /// </summary>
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

        private GameObject canvasObject;
        private GameObject modalObject;
        private GameObject saveObject;
        private GameObject economyObject;
        private LevelUpModalUI modal;
        private Text levelText;
        private Text rewardText;
        private Text descriptionText;
        private Button claimButton;
        private MockSaveManager mockSaveManager;
        private EconomyManager economyManager;
        private readonly List<RecipeSO> createdRecipes = new List<RecipeSO>();

        [SetUp]
        public void SetUp()
        {
            SetSingleton(typeof(LevelUpModalUI), "Instance", null);

            canvasObject = new GameObject("L2_08_Canvas", typeof(RectTransform), typeof(Canvas));
            ((RectTransform)canvasObject.transform).sizeDelta = new Vector2(1920f, 1080f);

            saveObject = new GameObject("L2_08_MockSaveManager");
            SetSingleton(typeof(SaveManager), "_instance", null);
            mockSaveManager = saveObject.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = CreateCleanSave();
            SetSingleton(typeof(SaveManager), "_instance", mockSaveManager);

            economyObject = new GameObject("L2_08_EconomyManager");
            SetSingleton(typeof(EconomyManager), "_instance", null);
            economyManager = economyObject.AddComponent<EconomyManager>();
            SetSingleton(typeof(EconomyManager), "_instance", economyManager);

            modalObject = new GameObject("LevelUpModal", typeof(RectTransform), typeof(Image));
            modalObject.transform.SetParent(canvasObject.transform, false);

            levelText = CreateText("LevelNum", modalObject.transform);
            rewardText = CreateText("Reward", modalObject.transform);
            descriptionText = CreateText("Desc", modalObject.transform);

            GameObject buttonGO = new GameObject("ClaimBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            buttonGO.transform.SetParent(modalObject.transform, false);
            claimButton = buttonGO.GetComponent<Button>();
            CreateText("Label", buttonGO.transform);

            modal = modalObject.AddComponent<LevelUpModalUI>();
            modal.panelRoot = modalObject;
            modal.levelNumberText = levelText;
            modal.rewardText = rewardText;
            modal.descriptionText = descriptionText;
            modal.claimButton = claimButton;
            modal.ConfigureLayout();
        }

        [TearDown]
        public void TearDown()
        {
            SetSingleton(typeof(LevelUpModalUI), "Instance", null);
            SetSingleton(typeof(EconomyManager), "_instance", null);
            SetSingleton(typeof(SaveManager), "_instance", null);

            if (modalObject != null) UnityEngine.Object.DestroyImmediate(modalObject);
            if (economyObject != null) UnityEngine.Object.DestroyImmediate(economyObject);
            if (saveObject != null) UnityEngine.Object.DestroyImmediate(saveObject);
            if (canvasObject != null) UnityEngine.Object.DestroyImmediate(canvasObject);

            modalObject = null;
            economyObject = null;
            saveObject = null;
            canvasObject = null;
            modal = null;
            mockSaveManager = null;
            economyManager = null;

            for (int i = 0; i < createdRecipes.Count; i++)
            {
                if (createdRecipes[i] != null) UnityEngine.Object.DestroyImmediate(createdRecipes[i]);
            }
            createdRecipes.Clear();
        }

        [Test]
        public void Describe_ListsCurrentLevelUnlock_AndNextLevelRecipe()
        {
            RecipeSO nowRecipe = CreateRecipe("rec_now", "Empanada de Pino", 3);
            RecipeSO nextRecipe = CreateRecipe("rec_next", "Cazuela de Pollo", 4);
            var known = new HashSet<string> { nowRecipe.recipeID };

            string text = LevelUpModalUI.Describe(3, new[] { nowRecipe, nextRecipe }, id => known.Contains(id));

            StringAssert.Contains("Desbloqueaste: Empanada de Pino", text);
            StringAssert.Contains("En nivel 4: Cazuela de Pollo", text);
        }

        [Test]
        public void Describe_FallsBackToBonusWording_AndSkipsHiddenOrExperimentalRecipes()
        {
            RecipeSO hidden = CreateRecipe("rec_hidden", "Receta Oculta", 2);
            hidden.hiddenInV1 = true;
            RecipeSO experimental = CreateRecipe("rec_exp", "Receta Experimental", 2);
            experimental.discoveryMode = RecipeDiscoveryMode.Experimentacion;

            string text = LevelUpModalUI.Describe(2, new[] { hidden, experimental }, id => true);

            StringAssert.Contains("Desbloqueaste: bonificación de nivel", text);
            StringAssert.Contains("En nivel 3:", text);
            StringAssert.DoesNotContain("Receta Oculta", text);
            StringAssert.DoesNotContain("Receta Experimental", text);
        }

        [Test]
        public void ConfigureLayout_MovesSerializedCenterModal_ToTopRightCorner_AbovePhone()
        {
            RectTransform rect = (RectTransform)modal.panelRoot.transform;
            // Peor caso: así está serializado hoy en 02_Restaurant (centrado, 680x440).
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(680f, 440f);

            modal.ConfigureLayout();

            Assert.AreEqual(Vector2.one, rect.anchorMin, "R14: el modal debe anclarse en la esquina superior derecha.");
            Assert.AreEqual(Vector2.one, rect.anchorMax, "R14: el modal debe anclarse en la esquina superior derecha.");
            Assert.AreEqual(Vector2.one, rect.pivot, "R14: el pivot debe ser (1,1).");
            Assert.AreNotEqual(new Vector2(0.5f, 0.5f), rect.anchorMin, "R14: prohibido el modal central.");
            Assert.LessOrEqual(rect.sizeDelta.x, 440f, "El ancho no debe exceder 440 px.");
            Assert.LessOrEqual(rect.sizeDelta.y, 226f, "El alto no debe exceder 226 px.");

            Canvas canvas = modal.panelRoot.GetComponent<Canvas>();
            Assert.IsNotNull(canvas, "El modal necesita Canvas propio para ordenarse sobre el HUD.");
            Assert.IsTrue(canvas.overrideSorting, "El Canvas debe usar overrideSorting.");
            Assert.Greater(canvas.sortingOrder, 850, "Debe quedar por encima del teléfono (850).");
        }

        [Test]
        public void ConfigureLayout_RaycastHygiene_PanelSurfaceBlocks_TextsDoNot_ButtonDoes()
        {
            Image surface = modal.panelRoot.GetComponent<Image>();
            Assert.IsNotNull(surface);
            Assert.IsTrue(surface.raycastTarget, "La superficie del panel bloquea el toque mientras está visible (§4.6.1).");

            Assert.IsFalse(levelText.raycastTarget, "Los textos del modal no deben interceptar el toque.");
            Assert.IsFalse(rewardText.raycastTarget, "Los textos del modal no deben interceptar el toque.");
            Assert.IsFalse(descriptionText.raycastTarget, "Los textos del modal no deben interceptar el toque.");

            foreach (Text text in modal.GetComponentsInChildren<Text>(true))
            {
                Assert.IsFalse(text.raycastTarget, $"El texto '{text.name}' debe tener raycastTarget = false.");
            }

            Assert.IsNotNull(claimButton.targetGraphic, "El botón de cierre debe tener targetGraphic.");
            Assert.IsTrue(claimButton.targetGraphic.raycastTarget, "El botón de cierre sí debe recibir el toque.");
        }

        [Test]
        public void ConfigureLayout_R27_EveryEnabledImageHasSprite()
        {
            foreach (Image image in modal.GetComponentsInChildren<Image>(true))
            {
                Assert.IsTrue(image.sprite != null || !image.enabled,
                    $"R27: '{image.name}' no puede quedar como Image habilitada sin sprite (placeholder blanco).");
            }
        }

        [Test]
        public void HandleLevelUp_ShowsTopRightPanel_CreditsBonus_AndCloseHides()
        {
            int coinsBefore = economyManager.Coins;

            modal.HandleLevelUp(3);

            Assert.IsTrue(modal.panelRoot.activeSelf, "El panel debe mostrarse al subir de nivel.");
            Assert.AreEqual("¡NIVEL 3!", levelText.text);
            StringAssert.Contains("bonificación", rewardText.text);
            Assert.AreEqual(coinsBefore + 15000, economyManager.Coins, "El bono de nivel es 5000 monedas por nivel.");
            Assert.AreEqual(economyManager.Coins, mockSaveManager.CurrentSave.coins,
                "El bono debe persistirse en el save (mock), no en el archivo real.");

            modal.ApplyPendingDescription();
            StringAssert.Contains("Desbloqueaste:", descriptionText.text);
            StringAssert.Contains("En nivel 4:", descriptionText.text);

            modal.Close();
            Assert.IsFalse(modal.panelRoot.activeSelf, "Cerrar debe ocultar el panel.");
        }

        private Text CreateText(string name, Transform parent)
        {
            GameObject go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            return go.GetComponent<Text>();
        }

        private RecipeSO CreateRecipe(string id, string name, int unlockLevel)
        {
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = id;
            recipe.recipeName = name;
            recipe.unlockLevel = unlockLevel;
            recipe.discoveryMode = RecipeDiscoveryMode.Automatico;
            createdRecipes.Add(recipe);
            return recipe;
        }

        private static SaveData CreateCleanSave()
        {
            return new SaveData
            {
                level = 1,
                quests = new List<QuestSaveData>(),
                merchantRelationships = new Dictionary<string, int>(),
                merchantStoryChapters = new Dictionary<string, int>()
            };
        }

        private static void SetSingleton(Type type, string memberName, object value)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            var field = type.GetField(memberName, flags);
            if (field != null)
            {
                field.SetValue(null, value);
                return;
            }

            var prop = type.GetProperty(memberName, flags);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }

            var backingField = type.GetField($"<{memberName}>k__BackingField", flags);
            if (backingField != null)
            {
                backingField.SetValue(null, value);
                return;
            }

            Assert.Fail($"SetSingleton: no se encontró campo ni propiedad escribible '{memberName}' en {type.Name}.");
        }
    }
}
#endif
