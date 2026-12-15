#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// L3-07: ciclo Activo -> Fatiga -> Recarga, multiplicadores de fatiga, Tiempo Lento sin timeScale
    /// y desbloqueo por hazañas. Solo API pública; SaveManager simulado según R19.
    /// </summary>
    [Category("VDC_L3_MIRACLES")]
    public class MiracleCycleEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData data = new SaveData();
            public override SaveData CurrentSave { get => data; set => data = value; }
            public override SaveData SaveData => data;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private GameObject managerGO;
        private GameObject saveGO;
        private MiracleManager manager;
        private MockSaveManager save;
        private readonly List<MiracleSO> created = new List<MiracleSO>();

        [SetUp]
        public void SetUp()
        {
            saveGO = new GameObject("MiracleTest_Save");
            save = saveGO.AddComponent<MockSaveManager>();
            SetSaveInstance(save);

            managerGO = new GameObject("MiracleTest_Manager");
            manager = managerGO.AddComponent<MiracleManager>();
            MiracleManager.SetInstanceForTesting(manager);
            Time.timeScale = 1f;
        }

        [TearDown]
        public void TearDown()
        {
            MiracleManager.SetInstanceForTesting(null);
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

        private MiracleSO Make(string id, float duration = 15f, float cooldown = 120f, float fatigue = 6f)
        {
            var so = ScriptableObject.CreateInstance<MiracleSO>();
            so.miracleID = id;
            so.miracleName = id;
            so.duration = duration;
            so.cooldown = cooldown;
            so.fatigueDuration = fatigue;
            so.cookSpeedMultiplier = 1.35f;
            so.miraclePointsCost = 0;
            created.Add(so);
            manager.allMiracles.Add(so);
            return so;
        }

        private MiracleSO MakeUnlocked(string id, float duration = 15f, float cooldown = 120f, float fatigue = 6f)
        {
            var so = Make(id, duration, cooldown, fatigue);
            Assert.IsTrue(manager.TryUnlockMiracle(id));
            return so;
        }

        [Test]
        public void Activate_EntersActiveState_WithBoost()
        {
            MakeUnlocked("m_a");
            Assert.AreEqual(MiracleManager.MiracleCycleState.Normal, manager.CurrentCycleState);
            Assert.IsTrue(manager.TryActivateMiracle("m_a"));
            Assert.AreEqual(MiracleManager.MiracleCycleState.Active, manager.CurrentCycleState);
            Assert.AreEqual(1.35f, manager.GetActiveMultiplier("cookspeed"), 0.001f);
        }

        [Test]
        public void EndOfDuration_EntersFatigue_WithMildPenalty()
        {
            MakeUnlocked("m_b");
            manager.TryActivateMiracle("m_b");
            manager.ForceEndActiveForTesting();

            Assert.IsFalse(manager.IsMiracleActive);
            Assert.IsTrue(manager.IsInFatigue);
            Assert.AreEqual(MiracleManager.MiracleCycleState.Fatigue, manager.CurrentCycleState);
            Assert.AreEqual(0.85f, manager.GetActiveMultiplier("cookspeed"), 0.001f);
            Assert.AreEqual(0.85f, manager.GetActiveMultiplier("movespeed"), 0.001f);
            Assert.AreEqual(1f, manager.GetActiveMultiplier("gold"), 0.001f, "La fatiga no castiga la economía");
        }

        [Test]
        public void CannotActivateAnotherMiracle_DuringFatigue()
        {
            MakeUnlocked("m_c1");
            MakeUnlocked("m_c2");
            manager.TryActivateMiracle("m_c1");
            manager.ForceEndActiveForTesting();
            Assert.IsFalse(manager.TryActivateMiracle("m_c2"));
        }

        [Test]
        public void AfterFatigue_CooldownBlocksSameMiracle_ButOtherIsAllowed()
        {
            MakeUnlocked("m_d1");
            MakeUnlocked("m_d2");
            manager.TryActivateMiracle("m_d1");
            manager.ForceEndActiveForTesting();
            manager.ForceEndFatigueForTesting();

            Assert.AreEqual(MiracleManager.MiracleCycleState.Cooldown, manager.CurrentCycleState);
            Assert.IsTrue(manager.IsOnCooldown("m_d1"));
            Assert.IsFalse(manager.TryActivateMiracle("m_d1"));
            Assert.IsTrue(manager.TryActivateMiracle("m_d2"));
        }

        [Test]
        public void CooldownExpires_ReturnsToNormal()
        {
            MakeUnlocked("m_e", cooldown: 10f);
            manager.TryActivateMiracle("m_e");
            manager.ForceEndActiveForTesting();
            manager.ForceEndFatigueForTesting();
            manager.AdvanceCooldowns(11f);
            Assert.AreEqual(MiracleManager.MiracleCycleState.Normal, manager.CurrentCycleState);
            Assert.IsTrue(manager.TryActivateMiracle("m_e"));
        }

        [Test]
        public void TiempoLento_SlowsPatience_WithoutTouchingTimeScale()
        {
            var so = MakeUnlocked("m_tiempo");
            so.customerPatienceDecayMultiplier = 0.5f;
            Assert.AreEqual(1f, manager.GetActiveMultiplier("patiencedecay"), 0.001f);
            manager.TryActivateMiracle("m_tiempo");
            Assert.AreEqual(0.5f, manager.GetActiveMultiplier("patiencedecay"), 0.001f);
            Assert.AreEqual(1f, Time.timeScale, 0.0001f);
            manager.ForceEndActiveForTesting();
            Assert.AreEqual(1f, manager.GetActiveMultiplier("patiencedecay"), 0.001f, "La fatiga no hereda Tiempo Lento");
            Assert.AreEqual(1f, Time.timeScale, 0.0001f);
        }

        [Test]
        public void FeatUnlocks_ByCustomersRecipesAndLevel_WithoutSpendingPoints()
        {
            var byCustomers = Make("f_clientes");
            byCustomers.unlockFeat = MiracleSO.MiracleFeat.ClientesAtendidos;
            byCustomers.unlockFeatTarget = 10;
            byCustomers.miraclePointsCost = 999;

            var byRecipes = Make("f_recetas");
            byRecipes.unlockFeat = MiracleSO.MiracleFeat.RecetasDesbloqueadas;
            byRecipes.unlockFeatTarget = 3;

            var byLevel = Make("f_nivel");
            byLevel.unlockFeat = MiracleSO.MiracleFeat.NivelAlcanzado;
            byLevel.unlockFeatTarget = 8;

            save.CurrentSave.customersServedTotal = 9;
            save.CurrentSave.unlockedRecipes = new List<string> { "a", "b" };
            save.CurrentSave.level = 7;
            Assert.AreEqual(0, manager.EvaluateFeatUnlocks().Count, "Nada se desbloquea antes de cumplir la hazaña");

            save.CurrentSave.customersServedTotal = 10;
            save.CurrentSave.unlockedRecipes.Add("c");
            save.CurrentSave.level = 8;
            var unlocked = manager.EvaluateFeatUnlocks();

            CollectionAssert.AreEquivalent(new[] { "f_clientes", "f_recetas", "f_nivel" }, unlocked);
            Assert.AreEqual(0, manager.GetMiraclePoints(), "Las hazañas no gastan puntos");
            Assert.IsNotNull(manager.GetEquippedMiracle(), "El primer milagro ganado queda equipado");
            Assert.AreEqual(0, manager.EvaluateFeatUnlocks().Count, "Idempotente");
            CollectionAssert.Contains(save.CurrentSave.unlockedMiracles, "f_clientes", "Se persiste en el guardado");
        }
    }
}
#endif
