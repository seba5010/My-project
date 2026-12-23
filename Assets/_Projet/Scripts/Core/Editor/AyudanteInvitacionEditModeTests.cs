#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode para la corrección de invitación repetida del ayudante
    /// y la caché de rendimiento en CustomerController (FIX_CLIENTES_REND).
    /// </summary>
    [TestFixture]
    [Category("L4_12_AYUDANTE_INVITACION")]
    public sealed class AyudanteInvitacionEditModeTests
    {
        private sealed class InMemorySaveManager : SaveManager
        {
            private SaveData data = new SaveData();

            public override SaveData CurrentSave
            {
                get => data;
                set => data = value;
            }

            public override SaveData SaveData => data;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private SaveManager previousSaveInstance;
        private HelperIntroDialogUI previousDialogInstance;
        private CustomerManager previousCustomerManager;
        private string tempSavePath;
        private InMemorySaveManager mockSaveManager;

        [SetUp]
        public void SetUp()
        {
            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousDialogInstance = HelperIntroDialogUI.Instance;
            previousCustomerManager = CustomerManager.Instance;

            string tempDir = string.IsNullOrEmpty(Application.temporaryCachePath)
                ? Path.GetTempPath()
                : Application.temporaryCachePath;
            tempSavePath = Path.Combine(tempDir, "L4_12_ayudante_invitacion_test_save.json");
            TryDeleteFile(tempSavePath);
            TryDeleteFile(tempSavePath + ".bak");
            SaveManager.SetSaveFilePathForTests(tempSavePath);

            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticPropertyBacking(typeof(HelperIntroDialogUI), "Instance", null);
            SetStaticPropertyBacking(typeof(CustomerManager), "Instance", null);

            var saveGo = Track(new GameObject("Test_MockSaveManager"));
            mockSaveManager = saveGo.AddComponent<InMemorySaveManager>();
            mockSaveManager.CurrentSave = new SaveData
            {
                selectedPlayerCharacterID = "alex",
                selectedHelperCharacterID = "",
                helperIntroTriggered = false,
                helperSelectionSkipped = false,
                customersServedTotal = 0
            };
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);
        }

        [TearDown]
        public void TearDown()
        {
            if (HelperIntroDialogUI.Instance != null && HelperIntroDialogUI.Instance != previousDialogInstance)
            {
                UnityEngine.Object.DestroyImmediate(HelperIntroDialogUI.Instance.gameObject);
            }

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
            SetStaticPropertyBacking(typeof(HelperIntroDialogUI), "Instance", previousDialogInstance);
            SetStaticPropertyBacking(typeof(CustomerManager), "Instance", previousCustomerManager);
            SaveManager.SetSaveFilePathForTests(null);
            TryDeleteFile(tempSavePath);
            TryDeleteFile(tempSavePath + ".bak");
        }

        [Test]
        public void HandleCustomerServed_WithHiredHelperAndUnsetIntroFlag_MarksIntroTriggeredAndDoesNotShowDialog()
        {
            List<CharacterSO> friends = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.GreaterOrEqual(friends.Count, 1, "Debe existir al menos un amigo elegible en Resources/Characters.");
            CharacterSO hired = friends[0];

            mockSaveManager.CurrentSave.selectedHelperCharacterID = hired.characterID;
            mockSaveManager.CurrentSave.helperIntroTriggered = false;
            mockSaveManager.CurrentSave.helperSelectionSkipped = true;
            mockSaveManager.CurrentSave.customersServedTotal = 2;

            var customerMgrGo = Track(new GameObject("Test_CustomerManager"));
            var customerManager = customerMgrGo.AddComponent<CustomerManager>();
            SetStaticPropertyBacking(typeof(CustomerManager), "Instance", customerManager);

            InvokeInstance(customerManager, "HandleCustomerServed", null, true);

            Assert.AreEqual(3, mockSaveManager.CurrentSave.customersServedTotal);
            Assert.IsTrue(mockSaveManager.CurrentSave.helperIntroTriggered,
                "Si ya hay ayudante contratado, helperIntroTriggered debe marcarse como visto.");
            Assert.IsFalse(mockSaveManager.CurrentSave.helperSelectionSkipped);
            Assert.AreEqual(hired.characterID, mockSaveManager.CurrentSave.selectedHelperCharacterID,
                "Nunca debe sustituirse el ayudante ya contratado.");
            Assert.IsNull(HelperIntroDialogUI.Instance,
                "No debe abrirse ni instanciarse el diálogo de invitación cuando ya hay ayudante.");
        }

        [Test]
        public void ShowIfAvailable_WithHiredHelperAndUnsetIntroFlag_DoesNotOpenModalAndMarksIntroTriggered()
        {
            List<CharacterSO> friends = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.GreaterOrEqual(friends.Count, 1);
            CharacterSO hired = friends[0];

            mockSaveManager.CurrentSave.selectedHelperCharacterID = hired.characterID;
            mockSaveManager.CurrentSave.helperIntroTriggered = false;

            HelperIntroDialogUI.ShowIfAvailable();

            Assert.IsNull(HelperIntroDialogUI.Instance,
                "ShowIfAvailable no debe crear el modal fallback si ya hay ayudante contratado.");
            Assert.IsTrue(mockSaveManager.CurrentSave.helperIntroTriggered);
            Assert.AreEqual(hired.characterID, mockSaveManager.CurrentSave.selectedHelperCharacterID);
        }

        [Test]
        public void OpenInviteModal_And_AcceptStrangerOffer_WithHiredHelper_NeverReplacesHelper()
        {
            List<CharacterSO> friends = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.GreaterOrEqual(friends.Count, 2, "Se requieren al menos 2 amigos elegibles para probar no-sustitución.");
            CharacterSO hired = friends[0];
            CharacterSO candidate = friends[1];

            mockSaveManager.CurrentSave.selectedHelperCharacterID = hired.characterID;
            mockSaveManager.CurrentSave.helperIntroTriggered = false;

            var modalRoot = Track(new GameObject("Test_HelperModalRoot"));
            modalRoot.SetActive(false);
            var dialog = modalRoot.AddComponent<HelperIntroDialogUI>();
            SetPrivateField(dialog, "modalRoot", modalRoot);
            SetPrivateField(dialog, "strangerCandidate", candidate);

            dialog.OpenInviteModal(candidate);

            Assert.IsFalse(modalRoot.activeSelf, "OpenInviteModal no debe mostrar el modal si ya hay ayudante.");
            Assert.IsTrue(mockSaveManager.CurrentSave.helperIntroTriggered);

            bool accepted = dialog.AcceptStrangerOffer();
            Assert.IsFalse(accepted, "AcceptStrangerOffer debe rechazar la contratación si ya hay ayudante.");
            Assert.AreEqual(hired.characterID, mockSaveManager.CurrentSave.selectedHelperCharacterID,
                "AcceptStrangerOffer nunca debe reemplazar al ayudante ya contratado.");
        }

        [Test]
        public void TryHireHelper_AllowReplaceFalseBlocksReplacement_WhileStaffReplacementRemainsEnabled()
        {
            List<CharacterSO> friends = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.GreaterOrEqual(friends.Count, 2);
            CharacterSO hired = friends[0];
            CharacterSO replacement = friends[1];
            CharacterOutfit replacementOutfit = HelperIntroDialogUI.ResolveDefaultChefOutfit(replacement);

            mockSaveManager.CurrentSave.selectedHelperCharacterID = hired.characterID;
            mockSaveManager.CurrentSave.helperIntroTriggered = false;

            bool blocked = HelperIntroDialogUI.TryHireHelper(replacement, replacementOutfit, allowReplace: false);
            Assert.IsFalse(blocked);
            Assert.AreEqual(hired.characterID, mockSaveManager.CurrentSave.selectedHelperCharacterID);
            Assert.IsTrue(mockSaveManager.CurrentSave.helperIntroTriggered);

            bool staffReplaced = HelperIntroDialogUI.TryHireHelper(replacement, replacementOutfit);
            Assert.IsTrue(staffReplaced, "El relevo explícito desde StaffMenuUI (allowReplace=true) debe seguir funcionando.");
            Assert.AreEqual(replacement.characterID, mockSaveManager.CurrentSave.selectedHelperCharacterID);
        }

        [Test]
        public void CustomerController_CachesSortingOrderAndCountdown_AndKeepsFeetColliderPhysical()
        {
            var customerGo = Track(new GameObject("Test_Customer"));
            var sr = customerGo.AddComponent<SpriteRenderer>();
            var tex = new Texture2D(16, 16);
            sr.sprite = Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0f), 16f);

            var controller = customerGo.AddComponent<CustomerController>();
            SetPrivateField(controller, "characterRenderer", sr);
            InvokeInstance(controller, "EnsureNavigationPhysics");

            var feet = customerGo.GetComponent<CircleCollider2D>();
            Assert.IsNotNull(feet);
            Assert.IsFalse(feet.isTrigger, "Los pies del cliente deben seguir siendo un colisionador físico (isTrigger = false).");

            InvokeInstance(controller, "EnsureOrderBubbleVisual");
            controller.currentState = CustomerState.WaitingForFood;
            controller.maxPatience = 10f;
            controller.currentPatience = 9.7f;

            InvokeInstance(controller, "Update");
            Assert.AreEqual(9, GetPrivateField<int>(controller, "_lastPatienceCountdownSecond"));

            controller.currentState = CustomerState.Entering;
            customerGo.transform.position = new Vector3(0f, 2f, 0f);
            InvokeInstance(controller, "LateUpdate");
            int firstOrder = sr.sortingOrder;
            Assert.AreEqual(CustomerState.Entering, GetPrivateField<CustomerState>(controller, "_lastSortingState"));

            // Misma posición Y y mismo estado: conserva sortingOrder cacheado.
            InvokeInstance(controller, "LateUpdate");
            Assert.AreEqual(firstOrder, sr.sortingOrder);

            UnityEngine.Object.DestroyImmediate(sr.sprite);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        private GameObject Track(GameObject go)
        {
            createdObjects.Add(go);
            return go;
        }

        private static void TryDeleteFile(string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path))
            {
                File.Delete(path);
            }
        }

        private static void InvokeInstance(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(method, $"No se encontró el método {methodName} en {target.GetType().Name}.");
            method.Invoke(target, args);
        }

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"No se encontró el campo {fieldName} en {target.GetType().Name}.");
            return (T)field.GetValue(target);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(
                fieldName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"No se encontró el campo {fieldName} en {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static T GetStaticField<T>(Type type, string fieldName)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            return field != null ? (T)field.GetValue(null) : default;
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(null, value);
        }

        private static void SetStaticPropertyBacking(Type type, string propName, object value)
        {
            FieldInfo field = type.GetField($"<{propName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null) field.SetValue(null, value);
        }
    }
}
#endif
