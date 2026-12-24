#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    [Category("REV_PERSONAL_APERTURA_AYUDANTE")]
    public sealed class RevPersonalAperturaEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            public override SaveData CurrentSave { get; set; } = new SaveData();
            public override SaveData SaveData => CurrentSave;
            public override bool SaveGame() => true;
            public override void RequestSaveSoon(string reason) { }
        }

        private const BindingFlags Private = BindingFlags.NonPublic | BindingFlags.Instance;
        private readonly Dictionary<FieldInfo, object> saved = new Dictionary<FieldInfo, object>();
        private GameObject root;
        private MockSaveManager save;
        private float scale;

        private void Replace<T>(object value, string name = "<Instance>k__BackingField")
        {
            var field = typeof(T).GetField(name, BindingFlags.Static | BindingFlags.NonPublic);
            saved.Add(field, field.GetValue(null));
            field.SetValue(null, value);
        }

        private static void Set(object target, string name, object value) =>
            target.GetType().GetField(name, Private).SetValue(target, value);

        private GameObject Child(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root.transform);
            return go;
        }

        [SetUp]
        public void SetUp()
        {
            scale = Time.timeScale;
            Time.timeScale = 1f;
            EscapeRouter.ResetForTests();
            root = new GameObject("RevPersonal");
            save = root.AddComponent<MockSaveManager>();
            Replace<SaveManager>(save, "_instance");
            Replace<SaveManager>(false, "_applicationQuitting");
            Replace<CustomerManager>(null);
            Replace<WorkerManager>(null);
            save.CurrentSave.selectedHelperCharacterID = "";
            save.CurrentSave.selectedPlayerCharacterID = "";
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(root);
            foreach (var pair in saved) pair.Key.SetValue(null, pair.Value);
            saved.Clear();
            EscapeRouter.ResetForTests();
            Time.timeScale = scale;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void CierreTelefonoLiberaPersonalYPausa(bool disable)
        {
            var phone = root.AddComponent<PhoneUIController>();
            Replace<PhoneUIController>(phone, "active");
            Set(phone, "opened", true);
            EscapeRouter.Register(phone, phone.ForceClosePhone);
            Assert.IsTrue(StaffMenuUI.IsBlockedFromOpening());
            Assert.IsFalse(EscapeRouter.TryConsume(EscapePriority.Pause, true));
            if (disable) typeof(PhoneUIController).GetMethod("OnDisable", Private).Invoke(phone, null);
            else phone.ForceClosePhone();
            Assert.IsFalse(phone.BlocksWorldInput);
            Assert.IsFalse(StaffMenuUI.IsBlockedFromOpening());
            Assert.AreEqual(0, EscapeRouter.BackStackCount);
            Assert.IsTrue(EscapeRouter.TryConsume(EscapePriority.Pause, true));
        }

        [Test]
        public void AtrasCierraPersonalYFondoSinPausarEnElMismoFrame()
        {
            var staff = root.AddComponent<StaffMenuUI>();
            var fondo = Child("Fondo");
            Set(staff, "menuRoot", Child("Personal"));
            Set(staff, "backdropRoot", fondo);
            EscapeRouter.Register(staff, staff.Close);
            Assert.IsTrue(EscapeRouter.HandleBackPress(true));
            Assert.IsFalse(staff.IsOpen);
            Assert.IsFalse(fondo.activeSelf);
            Assert.IsFalse(EscapeRouter.TryConsume(EscapePriority.Pause, true));
        }

        [Test]
        public void RelojRecargaMedianocheYAvanzaTrasCerrarTelefono()
        {
            var clock = root.AddComponent<WorldClockManager>();
            save.CurrentSave.worldClockInitialized = true;
            save.CurrentSave.gameTimeMinutes = 0;
            clock.ReloadFromSave();
            Assert.AreEqual(0, clock.CurrentMinutesOfDay);
            var phone = root.AddComponent<PhoneUIController>();
            Set(phone, "opened", true);
            phone.ForceClosePhone();
            Time.timeScale = 0f;
            Assert.IsFalse(clock.ShouldTickClock());
            Time.timeScale = 1f;
            Assert.IsTrue(clock.ShouldTickClock());
            Set(clock, "minuteTimer", clock.realSecondsPerGameMinute);
            typeof(WorldClockManager).GetMethod("Update", Private).Invoke(clock, null);
            Assert.AreEqual(1, clock.CurrentMinutesOfDay);
        }

        [Test]
        public void ClosedNoLiberaUnPlatoReasignadoTrasElWatchdog()
        {
            var manager = root.AddComponent<WorkerManager>();
            var worker = Child("Worker").AddComponent<WorkerController>();
            manager.activeWorkers.Add(worker);
            var dish = Child("Dish").AddComponent<DishInstance>();
            dish.isReserved = true;
            Set(worker, "currentlyReservedDish", dish);
            manager.ReleaseAllWorkerReservations();
            Assert.IsFalse(dish.isReserved);
            dish.isReserved = true;
            manager.HandleOperatingPhaseChanged(RestaurantOperatingState.Closed);
            Assert.IsTrue(dish.isReserved);
        }

        [TestCase("sofía", "SOFÍA", CharacterOutfit.ChefWhite)]
        [TestCase("Tomás", "TOMÁS", CharacterOutfit.ChefBlack)]
        public void SoloExcluyeAlJugadorConElMismoId(string id, string player, CharacterOutfit outfit)
        {
            var candidate = Object.Instantiate(Resources.Load<CharacterSO>("Characters/alex"));
            try
            {
                candidate.characterID = id;
                save.CurrentSave.selectedPlayerCharacterID = player;
                Assert.IsFalse(HelperIntroDialogUI.TryHireHelper(candidate, outfit));
                save.CurrentSave.selectedPlayerCharacterID = "alex";
                Assert.IsTrue(HelperIntroDialogUI.TryHireHelper(candidate, outfit));
                Assert.AreEqual(id, save.CurrentSave.selectedHelperCharacterID);
                Assert.AreEqual(outfit, save.CurrentSave.helperChefOutfit);
            }
            finally { Object.DestroyImmediate(candidate); }
        }

        [Test]
        public void InvitacionApareceUnaVezYSigueEnSeleccionAlReintentar()
        {
            var dialog = root.AddComponent<HelperIntroDialogUI>();
            Replace<HelperIntroDialogUI>(dialog);
            var modal = Child("Modal");
            var invite = Child("Invite");
            Set(dialog, "modalRoot", modal);
            Set(dialog, "invitePanel", invite);
            modal.SetActive(false);
            invite.SetActive(false);
            save.CurrentSave.helperIntroTriggered = false;
            save.CurrentSave.helperSelectionSkipped = false;
            HelperIntroDialogUI.ShowIfAvailable();
            Assert.IsTrue(dialog.IsModalVisible && invite.activeSelf);
            invite.SetActive(false);
            HelperIntroDialogUI.ShowIfAvailable();
            Assert.IsFalse(invite.activeSelf);
        }
    }
}
#endif
