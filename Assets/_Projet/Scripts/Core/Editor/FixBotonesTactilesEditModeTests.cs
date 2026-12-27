#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_FIX_BOTONES_TACTILES")]
    [Category("MobileAndCamera")]
    public class FixBotonesTactilesEditModeTests
    {
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            GameObject equipmentSheet = GameObject.Find("KitchenEquipment");
            if (equipmentSheet != null)
            {
                Object.DestroyImmediate(equipmentSheet);
            }

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) createdObjects.Add(obj);
            return obj;
        }

        private static Transform FindChildByName(Transform root, string name)
        {
            if (root == null) return null;
            if (root.name == name) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildByName(root.GetChild(i), name);
                if (found != null) return found;
            }
            return null;
        }

        private static RectTransform GetEffectiveTouchRect(Button button)
        {
            Assert.IsNotNull(button, "El botón no debe ser nulo.");
            Transform hitZone = button.transform.Find("TouchHitZone");
            if (hitZone != null)
            {
                Image hitImg = hitZone.GetComponent<Image>();
                if (hitImg != null && hitImg.raycastTarget)
                {
                    return hitZone.GetComponent<RectTransform>();
                }
            }
            return button.GetComponent<RectTransform>();
        }

        private static void AssertMinTouchSize(Button button, float minWidth, float minHeight, string label)
        {
            RectTransform rt = GetEffectiveTouchRect(button);
            Assert.IsNotNull(rt, $"{label}: debe tener RectTransform.");
            Assert.GreaterOrEqual(rt.sizeDelta.x, minWidth, $"{label}: ancho táctil ({rt.sizeDelta.x}) debe ser >= {minWidth}.");
            Assert.GreaterOrEqual(rt.sizeDelta.y, minHeight, $"{label}: alto táctil ({rt.sizeDelta.y}) debe ser >= {minHeight}.");
        }

        private static void AssertLastSibling(Transform tr, string label)
        {
            Assert.IsNotNull(tr, $"{label}: Transform no debe ser nulo.");
            Assert.IsNotNull(tr.parent, $"{label}: debe tener padre.");
            Assert.AreEqual(tr.parent.childCount - 1, tr.GetSiblingIndex(), $"{label}: debe estar al frente con SetAsLastSibling().");
        }

        [Test]
        public void KitchenStationView_CancelAndRoleButtons_MeetMinimumTouchTarget()
        {
            GameObject go = Track(new GameObject("Test_KitchenStationView"));
            KitchenStationView view = go.AddComponent<KitchenStationView>();

            MethodInfo buildMethod = typeof(KitchenStationView).GetMethod("Build", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(buildMethod, "KitchenStationView.Build debe existir.");
            buildMethod.Invoke(view, null);

            FieldInfo rootField = typeof(KitchenStationView).GetField("root", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(rootField, "KitchenStationView.root debe existir.");
            GameObject root = rootField.GetValue(view) as GameObject;
            Track(root);
            Assert.IsNotNull(root, "root debe haberse construido.");

            Transform cancelTr = root.transform.Find("CancelPreparation");
            Assert.IsNotNull(cancelTr, "CancelPreparation debe existir.");
            Button cancelBtn = cancelTr.GetComponent<Button>();
            AssertMinTouchSize(cancelBtn, 44f, 44f, "KitchenStationView.CancelPreparation");
            AssertLastSibling(cancelTr, "KitchenStationView.CancelPreparation");

            Transform chefTr = root.transform.Find("RoleChoices/Chef");
            Transform helperTr = root.transform.Find("RoleChoices/Helper");
            Assert.IsNotNull(chefTr, "RoleChoices/Chef debe existir.");
            Assert.IsNotNull(helperTr, "RoleChoices/Helper debe existir.");
            AssertMinTouchSize(chefTr.GetComponent<Button>(), 44f, 44f, "KitchenStationView.Chef");
            AssertMinTouchSize(helperTr.GetComponent<Button>(), 44f, 44f, "KitchenStationView.Helper");
        }

        [Test]
        public void CookStationUI_CloseAndActorButtons_MeetMinimumTouchTarget()
        {
            GameObject canvasGo = Track(new GameObject("Test_CookCanvas", typeof(RectTransform), typeof(Canvas)));
            GameObject go = Track(new GameObject("Test_CookStationUI", typeof(RectTransform)));
            go.transform.SetParent(canvasGo.transform, false);
            CookStationUI ui = go.AddComponent<CookStationUI>();
            ui.panelRoot = go;
            ui.EnsureLayoutIntegrity();

            AssertMinTouchSize(ui.closeButton, 44f, 44f, "CookStationUI.FallbackCloseBtn");
            AssertLastSibling(ui.closeButton.transform, "CookStationUI.FallbackCloseBtn");

            MethodInfo buildRefMethod = typeof(CookStationUI).GetMethod("BuildReferenceView", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(buildRefMethod, "CookStationUI.BuildReferenceView debe existir.");
            buildRefMethod.Invoke(ui, null);

            FieldInfo viewField = typeof(CookStationUI).GetField("view", BindingFlags.NonPublic | BindingFlags.Instance);
            GameObject viewGo = viewField != null ? viewField.GetValue(ui) as GameObject : null;
            Track(viewGo);
            Assert.IsNotNull(viewGo, "CookStationUI.view debe haberse creado.");

            Transform refRoot = viewGo.transform.Find("ReferenceComposition");
            Assert.IsNotNull(refRoot, "ReferenceComposition debe existir.");

            Transform closeTr = FindChildByName(refRoot, "CloseBtn");
            Assert.IsNotNull(closeTr, "ReferenceComposition/CloseBtn debe existir.");
            AssertMinTouchSize(closeTr.GetComponent<Button>(), 44f, 44f, "CookStationUI.HeaderCloseBtn");
            AssertLastSibling(closeTr, "CookStationUI.HeaderCloseBtn");

            Transform chefTr = FindChildByName(refRoot, "ChooseChef");
            Transform helperTr = FindChildByName(refRoot, "ChooseHelper");
            Assert.IsNotNull(chefTr, "ChooseChef debe existir.");
            Assert.IsNotNull(helperTr, "ChooseHelper debe existir.");
            AssertMinTouchSize(chefTr.GetComponent<Button>(), 44f, 44f, "CookStationUI.ChooseChef");
            AssertMinTouchSize(helperTr.GetComponent<Button>(), 44f, 44f, "CookStationUI.ChooseHelper");
        }

        [Test]
        public void AlbumUI_CloseButtonAndPostalViewButton_MeetMinimumTouchTarget()
        {
            AlbumUI album = AlbumUI.EnsureInstance();
            Assert.IsNotNull(album, "AlbumUI.EnsureInstance debe devolver una instancia.");
            Track(album.gameObject);

            FieldInfo closeField = typeof(AlbumUI).GetField("closeButton", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(closeField, "AlbumUI.closeButton debe existir.");
            Button closeBtn = closeField.GetValue(album) as Button;
            AssertMinTouchSize(closeBtn, 44f, 44f, "AlbumUI.CloseButton");
            AssertLastSibling(closeBtn.transform, "AlbumUI.CloseButton");

            GameObject postalItem = Track(AlbumUI.CreatePostalItemPrefab());
            Transform viewBtnTr = postalItem.transform.Find("Button_View");
            Assert.IsNotNull(viewBtnTr, "Button_View debe existir en el prefab de postal.");
            LayoutElement layout = viewBtnTr.GetComponent<LayoutElement>();
            Assert.IsNotNull(layout, "Button_View debe tener LayoutElement.");
            Assert.GreaterOrEqual(layout.minHeight, 44f, "AlbumUI.Button_View minHeight debe ser >= 44.");
            Assert.GreaterOrEqual(layout.minWidth, 44f, "AlbumUI.Button_View minWidth debe ser >= 44.");
        }

        [Test]
        public void CropSelectionUI_CloseAndPlantButtons_MeetMinimumTouchTarget()
        {
            GameObject canvasGo = Track(new GameObject("Test_CropCanvas", typeof(RectTransform), typeof(Canvas)));
            GameObject go = Track(new GameObject("Test_CropSelectionUI", typeof(RectTransform)));
            go.transform.SetParent(canvasGo.transform, false);
            CropSelectionUI ui = go.AddComponent<CropSelectionUI>();
            ui.EnsureLayoutIntegrity();

            AssertMinTouchSize(ui.closeButton, 44f, 44f, "CropSelectionUI.CloseBtn");
            AssertLastSibling(ui.closeButton.transform, "CropSelectionUI.CloseBtn");

            CropSO crop = Track(ScriptableObject.CreateInstance<CropSO>());
            crop.cropID = "test_crop";
            crop.cropName = "Tomate Test";
            crop.unlockLevel = 1;
            crop.seedCost = 10;

            FieldInfo cachedField = typeof(CropSelectionUI).GetField("cachedCrops", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(cachedField, "CropSelectionUI.cachedCrops debe existir.");
            cachedField.SetValue(ui, new List<CropSO> { crop });

            MethodInfo populateMethod = typeof(CropSelectionUI).GetMethod("PopulateCropCards", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(populateMethod, "CropSelectionUI.PopulateCropCards debe existir.");
            populateMethod.Invoke(ui, null);

            Transform plantTr = ui.panelRoot.transform.Find("CropsScroll/Content/Card_test_crop/PlantButton");
            Assert.IsNotNull(plantTr, "PlantButton debe existir.");
            AssertMinTouchSize(plantTr.GetComponent<Button>(), 44f, 44f, "CropSelectionUI.PlantButton");
        }

        [Test]
        public void CraftingUI_CloseAndProduceButtons_MeetMinimumTouchTarget()
        {
            GameObject canvasGo = Track(new GameObject("Test_CraftCanvas", typeof(RectTransform), typeof(Canvas)));
            GameObject go = Track(new GameObject("Test_CraftingUI", typeof(RectTransform)));
            go.transform.SetParent(canvasGo.transform, false);
            CraftingUI ui = go.AddComponent<CraftingUI>();
            ui.panelRoot = go;
            ui.EnsureLayoutIntegrity();

            AssertMinTouchSize(ui.closeButton, 44f, 44f, "CraftingUI.CloseBtn");
            AssertLastSibling(ui.closeButton.transform, "CraftingUI.CloseBtn");

            CraftingRecipeSO recipe = Track(ScriptableObject.CreateInstance<CraftingRecipeSO>());
            recipe.craftID = "test_craft";
            recipe.recipeName = "Harina Test";
            recipe.resultAmount = 1;
            recipe.craftTimeSeconds = 5f;

            MethodInfo buildCardMethod = typeof(CraftingUI).GetMethod("BuildDefaultCraftCard", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(buildCardMethod, "CraftingUI.BuildDefaultCraftCard debe existir.");
            GameObject card = Track(buildCardMethod.Invoke(ui, new object[] { recipe }) as GameObject);
            Assert.IsNotNull(card, "BuildDefaultCraftCard debe devolver una tarjeta.");

            Transform produceTr = card.transform.Find("ProduceBtn");
            Assert.IsNotNull(produceTr, "ProduceBtn debe existir.");
            AssertMinTouchSize(produceTr.GetComponent<Button>(), 44f, 44f, "CraftingUI.ProduceBtn");
        }

        [Test]
        public void KitchenEquipmentView_CloseButton_MeetsMinimumTouchTarget()
        {
            KitchenEquipmentView.Open(false);
            GameObject sheet = GameObject.Find("KitchenEquipment");
            Assert.IsNotNull(sheet, "KitchenEquipmentView.Open debe crear KitchenEquipment.");
            Track(sheet);

            Transform closeTr = sheet.transform.Find("Panel/Close");
            Assert.IsNotNull(closeTr, "Panel/Close debe existir.");
            AssertMinTouchSize(closeTr.GetComponent<Button>(), 44f, 44f, "KitchenEquipmentView.Close");
            AssertLastSibling(closeTr, "KitchenEquipmentView.Close");
        }

        [Test]
        public void DaySummaryUI_CloseButton_MeetsMinimumTouchTarget()
        {
            GameObject canvasGo = Track(new GameObject("Test_DaySummaryCanvas", typeof(RectTransform), typeof(Canvas)));
            GameObject go = Track(new GameObject("Test_DaySummaryUI", typeof(RectTransform)));
            go.transform.SetParent(canvasGo.transform, false);
            DaySummaryUI ui = go.AddComponent<DaySummaryUI>();
            ui.EnsureUI();

            FieldInfo closeField = typeof(DaySummaryUI).GetField("closeButton", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(closeField, "DaySummaryUI.closeButton debe existir.");
            Button closeBtn = closeField.GetValue(ui) as Button;
            AssertMinTouchSize(closeBtn, 44f, 44f, "DaySummaryUI.CloseBtn");
            AssertLastSibling(closeBtn.transform, "DaySummaryUI.CloseBtn");
        }

        [Test]
        public void ExpansionUI_CloseButton_MeetsMinimumTouchTarget()
        {
            GameObject canvasGo = Track(new GameObject("Test_ExpansionCanvas", typeof(RectTransform), typeof(Canvas)));
            GameObject go = Track(new GameObject("Test_ExpansionUI", typeof(RectTransform)));
            go.transform.SetParent(canvasGo.transform, false);
            ExpansionUI ui = go.AddComponent<ExpansionUI>();
            ui.panelRoot = go;
            ui.EnsureLayoutIntegrity();

            AssertMinTouchSize(ui.closeButton, 44f, 44f, "ExpansionUI.CloseBtn");
            AssertLastSibling(ui.closeButton.transform, "ExpansionUI.CloseBtn");
        }

        [Test]
        public void OrderBoardInitializer_CloseAndViewTableButtons_MeetMinimumTouchTarget_AndFooterIsNotButton()
        {
            GameObject parentGo = Track(new GameObject("Test_OrderBoardParent", typeof(RectTransform)));

            MethodInfo createHeader = typeof(OrderBoardInitializer).GetMethod("CreateHeader", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(createHeader, "OrderBoardInitializer.CreateHeader debe existir.");
            GameObject header = Track(createHeader.Invoke(null, new object[] { parentGo.transform }) as GameObject);
            Transform closeTr = header.transform.Find("CloseButton");
            Assert.IsNotNull(closeTr, "Header/CloseButton debe existir.");
            AssertMinTouchSize(closeTr.GetComponent<Button>(), 44f, 44f, "OrderBoardInitializer.CloseButton");
            AssertLastSibling(closeTr, "OrderBoardInitializer.CloseButton");

            MethodInfo createCard = typeof(OrderBoardInitializer).GetMethod("CreateProgrammaticOrderCardPrefab", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(createCard, "OrderBoardInitializer.CreateProgrammaticOrderCardPrefab debe existir.");
            GameObject cardPrefab = Track(createCard.Invoke(null, null) as GameObject);
            Transform viewTableTr = cardPrefab.transform.Find("RightColumn/ViewTableButton");
            Assert.IsNotNull(viewTableTr, "RightColumn/ViewTableButton debe existir.");
            AssertMinTouchSize(viewTableTr.GetComponent<Button>(), 44f, 44f, "OrderBoardInitializer.ViewTableButton");

            MethodInfo createFooter = typeof(OrderBoardInitializer).GetMethod("CreateFooter", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(createFooter, "OrderBoardInitializer.CreateFooter debe existir.");
            GameObject footer = Track(createFooter.Invoke(null, new object[] { parentGo.transform }) as GameObject);
            Assert.IsNull(footer.GetComponent<Button>(), "Footer no es un botón táctil (falso positivo de auditoría).");
            Assert.IsNull(footer.GetComponent<Image>(), "Footer no tiene Image interactiva.");
        }
    }
}
#endif
