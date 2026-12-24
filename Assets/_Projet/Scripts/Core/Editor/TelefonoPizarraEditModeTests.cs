#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// FIX_TELEFONO_PIZARRA: al abrir el telefono (TogglePhone u OpenToView) con la pizarra
    /// de comandas abierta, la pizarra debe cerrarse con su Close normal, sin ciclos ni
    /// reaperturas, y abrir la pizarra con el telefono abierto debe seguir funcionando igual.
    /// </summary>
    public sealed class TelefonoPizarraEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData data = new SaveData();
            public override SaveData CurrentSave { get => data; set => data = value; }
            public override SaveData SaveData => data;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private GameObject saveGO;
        private MockSaveManager save;
        private GameObject phoneGO;
        private PhoneUIController phone;
        private GameObject orderBoardGO;
        private GameObject orderPanel;
        private GameObject orderBackdrop;
        private OrderBoardUI orderBoard;
        private GameObject radioHostCreated;

        private bool prevMenuPaused;
        private object prevSaveInstance;
        private object prevSaveQuitting;
        private object prevPhoneActive;
        private object prevOrderBoardInstance;
        private object prevInventoryInstance;
        private object prevRadioInstance;
        private object prevHubInstance;

        [SetUp]
        public void SetUp()
        {
            prevMenuPaused = AudioManager.MenuPaused;
            prevSaveInstance = GetStaticMember(typeof(SaveManager), "_instance");
            prevSaveQuitting = GetStaticMember(typeof(SaveManager), "_applicationQuitting");
            prevPhoneActive = GetStaticMember(typeof(PhoneUIController), "active");
            prevOrderBoardInstance = GetStaticMember(typeof(OrderBoardUI), "Instance");
            prevInventoryInstance = GetStaticMember(typeof(InventoryUI), "_instance");
            prevRadioInstance = GetStaticMember(typeof(CustomRadioManager), "Instance");
            prevHubInstance = GetStaticMember(typeof(UnifiedMusicHub), "Instance");

            AudioManager.MenuPaused = false;
            EscapeRouter.ResetForTests();

            SetStaticField(typeof(SaveManager), "_applicationQuitting", false);
            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticField(typeof(PhoneUIController), "active", null);
            SetStaticMember(typeof(OrderBoardUI), "Instance", null);
            SetStaticField(typeof(InventoryUI), "_instance", null);

            saveGO = new GameObject("TelefonoPizarraQA_Save");
            saveGO.SetActive(false);
            save = saveGO.AddComponent<MockSaveManager>();
            save.CurrentSave.saveVersion = 13;
            save.CurrentSave.coins = 5000;
            SetStaticField(typeof(SaveManager), "_instance", save);
            saveGO.SetActive(true);

            phoneGO = new GameObject("TelefonoPizarraQA_Phone");
            phone = phoneGO.AddComponent<PhoneUIController>();
            phone.EnsureUIBuilt();

            if (prevRadioInstance == null && CustomRadioManager.Instance != null)
            {
                radioHostCreated = CustomRadioManager.Instance.gameObject;
            }

            orderBoardGO = new GameObject("TelefonoPizarraQA_OrderBoard", typeof(RectTransform));
            orderBoardGO.SetActive(false);
            orderBoard = orderBoardGO.AddComponent<OrderBoardUI>();

            orderPanel = new GameObject("OrderPanel", typeof(RectTransform));
            orderPanel.transform.SetParent(orderBoardGO.transform, false);
            orderPanel.SetActive(false);

            orderBackdrop = new GameObject("OrderBackdrop", typeof(RectTransform));
            orderBackdrop.transform.SetParent(orderBoardGO.transform, false);
            orderBackdrop.SetActive(false);

            orderBoard.panelRoot = orderPanel;
            orderBoard.backdropRoot = orderBackdrop;
            SetStaticMember(typeof(OrderBoardUI), "Instance", orderBoard);
            orderBoardGO.SetActive(true);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                EscapeRouter.ResetForTests();
                if (orderBoardGO != null) Object.DestroyImmediate(orderBoardGO);
                if (phone != null)
                {
                    try { InvokePrivateMethod(phone, "OnDestroy"); } catch { /* limpieza best-effort */ }
                }
                if (phoneGO != null) Object.DestroyImmediate(phoneGO);
                if (radioHostCreated != null) Object.DestroyImmediate(radioHostCreated);
                if (saveGO != null) Object.DestroyImmediate(saveGO);
            }
            finally
            {
                EscapeRouter.ResetForTests();
                AudioManager.MenuPaused = prevMenuPaused;

                RestoreStaticMember(typeof(OrderBoardUI), "Instance", prevOrderBoardInstance);
                SetStaticField(typeof(InventoryUI), "_instance", prevInventoryInstance);
                SetStaticField(typeof(PhoneUIController), "active", prevPhoneActive);
                RestoreStaticMember(typeof(CustomRadioManager), "Instance", prevRadioInstance);
                RestoreStaticMember(typeof(UnifiedMusicHub), "Instance", prevHubInstance);
                SetStaticField(typeof(SaveManager), "_applicationQuitting", prevSaveQuitting);
                SetStaticField(typeof(SaveManager), "_instance", prevSaveInstance);
            }
        }

        [Test]
        public void TogglePhone_WithOrderBoardOpen_ClosesBoard_WithoutCycle_AndCanReopenAfter()
        {
            orderBoard.Open();
            Assert.IsTrue(orderPanel.activeSelf, "La pizarra debe abrirse inicialmente.");
            Assert.IsTrue(orderBackdrop.activeSelf, "El backdrop de la pizarra debe estar activo al abrir.");

            phone.TogglePhone();

            Assert.IsTrue(phone.IsOpenForTests, "El telefono debe quedar abierto.");
            Assert.IsTrue(phone.BlocksWorldInput, "El telefono abierto debe bloquear el mundo.");
            Assert.IsFalse(orderPanel.activeSelf, "Abrir el telefono debe cerrar el panel de la pizarra.");
            Assert.IsFalse(orderBackdrop.activeSelf, "Cerrar la pizarra debe ocultar su backdrop.");
            Assert.IsFalse(GetPrivateField<bool>(orderBoard, "_isOpen"), "El estado logico de la pizarra debe quedar cerrado.");
            Assert.AreEqual(1, EscapeRouter.BackStackCount, "Solo el telefono debe quedar registrado en EscapeRouter.");
            Assert.AreSame(phone, EscapeRouter.PeekBackStack(), "El telefono debe quedar arriba en EscapeRouter.");

            // Cerrar el telefono no debe reabrir la pizarra ni dejar ciclos.
            phone.TogglePhone();
            Assert.IsFalse(phone.IsOpenForTests, "Segundo TogglePhone debe cerrar el telefono.");
            Assert.IsFalse(orderPanel.activeSelf, "La pizarra debe permanecer cerrada tras cerrar el telefono.");

            // Tras cerrar el telefono, la pizarra debe poder abrirse normalmente.
            orderBoard.Open();
            Assert.IsTrue(orderPanel.activeSelf, "La pizarra debe poder reabrirse tras cerrar el telefono.");
            Assert.IsTrue(GetPrivateField<bool>(orderBoard, "_isOpen"));
            Assert.AreEqual(1, EscapeRouter.BackStackCount);
            Assert.AreSame(orderBoard, EscapeRouter.PeekBackStack());
        }

        [Test]
        public void OpenToView_WithOrderBoardOpen_ClosesBoard_AndOpensPhone()
        {
            orderBoard.Open();
            Assert.IsTrue(orderPanel.activeSelf, "La pizarra debe abrirse antes de abrir el telefono.");
            Assert.IsTrue(GetPrivateField<bool>(orderBoard, "_isOpen"));

            phone.OpenToView(PhoneUIController.View.Misiones);

            Assert.IsTrue(phone.IsOpenForTests, "OpenToView debe abrir el telefono.");
            Assert.AreEqual(PhoneUIController.View.Misiones, GetPrivateField<PhoneUIController.View>(phone, "currentView"));
            Assert.IsFalse(orderPanel.activeSelf, "OpenToView debe cerrar la pizarra con su Close normal.");
            Assert.IsFalse(orderBackdrop.activeSelf, "El backdrop de la pizarra debe quedar oculto.");
            Assert.IsFalse(GetPrivateField<bool>(orderBoard, "_isOpen"), "El estado logico de la pizarra debe quedar cerrado.");
            Assert.AreEqual(1, EscapeRouter.BackStackCount, "Solo el telefono debe quedar registrado en EscapeRouter.");
            Assert.AreSame(phone, EscapeRouter.PeekBackStack());
        }

        [Test]
        public void OrderBoardOpen_WithPhoneOpen_StillOpensAsBefore_AndDoesNotClosePhone()
        {
            phone.TogglePhone();
            Assert.IsTrue(phone.IsOpenForTests, "El telefono debe estar abierto antes de abrir la pizarra.");

            orderBoard.Open();

            Assert.IsTrue(orderPanel.activeSelf, "Abrir la pizarra con el telefono abierto debe seguir funcionando como hoy.");
            Assert.IsTrue(GetPrivateField<bool>(orderBoard, "_isOpen"));
            Assert.IsTrue(phone.IsOpenForTests, "OrderBoardUI.Open no debe cerrar el telefono.");

            orderBoard.Close();
            Assert.IsFalse(orderPanel.activeSelf);
            Assert.IsTrue(phone.IsOpenForTests, "Cerrar la pizarra no debe alterar el telefono abierto.");

            phone.TogglePhone();
            Assert.IsFalse(phone.IsOpenForTests);
        }

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            FieldInfo f = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(f, $"Campo privado '{fieldName}' no encontrado en {target.GetType().Name}.");
            return (T)f.GetValue(target);
        }

        private static void InvokePrivateMethod(object target, string methodName)
        {
            MethodInfo m = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(m, $"Metodo privado '{methodName}' no encontrado en {target.GetType().Name}.");
            m.Invoke(target, null);
        }

        private static object GetStaticMember(System.Type type, string name)
        {
            PropertyInfo p = type.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (p != null && p.GetMethod != null) return p.GetValue(null);
            FieldInfo f = type.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null) return f.GetValue(null);
            f = type.GetField($"<{name}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(f, $"Miembro estatico '{type.Name}.{name}' no encontrado.");
            return f.GetValue(null);
        }

        private static void SetStaticMember(System.Type type, string name, object value)
        {
            PropertyInfo p = type.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            MethodInfo setter = p?.GetSetMethod(true);
            if (setter != null)
            {
                setter.Invoke(null, new[] { value });
                return;
            }
            FieldInfo f = type.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (f == null)
            {
                f = type.GetField($"<{name}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            }
            Assert.IsNotNull(f, $"Campo/Miembro escribible '{type.Name}.{name}' no encontrado.");
            f.SetValue(null, value);
        }

        private static void RestoreStaticMember(System.Type type, string name, object value)
        {
            PropertyInfo p = type.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            MethodInfo setter = p?.GetSetMethod(true);
            if (setter != null)
            {
                setter.Invoke(null, new[] { value });
                return;
            }
            if (p != null) return; // Propiedad sin setter: no intentar escribirla.
            FieldInfo f = type.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (f != null) f.SetValue(null, value);
        }

        private static void SetStaticField(System.Type type, string name, object value)
        {
            FieldInfo f = type.GetField(name, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(f, $"Campo estatico {type.Name}.{name} no encontrado.");
            f.SetValue(null, value);
        }
    }
}
#endif
