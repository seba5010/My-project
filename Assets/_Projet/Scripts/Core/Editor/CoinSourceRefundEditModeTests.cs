#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// L4-12: los reembolsos y las ventas de muebles acreditan monedas pero NO son ingresos
    /// ganados, por lo que no deben avanzar las misiones EarnCoins. La venta de un plato sí.
    /// </summary>
    [Category("VDC_L4_12_COIN_SOURCE")]
    public class CoinSourceRefundEditModeTests
    {
        private GameObject economyObject;
        private EconomyManager economyManager;
        private readonly List<int> earnCoinsEvents = new List<int>();
        private Action<QuestType, string, int> earnCoinsSpy;

        [SetUp]
        public void SetUp()
        {
            TearDown();

            economyObject = new GameObject("L4-12_EconomyManager");
            economyManager = economyObject.AddComponent<EconomyManager>();
            SetSingleton(typeof(EconomyManager), "_instance", economyManager);

            earnCoinsEvents.Clear();
            earnCoinsSpy = (type, targetID, amount) =>
            {
                if (type == QuestType.EarnCoins) earnCoinsEvents.Add(amount);
            };
            GameEvents.OnQuestProgressMade += earnCoinsSpy;
        }

        [TearDown]
        public void TearDown()
        {
            if (earnCoinsSpy != null)
            {
                GameEvents.OnQuestProgressMade -= earnCoinsSpy;
                earnCoinsSpy = null;
            }

            if (economyObject != null)
            {
                UnityEngine.Object.DestroyImmediate(economyObject);
                economyObject = null;
            }
            economyManager = null;

            foreach (var em in UnityEngine.Object.FindObjectsByType<EconomyManager>())
            {
                if (em != null) UnityEngine.Object.DestroyImmediate(em.gameObject);
            }

            SetSingleton(typeof(EconomyManager), "_instance", null);
            earnCoinsEvents.Clear();
        }

        [Test]
        public void RefundAndFurnitureSale_DoNotAdvanceEarnCoins_ButDishSaleDoes()
        {
            int coinsBefore = economyManager.Coins;

            economyManager.AddCoins(50, CoinSource.Reembolso);
            Assert.AreEqual(coinsBefore + 50, economyManager.Coins, "El reembolso debe acreditar el saldo.");
            Assert.IsEmpty(earnCoinsEvents, "Un reembolso no debe avanzar EarnCoins.");

            economyManager.AddCoins(30, CoinSource.VentaMueble);
            Assert.AreEqual(coinsBefore + 80, economyManager.Coins, "La venta de mueble debe acreditar el saldo.");
            Assert.IsEmpty(earnCoinsEvents, "Una venta de mueble no debe avanzar EarnCoins.");

            economyManager.AddCoins(120, CoinSource.Venta);
            CollectionAssert.AreEqual(new[] { 120 }, earnCoinsEvents,
                "La venta de un plato sí debe avanzar EarnCoins.");
        }

        private static void SetSingleton(Type type, string name, object value)
        {
            var property = type.GetProperty(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (property != null && property.CanWrite) { property.SetValue(null, value); return; }
            var field = type.GetField(name, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic)
                        ?? type.GetField("<" + name + ">k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"{type.Name}.{name} not found");
            field.SetValue(null, value);
        }
    }
}
#endif
