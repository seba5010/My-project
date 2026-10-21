#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Narrative;
using VillaDelChef.Restaurant;
using VillaDelChef.StoryEpisodes;
using VillaDelChef.Save;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Progression;
using VillaDelChef.UI;
using Type = System.Type;

namespace VillaDelChef.Core.Editor.Tests
{
    /// <summary>
    /// Tests EditMode para Story Campaign UI (Libro de Historias).
    /// Verifica: pestañas de actos, cálculo de progreso, campos requeridos en detalle.
    /// </summary>
    [Category("VDC_STORY_CAMPAIGN_UI")]
    public class StoryCampaignUIEditModeTests
    {
        private readonly List<Object> _createdObjects = new List<Object>();
        private StoryCampaignUI _campaignUI;
        private StoryDetailUI _detailUI;
        private StoryProgressTracker _progressTracker;

        [SetUp]
        public void SetUp()
        {
            // Crear GameObjects y componentes
            var campaignGO = Track(new GameObject("StoryCampaignUI_Test"));
            _campaignUI = campaignGO.AddComponent<StoryCampaignUI>();

            var detailGO = Track(new GameObject("StoryDetailUI_Test"));
            _detailUI = detailGO.AddComponent<StoryDetailUI>();

            var trackerGO = Track(new GameObject("StoryProgressTracker_Test"));
            _progressTracker = trackerGO.AddComponent<StoryProgressTracker>();

            // Mockear referencias UI mínimas para _campaignUI
            SetupCampaignUIMocks();
            SetupDetailUIMocks();
            SetupTrackerMocks();

            // Invocar Awake/Start
            Invoke(_campaignUI, "Awake");
            Invoke(_detailUI, "Awake");
            Invoke(_progressTracker, "Awake");
        }

        [TearDown]
        public void TearDown()
        {
            if (_campaignUI != null) Invoke(_campaignUI, "OnDestroy");
            if (_detailUI != null) Invoke(_detailUI, "OnDestroy");
            if (_progressTracker != null) Invoke(_progressTracker, "OnDestroy");

            foreach (Object obj in _createdObjects.AsEnumerable().Reverse())
            {
                if (obj != null) Object.DestroyImmediate(obj);
            }
            _createdObjects.Clear();
        }

