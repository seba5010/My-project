#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.Save;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// Regresiones de coherencia: partida nueva y tutorial de servicio real.
    /// No abre escenas, no crea SaveManager y no modifica el guardado del jugador.
    /// </summary>
    public class JugabilidadCoherenceEditModeTests
    {
        private static readonly string[] TutorialKeys =
        {
            "VillaDelChef_TutorialCompleted",
            "VillaDelChef_Tip_Experiment",
            "VillaDelChef_Tip_Discovery",
            "VillaDelChef_Tip_Mastery",
            "VillaDelChef_Tip_Level",
            "VillaDelChef_Tip_ChefMatias"
        };

        [Test]
        public void NewGame_ClearsAllLegacyTutorialPreferences()
        {
            var original = new Dictionary<string, int>();
            var existed = new Dictionary<string, bool>();
            foreach (string key in TutorialKeys)
            {
                existed[key] = PlayerPrefs.HasKey(key);
                original[key] = PlayerPrefs.GetInt(key, 0);
            }
            try
            {
                foreach (string key in TutorialKeys) PlayerPrefs.SetInt(key, 1);
                SaveManager.ClearNewGameTutorialPreferences();
                foreach (string key in TutorialKeys)
                    Assert.IsFalse(PlayerPrefs.HasKey(key), "No se reinició la ayuda: " + key);
            }
            finally
            {
                foreach (string key in TutorialKeys)
                {
                    if (existed[key]) PlayerPrefs.SetInt(key, original[key]);
                    else PlayerPrefs.DeleteKey(key);
                }
                PlayerPrefs.Save();
            }
        }

        [TestCase(TutorialStep.ServeCustomer, true, true, true)]
        [TestCase(TutorialStep.ServeCustomer, true, false, false)]
        [TestCase(TutorialStep.ServeCustomer, false, true, false)]
        [TestCase(TutorialStep.CookFirstDish, true, true, false)]
        [TestCase(TutorialStep.Completed, true, true, false)]
        public void Tutorial_OnlyAdvancesOnSuccessfulPaidService(
            TutorialStep step, bool active, bool satisfied, bool expected)
        {
            Assert.AreEqual(expected,
                TutorialManager.ShouldAdvanceAfterPaidService(step, active, satisfied));
        }
    }
}
#endif
