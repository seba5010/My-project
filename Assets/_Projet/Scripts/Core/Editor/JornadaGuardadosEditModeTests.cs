#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    public sealed class JornadaGuardadosEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            public override SaveData CurrentSave { get; set; } = new SaveData { hasStartedGame = true };
            public override SaveData SaveData => CurrentSave;
            public int Writes;
            public int Marks;
            public override void MarkDirty()
            {
                Marks++;
                isSaveDirty = true;
            }
            public override bool SaveGame()
            {
                Writes++;
                isSaveDirty = false;
                return true;
            }
        }

        private const BindingFlags Members = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance;
        private static readonly FieldInfo Singleton = typeof(SaveManager).GetField("_instance",
            BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static);
        private object previous;
        private GameObject root;
        private MockSaveManager manager;

        [SetUp]
        public void SetUp()
        {
            previous = Singleton.GetValue(null);
            root = new GameObject("JornadaGuardados");
            root.SetActive(false);
            manager = root.AddComponent<MockSaveManager>();
            Singleton.SetValue(null, manager);
        }

        [TearDown]
        public void TearDown()
        {
            Singleton.SetValue(null, previous);
            Object.DestroyImmediate(root);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ServicioNormal_DifiereEscritura(bool contratado)
        {
            var data = manager.CurrentSave;
            if (contratado)
            {
                data.selectedHelperCharacterID = "test_helper";
                data.helperIntroTriggered = true;
            }
            var customers = root.AddComponent<CustomerManager>();
            var serve = typeof(CustomerManager).GetMethod("HandleCustomerServed", Members);
            serve.Invoke(customers, new object[] { null, false });
            Assert.IsFalse(manager.isSaveDirty);
            serve.Invoke(customers, new object[] { null, true });
            serve.Invoke(customers, new object[] { null, true });
            Assert.AreEqual(2, data.customersServedTotal);
            Assert.AreEqual(0, manager.Writes);
            Assert.IsTrue(manager.isSaveDirty);
            Assert.AreEqual(true, typeof(SaveManager).GetField("saveSoonPending", Members).GetValue(manager));
        }

        [Test]
        public void AyudanteContratado_GuardaSoloAlCorregirInvitacion()
        {
            manager.CurrentSave.selectedHelperCharacterID = "test_helper";
            manager.CurrentSave.helperIntroTriggered = false;
            var customers = root.AddComponent<CustomerManager>();
            var serve = typeof(CustomerManager).GetMethod("HandleCustomerServed", Members);
            serve.Invoke(customers, new object[] { null, true });
            Assert.IsTrue(manager.CurrentSave.helperIntroTriggered);
            Assert.AreEqual(1, manager.Writes);
            serve.Invoke(customers, new object[] { null, true });
            Assert.AreEqual(1, manager.Writes);
            Assert.IsTrue(manager.isSaveDirty);
        }

        internal static void LoadClock(WorldClockManager clock) =>
            typeof(WorldClockManager).GetMethod("LoadClockFromSave", Members).Invoke(clock, null);

        [TestCase(false, 540)]
        public void Reloj_SoloMarcaAlMigrar(bool inicializado, int minutos)
        {
            var data = manager.CurrentSave;
            data.worldClockInitialized = inicializado;
            data.gameTimeMinutes = 0;
            data.dayTimeSeconds = 0f;
            var clock = root.AddComponent<WorldClockManager>();
            LoadClock(clock);
            Assert.AreEqual(minutos, clock.CurrentMinutesOfDay);
            Assert.AreEqual(minutos, data.gameTimeMinutes);
            Assert.IsTrue(data.worldClockInitialized);
            Assert.AreEqual(!inicializado, manager.isSaveDirty);
            manager.isSaveDirty = false;
            LoadClock(clock);
            Assert.IsFalse(manager.isSaveDirty);
            Assert.AreEqual(inicializado ? 0 : 1, manager.Marks);
            Assert.AreEqual(0, manager.Writes);
        }
    }
}
#endif