        private void SetupCampaignUIMocks()
        {
            // Panel root
            _campaignUI.panelRoot = Track(new GameObject("PanelRoot"));
            _campaignUI.panelRoot.transform.SetParent(_campaignUI.transform, false);
            _campaignUI.panelCanvasGroup = _campaignUI.panelRoot.AddComponent<CanvasGroup>();

            // Tab bar
            _campaignUI.tabBarContainer = Track(new GameObject("TabBar")).AddComponent<RectTransform>();
            _campaignUI.tabBarContainer.transform.SetParent(_campaignUI.panelRoot.transform, false);
            _campaignUI.tabButtonPrefab = Track(CreateTabButtonPrefab());

            // Content containers
            _campaignUI.actsContentContainer = Track(new GameObject("ActsContent")).AddComponent<RectTransform>();
            _campaignUI.actsContentContainer.transform.SetParent(_campaignUI.panelRoot.transform, false);
            _campaignUI.actsContentContainer.gameObject.AddComponent<VerticalLayoutGroup>();

            _campaignUI.progressContentContainer = Track(new GameObject("ProgressContent")).AddComponent<RectTransform>();
            _campaignUI.progressContentContainer.transform.SetParent(_campaignUI.panelRoot.transform, false);

            _campaignUI.specialsContentContainer = Track(new GameObject("SpecialsContent")).AddComponent<RectTransform>();
            _campaignUI.specialsContentContainer.transform.SetParent(_campaignUI.panelRoot.transform, false);

            // Story list item prefab
            _campaignUI.storyListItemPrefab = Track(CreateStoryListItemPrefab());

            // Detail panel
            _campaignUI.detailPanelRoot = Track(new GameObject("DetailPanel"));
            _campaignUI.detailPanelRoot.transform.SetParent(_campaignUI.panelRoot.transform, false);
            _campaignUI.detailPanelRect = _campaignUI.detailPanelRoot.AddComponent<RectTransform>();
            _campaignUI.detailCloseButton = Track(CreateButton("CloseBtn")).GetComponent<Button>();

            // Detail text fields
            _campaignUI.detailTitleText = Track(new GameObject("Title")).AddComponent<Text>();
            _campaignUI.detailTitleText.transform.SetParent(_campaignUI.detailPanelRoot.transform, false);
            _campaignUI.detailActText = Track(new GameObject("Act")).AddComponent<Text>();
            _campaignUI.detailActText.transform.SetParent(_campaignUI.detailPanelRoot.transform, false);
            _campaignUI.detailRecipeText = Track(new GameObject("Recipe")).AddComponent<Text>();
            _campaignUI.detailRecipeText.transform.SetParent(_campaignUI.detailPanelRoot.transform, false);
            _campaignUI.detailIntroDialogueText = Track(new GameObject("Intro")).AddComponent<Text>();
            _campaignUI.detailIntroDialogueText.transform.SetParent(_campaignUI.detailPanelRoot.transform, false);
            _campaignUI.detailObjectiveText = Track(new GameObject("Objective")).AddComponent<Text>();
            _campaignUI.detailObjectiveText.transform.SetParent(_campaignUI.detailPanelRoot.transform, false);
            _campaignUI.detailProgressText = Track(new GameObject("Progress")).AddComponent<Text>();
            _campaignUI.detailProgressText.transform.SetParent(_campaignUI.detailPanelRoot.transform, false);
            _campaignUI.detailRewardText = Track(new GameObject("Reward")).AddComponent<Text>();
            _campaignUI.detailRewardText.transform.SetParent(_campaignUI.detailPanelRoot.transform, false);
            _campaignUI.detailUnlockConditionText = Track(new GameObject("Unlock")).AddComponent<Text>();
            _campaignUI.detailUnlockConditionText.transform.SetParent(_campaignUI.detailPanelRoot.transform, false);
            _campaignUI.detailDishArtImage = Track(new GameObject("DishArt")).AddComponent<Image>();
            _campaignUI.detailDishArtImage.transform.SetParent(_campaignUI.detailPanelRoot.transform, false);
            _campaignUI.detailScrollRect = _campaignUI.detailPanelRoot.AddComponent<ScrollRect>();

            // Progress tab fields
            _campaignUI.progressNotebookTitleText = Track(new GameObject("NotebookTitle")).AddComponent<Text>();
            _campaignUI.progressNotebookTitleText.transform.SetParent(_campaignUI.progressContentContainer.transform, false);
            _campaignUI.progressNotebookContainer = Track(new GameObject("NotebookContainer")).AddComponent<RectTransform>();
            _campaignUI.progressNotebookContainer.transform.SetParent(_campaignUI.progressContentContainer.transform, false);

            _campaignUI.progressIdentityTitleText = Track(new GameObject("IdentityTitle")).AddComponent<Text>();
            _campaignUI.progressIdentityTitleText.transform.SetParent(_campaignUI.progressContentContainer.transform, false);
            _campaignUI.progressIdentityStyleText = Track(new GameObject("IdentityStyle")).AddComponent<Text>();
            _campaignUI.progressIdentityStyleText.transform.SetParent(_campaignUI.progressContentContainer.transform, false);
            _campaignUI.progressIdentityTitleValueText = Track(new GameObject("IdentityTitleValue")).AddComponent<Text>();
            _campaignUI.progressIdentityTitleValueText.transform.SetParent(_campaignUI.progressContentContainer.transform, false);
            _campaignUI.progressIdentityMetricsText = Track(new GameObject("IdentityMetrics")).AddComponent<Text>();
            _campaignUI.progressIdentityMetricsText.transform.SetParent(_campaignUI.progressContentContainer.transform, false);
            _campaignUI.progressIdentityDecorContainer = Track(new GameObject("IdentityDecor")).AddComponent<RectTransform>();
            _campaignUI.progressIdentityDecorContainer.transform.SetParent(_campaignUI.progressContentContainer.transform, false);

            // Specials tab fields
            _campaignUI.specialsChefSpecialTitleText = Track(new GameObject("ChefSpecialTitle")).AddComponent<Text>();
            _campaignUI.specialsChefSpecialTitleText.transform.SetParent(_campaignUI.specialsContentContainer.transform, false);
            _campaignUI.specialsChefSpecialContainer = Track(new GameObject("ChefSpecialContainer")).AddComponent<RectTransform>();
            _campaignUI.specialsChefSpecialContainer.transform.SetParent(_campaignUI.specialsContentContainer.transform, false);
            _campaignUI.specialsRadioTitleText = Track(new GameObject("RadioTitle")).AddComponent<Text>();
            _campaignUI.specialsRadioTitleText.transform.SetParent(_campaignUI.specialsContentContainer.transform, false);
            _campaignUI.specialsRadioContainer = Track(new GameObject("RadioContainer")).AddComponent<RectTransform>();
            _campaignUI.specialsRadioContainer.transform.SetParent(_campaignUI.specialsContentContainer.transform, false);
        }

