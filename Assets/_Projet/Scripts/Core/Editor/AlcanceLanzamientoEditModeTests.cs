#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Network.Modes;
using VillaDelChef.NPC;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTools
{
    public sealed class AlcanceLanzamientoEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            public override bool SaveGame() => false;
        }

        [Test]
        public void Editor_PermiteActivarYDesactivarPruebaVs()
        {
            bool previous = ChefVsChefController.QaPlaytestUnlockEnabled;
            var nivel = new NivelDePrueba(4);
            try
            {
                Assert.IsTrue(ChefVsChefController.CanPlaytestVs);
                ChefVsChefController.QaPlaytestUnlockEnabled = true;
                Assert.IsTrue(ChefVsChefController.IsVsModeUnlocked);
                ChefVsChefController.QaPlaytestUnlockEnabled = false;
                Assert.IsFalse(ChefVsChefController.IsVsModeUnlocked);
                nivel.Nivel = 5;
                Assert.IsTrue(ChefVsChefController.IsVsModeUnlocked, "Nivel 5 abre el VS sin prueba.");
            }
            finally
            {
                nivel.Dispose();
                ChefVsChefController.QaPlaytestUnlockEnabled = previous;
            }
        }

        [TestCase("05_Vicuna", false, true, "02_Restaurant")]
        [TestCase("04_ShopInterior", false, true, "02_Restaurant")]
        [TestCase("02_Restaurant_Plaza", true, true, "02_Restaurant")]
        [TestCase("01_MainMenu", true, true, "02_Restaurant")]
        [TestCase("03_Prologue", true, true, "02_Restaurant")]
        [TestCase("03_Prologue", false, true, "03_Prologue")]
        [TestCase("03_Prologue", false, false, "02_Restaurant")]
        [TestCase("", true, true, "02_Restaurant")]
        [TestCase("", false, true, "03_Prologue")]
        [TestCase("", false, false, "02_Restaurant")]
        [TestCase(null, true, true, "02_Restaurant")]
        [TestCase(null, false, true, "03_Prologue")]
        [TestCase(null, false, false, "02_Restaurant")]
        public void Reanudar_RespetaAlcance(string scene, bool completed, bool available, string expected)
        {
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
            var probe = typeof(SceneAvailability).GetField("CanLoadForTests", flags);
            var entry = typeof(ShopTransitionManager).GetProperty("PendingInteriorEntry", flags);
            var oldProbe = probe.GetValue(null);
            var oldEntry = entry.GetValue(null);
            var host = new GameObject("MockSave");
            host.SetActive(false);
            try
            {
                probe.SetValue(null, new System.Func<string, bool>(_ => available));
                var manager = host.AddComponent<MockSaveManager>();
                manager.CurrentSave = new SaveData
                {
                    hasStartedGame = true, currentSceneName = scene, prologueCompleted = completed
                };
                Assert.AreEqual(expected, manager.GetTargetGameplayScene());
                Assert.AreEqual(scene, manager.CurrentSave.currentSceneName);
            }
            finally
            {
                probe.SetValue(null, oldProbe);
                entry.SetValue(null, oldEntry);
                Object.DestroyImmediate(host);
            }
        }

        [TestCase(null, false, false, true, "03_Prologue")]
        [TestCase("", false, false, true, "03_Prologue")]
        [TestCase(null, false, false, false, "02_Restaurant")]
        [TestCase("", false, false, false, "02_Restaurant")]
        [TestCase(null, true, true, true, "02_Restaurant")]
        [TestCase("", true, true, true, "02_Restaurant")]
        public void Reanudar_PartidaNuevaONombreVacio_NoRompeIntroNiLanza(
            string scene, bool started, bool prologueCompleted, bool prologueAvailable, string expected)
        {
            const BindingFlags flags = BindingFlags.NonPublic | BindingFlags.Static;
            var probe = typeof(SceneAvailability).GetField("CanLoadForTests", flags);
            var entry = typeof(ShopTransitionManager).GetProperty("PendingInteriorEntry", flags);
            var oldProbe = probe.GetValue(null);
            var oldEntry = entry.GetValue(null);
            var host = new GameObject("MockSave");
            host.SetActive(false);
            try
            {
                probe.SetValue(null, new System.Func<string, bool>(name =>
                    string.Equals(name, "03_Prologue", System.StringComparison.OrdinalIgnoreCase)
                        ? prologueAvailable
                        : true));
                var manager = host.AddComponent<MockSaveManager>();
                manager.CurrentSave = new SaveData
                {
                    hasStartedGame = started, currentSceneName = scene, prologueCompleted = prologueCompleted
                };
                Assert.DoesNotThrow(() => manager.GetTargetGameplayScene());
                Assert.AreEqual(expected, manager.GetTargetGameplayScene());
            }
            finally
            {
                probe.SetValue(null, oldProbe);
                entry.SetValue(null, oldEntry);
                Object.DestroyImmediate(host);
            }
        }
    }
}
#endif
