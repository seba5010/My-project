#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.Narrative;
using VillaDelChef.Narrative.Chapters;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// FIX_CH06_RADIO (L4_12):
    /// - CH06 solo debe acumular aumentos reales de oro mientras el frenesí está activo,
    ///   sin contar el saldo previo y sin duplicar al recargar.
    /// - Los dos CustomRadioManager (Narrative/Phone) son clases distintas: solo la del
    ///   teléfono reproduce audio y mantiene un host persistente único.
    /// Solo usa miembros públicos de las clases bajo prueba.
    /// </summary>
    [TestFixture]
    [Category("VDC_L4_12_FIX_CH06_RADIO")]
    public class FixCh06RadioEditModeTests
    {
        private readonly List<GameObject> objects = new List<GameObject>();

        private GameObject CreateObject(string name)
        {
            var go = new GameObject(name);
            objects.Add(go);
            return go;
        }

        private void Cleanup()
        {
            for (int i = 0; i < objects.Count; i++)
            {
                if (objects[i] != null) UnityEngine.Object.DestroyImmediate(objects[i]);
            }
            objects.Clear();
        }

        [TearDown]
        public void TearDown()
        {
            Cleanup();
        }

        [Test]
        public void FrenzyGold_CountsOnlyRealIncreasesWhileFrenzyIsActive()
        {
            var economy = CreateObject("FIX_CH06_Economy").AddComponent<EconomyManager>();
            var chapter = CreateObject("FIX_CH06_Chapter").AddComponent<Chapter06_ModoFrenesi>();

            Assume.That(EconomyManager.Instance, Is.SameAs(economy),
                "Otra instancia de EconomyManager quedó activa de una prueba anterior.");
            economy.RestoreCoinsSnapshot(1000);
            chapter.Initialize();
            chapter.ch06Unlocked = true; // Aísla la prueba de oro del unlock/recompensa.

            ChapterGameEvents.TriggerFrenzyModeChanged(true, 35f);

            economy.AddCoins(100);
            ChapterGameEvents.TriggerGoldChanged(economy.Coins); // 1100
            Assert.AreEqual(100, chapter.goldDuringFrenzy, "Solo el aumento desde el inicio del frenesí debe contarse.");

            economy.AddCoins(50);
            ChapterGameEvents.TriggerGoldChanged(economy.Coins); // 1150
            Assert.AreEqual(150, chapter.goldDuringFrenzy);

            economy.SpendCoins(30);
            ChapterGameEvents.TriggerGoldChanged(economy.Coins); // 1120 (gasto: no resta)
            Assert.AreEqual(150, chapter.goldDuringFrenzy, "Un gasto no debe descontar el oro ya ganado en frenesí.");

            economy.AddCoins(20);
            ChapterGameEvents.TriggerGoldChanged(economy.Coins); // 1140
            Assert.AreEqual(170, chapter.goldDuringFrenzy);

            ChapterGameEvents.TriggerFrenzyModeChanged(false, 0f);
            economy.AddCoins(100);
            ChapterGameEvents.TriggerGoldChanged(economy.Coins); // Fuera del frenesí.
            Assert.AreEqual(170, chapter.goldDuringFrenzy, "Fuera del frenesí no debe acumularse oro.");
            Assert.AreEqual(170, chapter.frenzyHistory[chapter.frenzyHistory.Count - 1].oroGanado,
                "El historial del frenesí debe reflejar exactamente lo acumulado.");
        }

        [Test]
        public void FrenzyGold_Reload_DoesNotDuplicateAccumulatedGold()
        {
            var economy = CreateObject("FIX_CH06_EconomyReload").AddComponent<EconomyManager>();
            var first = CreateObject("FIX_CH06_First").AddComponent<Chapter06_ModoFrenesi>();

            Assume.That(EconomyManager.Instance, Is.SameAs(economy),
                "Otra instancia de EconomyManager quedó activa de una prueba anterior.");
            economy.RestoreCoinsSnapshot(5000);
            first.Initialize();
            first.ch06Unlocked = true;
            ChapterGameEvents.TriggerFrenzyModeChanged(true, 35f);
            economy.AddCoins(200);
            ChapterGameEvents.TriggerGoldChanged(economy.Coins); // 5200
            Assert.AreEqual(200, first.goldDuringFrenzy);

            // Recarga: se destruye el capítulo y se hidrata el acumulado persistido.
            UnityEngine.Object.DestroyImmediate(first.gameObject);
            var second = CreateObject("FIX_CH06_Second").AddComponent<Chapter06_ModoFrenesi>();
            second.Initialize(); // Línea base = saldo actual (5200).
            second.goldDuringFrenzy = 200; // Valor persistido en save.
            second.ch06Unlocked = true;

            ChapterGameEvents.TriggerFrenzyModeChanged(true, 35f);
            ChapterGameEvents.TriggerGoldChanged(5200); // Reemisión del saldo actual al cargar.
            Assert.AreEqual(200, second.goldDuringFrenzy, "Recargar y reemitir el saldo no debe duplicar lo acumulado.");

            economy.AddCoins(100);
            ChapterGameEvents.TriggerGoldChanged(economy.Coins); // 5300
            Assert.AreEqual(300, second.goldDuringFrenzy, "Solo el aumento posterior a la recarga debe sumarse.");
        }

        [Test]
        public void RadioManagers_NarrativeAndPhone_AreDistinctAndOnlyPhoneOwnsPlayback()
        {
            Type narrative = typeof(VillaDelChef.Narrative.CustomRadioManager);
            Type phone = typeof(VillaDelChef.Phone.CustomRadioManager);

            Assert.AreNotEqual(narrative, phone, "Son dos clases distintas en namespaces distintos.");
            Assert.IsNotNull(phone.GetMethod("PlayTrack", BindingFlags.Public | BindingFlags.Instance),
                "La radio del teléfono es la que reproduce audio.");
            Assert.IsNull(narrative.GetMethod("PlayTrack", BindingFlags.Public | BindingFlags.Instance),
                "La radio narrativa solo genera titulares: no reproduce audio.");
            Assert.AreEqual("RadioElqui_Persistent", VillaDelChef.Phone.CustomRadioManager.PersistentHostName);
        }

        [Test]
        public static void RadioManagers_StaticInstances_AreIndependentPerType()
        {
            // Cada clase tiene su propia propiedad estática Instance: coexistir no
            // significa compartir estado ni reproducir dos audios.
            Assert.IsNotNull(typeof(VillaDelChef.Narrative.CustomRadioManager).GetProperty(
                "Instance", BindingFlags.Public | BindingFlags.Static));
            Assert.IsNotNull(typeof(VillaDelChef.Phone.CustomRadioManager).GetProperty(
                "Instance", BindingFlags.Public | BindingFlags.Static));
        }
    }
}
#endif