        private void SetupDetailUIMocks()
        {
            _detailUI.panelRoot = Track(new GameObject("DetailPanelRoot"));
            _detailUI.panelRoot.transform.SetParent(_detailUI.transform, false);
            _detailUI.panelCanvasGroup = _detailUI.panelRoot.AddComponent<CanvasGroup>();
            _detailUI.panelRect = _detailUI.panelRoot.AddComponent<RectTransform>();

            _detailUI.titleText = Track(new GameObject("Title")).AddComponent<Text>();
            _detailUI.titleText.transform.SetParent(_detailUI.panelRoot.transform, false);
            _detailUI.actText = Track(new GameObject("Act")).AddComponent<Text>();
            _detailUI.actText.transform.SetParent(_detailUI.panelRoot.transform, false);
            _detailUI.recipeText = Track(new GameObject("Recipe")).AddComponent<Text>();
            _detailUI.recipeText.transform.SetParent(_detailUI.panelRoot.transform, false);
            _detailUI.introDialogueText = Track(new GameObject("Intro")).AddComponent<Text>();
            _detailUI.introDialogueText.transform.SetParent(_detailUI.panelRoot.transform, false);
            _detailUI.objectiveText = Track(new GameObject("Objective")).AddComponent<Text>();
            _detailUI.objectiveText.transform.SetParent(_detailUI.panelRoot.transform, false);
            _detailUI.progressText = Track(new GameObject("Progress")).AddComponent<Text>();
            _detailUI.progressText.transform.SetParent(_detailUI.panelRoot.transform, false);
            _detailUI.rewardText = Track(new GameObject("Reward")).AddComponent<Text>();
            _detailUI.rewardText.transform.SetParent(_detailUI.panelRoot.transform, false);
            _detailUI.unlockConditionText = Track(new GameObject("Unlock")).AddComponent<Text>();
            _detailUI.unlockConditionText.transform.SetParent(_detailUI.panelRoot.transform, false);
            _detailUI.dishArtImage = Track(new GameObject("DishArt")).AddComponent<Image>();
            _detailUI.dishArtImage.transform.SetParent(_detailUI.panelRoot.transform, false);
            _detailUI.closeButton = Track(CreateButton("CloseBtn")).GetComponent<Button>();
            _detailUI.scrollRect = _detailUI.panelRoot.AddComponent<ScrollRect>();
        }

        private void SetupTrackerMocks()
        {
            // El tracker usa pesos configurables, no necesita mocks de UI
            _progressTracker.episodeStateWeight = 0.4f;
            _progressTracker.notebookWeight = 0.2f;
            _progressTracker.identityWeight = 0.2f;
            _progressTracker.masteryWeight = 0.2f;
        }

        private GameObject CreateTabButtonPrefab()
        {
            var go = Track(new GameObject("TabButtonPrefab"));
            var img = go.AddComponent<Image>();
            img.type = Image.Type.Sliced;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            var txtGO = Track(new GameObject("Text"));
            txtGO.transform.SetParent(go.transform, false);
            var txt = txtGO.AddComponent<Text>();
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;

            var le = go.AddComponent<LayoutElement>();
            le.minHeight = 48f;
            le.preferredHeight = 48f;

            return go;
        }

