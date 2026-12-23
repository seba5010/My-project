#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Contrato de recompensas por categoria de ChileEconomyPrices (ECONOMIA_PRECIOS, punto 1):
    /// diarias 8.000-20.000, comerciantes 10.000-30.000, historias del restaurante 15.000-45.000,
    /// historia principal sin cambios, piso universal de 8.000 y redondeo a 500.
    /// </summary>
    [Category("VDC_ECONOMIA_RECOMPENSAS")]
    public class EconomiaRecompensasEditModeTests
    {
        private readonly List<QuestSO> created = new List<QuestSO>();

        [TearDown]
        public void TearDown()
        {
            foreach (QuestSO quest in created)
                if (quest != null) Object.DestroyImmediate(quest);
            created.Clear();
        }

        private QuestSO Quest(string id, int reward, int level = 1,
            QuestCategory category = QuestCategory.Secundaria, string merchant = "")
        {
            var quest = ScriptableObject.CreateInstance<QuestSO>();
            quest.questID = id;
            quest.rewardCoins = reward;
            quest.requiredLevel = level;
            quest.category = category;
            quest.merchantID = merchant;
            created.Add(quest);
            return quest;
        }

        private static string BandOf(QuestSO quest)
        {
            string id = quest.questID ?? string.Empty;
            if (id.StartsWith("story_")) return "story";
            if (id.StartsWith("quest_hist_") || quest.category == QuestCategory.Historia) return "historia";
            if (id.StartsWith("daily_") || quest.category == QuestCategory.Diaria) return "diaria";
            if (quest.category == QuestCategory.Comerciante ||
                !string.IsNullOrEmpty(quest.merchantID) || quest.isPartOfArc) return "comerciante";
            return "otra";
        }

        [Test]
        public void Diarias_QuedanEnRangoYConservanOrden()
        {
            var quests = new List<QuestSO>
            {
                Quest("daily_01_serve_3", 1500),
                Quest("daily_07_serve_6", 2200),
                Quest("daily_12_serve_10", 3800),
            };

            ChileEconomyPrices.ApplyQuestRewardBands(quests);

            foreach (QuestSO quest in quests)
                Assert.That(quest.rewardCoins, Is.InRange(8000, 20000), quest.questID);
            Assert.AreEqual(8000, quests[0].rewardCoins);
            Assert.AreEqual(20000, quests[2].rewardCoins);
            Assert.GreaterOrEqual(quests[1].rewardCoins, quests[0].rewardCoins);
            Assert.GreaterOrEqual(quests[2].rewardCoins, quests[1].rewardCoins);
        }

        [Test]
        public void DiariaPorCategoria_SinPrefijo_TambienSeEscala()
        {
            var quest = Quest("quest_city_daily", 500, 1, QuestCategory.Diaria);

            ChileEconomyPrices.ApplyQuestRewardBands(new List<QuestSO> { quest });

            Assert.That(quest.rewardCoins, Is.InRange(8000, 20000));
            Assert.AreEqual(0, quest.rewardCoins % 500);
        }

        [Test]
        public void Comerciantes_QuedanEnRangoYConservanOrden()
        {
            var quests = new List<QuestSO>
            {
                Quest("quest_elena_01", 110, 1, QuestCategory.Comerciante, "elena"),
                Quest("quest_amelia_02", 200, 8, QuestCategory.Comerciante, "amelia"),
                Quest("quest_sofia_03", 280, 5, QuestCategory.Comerciante, "sofia"),
            };

            ChileEconomyPrices.ApplyQuestRewardBands(quests);

            foreach (QuestSO quest in quests)
                Assert.That(quest.rewardCoins, Is.InRange(10000, 30000), quest.questID);
            Assert.AreEqual(10000, quests[0].rewardCoins);
            Assert.AreEqual(30000, quests[2].rewardCoins);
            Assert.GreaterOrEqual(quests[1].rewardCoins, quests[0].rewardCoins);
            Assert.GreaterOrEqual(quests[2].rewardCoins, quests[1].rewardCoins);
        }

        [Test]
        public void ComerciantePorMerchantID_SinCategoria_TambienSeEscala()
        {
            var quest = Quest("quest_marina_01", 120, 6, QuestCategory.Secundaria, "marina");

            ChileEconomyPrices.ApplyQuestRewardBands(new List<QuestSO> { quest });

            Assert.That(quest.rewardCoins, Is.InRange(10000, 30000));
            Assert.AreEqual(0, quest.rewardCoins % 500);
        }

        [Test]
        public void HistoriasDelRestaurante_QuedanEnRangoYConservanOrden()
        {
            var quests = new List<QuestSO>
            {
                Quest("quest_hist_02", 120, 1, QuestCategory.Historia),
                Quest("quest_hist_12", 230, 6, QuestCategory.Historia),
                Quest("quest_hist_20", 250, 9, QuestCategory.Historia),
            };

            ChileEconomyPrices.ApplyQuestRewardBands(quests);

            foreach (QuestSO quest in quests)
                Assert.That(quest.rewardCoins, Is.InRange(15000, 45000), quest.questID);
            Assert.AreEqual(15000, quests[0].rewardCoins);
            Assert.AreEqual(45000, quests[2].rewardCoins);
            Assert.GreaterOrEqual(quests[1].rewardCoins, quests[0].rewardCoins);
            Assert.GreaterOrEqual(quests[2].rewardCoins, quests[1].rewardCoins);
        }

        [Test]
        public void OrdenRelativo_SeConservaAunqueElNivelNoAcompane()
        {
            // quest_hist_05 (nivel 3) paga mas que quest_hist_07 (nivel 4) en el asset.
            var quests = new List<QuestSO>
            {
                Quest("quest_hist_07", 160, 4, QuestCategory.Historia),
                Quest("quest_hist_05", 250, 3, QuestCategory.Historia),
                Quest("quest_hist_02", 120, 1, QuestCategory.Historia),
            };

            ChileEconomyPrices.ApplyQuestRewardBands(quests);

            Assert.Less(quests[2].rewardCoins, quests[0].rewardCoins);
            Assert.Less(quests[0].rewardCoins, quests[1].rewardCoins);
            Assert.That(quests[0].rewardCoins, Is.InRange(15000, 45000));
            Assert.That(quests[1].rewardCoins, Is.InRange(15000, 45000));
            Assert.That(quests[2].rewardCoins, Is.InRange(15000, 45000));
        }

        [Test]
        public void HistoriaPrincipal_NoSeReescala()
        {
            var quests = new List<QuestSO>
            {
                Quest("story_01_abrir", 12000, 1, QuestCategory.Historia),
                Quest("story_15_gran_cena", 60000, 9, QuestCategory.Historia),
            };

            ChileEconomyPrices.ApplyQuestRewardBands(quests);

            Assert.AreEqual(12000, quests[0].rewardCoins);
            Assert.AreEqual(60000, quests[1].rewardCoins);
        }

        [Test]
        public void MisionesSecundarias_SoloRespetanPisoDe8000()
        {
            var quests = new List<QuestSO>
            {
                Quest("quest_bake_pizzas", 220),
                Quest("quest_sofia_prestige", 300),
            };

            ChileEconomyPrices.ApplyQuestRewardBands(quests);

            Assert.AreEqual(8000, quests[0].rewardCoins);
            Assert.AreEqual(8000, quests[1].rewardCoins);
        }

        [Test]
        public void RecompensasIguales_QuedanIguales()
        {
            var quests = new List<QuestSO>
            {
                Quest("daily_01_serve_3", 1500, 1, QuestCategory.Diaria),
                Quest("daily_02_earn_5000", 1500, 1, QuestCategory.Diaria),
                Quest("daily_03_cook_completo", 1800, 1, QuestCategory.Diaria),
            };

            ChileEconomyPrices.ApplyQuestRewardBands(quests);

            Assert.AreEqual(quests[0].rewardCoins, quests[1].rewardCoins);
            Assert.Greater(quests[2].rewardCoins, quests[1].rewardCoins);
        }

        [Test]
        public void RecursosReales_TrasAplicar_RespetanPisoBandasYRedondeo()
        {
            ChileEconomyPrices.ApplyToLoadedResources();

            QuestSO[] quests = Resources.LoadAll<QuestSO>("Quests");
            Assert.IsNotEmpty(quests, "Deben existir misiones en Resources/Quests.");

            foreach (QuestSO quest in quests)
            {
                if (quest == null || quest.rewardCoins <= 0) continue;

                Assert.GreaterOrEqual(quest.rewardCoins, 8000, quest.questID + " no puede pagar menos de 8.000.");
                Assert.AreEqual(0, quest.rewardCoins % 500, quest.questID + " debe redondear a 500.");

                switch (BandOf(quest))
                {
                    case "diaria":
                        Assert.That(quest.rewardCoins, Is.InRange(8000, 20000), quest.questID);
                        break;
                    case "comerciante":
                        Assert.That(quest.rewardCoins, Is.InRange(10000, 30000), quest.questID);
                        break;
                    case "historia":
                        Assert.That(quest.rewardCoins, Is.InRange(15000, 45000), quest.questID);
                        break;
                }
            }
        }

        [Test]
        public void RecursosReales_AplicarDosVeces_EsIdempotente()
        {
            ChileEconomyPrices.ApplyToLoadedResources();

            var first = new Dictionary<string, int>();
            foreach (QuestSO quest in Resources.LoadAll<QuestSO>("Quests"))
                if (quest != null) first[quest.questID] = quest.rewardCoins;

            ChileEconomyPrices.ApplyToLoadedResources();

            foreach (QuestSO quest in Resources.LoadAll<QuestSO>("Quests"))
                if (quest != null)
                    Assert.AreEqual(first[quest.questID], quest.rewardCoins,
                        quest.questID + " no debe cambiar al reaplicar.");
        }

        [Test]
        public void RecursosReales_ConservanOrdenRelativoDentroDeCadaBanda()
        {
            QuestSO[] quests = Resources.LoadAll<QuestSO>("Quests");
            var before = new Dictionary<string, int>();
            foreach (QuestSO quest in quests)
                if (quest != null) before[quest.questID] = quest.rewardCoins;

            ChileEconomyPrices.ApplyToLoadedResources();

            var groups = new Dictionary<string, List<QuestSO>>();
            foreach (QuestSO quest in quests)
            {
                if (quest == null) continue;
                string band = BandOf(quest);
                if (!groups.TryGetValue(band, out List<QuestSO> list))
                {
                    list = new List<QuestSO>();
                    groups[band] = list;
                }
                list.Add(quest);
            }

            foreach (KeyValuePair<string, List<QuestSO>> pair in groups)
            {
                List<QuestSO> ordered = pair.Value;
                ordered.Sort((a, b) => before[a.questID].CompareTo(before[b.questID]));
                for (int i = 1; i < ordered.Count; i++)
                {
                    if (before[ordered[i].questID] <= before[ordered[i - 1].questID]) continue;
                    Assert.GreaterOrEqual(ordered[i].rewardCoins, ordered[i - 1].rewardCoins,
                        ordered[i].questID + " pagaba mas que " + ordered[i - 1].questID +
                        " y no puede quedar por debajo en la banda " + pair.Key + ".");
                }
            }
        }
    }
}
#endif
