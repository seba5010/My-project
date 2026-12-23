#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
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
    /// QA_AYUDANTE_CONTRATACION: contrato de contratar, cambiar y despedir al ayudante.
    /// Cubre WorkerManager + WorkerController + la pantalla PERSONAL (StaffMenuUI) y las
    /// reglas del proyecto: el ayudante siempre es un Friend del elenco (nunca dummy),
    /// sin contrato no hay NPC en cocina, protagonista y ayudante activo no son comensales,
    /// el ayudante anterior vuelve al pool al relevarse y el despido libera reservas.
    /// </summary>
    [TestFixture]
    [Category("L4_12_QA_AYUDANTE_CONTRATACION")]
    public sealed class QaAyudanteContratacionEditModeTests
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

        private readonly List<UnityEngine.Object> created = new List<UnityEngine.Object>();
        private readonly Dictionary<FieldInfo, object> previousStatics = new Dictionary<FieldInfo, object>();

        private MockSaveManager save;
        private WorkerManager workers;
        private StaffMenuUI previousStaff;

        [SetUp]
        public void SetUp()
        {
            previousStaff = StaffMenuUI.Instance;

            // Capturar los originales antes de crear componentes: AddComponent en EditMode
            // podría inicializar singletons y no queremos registrarlos como valor previo.
            Capture(typeof(RuntimeLifecycle), "quitting");
            Capture(typeof(WorkerController), nameof(WorkerController.ShowHelperBubbles));
            Capture(typeof(SaveManager), "_instance");
            Capture(typeof(WorkerManager), "<Instance>k__BackingField");
            Capture(typeof(StaffMenuUI), "<Instance>k__BackingField");
            Capture(typeof(CustomerManager), "<Instance>k__BackingField");
            Capture(typeof(DeliveryCounter), "<Instance>k__BackingField");
            Capture(typeof(PreservationManager), "<Instance>k__BackingField");

            SetStatic(typeof(RuntimeLifecycle), "quitting", false);
            SetStatic(typeof(WorkerController), nameof(WorkerController.ShowHelperBubbles), false);
            SetStatic(typeof(CustomerManager), "<Instance>k__BackingField", null);
            SetStatic(typeof(DeliveryCounter), "<Instance>k__BackingField", null);
            SetStatic(typeof(PreservationManager), "<Instance>k__BackingField", null);
            SetStatic(typeof(StaffMenuUI), "<Instance>k__BackingField", null);

            save = Track(new GameObject("QA_AYUDANTE_CONTRATACION_Save")).AddComponent<MockSaveManager>();
            save.CurrentSave = new SaveData
            {
                selectedPlayerCharacterID = "",
                selectedHelperCharacterID = "",
                helperIntroTriggered = true,
                helperSelectionSkipped = false
            };
            SetStatic(typeof(SaveManager), "_instance", save);

            workers = Track(new GameObject("QA_AYUDANTE_CONTRATACION_Workers")).AddComponent<WorkerManager>();
            SetStatic(typeof(WorkerManager), "<Instance>k__BackingField", workers);
        }

        [TearDown]
        public void TearDown()
        {
            StaffMenuUI staff = StaffMenuUI.Instance;
            if (staff != null && staff != previousStaff)
                UnityEngine.Object.DestroyImmediate(staff.gameObject);

            if (workers != null)
            {
                for (int i = workers.activeWorkers.Count - 1; i >= 0; i--)
                {
                    WorkerController worker = workers.activeWorkers[i];
                    if (worker != null) UnityEngine.Object.DestroyImmediate(worker.gameObject);
                }
                workers.activeWorkers.Clear();
            }

            for (int i = created.Count - 1; i >= 0; i--)
            {
                if (created[i] != null) UnityEngine.Object.DestroyImmediate(created[i]);
            }
            created.Clear();

            foreach (KeyValuePair<FieldInfo, object> entry in previousStatics)
            {
                entry.Key.SetValue(null, entry.Value);
            }
            previousStatics.Clear();
        }

        [Test]
        public void HireFromStaffMenu_CreatesSingleFriendHelper_NotDummy_AndExcludesPlayerAndHelperFromCustomers()
        {
            List<CharacterSO> eligible = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.GreaterOrEqual(eligible.Count, 2, "Se requieren al menos 2 Friends elegibles en Resources/Characters.");
            CharacterSO player = eligible[0];
            save.CurrentSave.selectedPlayerCharacterID = player.characterID;

            StaffMenuUI staff = OpenStaffMenu();
            Assert.IsEmpty(workers.activeWorkers, "Sin ayudante contratado no debe existir ningún NPC en la cocina.");

            var available = GetPrivateField<List<CharacterSO>>(staff, "availableFriends");
            Assert.Greater(available.Count, 0);
            Assert.IsFalse(available.Contains(player), "El protagonista no puede listarse como ayudante.");

            CharacterSO helper = available[0];
            HireFromStaff(staff, helper);

            Assert.AreEqual(helper.characterID, save.CurrentSave.selectedHelperCharacterID);
            Assert.AreEqual(1, workers.activeWorkers.Count, "Debe existir exactamente un ayudante.");
            WorkerController worker = workers.activeWorkers[0];
            Assert.IsNotNull(worker.workerData);
            Assert.AreEqual($"worker_{helper.characterID}", worker.workerData.workerID);

            var appearance = worker.GetComponent<CharacterAppearanceController>();
            Assert.IsNotNull(appearance);
            Assert.AreSame(helper, appearance.CurrentCharacter,
                "El ayudante debe ser el Friend del elenco, nunca un dummy procedimental (AGENTS 4.5).");

            HashSet<string> excluded = ExcludedIdentities(save.CurrentSave);
            Assert.IsTrue(excluded.Contains(player.characterID), "El protagonista no puede aparecer como comensal.");
            Assert.IsTrue(excluded.Contains(helper.characterID), "El ayudante activo no puede aparecer como comensal.");
        }

        [Test]
        public void ChangeHelperFromStaffMenu_ReplacesWorker_AndReturnsPreviousFriendToPool()
        {
            List<CharacterSO> eligible = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.GreaterOrEqual(eligible.Count, 2, "Se requieren al menos 2 Friends elegibles para probar el relevo.");
            CharacterSO first = eligible[0];
            CharacterSO second = eligible[1];

            StaffMenuUI staff = OpenStaffMenu();
            HireFromStaff(staff, first);
            Assert.AreEqual(1, workers.activeWorkers.Count);

            InvokePrivate(staff, "OpenSelectionPanel");
            var available = GetPrivateField<List<CharacterSO>>(staff, "availableFriends");
            Assert.IsFalse(available.Contains(first), "El ayudante activo no debe poder contratarse dos veces.");
            Assert.IsTrue(available.Contains(second), "El segundo Friend debe seguir disponible para el relevo.");

            HireFromStaff(staff, second);

            Assert.AreEqual(second.characterID, save.CurrentSave.selectedHelperCharacterID);
            Assert.AreEqual(1, workers.activeWorkers.Count, "El relevo no debe dejar dos ayudantes activos.");
            var appearance = workers.activeWorkers[0].GetComponent<CharacterAppearanceController>();
            Assert.AreSame(second, appearance.CurrentCharacter);

            HashSet<string> excluded = ExcludedIdentities(save.CurrentSave);
            Assert.IsFalse(excluded.Contains(first.characterID), "El ayudante anterior debe volver al pool de comensales.");
            Assert.IsTrue(excluded.Contains(second.characterID), "El nuevo ayudante queda excluido de comensales.");
        }

        [Test]
        public void Hire_WhenFriendIsVisitingAsCustomer_IsRejected_AndNoNpcSpawns()
        {
            List<CharacterSO> eligible = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.Greater(eligible.Count, 0);
            CharacterSO candidate = eligible[0];

            var customers = Track(new GameObject("QA_AYUDANTE_CONTRATACION_Customers")).AddComponent<CustomerManager>();
            SetStatic(typeof(CustomerManager), "<Instance>k__BackingField", customers);
            var visiting = Track(new GameObject("QA_AYUDANTE_CONTRATACION_Visiting")).AddComponent<CustomerController>();
            visiting.characterAppearance = candidate;
            customers.activeCustomers.Add(visiting);

            bool hired = HelperIntroDialogUI.TryHireHelper(candidate, HelperIntroDialogUI.ResolveDefaultChefOutfit(candidate));

            Assert.IsFalse(hired, "Un Friend que está de comensal no puede contratarse como ayudante.");
            Assert.AreEqual("", save.CurrentSave.selectedHelperCharacterID);
            Assert.IsEmpty(workers.activeWorkers, "No debe duplicarse como NPC de cocina a un comensal activo.");
        }

        [Test]
        public void DismissHelperFromStaffMenu_WithCarriedDish_ReturnsDishToCounter_AndLeavesNoNpc()
        {
            CharacterSO helper = FirstEligibleHelper();
            HireHelperDirect(helper);

            var counter = Track(new GameObject("QA_AYUDANTE_CONTRATACION_Counter")).AddComponent<DeliveryCounter>();
            InvokePrivate(counter, "Awake");
            counter.counterLevel = 1;
            Assert.AreSame(counter, DeliveryCounter.Instance);

            WorkerController worker = workers.activeWorkers[0];
            var dish = Track(new GameObject("QA_AYUDANTE_CONTRATACION_Dish")).AddComponent<DishInstance>();
            dish.isReserved = true;
            dish.transform.SetParent(worker.transform, false);
            worker.carryingDish = dish;

            StaffMenuUI staff = OpenStaffMenu();
            InvokePrivate(staff, "OnDismissHelperClicked");

            Assert.AreEqual("", save.CurrentSave.selectedHelperCharacterID);
            Assert.IsEmpty(workers.activeWorkers, "Al despedir no debe quedar ningún NPC en la cocina.");
            Assert.IsTrue(counter.readyDishes.Contains(dish), "El plato en la mano debe volver al mostrador.");
            Assert.IsFalse(dish.isReserved, "El plato devuelto no debe conservar la reserva.");
            Assert.IsTrue(dish.transform.IsChildOf(counter.transform),
                "El plato no debe quedar colgando del ayudante que se destruye.");
        }

        [Test]
        public void DismissHelperFromStaffMenu_WithReservedOrderTask_ReleasesTableFlags()
        {
            CharacterSO helper = FirstEligibleHelper();
            HireHelperDirect(helper);
            WorkerController worker = workers.activeWorkers[0];

            var table = Track(new GameObject("QA_AYUDANTE_CONTRATACION_Table")).AddComponent<Table>();
            var customer = Track(new GameObject("QA_AYUDANTE_CONTRATACION_Customer")).AddComponent<CustomerController>();
            customer.assignedTable = table;
            customer.currentState = CustomerState.WaitingForOrderTaking;
            Assert.IsTrue(worker.TryReserveOrderTaking(table, customer), "Precondición: reserva de toma de orden.");
            Assert.IsTrue(table.isOrderTakingReserved);

            StaffMenuUI staff = OpenStaffMenu();
            InvokePrivate(staff, "OnDismissHelperClicked");

            Assert.IsFalse(table.isOrderTakingReserved, "Despedir debe liberar la reserva de toma de orden.");
            Assert.IsFalse(table.isCleaningReserved);
            Assert.IsEmpty(workers.activeWorkers);
        }

        [Test]
        public void DismissHelperFromStaffMenu_WhileCleaningTable_RestoresTableToDirty()
        {
            CharacterSO helper = FirstEligibleHelper();
            HireHelperDirect(helper);
            WorkerController worker = workers.activeWorkers[0];

            var table = Track(new GameObject("QA_AYUDANTE_CONTRATACION_CleaningTable")).AddComponent<Table>();
            table.tableState = TableState.Cleaning;
            table.needsCleaning = true;
            table.isCleaningReserved = true;
            SetPrivateField(worker, "currentlyReservedTable", table);

            StaffMenuUI staff = OpenStaffMenu();
            InvokePrivate(staff, "OnDismissHelperClicked");

            Assert.AreEqual(TableState.Dirty, table.tableState,
                "La mesa a medio limpiar debe volver a sucia para no quedar bloqueada.");
            Assert.IsFalse(table.isCleaningReserved);
            Assert.IsEmpty(workers.activeWorkers);
        }

        [Test]
        public void LoadGame_WithHelper_ReusesWorkerAndReleasesStaleReservation_ThenEmptySaveRemovesNpc()
        {
            CharacterSO helper = FirstEligibleHelper();
            save.CurrentSave.selectedHelperCharacterID = helper.characterID;
            save.CurrentSave.helperChefOutfit = HelperIntroDialogUI.ResolveDefaultChefOutfit(helper);
            InvokePrivate(workers, "Start");
            Assert.AreEqual(1, workers.activeWorkers.Count);
            WorkerController worker = workers.activeWorkers[0];

            var table = Track(new GameObject("QA_AYUDANTE_CONTRATACION_LoadTable")).AddComponent<Table>();
            var customer = Track(new GameObject("QA_AYUDANTE_CONTRATACION_LoadCustomer")).AddComponent<CustomerController>();
            customer.assignedTable = table;
            customer.currentState = CustomerState.WaitingForOrderTaking;
            Assert.IsTrue(worker.TryReserveOrderTaking(table, customer));
            Assert.IsTrue(table.isOrderTakingReserved);

            var reloaded = new SaveData
            {
                selectedHelperCharacterID = helper.characterID,
                helperChefOutfit = save.CurrentSave.helperChefOutfit
            };
            save.CurrentSave = reloaded;
            InvokeSaveManager("NotifyLoadGame", reloaded);

            Assert.IsFalse(table.isOrderTakingReserved, "Cargar partida debe liberar las reservas de la sesión anterior.");
            Assert.AreEqual(1, workers.activeWorkers.Count, "La carga no debe duplicar al ayudante.");
            Assert.AreSame(worker, workers.GetActiveHelper(reloaded));

            var withoutHelper = new SaveData();
            save.CurrentSave = withoutHelper;
            InvokeSaveManager("NotifyLoadGame", withoutHelper);

            Assert.IsEmpty(workers.activeWorkers, "Una partida sin ayudante no debe dejar NPC en la cocina.");
        }

        private CharacterSO FirstEligibleHelper()
        {
            List<CharacterSO> eligible = HelperIntroDialogUI.GetEligibleHelperFriends();
            Assert.Greater(eligible.Count, 0, "Debe existir al menos un Friend elegible como ayudante.");
            return eligible[0];
        }

        private void HireHelperDirect(CharacterSO helper)
        {
            save.CurrentSave.selectedPlayerCharacterID = "";
            save.CurrentSave.selectedHelperCharacterID = helper.characterID;
            save.CurrentSave.helperChefOutfit = HelperIntroDialogUI.ResolveDefaultChefOutfit(helper);
            workers.ReconcileHelper(save.CurrentSave);
            Assert.AreEqual(1, workers.activeWorkers.Count, "Precondición: el ayudante debe quedar instanciado.");
        }

        private StaffMenuUI OpenStaffMenu()
        {
            StaffMenuUI.CreateFallbackModal();
            StaffMenuUI staff = StaffMenuUI.Instance;
            Assert.IsNotNull(staff, "Debe crearse la pantalla PERSONAL de respaldo.");
            return staff;
        }

        private void HireFromStaff(StaffMenuUI staff, CharacterSO friend)
        {
            SetPrivateField(staff, "pendingSelectedFriend", friend);
            SetPrivateField(staff, "pendingSelectedOutfit", HelperIntroDialogUI.ResolveDefaultChefOutfit(friend));
            InvokePrivate(staff, "UpdateSelectionDisplay");
            InvokePrivate(staff, "OnConfirmSelectionClicked");
        }

        private static HashSet<string> ExcludedIdentities(SaveData data)
        {
            MethodInfo method = typeof(CustomerManager).GetMethod("GetExcludedDinerIdentities", StaticFlags);
            Assert.IsNotNull(method, "CustomerManager.GetExcludedDinerIdentities no encontrado.");
            return (HashSet<string>)method.Invoke(null, new object[] { data });
        }

        private void InvokeSaveManager(string methodName, params object[] args)
        {
            MethodInfo method = typeof(SaveManager).GetMethod(methodName, InstanceFlags);
            Assert.IsNotNull(method, $"SaveManager.{methodName} no encontrado.");
            method.Invoke(save, args);
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            if (obj != null) created.Add(obj);
            return obj;
        }

        private void Capture(Type type, string fieldName)
        {
            FieldInfo field = type.GetField(fieldName, StaticFlags);
            Assert.IsNotNull(field, $"No se encontró el campo estático {type.Name}.{fieldName}.");
            if (!previousStatics.ContainsKey(field)) previousStatics.Add(field, field.GetValue(null));
        }

        private static void SetStatic(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, StaticFlags);
            Assert.IsNotNull(field, $"No se encontró el campo estático {type.Name}.{fieldName}.");
            field.SetValue(null, value);
        }

        private static T GetPrivateField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, InstanceFlags);
            Assert.IsNotNull(field, $"No se encontró el campo {fieldName} en {target.GetType().Name}.");
            return (T)field.GetValue(target);
        }

        private static void SetPrivateField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, InstanceFlags);
            Assert.IsNotNull(field, $"No se encontró el campo {fieldName} en {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static void InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, InstanceFlags);
            Assert.IsNotNull(method, $"No se encontró el método {methodName} en {target.GetType().Name}.");
            method.Invoke(target, args);
        }
    }
}
#endif