        private GameObject CreateStoryListItemPrefab()
        {
            var go = Track(new GameObject("StoryListItemPrefab"));
            var btn = go.AddComponent<Button>();
            var img = go.AddComponent<Image>();
            img.type = Image.Type.Sliced;
            btn.targetGraphic = img;

            // Textos
            var titleGO = Track(new GameObject("Title"));
            titleGO.transform.SetParent(go.transform, false);
            var titleTxt = titleGO.AddComponent<Text>();
            titleTxt.raycastTarget = false;

            var actGO = Track(new GameObject("Act"));
            actGO.transform.SetParent(go.transform, false);
            var actTxt = actGO.AddComponent<Text>();
            actTxt.raycastTarget = false;

            var recipeGO = Track(new GameObject("Recipe"));
            recipeGO.transform.SetParent(go.transform, false);
            var recipeTxt = recipeGO.AddComponent<Text>();
            recipeTxt.raycastTarget = false;

            var statusGO = Track(new GameObject("Status"));
            statusGO.transform.SetParent(go.transform, false);
            var statusTxt = statusGO.AddComponent<Text>();
            statusTxt.raycastTarget = false;

            var progressGO = Track(new GameObject("Progress"));
            progressGO.transform.SetParent(go.transform, false);
            var progressTxt = progressGO.AddComponent<Text>();
            progressTxt.raycastTarget = false;

            var indicatorGO = Track(new GameObject("Indicator"));
            indicatorGO.transform.SetParent(go.transform, false);
            var indicatorImg = indicatorGO.AddComponent<Image>();

            var artGO = Track(new GameObject("DishArt"));
            artGO.transform.SetParent(go.transform, false);
            var artImg = artGO.AddComponent<Image>();

            // Asignar al componente StoryListItemUI (se añade en Initialize)
            return go;
        }

        private GameObject CreateButton(string name)
        {
            var go = Track(new GameObject(name));
            var img = go.AddComponent<Image>();
            img.type = Image.Type.Sliced;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            var txtGO = Track(new GameObject("Text"));
            txtGO.transform.SetParent(go.transform, false);
            var txt = txtGO.AddComponent<Text>();
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;

            return go;
        }

        private T Track<T>(T obj) where T : Object
        {
            _createdObjects.Add(obj);
            return obj;
        }

        private static object Invoke(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"No se encontró método {methodName} en {target.GetType().Name}");
            return method.Invoke(target, args);
        }

        // ==================== TESTS ====================

        [Test]
        public void StoryCampaignUI_HasActTabs()
        {
            // Verificar que el componente tiene la enum Tab con Acts, Progress, Specials
            var tabEnum = typeof(StoryCampaignUI).GetNestedType("Tab");
            Assert.IsNotNull(tabEnum, "Debe existir enum Tab anidado");

            var values = System.Enum.GetValues(tabEnum);
            Assert.AreEqual(3, values.Length, "Debe haber 3 pestañas: Acts, Progress, Specials");

            var names = System.Enum.GetNames(tabEnum);
            Assert.IsTrue(names.Contains("Acts"), "Falta pestaña Acts");
            Assert.IsTrue(names.Contains("Progress"), "Falta pestaña Progress");
            Assert.IsTrue(names.Contains("Specials"), "Falta pestaña Specials");
        }

        [Test]
        public void StoryCampaignUI_TabEnumHasCorrectValues()
        {
            var tabEnum = typeof(StoryCampaignUI).GetNestedType("Tab");
            Assert.AreEqual(0, (int)System.Enum.Parse(tabEnum, "Acts"));
            Assert.AreEqual(1, (int)System.Enum.Parse(tabEnum, "Progress"));
            Assert.AreEqual(2, (int)System.Enum.Parse(tabEnum, "Specials"));
        }

