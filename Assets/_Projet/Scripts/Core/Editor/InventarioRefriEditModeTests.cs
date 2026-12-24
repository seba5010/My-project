#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    public class InventarioRefriEditModeTests
    {
        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private readonly List<Object> createdAssets = new List<Object>();

        private object prevSaveInstance;
        private object prevSaveQuitting;
        private object prevInvMgrInstance;
        private object prevPresMgrInstance;
        private object prevInvUIInstance;
        private object prevPresUIInstance;
        private object prevPhoneActive;
        private object prevOrderBoardInstance;
        private object prevCookStationInstance;

        [SetUp]
        public void SetUp()
        {
            EscapeRouter.ResetForTests();

            prevSaveInstance = GetStaticField(typeof(SaveManager), "_instance");
            prevSaveQuitting = GetStaticField(typeof(SaveManager), "_applicationQuitting");
            SetStaticField(typeof(SaveManager), "_applicationQuitting", false);
            SetStaticField(typeof(SaveManager), "_instance", null);

            prevInvMgrInstance = GetStaticProperty(typeof(InventoryManager), "Instance");
            SetStaticProperty(typeof(InventoryManager), "Instance", null);

            prevPresMgrInstance = GetStaticProperty(typeof(PreservationManager), "Instance");
            SetStaticProperty(typeof(PreservationManager), "Instance", null);

            prevInvUIInstance = GetStaticField(typeof(InventoryUI), "_instance");
            SetStaticField(typeof(InventoryUI), "_instance", null);

            prevPresUIInstance = GetStaticProperty(typeof(PreservationUI), "Instance");
            SetStaticProperty(typeof(PreservationUI), "Instance", null);

            prevPhoneActive = GetStaticField(typeof(PhoneUIController), "active");
            SetStaticField(typeof(PhoneUIController), "active", null);

            prevOrderBoardInstance = GetStaticProperty(typeof(OrderBoardUI), "Instance");
            SetStaticProperty(typeof(OrderBoardUI), "Instance", null);

            prevCookStationInstance = GetStaticField(typeof(CookStationUI), "_instance");
            SetStaticField(typeof(CookStationUI), "_instance", null);
        }

        [TearDown]
        public void TearDown()
        {
            EscapeRouter.ResetForTests();

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            for (int i = createdAssets.Count - 1; i >= 0; i--)
            {
                if (createdAssets[i] != null) Object.DestroyImmediate(createdAssets[i]);
            }
            createdAssets.Clear();

            SetStaticField(typeof(SaveManager), "_instance", prevSaveInstance);
            SetStaticField(typeof(SaveManager), "_applicationQuitting", prevSaveQuitting);
            SetStaticProperty(typeof(InventoryManager), "Instance", prevInvMgrInstance);
            SetStaticProperty(typeof(PreservationManager), "Instance", prevPresMgrInstance);
            SetStaticField(typeof(InventoryUI), "_instance", prevInvUIInstance);
            SetStaticProperty(typeof(PreservationUI), "Instance", prevPresUIInstance);
            SetStaticField(typeof(PhoneUIController), "active", prevPhoneActive);
            SetStaticProperty(typeof(OrderBoardUI), "Instance", prevOrderBoardInstance);
            SetStaticField(typeof(CookStationUI), "_instance", prevCookStationInstance);
        }

        [Test]
        public void InventoryUI_R27_NoWhiteSquare_And_ScrollHasRectMask2D()
        {
            var (_, invUI, _) = CreateInventoryUIHierarchy();
            invUI.EnsureLayoutIntegrity();

            var viewport = invUI.itemsContainer.parent;
            Assert.IsNotNull(viewport, "itemsContainer debe tener un viewport padre.");
            Assert.IsNotNull(viewport.GetComponent<RectMask2D>(), "El viewport del scroll debe tener RectMask2D.");

            var ingNoIcon = ScriptableObject.CreateInstance<IngredientSO>();
            ingNoIcon.ingredientID = "ing_sin_icono_qa_test";
            ingNoIcon.ingredientName = "Ingrediente Sin Icono Largo De Prueba";
            ingNoIcon.icon = null;
            createdAssets.Add(ingNoIcon);

            MethodInfo createCard = typeof(InventoryUI).GetMethod(
                "CreateItemCard",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(createCard, "No se encontro InventoryUI.CreateItemCard.");
            createCard.Invoke(invUI, new object[] { ingNoIcon, 3 });

            Transform slot = invUI.itemsContainer.Find("Slot_" + ingNoIcon.ingredientName);
            Assert.IsNotNull(slot, "Debe crearse la tarjeta del ingrediente.");

            Image iconImg = slot.Find("Icon")?.GetComponent<Image>();
            Assert.IsNotNull(iconImg, "La tarjeta debe tener componente Image en Icon.");
            Assert.IsFalse(iconImg.enabled, "R27: Image.enabled debe ser false cuando el sprite es null.");

            RectTransform nameRt = slot.Find("Name")?.GetComponent<RectTransform>();
            Assert.IsNotNull(nameRt, "La tarjeta debe tener Name.");
            Assert.GreaterOrEqual(nameRt.sizeDelta.x, 250f, "R27: El nombre debe tener >= 250 px de ancho.");
        }

        [Test]
        public void InventoryUI_CloseButtonLastSibling_DimmerAndEscapeClose_AndNoHudBlock()
        {
            var (canvasGo, invUI, rootGo) = CreateInventoryUIHierarchy();
            invUI.Open();

            Assert.IsTrue(invUI.IsOpen(), "InventoryUI debe quedar abierto tras Open().");
            Assert.IsNotNull(invUI.closeButton, "Debe existir closeButton.");
            Assert.AreEqual(
                rootGo.transform.childCount - 1,
                invUI.closeButton.transform.GetSiblingIndex(),
                "closeButton debe quedar como ultimo hermano (SetAsLastSibling).");

            GameObject backdropRoot = GetInstanceField<GameObject>(invUI, "backdropRoot");
            Image backdropImage = GetInstanceField<Image>(invUI, "backdropImage");
            Assert.IsNotNull(backdropRoot, "Debe crearse Inventory_Backdrop.");
            Assert.IsTrue(backdropRoot.activeSelf, "Backdrop debe estar activo mientras InventoryUI esta abierto.");
            Assert.IsTrue(backdropImage.raycastTarget, "Backdrop raycastTarget debe estar activo al abrir.");

            // Cierre por EscapeRouter
            Assert.IsTrue(EscapeRouter.HandleBackPress(true), "EscapeRouter debe cerrar InventoryUI.");
            Assert.IsFalse(invUI.IsOpen(), "InventoryUI debe cerrarse tras EscapeRouter.");
            Assert.IsFalse(backdropRoot.activeSelf, "Backdrop debe desactivarse al cerrar.");
            Assert.IsFalse(backdropImage.raycastTarget, "Backdrop raycastTarget debe ser false al cerrar para no bloquear HUD.");

            // Cierre por dimmer
            invUI.Open();
            Assert.IsTrue(invUI.IsOpen());
            Button dimmerBtn = backdropRoot.GetComponent<Button>();
            Assert.IsNotNull(dimmerBtn, "Backdrop debe tener Button para cierre por toque.");
            dimmerBtn.onClick.Invoke();
            Assert.IsFalse(invUI.IsOpen(), "InventoryUI debe cerrarse al pulsar el dimmer.");
            Assert.IsFalse(backdropImage.raycastTarget, "Backdrop raycastTarget debe quedar en false tras cerrar por dimmer.");
        }

        [Test]
        public void InventoryUI_MutualExclusion_Phone_OrderBoard_And_CookStation()
        {
            var (canvasGo, invUI, _) = CreateInventoryUIHierarchy();

            // 1. Pizarra (OrderBoardUI) <-> InventoryUI
            var orderGo = new GameObject("OrderBoard_Mock", typeof(RectTransform));
            orderGo.SetActive(false);
            orderGo.transform.SetParent(canvasGo.transform, false);
            createdObjects.Add(orderGo);
            var orderBoard = orderGo.AddComponent<OrderBoardUI>();
            var orderPanel = new GameObject("OrderPanel", typeof(RectTransform));
            orderPanel.transform.SetParent(orderGo.transform, false);
            orderPanel.SetActive(false);
            orderBoard.panelRoot = orderPanel;
            SetStaticProperty(typeof(OrderBoardUI), "Instance", orderBoard);
            orderGo.SetActive(true);

            invUI.Open();
            Assert.IsTrue(invUI.IsOpen());
            orderBoard.Open();
            Assert.IsFalse(invUI.IsOpen(), "Abrir la pizarra debe cerrar InventoryUI.");
            Assert.IsTrue(orderPanel.activeSelf, "OrderBoardUI debe quedar abierto.");

            invUI.Open();
            Assert.IsTrue(invUI.IsOpen(), "Abrir InventoryUI debe cerrar la pizarra.");
            Assert.IsFalse(orderPanel.activeSelf, "OrderBoardUI debe cerrarse al abrir InventoryUI.");

            // 2. Telefono (PhoneUIController) <-> InventoryUI
            var phoneGo = new GameObject("Phone_Mock", typeof(RectTransform));
            phoneGo.SetActive(false);
            phoneGo.transform.SetParent(canvasGo.transform, false);
            createdObjects.Add(phoneGo);
            var phone = phoneGo.AddComponent<PhoneUIController>();
            var phonePanel = new GameObject("PhonePanel", typeof(RectTransform)).GetComponent<RectTransform>();
            phonePanel.transform.SetParent(phoneGo.transform, false);
            var phoneTab = new GameObject("PhoneTab", typeof(RectTransform)).GetComponent<RectTransform>();
            phoneTab.transform.SetParent(phoneGo.transform, false);
            SetInstanceField(phone, "panel", phonePanel);
            SetInstanceField(phone, "phoneTab", phoneTab);
            SetStaticField(typeof(PhoneUIController), "active", phone);

            phone.TogglePhone();
            Assert.IsTrue(phone.BlocksWorldInput, "El telefono debe estar abierto.");
            Assert.IsFalse(invUI.IsOpen(), "Abrir el telefono debe cerrar InventoryUI.");

            invUI.Open();
            Assert.IsFalse(invUI.IsOpen(), "InventoryUI no debe abrirse mientras el telefono esta abierto.");

            phone.TogglePhone();
            Assert.IsFalse(phone.BlocksWorldInput);

            // 3. Cocina/Refri (CookStationUI) <-> InventoryUI
            var cookGo = new GameObject("CookStation_Mock", typeof(RectTransform));
            cookGo.SetActive(false);
            cookGo.transform.SetParent(canvasGo.transform, false);
            createdObjects.Add(cookGo);
            var cookUI = cookGo.AddComponent<CookStationUI>();
            var cookView = new GameObject("CookView", typeof(RectTransform));
            cookView.transform.SetParent(cookGo.transform, false);
            cookView.SetActive(true);
            SetInstanceField(cookUI, "view", cookView);
            SetStaticField(typeof(CookStationUI), "_instance", cookUI);
            cookGo.SetActive(true);

            invUI.Open();
            Assert.IsFalse(invUI.IsOpen(), "InventoryUI no debe abrirse mientras CookStationUI esta visible.");
        }

        [Test]
        public void PreservationUI_EnsureUIHierarchy_HasScrollRectAndRectMask2D()
        {
            var canvasGo = new GameObject("PresCanvas", typeof(RectTransform), typeof(Canvas));
            createdObjects.Add(canvasGo);

            var presGo = new GameObject("PreservationUI_Mock", typeof(RectTransform));
            presGo.SetActive(false);
            presGo.transform.SetParent(canvasGo.transform, false);
            createdObjects.Add(presGo);
            var presUI = presGo.AddComponent<PreservationUI>();
            SetStaticProperty(typeof(PreservationUI), "Instance", presUI);

            MethodInfo ensureHierarchy = typeof(PreservationUI).GetMethod(
                "EnsureUIHierarchy",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(ensureHierarchy, "No se encontro PreservationUI.EnsureUIHierarchy.");
            ensureHierarchy.Invoke(presUI, null);

            Transform contentContainer = GetInstanceField<Transform>(presUI, "contentContainer");
            Assert.IsNotNull(contentContainer, "Debe crearse contentContainer.");
            Assert.IsNotNull(contentContainer.GetComponent<ContentSizeFitter>(), "Container debe tener ContentSizeFitter.");
            ScrollRect sr = contentContainer.GetComponentInParent<ScrollRect>();
            Assert.IsNotNull(sr, "ContentScroll debe tener ScrollRect.");
            Assert.IsNotNull(sr.viewport.GetComponent<RectMask2D>(), "El viewport de PreservationUI debe tener RectMask2D.");
        }

        [Test]
        public void InventoryAndPreservation_SaveLoad_NoNegatives_FrozenFreshSeparated()
        {
            var save = new SaveData { starterItemsGranted = true };
            var saveGo = new GameObject("SaveMgr_Mock");
            saveGo.SetActive(false);
            createdObjects.Add(saveGo);
            var saveMgr = saveGo.AddComponent<SaveManager>();
            saveMgr.CurrentSave = save;
            SetStaticField(typeof(SaveManager), "_instance", saveMgr);

            var invGo = new GameObject("InvMgr_Mock");
            invGo.SetActive(false);
            createdObjects.Add(invGo);
            var invMgr = invGo.AddComponent<InventoryManager>();
            SetStaticProperty(typeof(InventoryManager), "Instance", invMgr);

            var presGo = new GameObject("PresMgr_Mock");
            presGo.SetActive(false);
            createdObjects.Add(presGo);
            var presMgr = presGo.AddComponent<PreservationManager>();
            SetStaticProperty(typeof(PreservationManager), "Instance", presMgr);

            Assert.IsTrue(invMgr.AddItem("ing_tomate", 4));
            Assert.IsTrue(invMgr.AddItem("ing_tomate_congelado", 2));
            Assert.AreEqual(4, invMgr.GetItemCount("ing_tomate"));
            Assert.AreEqual(2, invMgr.GetItemCount("ing_tomate_congelado"));
            Assert.AreEqual(2, invMgr.GetAllItems().Count, "Fresco y congelado no deben mezclarse ni duplicarse.");

            var tomato = ScriptableObject.CreateInstance<IngredientSO>();
            tomato.ingredientID = "ing_tomate";
            tomato.ingredientName = "Tomate";
            createdAssets.Add(tomato);

            var tooMuch = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = tomato, amount = 5 }
            };
            Assert.IsFalse(invMgr.ConsumeIngredients(tooMuch), "No debe permitir consumir mas de lo disponible.");
            Assert.AreEqual(4, invMgr.GetItemCount("ing_tomate"), "El stock no debe volverse negativo.");

            var validReq = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = tomato, amount = 3 }
            };
            Assert.IsTrue(invMgr.ConsumeIngredients(validReq));
            Assert.AreEqual(1, invMgr.GetItemCount("ing_tomate"));
            Assert.AreEqual(2, invMgr.GetItemCount("ing_tomate_congelado"));

            // Recarga desde SaveData mock
            MethodInfo loadInv = typeof(InventoryManager).GetMethod(
                "LoadFromSaveOrDefaults",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(loadInv);
            loadInv.Invoke(invMgr, null);
            Assert.AreEqual(1, invMgr.GetItemCount("ing_tomate"));
            Assert.AreEqual(2, invMgr.GetItemCount("ing_tomate_congelado"));

            // Almacenamiento en frio: fresco (asFrozen=false) y congelado (asFrozen=true) separados
            Assert.IsTrue(presMgr.StoreInColdStorage("ing_tomate", 1, asFrozen: false));
            Assert.IsTrue(presMgr.StoreInColdStorage("ing_tomate_congelado", 2, asFrozen: true));
            Assert.IsTrue(presMgr.HasColdItem("ing_tomate", false, 1));
            Assert.IsFalse(presMgr.HasColdItem("ing_tomate", true, 1));
            Assert.IsTrue(presMgr.HasColdItem("ing_tomate_congelado", true, 2));
            Assert.AreEqual(2, presMgr.GetColdStorageItems().Count);
        }

        private (GameObject canvasGo, InventoryUI invUI, GameObject rootGo) CreateInventoryUIHierarchy()
        {
            var canvasGo = new GameObject("TestCanvas", typeof(RectTransform), typeof(Canvas));
            createdObjects.Add(canvasGo);

            var invHost = new GameObject("InventoryUI_Host", typeof(RectTransform));
            invHost.SetActive(false);
            invHost.transform.SetParent(canvasGo.transform, false);
            createdObjects.Add(invHost);

            var rootGo = new GameObject("PanelRoot", typeof(RectTransform));
            rootGo.transform.SetParent(invHost.transform, false);
            rootGo.SetActive(false);

            var scrollGo = new GameObject("InventoryScroll", typeof(RectTransform));
            scrollGo.transform.SetParent(rootGo.transform, false);

            var contentGo = new GameObject("Content", typeof(RectTransform));
            contentGo.transform.SetParent(scrollGo.transform, false);

            var invUI = invHost.AddComponent<InventoryUI>();
            invUI.panelRoot = rootGo;
            invUI.itemsContainer = contentGo.transform;
            SetStaticField(typeof(InventoryUI), "_instance", invUI);

            return (canvasGo, invUI, rootGo);
        }

        private static object GetStaticField(System.Type type, string name)
        {
            FieldInfo f = type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(f, $"Campo estatico {type.Name}.{name} no encontrado.");
            return f.GetValue(null);
        }

        private static void SetStaticField(System.Type type, string name, object value)
        {
            FieldInfo f = type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(f, $"Campo estatico {type.Name}.{name} no encontrado.");
            f.SetValue(null, value);
        }

        private static object GetStaticProperty(System.Type type, string name)
        {
            PropertyInfo p = type.GetProperty(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(p, $"Propiedad estatica {type.Name}.{name} no encontrada.");
            return p.GetValue(null);
        }

        private static void SetStaticProperty(System.Type type, string name, object value)
        {
            PropertyInfo p = type.GetProperty(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(p, $"Propiedad estatica {type.Name}.{name} no encontrada.");
            p.SetValue(null, value);
        }

        private static T GetInstanceField<T>(object target, string name)
        {
            FieldInfo f = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(f, $"Campo de instancia {target.GetType().Name}.{name} no encontrado.");
            return (T)f.GetValue(target);
        }

        private static void SetInstanceField(object target, string name, object value)
        {
            FieldInfo f = target.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(f, $"Campo de instancia {target.GetType().Name}.{name} no encontrado.");
            f.SetValue(target, value);
        }
    }
}
#endif
