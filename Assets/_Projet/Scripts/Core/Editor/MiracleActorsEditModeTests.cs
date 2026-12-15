#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Network.Modes;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// L3-07i: Servicio Impecable acelera al ayudante (solo movespeed) y los milagros
    /// quedan bloqueados durante una partida Chef VS Chef activa (R35).
    /// Solo API pública; SaveManager simulado según R19.
    /// </summary>
    [Category("VDC_L3_MIRACLES")]
    public class MiracleActorsEditModeTests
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
        private GameObject managerGO;
        private MiracleManager manager;
        private GameObject workerGO;
        private WorkerController worker;
        private GameObject vsGO;
        private readonly List<MiracleSO> created = new List<MiracleSO>();

        [SetUp]
        public void SetUp()
        {
            saveGO = new GameObject("MiracleActorsTest_Save");
            save = saveGO.AddComponent<MockSaveManager>();
            SetSaveInstance(save);

            managerGO = new GameObject("MiracleActorsTest_Manager");
            manager = managerGO.AddComponent<MiracleManager>();
            MiracleManager.SetInstanceForTesting(manager);

            workerGO = new GameObject("MiracleActorsTest_Worker");
            worker = workerGO.AddComponent<WorkerController>();
        }

        [TearDown]
        public void TearDown()
        {
            MiracleManager.SetInstanceForTesting(null);
            if (vsGO != null) Object.DestroyImmediate(vsGO);
            if (workerGO != null) Object.DestroyImmediate(workerGO);
            if (managerGO != null) Object.DestroyImmediate(managerGO);
            SetSaveInstance(null);
            if (saveGO != null) Object.DestroyImmediate(saveGO);
            foreach (var so in created) if (so != null) Object.DestroyImmediate(so);
            created.Clear();
        }

        private static void SetSaveInstance(SaveManager value)
        {
            var field = typeof(SaveManager).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null) field.SetValue(null, value);
        }

        private MiracleSO MakeMiracle(string id, float moveSpeedMultiplier)
        {
            var so = ScriptableObject.CreateInstance<MiracleSO>();
            so.miracleID = id;
            so.miracleName = id;
            so.moveSpeedMultiplier = moveSpeedMultiplier;
            so.miraclePointsCost = 0;
            so.duration = 20f;
            so.cooldown = 180f;
            so.fatigueDuration = 8f;
            created.Add(so);
            return so;
        }

        private ChefVsChefController EnsureVsController()
        {
            if (vsGO == null)
            {
                vsGO = new GameObject("MiracleActorsTest_ChefVsChef");
                var controller = vsGO.AddComponent<ChefVsChefController>();
                controller.Initialize(packet => { });
                return controller;
            }
            return vsGO.GetComponent<ChefVsChefController>();
        }

        [Test]
        public void Helper_Accelerates_WithServicioImpecable()
        {
            float baseSpeed = worker.GetEffectiveMoveSpeed();
            Assert.Greater(baseSpeed, 0f, "La velocidad base del ayudante debe ser positiva.");

            var so = MakeMiracle("milagro_servicio_impecable", 1.3f);
            manager.SetActiveMiracleForTesting(so, 20f);

            Assert.AreEqual(1.3f, WorkerController.GetMiracleMoveSpeedMultiplier(manager), 0.001f);
            Assert.AreEqual(baseSpeed * 1.3f, worker.GetEffectiveMoveSpeed(), 0.001f,
                "El ayudante debe acelerar ×1,3 con Servicio Impecable activo.");
        }

        [Test]
        public void Helper_DoesNotAccelerate_WithOtherMiracle()
        {
            float baseSpeed = worker.GetEffectiveMoveSpeed();

            var so = MakeMiracle("milagro_manos_rapidas", 1.5f);
            manager.SetActiveMiracleForTesting(so, 20f);

            Assert.AreEqual(1f, WorkerController.GetMiracleMoveSpeedMultiplier(manager), 0.001f,
                "Solo Servicio Impecable puede aplicar movespeed al ayudante.");
            Assert.AreEqual(baseSpeed, worker.GetEffectiveMoveSpeed(), 0.001f,
                "Otro milagro no debe alterar la velocidad del ayudante.");
        }

        [Test]
        public void Helper_DoesNotAccelerate_WithoutActiveMiracle()
        {
            float baseSpeed = worker.GetEffectiveMoveSpeed();
            Assert.AreEqual(1f, WorkerController.GetMiracleMoveSpeedMultiplier(manager), 0.001f);
            Assert.AreEqual(baseSpeed, worker.GetEffectiveMoveSpeed(), 0.001f);
        }

        [Test]
        public void TryActivateMiracle_DuringActiveVsMatch_ReturnsFalseAndDoesNotActivate()
        {
            var so = MakeMiracle("milagro_servicio_impecable", 1.3f);
            manager.allMiracles.Add(so);
            Assert.IsTrue(manager.TryUnlockMiracle("milagro_servicio_impecable"));

            var vs = EnsureVsController();
            vs.StartMatch();
            Assert.AreEqual(ChefVsChefState.InMatch, vs.State);
            Assert.IsTrue(MiracleManager.IsChefVsChefMatchActive());

            Assert.IsFalse(manager.TryActivateMiracle("milagro_servicio_impecable"),
                "En partida VS activa la activación de milagros debe devolver false.");
            Assert.IsFalse(manager.IsMiracleActive);
            Assert.AreEqual(MiracleManager.MiracleCycleState.Normal, manager.CurrentCycleState);
            Assert.IsFalse(manager.IsOnCooldown("milagro_servicio_impecable"),
                "Un intento bloqueado en VS no debe consumir recarga.");
        }

        [Test]
        public void TryActivateMiracle_WhenVsControllerExistsButNotInMatch_AllowsActivation()
        {
            var so = MakeMiracle("milagro_servicio_impecable", 1.3f);
            manager.allMiracles.Add(so);
            Assert.IsTrue(manager.TryUnlockMiracle("milagro_servicio_impecable"));

            var vs = EnsureVsController();
            Assert.AreEqual(ChefVsChefState.Idle, vs.State);
            Assert.IsFalse(MiracleManager.IsChefVsChefMatchActive());

            Assert.IsTrue(manager.TryActivateMiracle("milagro_servicio_impecable"));
            Assert.IsTrue(manager.IsMiracleActive);
            Assert.AreEqual(1.3f, manager.GetActiveMultiplier("movespeed"), 0.001f);
        }
    }
}
#endif
