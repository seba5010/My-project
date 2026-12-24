#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VillaDelChef.Building;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// QA_PERSONAL: Pruebas EditMode de contratación, relevo, despido, uniformes,
    /// exclusión de dummies y elegibilidad de clientes en 02_Restaurant.
    /// </summary>
    [TestFixture]
    [Category("L4_12_QA_PERSONAL")]
    public sealed class PersonalEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;

            public override bool SaveGame() => true;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private const BindingFlags StaticFlags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
        private const BindingFlags InstanceFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private MockSaveManager mockSave;
        private WorkerManager workerManager;
        private CustomerManager customerManager;
        private StaffMenuUI staffMenu;
        private Canvas testCanvas;
        private string tempSavePath;

        [SetUp]
        public void SetUp()
        {
            EscapeRouter.ResetForTests();

            string tempDir = string.IsNullOrEmpty(Application.temporaryCachePath)
                ? Path.GetTempPath()
                : Application.temporaryCachePath;
            tempSavePath = Path.Combine(tempDir, "L4_12_qa_personal_editmode_save.json");
            SaveManager.SetSaveFilePathForTests(tempSavePath);

            DestroyExistingSingleton<SaveManager>(typeof(SaveManager), "_instance");
            DestroyExistingSingleton<WorkerManager>(typeof(WorkerManager), "<Instance>k__BackingField");
            DestroyExistingSingleton<CustomerManager>(typeof(CustomerManager), "<Instance>k__BackingField");
            DestroyExistingSingleton<StaffMenuUI>(typeof(StaffMenuUI), "<Instance>k__BackingField");
            DestroyExistingSingleton<HelperIntroDialogUI>(typeof(HelperIntroDialogUI), "<Instance>k__BackingField");

            SetStaticField(typeof(RuntimeLifecycle), "quitting", false);
            SetStaticField(typeof(SaveManager), "_applicationQuitting", false);
            SetStaticField(typeof(WorkerController), nameof(WorkerController.ShowHelperBubbles), false);

            // Crear GameObjects inactivos para no disparar Awake (DontDestroyOnLoad) en managers.
            var saveGo = Track(new GameObject("PersonalTest_MockSave"));
            saveGo.SetActive(false);
            mockSave = saveGo.AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData
            {
                selectedPlayerCharacterID = "alex",
                selectedHelperCharacterID = "",
                helperChefOutfit = CharacterOutfit.ChefWhite,
                helperIntroTriggered = true,
                helperSelectionSkipped = false,
                coins = 50000
            };
            SetStaticField(typeof(SaveManager), "_instance", mockSave);
            InvokePrivateMethod(mockSave, "OnEnable");

            var workerGo = Track(new GameObject("PersonalTest_WorkerManager"));
            workerGo.SetActive(false);
            workerManager = workerGo.AddComponent<WorkerManager>();
            workerManager.activeWorkers = new List<WorkerController>();
            SetStaticField(typeof(WorkerManager), "<Instance>k__BackingField", workerManager);

            var customerGo = Track(new GameObject("PersonalTest_CustomerManager"));
            customerGo.SetActive(false);
            customerManager = customerGo.AddComponent<CustomerManager>();
            customerManager.activeCustomers = new List<CustomerController>();
            customerManager.availableFriends = new List<CharacterSO>();
            SetStaticField(typeof(CustomerManager), "<Instance>k__BackingField", customerManager);

            var canvasGo = Track(new GameObject("PersonalTest_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)));
            testCanvas = canvasGo.GetComponent<Canvas>();
            testCanvas.renderMode = RenderMode.ScreenSpaceOverlay;

            var staffGo = Track(new GameObject("PersonalTest_StaffMenuUI"));
            staffGo.SetActive(false);
            staffGo.transform.SetParent(canvasGo.transform, false);
            staffMenu = staffGo.AddComponent<StaffMenuUI>();
            SetStaticField(typeof(StaffMenuUI), "<Instance>k__BackingField", staffMenu);
            InvokePrivateMethod(staffMenu, "OnEnable");
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                EscapeRouter.ResetForTests();

                if (workerManager != null && workerManager.activeWorkers != null)
                {
                    for (int i = workerManager.activeWorkers.Count - 1; i >= 0; i--)
                    {
                        var w = workerManager.activeWorkers[i];
                        if (w != null) UnityEngine.Object.DestroyImmediate(w.gameObject);
                    }
                    workerManager.activeWorkers.Clear();
                }

                for (int i = createdObjects.Count - 1; i >= 0; i--)
                {
                    if (createdObjects[i] != null)
                    {
                        UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                    }
                }
                createdObjects.Clear();
            }
            finally
            {
                SetStaticField(typeof(StaffMenuUI), "<Instance>k__BackingField", null);
                SetStaticField(typeof(HelperIntroDialogUI), "<Instance>k__BackingField", null);
                SetStaticField(typeof(CustomerManager), "<Instance>k__BackingField", null);
                SetStaticField(typeof(WorkerManager), "<Instance>k__BackingField", null);
                SetStaticField(typeof(SaveManager), "_instance", null);
                SaveManager.SetSaveFilePathForTests(null);
                TryDeleteFile(tempSavePath);
                TryDeleteFile(tempSavePath + ".bak");
            }
        }

        [Test]
        public void HireHelper_DoesNotDoubleChargeOrRequireNegativeBalance_AndInstantiatesSingleCastHelper()
        {
            var friends = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.GreaterOrEqual(friends.Count, 1, "Debe existir al menos un Friend elegible en Resources/Characters.");

            CharacterSO candidate = friends[0];
            int coinsBefore = mockSave.CurrentSave.coins;

            bool hired = HelperIntroDialogUI.TryHireHelper(candidate, CharacterOutfit.ChefWhite);
            Assert.IsTrue(hired, "La contratación del ayudante debe completarse correctamente.");
            Assert.AreEqual(coinsBefore, mockSave.CurrentSave.coins, "La contratación de Friend no debe cobrar oro ni duplicar cobros.");
            Assert.AreEqual(candidate.characterID, mockSave.CurrentSave.selectedHelperCharacterID);
            Assert.AreEqual(1, workerManager.activeWorkers.Count, "Debe existir exactamente un ayudante activo en cocina.");

            WorkerController active = workerManager.GetActiveHelper(mockSave.CurrentSave);
            Assert.IsNotNull(active);
            Assert.AreEqual($"worker_{candidate.characterID}", active.workerData.workerID);

            var appearance = active.GetComponent<CharacterAppearanceController>();
            Assert.IsNotNull(appearance);
            Assert.AreEqual(candidate, appearance.CurrentCharacter);
            Assert.AreEqual(CharacterOutfit.ChefWhite, appearance.CurrentOutfit);
        }

        [Test]
        public void ReconcileHelper_WithoutHiredHelper_LeavesNoNpcInKitchen_AndRejectsDummies()
        {
            // Dummy de escena debe desactivarse si no está gestionado por WorkerManager.
            var dummyTomas = Track(new GameObject("Worker_Tomas"));
            dummyTomas.SetActive(true);
            RestaurantBootstrap.DisableRestaurantSceneDummyWorkers();
            Assert.IsFalse(dummyTomas.activeSelf, "Worker_Tomas dummy debe desactivarse.");

            // SpawnWorker con un WorkerSO dummy no debe crear NPC si no hay ayudante contratado.
            var dummySO = Track(ScriptableObject.CreateInstance<WorkerSO>());
            dummySO.workerID = "worker_tomas";
            workerManager.SpawnWorker(dummySO, new Vector2Int(16, 4));
            Assert.AreEqual(0, workerManager.activeWorkers.Count, "Sin ayudante contratado no debe haber NPC en cocina.");

            // ReconcileHelper sin selectedHelperCharacterID debe limpiar cualquier worker previo.
            mockSave.CurrentSave.selectedHelperCharacterID = "";
            workerManager.ReconcileHelper(mockSave.CurrentSave);
            Assert.AreEqual(0, workerManager.activeWorkers.Count);
        }

        [Test]
        public void ChangeAndDismissHelper_DespawnsPreviousWorker_ReleasesReservations_AndRestoresCustomerEligibility()
        {
            var friends = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.GreaterOrEqual(friends.Count, 2, "Se requieren al menos 2 Friends elegibles para probar relevo.");

            CharacterSO first = friends[0];
            CharacterSO second = friends[1];

            Assert.IsTrue(HelperIntroDialogUI.TryHireHelper(first, CharacterOutfit.ChefWhite));
            WorkerController firstWorker = workerManager.GetActiveHelper(mockSave.CurrentSave);
            Assert.IsNotNull(firstWorker);

            // Simular reserva de mesa y plato en el primer ayudante antes del relevo.
            var tableGo = Track(new GameObject("PersonalTest_Table"));
            var table = tableGo.AddComponent<Table>();
            table.tableState = TableState.Cleaning;
            table.isCleaningReserved = true;

            var dishGo = Track(new GameObject("PersonalTest_Dish"));
            var dish = dishGo.AddComponent<DishInstance>();
            dish.isReserved = true;

            SetPrivateField(firstWorker, "currentlyReservedTable", table);
            SetPrivateField(firstWorker, "currentlyReservedDish", dish);

            // Verificar exclusión del pool de clientes mientras first es ayudante y alex es jugador.
            var eligibleAsCustomers = (List<string>)InvokePrivateMethod(customerManager, "GetEligibleFriendIds");
            CollectionAssert.DoesNotContain(eligibleAsCustomers, "alex", "El protagonista debe quedar excluido del pool de clientes.");
            CollectionAssert.DoesNotContain(eligibleAsCustomers, first.characterID, "El ayudante activo debe quedar excluido del pool de clientes.");

            // Cambiar al segundo ayudante mediante StaffMenuUI.
            SetPrivateField(staffMenu, "pendingSelectedFriend", second);
            SetPrivateField(staffMenu, "pendingSelectedOutfit", CharacterOutfit.ChefBlack);
            InvokePrivateMethod(staffMenu, "OnConfirmSelectionClicked");

            Assert.AreEqual(1, workerManager.activeWorkers.Count, "No deben quedar ayudantes duplicados tras el relevo.");
            Assert.IsTrue(firstWorker == null, "El GameObject del ayudante anterior debe destruirse al cambiarlo.");
            Assert.IsFalse(table.isCleaningReserved, "La reserva de mesa del ayudante anterior debe liberarse.");
            Assert.AreEqual(TableState.Dirty, table.tableState, "La mesa en limpieza reservada debe volver a Dirty.");
            Assert.IsFalse(dish.isReserved, "La reserva de plato del ayudante anterior debe liberarse.");

            WorkerController secondWorker = workerManager.GetActiveHelper(mockSave.CurrentSave);
            Assert.IsNotNull(secondWorker);
            Assert.AreEqual($"worker_{second.characterID}", secondWorker.workerData.workerID);

            var secondAppearance = secondWorker.GetComponent<CharacterAppearanceController>();
            Assert.AreEqual(CharacterOutfit.ChefBlack, secondAppearance.CurrentOutfit);

            // El primer ayudante debe volver a ser elegible como cliente; el segundo queda excluido.
            eligibleAsCustomers = (List<string>)InvokePrivateMethod(customerManager, "GetEligibleFriendIds");
            CollectionAssert.Contains(eligibleAsCustomers, first.characterID, "El ayudante anterior debe volver al pool de clientes.");
            CollectionAssert.DoesNotContain(eligibleAsCustomers, second.characterID, "El nuevo ayudante activo debe quedar excluido del pool de clientes.");

            // Despedir al segundo ayudante desde StaffMenuUI.
            InvokePrivateMethod(staffMenu, "OnDismissHelperClicked");
            Assert.AreEqual("", mockSave.CurrentSave.selectedHelperCharacterID);
            Assert.AreEqual(0, workerManager.activeWorkers.Count, "Tras despedir al ayudante no debe quedar ningún NPC en cocina.");
            Assert.IsTrue(secondWorker == null, "El GameObject del ayudante despedido debe destruirse.");

            eligibleAsCustomers = (List<string>)InvokePrivateMethod(customerManager, "GetEligibleFriendIds");
            CollectionAssert.Contains(eligibleAsCustomers, second.characterID, "El ayudante despedido debe volver a ser cliente elegible.");
        }

        [Test]
        public void HelperChefOutfits_RejectNormalOutfit_AndSwitchBetweenBlackAndWhite()
        {
            var friends = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.GreaterOrEqual(friends.Count, 1);
            CharacterSO candidate = friends[0];

            // Rechazar uniforme Normal para ayudante.
            bool hiredNormal = HelperIntroDialogUI.TryHireHelper(candidate, CharacterOutfit.Normal);
            Assert.IsFalse(hiredNormal, "No debe permitirse contratar ayudante con uniforme Normal.");
            Assert.AreEqual(0, workerManager.activeWorkers.Count);

            CharacterOutfit initialOutfit = candidate.HasCompleteOutfit(CharacterOutfit.ChefWhite)
                ? CharacterOutfit.ChefWhite
                : CharacterOutfit.ChefBlack;
            Assert.IsTrue(HelperIntroDialogUI.TryHireHelper(candidate, initialOutfit));

            WorkerController worker = workerManager.GetActiveHelper(mockSave.CurrentSave);
            Assert.IsNotNull(worker);
            var appearance = worker.GetComponent<CharacterAppearanceController>();
            Assert.AreEqual(initialOutfit, appearance.CurrentOutfit);

            CharacterOutfit otherOutfit = initialOutfit == CharacterOutfit.ChefWhite
                ? CharacterOutfit.ChefBlack
                : CharacterOutfit.ChefWhite;
            if (candidate.HasCompleteOutfit(otherOutfit))
            {
                InvokePrivateMethod(staffMenu, "SetCurrentHelperOutfit", otherOutfit);
                Assert.AreEqual(otherOutfit, mockSave.CurrentSave.helperChefOutfit);
                Assert.AreEqual(otherOutfit, appearance.CurrentOutfit);
            }
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) createdObjects.Add(obj);
            return obj;
        }

        private static void DestroyExistingSingleton<T>(Type ownerType, string fieldName) where T : Component
        {
            var field = ownerType.GetField(fieldName, StaticFlags);
            if (field == null) return;
            var existing = field.GetValue(null) as Component;
            if (existing != null)
            {
                UnityEngine.Object.DestroyImmediate(existing.gameObject);
            }
            field.SetValue(null, null);
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            var field = type.GetField(fieldName, StaticFlags);
            if (field != null) field.SetValue(null, value);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            Type t = target.GetType();
            while (t != null)
            {
                var field = t.GetField(fieldName, InstanceFlags);
                if (field != null)
                {
                    field.SetValue(target, value);
                    return;
                }
                t = t.BaseType;
            }
            Assert.Fail($"Campo no encontrado por reflexión: {target.GetType().Name}.{fieldName}");
        }

        private static object InvokePrivateMethod(object target, string methodName, params object[] args)
        {
            Type t = target.GetType();
            while (t != null)
            {
                var method = t.GetMethod(methodName, InstanceFlags);
                if (method != null)
                {
                    return method.Invoke(target, args);
                }
                t = t.BaseType;
            }
            Assert.Fail($"Método no encontrado por reflexión: {target.GetType().Name}.{methodName}");
            return null;
        }

        private static void TryDeleteFile(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch
            {
                // Ignorar en limpieza temporal
            }
        }
    }
}
#endif