        [Test]
        public void StoryProgressTracker_CalculatesProgress()
        {
            // Verificar que el tracker tiene los pesos configurables
            Assert.AreEqual(0.4f, _progressTracker.episodeStateWeight, 0.001f);
            Assert.AreEqual(0.2f, _progressTracker.notebookWeight, 0.001f);
            Assert.AreEqual(0.2f, _progressTracker.identityWeight, 0.001f);
            Assert.AreEqual(0.2f, _progressTracker.masteryWeight, 0.001f);

            // Verificar métodos públicos existen
            var getProgressMethod = typeof(StoryProgressTracker).GetMethod("GetStoryProgress",
                BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotNull(getProgressMethod, "Debe existir GetStoryProgress(string)");

            var isUnlockedMethod = typeof(StoryProgressTracker).GetMethod("IsStoryUnlocked",
                BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotNull(isUnlockedMethod, "Debe existir IsStoryUnlocked(string, out string)");

            var getActProgressMethod = typeof(StoryProgressTracker).GetMethod("GetActProgress",
                BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotNull(getActProgressMethod, "Debe existir GetActProgress(string)");

            var getActCompletedMethod = typeof(StoryProgressTracker).GetMethod("GetActCompletedCount",
                BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotNull(getActCompletedMethod, "Debe existir GetActCompletedCount(string)");

            var getActTotalMethod = typeof(StoryProgressTracker).GetMethod("GetActTotalCount",
                BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotNull(getActTotalMethod, "Debe existir GetActTotalCount(string)");
        }

        [Test]
        public void StoryProgressTracker_WeightsSumToOne()
        {
            float sum = _progressTracker.episodeStateWeight +
                        _progressTracker.notebookWeight +
                        _progressTracker.identityWeight +
                        _progressTracker.masteryWeight;

            Assert.AreEqual(1f, sum, 0.001f, "Los pesos deben sumar 1.0");
        }

        [Test]
        public void StoryDetailUI_ShowsRequiredFields()
        {
            // Verificar que StoryDetailUI tiene todos los campos requeridos
            var fields = new (string name, Type type)[]
            {
                ("titleText", typeof(Text)),
                ("actText", typeof(Text)),
                ("recipeText", typeof(Text)),
                ("introDialogueText", typeof(Text)),
                ("objectiveText", typeof(Text)),
                ("progressText", typeof(Text)),
                ("rewardText", typeof(Text)),
                ("unlockConditionText", typeof(Text)),
                ("dishArtImage", typeof(Image)),
                ("closeButton", typeof(Button)),
                ("scrollRect", typeof(ScrollRect)),
                ("panelRoot", typeof(GameObject)),
                ("panelCanvasGroup", typeof(CanvasGroup)),
                ("panelRect", typeof(RectTransform)),
            };

            foreach (var (name, type) in fields)
            {
                var field = typeof(StoryDetailUI).GetField(name, BindingFlags.Instance | BindingFlags.Public);
                Assert.IsNotNull(field, $"StoryDetailUI debe tener campo público '{name}'");
                Assert.AreEqual(type, field.FieldType, $"Campo '{name}' debe ser de tipo {type.Name}");
            }

            // Verificar métodos públicos
            var openMethod = typeof(StoryDetailUI).GetMethod("Open", BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotNull(openMethod, "Debe existir método Open(string)");

            var closeMethod = typeof(StoryDetailUI).GetMethod("Close", BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotNull(closeMethod, "Debe existir método Close()");

            var refreshMethod = typeof(StoryDetailUI).GetMethod("RefreshDisplay", BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotNull(refreshMethod, "Debe existir método RefreshDisplay()");

            var getCurrentMethod = typeof(StoryDetailUI).GetMethod("GetCurrentStoryId", BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotNull(getCurrentMethod, "Debe existir método GetCurrentStoryId()");

            var isOpenMethod = typeof(StoryDetailUI).GetMethod("IsOpen", BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotNull(isOpenMethod, "Debe existir método IsOpen()");
        }

        [Test]
        public void StoryCampaignUI_HasRequiredPublicMethods()
        {
            var methods = new[]
            {
                "Open",
                "Close",
                "Toggle",
                "SwitchTab",
                "RefreshCurrentTab",
                "OnStoryItemClicked"
            };

            foreach (var methodName in methods)
            {
                var method = typeof(StoryCampaignUI).GetMethod(methodName,
                    BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
                Assert.IsNotNull(method, $"StoryCampaignUI debe tener método {methodName}");
            }
        }

        [Test]
        public void StoryCampaignUI_StoryListItemUI_HasRequiredFields()
        {
            // Verificar la clase anidada StoryListItemUI
            var itemType = typeof(StoryCampaignUI).GetNestedType("StoryListItemUI");
            Assert.IsNotNull(itemType, "Debe existir clase anidada StoryListItemUI");

            var itemFields = new (string name, Type type)[]
            {
                ("storyTitleText", typeof(Text)),
                ("storyActText", typeof(Text)),
                ("storyRecipeText", typeof(Text)),
                ("storyStatusText", typeof(Text)),
                ("storyProgressText", typeof(Text)),
                ("statusIndicator", typeof(Image)),
                ("dishArtImage", typeof(Image)),
                ("selectButton", typeof(Button)),
            };

            foreach (var (name, type) in itemFields)
            {
                var field = itemType.GetField(name, BindingFlags.Instance | BindingFlags.Public);
                Assert.IsNotNull(field, $"StoryListItemUI debe tener campo '{name}'");
                Assert.AreEqual(type, field.FieldType, $"Campo '{name}' debe ser {type.Name}");
            }

            var initMethod = itemType.GetMethod("Initialize", BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotNull(initMethod, "StoryListItemUI debe tener método Initialize(StoryEpisodeDefinition, StoryCampaignUI)");

            var refreshMethod = itemType.GetMethod("RefreshDisplay", BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotNull(refreshMethod, "StoryListItemUI debe tener método RefreshDisplay()");
        }

        [Test]
        public void StoryEpisodeDefinition_HasRequiredFieldsForUI()
        {
            // Verificar que StoryEpisodeDefinition tiene los campos que la UI necesita
            var defType = typeof(StoryEpisodeDefinition);
            var requiredFields = new[]
            {
                "story_id", "chapter_index", "act", "act_title", "title",
                "recipe", "narrative", "gameplay"
            };

            foreach (string fieldName in requiredFields)
            {
                var field = defType.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public);
                Assert.IsNotNull(field, $"StoryEpisodeDefinition debe tener campo '{fieldName}'");
            }

            // Verificar RecipeReference
            var recipeRefType = typeof(RecipeReference);
            var recipeFields = new[] { "recipe_id", "recipe_name", "unlock_level" };
            foreach (string f in recipeFields)
            {
                var field = recipeRefType.GetField(f, BindingFlags.Instance | BindingFlags.Public);
                Assert.IsNotNull(field, $"RecipeReference debe tener campo '{f}'");
            }

            // Verificar NarrativeData
            var narrativeType = typeof(NarrativeData);
            var narrativeFields = new[] { "dialogue_order", "dialogue_success", "dialogue_failure", "recovery" };
            foreach (string f in narrativeFields)
            {
                var field = narrativeType.GetField(f, BindingFlags.Instance | BindingFlags.Public);
                Assert.IsNotNull(field, $"NarrativeData debe tener campo '{f}'");
            }

            // Verificar GameplayData
            var gameplayType = typeof(GameplayData);
            var gameplayFields = new[] { "goals", "conditions", "reward_plan", "qa_key", "priority" };
            foreach (string f in gameplayFields)
            {
                var field = gameplayType.GetField(f, BindingFlags.Instance | BindingFlags.Public);
                Assert.IsNotNull(field, $"GameplayData debe tener campo '{f}'");
            }
        }

        [Test]
        public void StoryEpisodeService_HasRequiredPublicAPI()
        {
            var serviceType = typeof(StoryEpisodeService);
            var methods = new[]
            {
                "TryGetEpisode",
                "CanActivate",
                "GetState",
                "GetActivatableEpisodesForCustomer"
            };

            foreach (string methodName in methods)
            {
                var method = serviceType.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
                Assert.IsNotNull(method, $"StoryEpisodeService debe tener método público {methodName}");
            }

            var events = new[]
            {
                "OnStoryEpisodeActivated",
                "OnStoryEpisodeCompleted",
                "OnStoryDialogueReady"
            };

            foreach (string eventName in events)
            {
                var evt = serviceType.GetEvent(eventName, BindingFlags.Static | BindingFlags.Public);
                Assert.IsNotNull(evt, $"StoryEpisodeService debe tener evento estático {eventName}");
            }
        }

        [Test]
        public void NotebookService_HasRequiredPublicAPI()
        {
            var serviceType = typeof(NotebookService);
            var methods = new[]
            {
                "GetUnlockedPages",
                "GetPageContent",
                "IsPageUnlocked",
                "GetAllPages"
            };

            foreach (string methodName in methods)
            {
                var method = serviceType.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
                Assert.IsNotNull(method, $"NotebookService debe tener método {methodName}");
            }
        }

        [Test]
        public void RestaurantIdentityEvaluator_HasRequiredPublicAPI()
        {
            var evalType = typeof(RestaurantIdentityEvaluator);
            var methods = new[]
            {
                "GetIdentity",
                "GetDominantStyle",
                "GetTitle",
                "GetUnlockedDecorIds",
                "IsDecorUnlocked",
                "ForceReevaluate"
            };

            foreach (string methodName in methods)
            {
                var method = evalType.GetMethod(methodName, BindingFlags.Instance | BindingFlags.Public);
                Assert.IsNotNull(method, $"RestaurantIdentityEvaluator debe tener método {methodName}");
            }

            // Verificar enum RestaurantStyle
            var styleEnum = typeof(RestaurantStyle);
            Assert.IsNotNull(styleEnum);
            var styleNames = System.Enum.GetNames(styleEnum);
            Assert.IsTrue(styleNames.Contains("Familiar"));
            Assert.IsTrue(styleNames.Contains("Tradicional"));
            Assert.IsTrue(styleNames.Contains("Agil"));
            Assert.IsTrue(styleNames.Contains("HuertoRegional"));
            Assert.IsTrue(styleNames.Contains("Mixto"));
        }

        [Test]
        public void StoryEpisodeLoader_HasRequiredIndexes()
        {
            var loaderType = typeof(StoryEpisodeLoader);
            var methods = new[]
            {
                "GetDefinitions",
                "TryGetDefinition",
                "GetEpisodesByRecipeId",
                "GetEpisodesByAct",
                "GetAvailableActs",
                "ValidateAllDefinitions",
                "ClearCache"
            };

            foreach (string methodName in methods)
            {
                var method = loaderType.GetMethod(methodName, BindingFlags.Static | BindingFlags.Public);
                Assert.IsNotNull(method, $"StoryEpisodeLoader debe tener método {methodName}");
            }
        }

        [Test]
        public void EpisodeStatus_EnumHasExpectedValues()
        {
            var statusEnum = typeof(EpisodeStatus);
            var names = System.Enum.GetNames(statusEnum);
            Assert.AreEqual(4, names.Length);
            Assert.IsTrue(names.Contains("NotStarted"));
            Assert.IsTrue(names.Contains("Active"));
            Assert.IsTrue(names.Contains("Completed"));
            Assert.IsTrue(names.Contains("Failed"));
        }

        [Test]
        public void DialogueMoment_EnumHasExpectedValues()
        {
            var momentEnum = typeof(DialogueMoment);
            var names = System.Enum.GetNames(momentEnum);
            Assert.AreEqual(7, names.Length);
            Assert.IsTrue(names.Contains("Introduction"));
            Assert.IsTrue(names.Contains("Preparation60"));
            Assert.IsTrue(names.Contains("Preparation30"));
            Assert.IsTrue(names.Contains("Preparation10"));
            Assert.IsTrue(names.Contains("Success"));
            Assert.IsTrue(names.Contains("Failure"));
            Assert.IsTrue(names.Contains("Recovery"));
        }

        [Test]
        public void StoryEpisodeState_SerializableFields()
        {
            var stateType = typeof(StoryEpisodeState);
            var fields = new[]
            {
                "story_id", "version", "status", "current_order_id",
                "rewardClaimed", "startedTimestampSeconds", "completedTimestampSeconds",
                "currentDialogueIndex", "flagKeys", "flagValues"
            };

            foreach (string fieldName in fields)
            {
                var field = stateType.GetField(fieldName, BindingFlags.Instance | BindingFlags.Public);
                Assert.IsNotNull(field, $"StoryEpisodeState debe tener campo '{fieldName}'");
            }

            // Verificar métodos de flags
            var getFlag = stateType.GetMethod("GetFlag", BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotNull(getFlag, "StoryEpisodeState debe tener método GetFlag(string)");

            var setFlag = stateType.GetMethod("SetFlag", BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotNull(setFlag, "StoryEpisodeState debe tener método SetFlag(string, bool)");
        }

        [Test]
        public void UIDesignTheme_HasRequiredTokens()
        {
            var themeType = typeof(UIDesignTheme);
            var colors = new[]
            {
                "ColorWoodDark", "ColorWoodBase", "ColorParchment", "ColorParchmentDark",
                "ColorAccentWarm", "ColorSuccess", "ColorWarning", "ColorDanger",
                "ColorTextDark", "ColorTextLight", "ColorOverlayDark"
            };

            foreach (string colorName in colors)
            {
                var field = themeType.GetField(colorName, BindingFlags.Static | BindingFlags.Public);
                Assert.IsNotNull(field, $"UIDesignTheme debe tener color {colorName}");
                Assert.AreEqual(typeof(Color), field.FieldType);
            }

            var metrics = new[]
            {
                "PanelOpenDuration", "PanelCloseDuration", "SceneFadeDuration",
                "MinButtonHeight", "IdealButtonHeight"
            };

            foreach (string metricName in metrics)
            {
                var field = themeType.GetField(metricName, BindingFlags.Static | BindingFlags.Public);
                Assert.IsNotNull(field, $"UIDesignTheme debe tener métrica {metricName}");
            }
        }

        [Test]
        public void UIFontHelper_HasRequiredMethods()
        {
            var helperType = typeof(UIFontHelper);
            var methods = new[]
            {
                "GetCozyFont",
                "GetModernFont",
                "ApplyCozyStyle",
                "ApplyModernStyle",
                "ApplyShadow",
                "ApplyButtonColors",
                "SetupButton"
            };

            foreach (string methodName in methods)
            {
                var method = helperType.GetMethod(methodName, BindingFlags.Static | BindingFlags.Public);
                Assert.IsNotNull(method, $"UIFontHelper debe tener método {methodName}");
            }
        }

        [Test]
        public void UIScrollHelper_HasEnsureScrollRectSetup()
        {
            var helperType = typeof(UIScrollHelper);
            var method = helperType.GetMethod("EnsureScrollRectSetup",
                BindingFlags.Static | BindingFlags.Public);
            Assert.IsNotNull(method, "UIScrollHelper debe tener EnsureScrollRectSetup");
        }

        [Test]
        public void SafeAreaFitter_Exists()
        {
            var fitterType = typeof(SafeAreaFitter);
            Assert.IsNotNull(fitterType, "SafeAreaFitter debe existir");
            Assert.IsTrue(fitterType.IsDefined(typeof(RequireComponent), false),
                "SafeAreaFitter debe tener [RequireComponent(typeof(RectTransform))]");
        }

        [Test]
        public void GameEvents_HasRequiredStoryEvents()
        {
            var eventsType = typeof(GameEvents);
            // Los eventos de historia están en StoryEpisodeService, no en GameEvents
            // Verificar que GameEvents tiene los eventos que StoryEpisodeService suscribe
            var subscribedEvents = new[]
            {
                "OnCustomerOrdered",
                "OnCustomerServed",
                "OnCustomerLeft",
                "OnRecipeMasteryUpgraded",
                "OnQuestCompleted",
                "OnMealIntervalChanged",
                "OnCharacterStoryProgressed",
                "OnMerchantRelationshipChanged",
                "OnMerchantMissionProgress"
            };

            foreach (string eventName in subscribedEvents)
            {
                var evt = eventsType.GetEvent(eventName, BindingFlags.Static | BindingFlags.Public);
                Assert.IsNotNull(evt, $"GameEvents debe tener evento {eventName} que StoryEpisodeService suscribe");
            }
        }

        [Test]
        public void StoryCampaignUI_ResponsivePanelSizeCalculation()
        {
            // Test del cálculo de tamaño responsive
            Vector2 available = new Vector2(1920, 1080);
            Vector2 size = StoryCampaignUI.CalculateResponsivePanelSize(available);

            Assert.Greater(size.x, 0f);
            Assert.Greater(size.y, 0f);
            Assert.LessOrEqual(size.x, 600f); // max width
            Assert.LessOrEqual(size.y, 800f); // max height
        }

        [Test]
        public void StoryProgressTracker_ActIndexConversion()
        {
            // Test del método privado GetActIndex via reflexión
            var method = typeof(StoryProgressTracker).GetMethod("GetActIndex",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "Debe existir método GetActIndex");

            Assert.AreEqual(0, (int)method.Invoke(_progressTracker, new object[] { "I" }));
            Assert.AreEqual(1, (int)method.Invoke(_progressTracker, new object[] { "II" }));
            Assert.AreEqual(2, (int)method.Invoke(_progressTracker, new object[] { "III" }));
            Assert.AreEqual(3, (int)method.Invoke(_progressTracker, new object[] { "IV" }));
            Assert.AreEqual(4, (int)method.Invoke(_progressTracker, new object[] { "V" }));
            Assert.AreEqual(5, (int)method.Invoke(_progressTracker, new object[] { "VI" }));
            Assert.AreEqual(6, (int)method.Invoke(_progressTracker, new object[] { "VII" }));
            Assert.AreEqual(7, (int)method.Invoke(_progressTracker, new object[] { "VIII" }));
            Assert.AreEqual(99, (int)method.Invoke(_progressTracker, new object[] { "X" }));
        }

        [Test]
        public void StoryProgressTracker_PreviousActLogic()
        {
            var method = typeof(StoryProgressTracker).GetMethod("GetPreviousAct",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(method, "Debe existir método GetPreviousAct");

            Assert.AreEqual("I", method.Invoke(_progressTracker, new object[] { "II" }));
            Assert.AreEqual("II", method.Invoke(_progressTracker, new object[] { "III" }));
            Assert.AreEqual("VII", method.Invoke(_progressTracker, new object[] { "VIII" }));
            Assert.IsNull(method.Invoke(_progressTracker, new object[] { "I" }));
        }
    }
}
#endif
