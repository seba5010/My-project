using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Tests.Editor
{
    public class MilagrosR34EditModeTests
    {
        private GameObject managerGo;
        private MiracleManager manager;
        private GameObject saveGo;
        private MiracleSO testMiracle;

        private readonly List<Action<int>> pointsHandlers = new List<Action<int>>();
        private readonly List<Action<MiracleSO>> unlockedHandlers = new List<Action<MiracleSO>>();
        private readonly List<Action<MiracleSO>> equippedHandlers = new List<Action<MiracleSO>>();
        private readonly List<Action<MiracleSO>> unequippedHandlers = new List<Action<MiracleSO>>();

        [SetUp]
        public void SetUp()
        {
            managerGo = new GameObject("MiracleManager_R34Test");
            manager = managerGo.AddComponent<MiracleManager>();
            MiracleManager.SetInstanceForTesting(manager);

            testMiracle = ScriptableObject.CreateInstance<MiracleSO>();
            testMiracle.miracleID = "test_miracle_r34";
            testMiracle.miracleName = "Milagro Prueba R34";
            testMiracle.miraclePointsCost = 10;
            testMiracle.unlockFeat = MiracleSO.MiracleFeat.NivelAlcanzado;
            testMiracle.unlockFeatTarget = 5;
            manager.allMiracles.Add(testMiracle);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                foreach (var h in pointsHandlers)
                    MiracleManager.OnMiraclePointsChanged -= h;
                pointsHandlers.Clear();

                foreach (var h in unlockedHandlers)
                    MiracleManager.OnMiracleUnlocked -= h;
                unlockedHandlers.Clear();

                foreach (var h in equippedHandlers)
                    MiracleManager.OnMiracleEquipped -= h;
                equippedHandlers.Clear();

                foreach (var h in unequippedHandlers)
                    MiracleManager.OnMiracleUnequipped -= h;
                unequippedHandlers.Clear();
            }
            finally
            {
                MiracleManager.SetInstanceForTesting(null);

                var instanceField = typeof(SaveManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
                if (instanceField != null)
                    instanceField.SetValue(null, null);

                if (testMiracle != null)
                    UnityEngine.Object.DestroyImmediate(testMiracle);

                if (managerGo != null)
                    UnityEngine.Object.DestroyImmediate(managerGo);

                if (saveGo != null)
                    UnityEngine.Object.DestroyImmediate(saveGo);
            }
        }

        [Test]
        public void OnMiraclePointsChanged_AddMiraclePoints_IsolatesSubscriberException()
        {
            bool secondCalled = false;
            int receivedPoints = -1;

            Action<int> throwingHandler = _ => throw new InvalidOperationException("Fallo simulado R34");
            Action<int> normalHandler = pts =>
            {
                secondCalled = true;
                receivedPoints = pts;
            };

            pointsHandlers.Add(throwingHandler);
            pointsHandlers.Add(normalHandler);
            MiracleManager.OnMiraclePointsChanged += throwingHandler;
            MiracleManager.OnMiraclePointsChanged += normalHandler;

            LogAssert.Expect(
                LogType.Warning,
                new Regex(@"\[GameEvents\] Excepcion aislada en suscriptor de OnMiraclePointsChanged:.*Fallo simulado R34")
            );

            manager.AddMiraclePoints(25);

            Assert.IsTrue(secondCalled, "El segundo suscriptor de OnMiraclePointsChanged debe ejecutarse aunque el primero lance excepcion.");
            Assert.AreEqual(25, receivedPoints);
        }

        [Test]
        public void OnMiraclePointsChanged_TryUnlockMiracle_IsolatesSubscriberException()
        {
            manager.AddMiraclePoints(15);

            bool secondCalled = false;
            int receivedPoints = -1;

            Action<int> throwingHandler = _ => throw new InvalidOperationException("Fallo simulado R34 unlock");
            Action<int> normalHandler = pts =>
            {
                secondCalled = true;
                receivedPoints = pts;
            };

            pointsHandlers.Add(throwingHandler);
            pointsHandlers.Add(normalHandler);
            MiracleManager.OnMiraclePointsChanged += throwingHandler;
            MiracleManager.OnMiraclePointsChanged += normalHandler;

            LogAssert.Expect(
                LogType.Warning,
                new Regex(@"\[GameEvents\] Excepcion aislada en suscriptor de OnMiraclePointsChanged:.*Fallo simulado R34 unlock")
            );

            bool unlocked = manager.TryUnlockMiracle(testMiracle.miracleID);

            Assert.IsTrue(unlocked);
            Assert.IsTrue(secondCalled, "El segundo suscriptor de OnMiraclePointsChanged debe ejecutarse tras TryUnlockMiracle.");
            Assert.AreEqual(5, receivedPoints);
        }

        [Test]
        public void OnMiracleUnlocked_EvaluateFeatUnlocks_IsolatesSubscriberException()
        {
            saveGo = new GameObject("SaveManager_R34Test");
            var saveManager = saveGo.AddComponent<SaveManager>();
            var save = new SaveData { level = 5 };
            saveManager.CurrentSave = save;

            var instanceField = typeof(SaveManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(instanceField);
            instanceField.SetValue(null, saveManager);

            bool secondCalled = false;
            MiracleSO receivedMiracle = null;

            Action<MiracleSO> throwingHandler = _ => throw new InvalidOperationException("Fallo simulado R34 feat");
            Action<MiracleSO> normalHandler = m =>
            {
                secondCalled = true;
                receivedMiracle = m;
            };

            unlockedHandlers.Add(throwingHandler);
            unlockedHandlers.Add(normalHandler);
            MiracleManager.OnMiracleUnlocked += throwingHandler;
            MiracleManager.OnMiracleUnlocked += normalHandler;

            LogAssert.Expect(
                LogType.Warning,
                new Regex(@"\[GameEvents\] Excepcion aislada en suscriptor de OnMiracleUnlocked:.*Fallo simulado R34 feat")
            );

            List<string> unlocked = manager.EvaluateFeatUnlocks();

            Assert.AreEqual(1, unlocked.Count);
            Assert.IsTrue(secondCalled, "El segundo suscriptor de OnMiracleUnlocked debe ejecutarse aunque el primero lance excepcion.");
            Assert.AreSame(testMiracle, receivedMiracle);
        }

        [Test]
        public void OnMiracleEquipped_EquipMiracle_IsolatesSubscriberException()
        {
            manager.AddMiraclePoints(10);
            Assert.IsTrue(manager.TryUnlockMiracle(testMiracle.miracleID));

            bool secondCalled = false;
            MiracleSO receivedMiracle = null;

            Action<MiracleSO> throwingHandler = _ => throw new InvalidOperationException("Fallo simulado R34 equip");
            Action<MiracleSO> normalHandler = m =>
            {
                secondCalled = true;
                receivedMiracle = m;
            };

            equippedHandlers.Add(throwingHandler);
            equippedHandlers.Add(normalHandler);
            MiracleManager.OnMiracleEquipped += throwingHandler;
            MiracleManager.OnMiracleEquipped += normalHandler;

            LogAssert.Expect(
                LogType.Warning,
                new Regex(@"\[GameEvents\] Excepcion aislada en suscriptor de OnMiracleEquipped:.*Fallo simulado R34 equip")
            );

            bool equipped = manager.EquipMiracle(testMiracle.miracleID);

            Assert.IsTrue(equipped);
            Assert.IsTrue(secondCalled, "El segundo suscriptor de OnMiracleEquipped debe ejecutarse aunque el primero lance excepcion.");
            Assert.AreSame(testMiracle, receivedMiracle);
        }

        [Test]
        public void OnMiracleUnequipped_UnequipMiracle_IsolatesSubscriberException()
        {
            manager.AddMiraclePoints(10);
            Assert.IsTrue(manager.TryUnlockMiracle(testMiracle.miracleID));
            Assert.IsTrue(manager.EquipMiracle(testMiracle.miracleID));

            bool secondCalled = false;
            MiracleSO receivedMiracle = null;

            Action<MiracleSO> throwingHandler = _ => throw new InvalidOperationException("Fallo simulado R34 unequip");
            Action<MiracleSO> normalHandler = m =>
            {
                secondCalled = true;
                receivedMiracle = m;
            };

            unequippedHandlers.Add(throwingHandler);
            unequippedHandlers.Add(normalHandler);
            MiracleManager.OnMiracleUnequipped += throwingHandler;
            MiracleManager.OnMiracleUnequipped += normalHandler;

            LogAssert.Expect(
                LogType.Warning,
                new Regex(@"\[GameEvents\] Excepcion aislada en suscriptor de OnMiracleUnequipped:.*Fallo simulado R34 unequip")
            );

            manager.UnequipMiracle();

            Assert.IsTrue(secondCalled, "El segundo suscriptor de OnMiracleUnequipped debe ejecutarse aunque el primero lance excepcion.");
            Assert.AreSame(testMiracle, receivedMiracle);
        }
    }
}
