#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.NPC;

namespace VillaDelChef.Core.Editor
{
    [TestFixture]
    public sealed class VendorResidentialPathValidationTests
    {
        private GameObject testRoot;
        private List<GameObject> createdObjects = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            testRoot = new GameObject("VendorValidation_Root");
            createdObjects.Add(testRoot);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in createdObjects)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
            createdObjects.Clear();
        }

        [Test]
        public void VendorSchedule_FSM_StatesTransitionCleanlyWithoutLeakingTrading()
        {
            GameObject vendorBuildingGO = new GameObject("TestBuilding_Sofia", typeof(VendorBuilding), typeof(VendorScheduleController));
            createdObjects.Add(vendorBuildingGO);

            var schedule = vendorBuildingGO.GetComponent<VendorScheduleController>();
            schedule.openAtMinute = 360;  // 06:00
            schedule.closeAtMinute = 1230; // 20:30

            // Marcar inicializado
            var initField = typeof(VendorScheduleController).GetField("initialized",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            initField.SetValue(schedule, true);

            // Estado inicial AtHome fuera de horario
            schedule.SetTrading(false);
            Assert.AreEqual(VendorScheduleController.ScheduleState.Closing, schedule.State);
            Assert.IsFalse(schedule.IsTradingOpen, "No debe permitir comercio mientras está cerrando");

            // Simular tick a las 10:00 (600 min) -> Apertura
            var clockMethod = typeof(VendorScheduleController).GetMethod("ClockTick",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            clockMethod.Invoke(schedule, new object[] { 10, 0, "day" });

            Assert.AreEqual(VendorScheduleController.ScheduleState.Working, schedule.State);
            Assert.IsTrue(schedule.IsTradingOpen, "El comercio debe estar abierto en horario diurno");

            // Simular tick a las 22:00 (1320 min) -> Cierre
            clockMethod.Invoke(schedule, new object[] { 22, 0, "night" });
            Assert.AreEqual(VendorScheduleController.ScheduleState.AtHome, schedule.State);
            Assert.IsFalse(schedule.IsTradingOpen, "El comercio debe cerrarse al llegar la noche");
        }

        [Test]
        public void VendorSchedule_MissingHomeRoute_DoesNotHangInInfiniteLoop()
        {
            GameObject vendorBuildingGO = new GameObject("TestBuilding_NoRoute", typeof(VendorBuilding), typeof(VendorScheduleController));
            createdObjects.Add(vendorBuildingGO);

            var schedule = vendorBuildingGO.GetComponent<VendorScheduleController>();
            schedule.homeEntrance = null;
            schedule.shopEntrance = null;
            Assert.IsFalse(schedule.HasHomeRoute);

            var initField = typeof(VendorScheduleController).GetField("initialized",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            initField.SetValue(schedule, true);

            var clockMethod = typeof(VendorScheduleController).GetMethod("ClockTick",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);

            // Tick de apertura sin ruta
            clockMethod.Invoke(schedule, new object[] { 8, 0, "morning" });
            Assert.AreEqual(VendorScheduleController.ScheduleState.Working, schedule.State);
            Assert.IsTrue(schedule.IsTradingOpen);

            // Tick de cierre sin ruta
            clockMethod.Invoke(schedule, new object[] { 23, 0, "night" });
            Assert.AreEqual(VendorScheduleController.ScheduleState.AtHome, schedule.State);
            Assert.IsFalse(schedule.IsTradingOpen);
        }

        [Test]
        public void VendorSchedule_AllSevenCanonicalVendors_HaveDefinedHomeCoordinates()
        {
            string[] vendors = new string[] { "amelia", "bruno", "elena", "lucas", "marina", "sofia", "tomas" };
            var method = typeof(VendorNPCAssetBinder).GetMethod("GetCanonicalCasonaPosition",
                System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);

            Assert.IsNotNull(method, "GetCanonicalCasonaPosition debe existir en VendorNPCAssetBinder");

            foreach (string v in vendors)
            {
                Vector3 pos = (Vector3)method.Invoke(null, new object[] { v });
                Assert.That(pos.x, Is.GreaterThan(0f), $"Coordenada X para {v} debe ser positiva en Vicuña.");
                Assert.That(pos.y, Is.InRange(-20f, 50f), $"Coordenada Y para {v} debe estar en el rango de calles de Vicuña.");
            }
        }
    }
}
#endif
