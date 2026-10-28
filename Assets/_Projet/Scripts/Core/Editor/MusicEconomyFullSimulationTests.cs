#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_MUSIC_TIPS")]
    public sealed class MusicEconomyFullSimulationTests
    {
        private GameObject _economyObj;
        private EconomyManager _economy;

        [SetUp]
        public void SetUp()
        {
            _economyObj = new GameObject("EconomyManager_Test");
            _economy = _economyObj.AddComponent<EconomyManager>();
            _economy.ResetAccounting();
        }

        [TearDown]
        public void TearDown()
        {
            if (_economyObj != null) Object.DestroyImmediate(_economyObj);
        }

        [Test]
        public void DishPrice_BonusNeverExceedsCapOf1500CLP()
        {
            int bonusNormal = MusicTasteTipPolicy.CalculateBonus(6900, 0.9f, 8f);
            Assert.AreEqual(345, bonusNormal, "5% de $6.900 es $345");

            int bonusLarge = MusicTasteTipPolicy.CalculateBonus(20000, 0.9f, 8f);
            Assert.AreEqual(1000, bonusLarge, "5% de $20.000 es $1.000");

            int bonusHuge = MusicTasteTipPolicy.CalculateBonus(50000, 0.9f, 8f);
            Assert.AreEqual(1500, bonusHuge, "5% de $50.000 es $2.500, debe toparse a $1.500 CLP");

            int bonusMillion = MusicTasteTipPolicy.CalculateBonus(1000000, 0.9f, 15f);
            Assert.AreEqual(1500, bonusMillion, "Plato millonario debe toparse estrictamente a $1.500 CLP");
        }

        [Test]
        public void Conditions_RequirePatienceAbove50AndEightSecondsListening()
        {
            // Menos de 8 segundos
            Assert.AreEqual(0, MusicTasteTipPolicy.CalculateBonus(10000, 0.9f, 7.99f));

            // Menos o igual al 50% de paciencia
            Assert.AreEqual(0, MusicTasteTipPolicy.CalculateBonus(10000, 0.50f, 8f));
            Assert.AreEqual(0, MusicTasteTipPolicy.CalculateBonus(10000, 0.40f, 12f));

            // Válido
            Assert.AreEqual(500, MusicTasteTipPolicy.CalculateBonus(10000, 0.51f, 8f));
        }

        [Test]
        public void AccountingBreakdown_ReconcilesToExactTotalCoins()
        {
            int initialCoins = _economy.Coins;
            _economy.RecordServiceIncome(6900, 690, 345, 1035, "customer_01");

            Assert.AreEqual(6900, _economy.TotalDishSales);
            Assert.AreEqual(690, _economy.TotalRegularTips);
            Assert.AreEqual(345, _economy.TotalMusicTips);
            Assert.AreEqual(1035, _economy.TotalOtherBonuses);

            int expectedTotal = 6900 + 690 + 345 + 1035;
            Assert.AreEqual(initialCoins + expectedTotal, _economy.Coins);
        }

        [Test]
        public void OverflowProtection_ClampsToIntMaxWithoutNegativeBalance()
        {
            _economy.ResetAccounting();
            // Acreditar cerca del límite máximo
            _economy.RecordServiceIncome(int.MaxValue - 100, 50, 0, 0, "big_service");
            Assert.GreaterOrEqual(_economy.Coins, int.MaxValue - 100);

            // Intentar desbordar con un monto grande
            _economy.RecordServiceIncome(5000, 1000, 500, 500, "overflow_attempt");
            Assert.AreEqual(int.MaxValue, _economy.Coins, "Debe quedar en int.MaxValue sin volverse negativo");
            Assert.GreaterOrEqual(_economy.Coins, 0);
        }

        [Test]
        public void SimulateOver100CompleteServices_MaintainsTotalEconomicIntegrity()
        {
            _economy.ResetAccounting();
            int startingCoins = _economy.Coins;

            int totalServices = 120; // Más de 100 servicios completos simulados
            var genresList = new[] { "cumbia", "rock", "pop", "jazz", "folclore", "urbano", "electronica", "desconocido" };

            var random = new System.Random(2026);

            for (int i = 0; i < totalServices; i++)
            {
                int dishPrice = random.Next(1500, 35000); // Entre $1.500 y $35.000 CLP
                float patience = (float)random.NextDouble(); // 0.0 a 1.0
                float listening = (float)(random.NextDouble() * 16.0); // 0 a 16 segundos
                string playingGenre = genresList[random.Next(0, genresList.Length)];
                var customerPrefs = new[] { genresList[random.Next(0, genresList.Length)] };

                bool isCompatible = MusicTasteTipPolicy.IsGenreCompatible(playingGenre, customerPrefs);
                float effectiveListening = isCompatible ? listening : 0f;

                // 1. Venta de plato
                int dishSale = dishPrice;

                // 2. Propina regular (50% chance si paciencia > 0.4)
                int regularTip = (patience > 0.4f && random.NextDouble() < 0.6) ? Mathf.RoundToInt(dishPrice * 0.10f) : 0;

                // 3. Propina musical
                int musicTip = MusicTasteTipPolicy.CalculateBonus(dishPrice, patience, effectiveListening);
                Assert.LessOrEqual(musicTip, 1500, $"La propina musical del servicio {i} excedió el tope de $1.500 CLP");

                // 4. Otras bonificaciones (aderezos, frenesí ocasional)
                int otherBonuses = 0;
                if (random.NextDouble() < 0.2) // 20% con aderezo
                {
                    otherBonuses += Mathf.RoundToInt(dishPrice * 0.15f);
                }
                if (random.NextDouble() < 0.05) // 5% con Frenesí
                {
                    otherBonuses += (dishSale + regularTip);
                }

                // Registrar ingreso en el manager económico oficial
                _economy.RecordServiceIncome(dishSale, regularTip, musicTip, otherBonuses, $"service_{i}");

                Assert.GreaterOrEqual(_economy.Coins, 0, $"Saldo negativo detectado en servicio {i}");
            }

            // Verificación contable consolidada de los 120 servicios
            long expectedAccumulated = _economy.TotalDishSales + _economy.TotalRegularTips +
                                      _economy.TotalMusicTips + _economy.TotalOtherBonuses;

            long actualGain = (long)_economy.Coins - startingCoins;
            Assert.AreEqual(expectedAccumulated, actualGain, "La suma del desglose contable debe coincidir al 100% con las monedas totales");
            Assert.Greater(_economy.TotalMusicTips, 0, "Debe haber existido recaudación de propinas musicales válidas durante la simulación");
        }
    }
}
#endif
