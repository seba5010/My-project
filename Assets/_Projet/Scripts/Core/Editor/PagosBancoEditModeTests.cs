using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>Caja con efectivo y tarjeta (Banco Patito) y precios del juego compilado.</summary>
    public class PagosBancoEditModeTests
    {
        [Test]
        public void Card_OnlyFromLevelThree()
        {
            Assert.IsFalse(RestaurantPayments.UsesCard(1, 0f));
            Assert.IsFalse(RestaurantPayments.UsesCard(2, 0f));
            Assert.IsTrue(RestaurantPayments.UsesCard(3, 0f));
            Assert.IsFalse(RestaurantPayments.UsesCard(3, 0.99f), "También hay clientes con efectivo.");
        }

        [Test]
        public void Fee_IsSmall_AndQuickTipBeatsIt()
        {
            Assert.AreEqual(61, RestaurantPayments.CardFee(3050));
            Assert.Greater(RestaurantPayments.QuickTipFor(3050), RestaurantPayments.CardFee(3050));
            Assert.AreEqual(0, RestaurantPayments.CardFee(0));
        }

        [Test]
        public void SafeAdd_NeverOverflows() =>
            Assert.AreEqual(int.MaxValue, RestaurantPayments.SafeAdd(int.MaxValue - 5, 100));

        [Test]
        public void WithoutRegister_PaymentStaysImmediate() =>
            Assert.IsFalse(RestaurantPayments.TryReceive(3000, 0, 0, 0, "", "", "", Vector3.zero));

        [Test]
        public void PendingMoney_SurvivesSaveRoundTrip()
        {
            var save = new SaveData { cashPending = 3350, bankPending = 5635 };
            save.bankMovements.Add(new BankMovementSaveEntry { day = 2, label = "Pago de Seba", amount = 5635 });
            var loaded = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(save));
            Assert.AreEqual(3350, loaded.cashPending);
            Assert.AreEqual(5635, loaded.bankPending);
            Assert.AreEqual("Pago de Seba", loaded.bankMovements[0].label);
        }

        [Test]
        public void Receipt_Group_SharesOnePaperWithEveryDish()
        {
            var save = new SaveData();
            RestaurantPayments.AddReceipt(save, "Millaray", "Completo Italiano", 1400, 100, 0, "mesa1", false);
            ReceiptSaveEntry r = RestaurantPayments.AddReceipt(save, "Seba", "Preparar Cazuela", 3000, 200, 0, "mesa1", false);
            Assert.AreEqual(1, save.receipts.Count);
            Assert.AreEqual("Millaray y Seba", r.customer);
            Assert.AreEqual(2, r.lines.Count);
            Assert.AreEqual("Cazuela", r.lines[1].dish, "Sin el verbo de la receta.");
            Assert.AreEqual(300, r.tip);
            Assert.AreEqual(4700, r.total);

            r = RestaurantPayments.AddReceipt(save, "Nico", "Completo Italiano", 1400, 0, 0, "mesa1", false);
            Assert.AreEqual("Millaray y 2 más", r.customer);
            Assert.AreEqual("2 x Completo Italiano", ReceiptPaperUI.VisibleLines(r)[0].dish);
            Assert.AreEqual(2800, ReceiptPaperUI.VisibleLines(r)[0].amount);

            RestaurantPayments.AddReceipt(save, "Amaro", "Humita", 900, 0, 0, "", true);
            Assert.AreEqual(2, save.receipts.Count, "Quien viene solo tiene su propia boleta.");
            Assert.AreEqual(2, save.receipts[0].number);
        }

        [Test]
        public void Receipt_ManyDishes_AreSummarizedAndAddUp()
        {
            var save = new SaveData();
            ReceiptSaveEntry r = null;
            for (int i = 0; i < 5; i++) r = RestaurantPayments.AddReceipt(save, "Ana", "Plato " + i, 100 * (i + 1), 0, 0, "g", false);
            var lines = ReceiptPaperUI.VisibleLines(r);
            Assert.AreEqual(ReceiptPaperUI.MaxLines, lines.Count);
            Assert.AreEqual("y 3 platos más", lines[2].dish);
            int sum = 0;
            foreach (var line in lines) sum += line.amount;
            Assert.AreEqual(r.total, sum);
        }

        [Test]
        public void Receipts_AreCapped_AndSurviveSaveRoundTrip()
        {
            var save = new SaveData();
            for (int i = 0; i < RestaurantPayments.MaxReceipts + 5; i++)
                RestaurantPayments.AddReceipt(save, "Ana", "Humita", 900, 0, 18, "", true);
            Assert.AreEqual(RestaurantPayments.MaxReceipts, save.receipts.Count);
            var loaded = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(save));
            Assert.AreEqual(RestaurantPayments.MaxReceipts + 5, loaded.receipts[0].number);
            Assert.AreEqual("Humita", loaded.receipts[0].lines[0].dish);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void ReceiptPaper_HasArtAndData(bool card)
        {
            var root = new GameObject("Raiz", typeof(RectTransform));
            try
            {
                var receipt = RestaurantPayments.AddReceipt(new SaveData(), "Millaray", "Humita", 900, 50, 0, "", card);
                RectTransform paper = ReceiptPaperUI.Build(root.transform, receipt);
                Assert.IsNotNull(paper.GetComponent<UnityEngine.UI.Image>().sprite, "Falta el papel en Resources/UI/Receipts.");
                Assert.IsNotNull(Resources.Load<Font>("Fonts/Caveat-Bold"));
                string all = "";
                foreach (var text in paper.GetComponentsInChildren<UnityEngine.UI.Text>()) all += text.text + "|";
                StringAssert.Contains("Millaray", all);
                StringAssert.Contains("Humita", all);
                StringAssert.Contains(ChileanCurrency.Format(950), all);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void DeferredIncome_CountsOnceAndPaysOnce()
        {
            var go = new GameObject("Eco_Test");
            try
            {
                var eco = go.AddComponent<EconomyManager>();
                int start = eco.Coins;
                int earned = 0;
                System.Action<int, CoinSource> count = (amount, _) => earned += amount;
                EconomyManager.OnCoinsEarned += count;
                try
                {
                    int total = eco.RecordDeferredServiceIncome(3000, 300, 0, 50);
                    Assert.AreEqual(3350, total);
                    Assert.AreEqual(start, eco.Coins, "El saldo no cambia hasta cobrar.");
                    eco.SettleDeferredIncome(total);
                    Assert.AreEqual(start + 3350, eco.Coins);
                    Assert.AreEqual(3350, earned, "El ingreso del día se cuenta una sola vez.");
                }
                finally { EconomyManager.OnCoinsEarned -= count; }
            }
            finally { Object.DestroyImmediate(go); }
        }

        [Test]
        public void ChileanPrices_KeepAssetsReferenced()
        {
            // Sin referencia viva, el juego compilado releía los platos con el precio viejo ($95).
            ChileEconomyPrices.ApplyToLoadedResources();
            foreach (RecipeSO recipe in Resources.LoadAll<RecipeSO>("Recipes"))
                Assert.IsTrue(ChileEconomyPrices.IsPinned(recipe), recipe.name);
            foreach (IngredientSO ingredient in Resources.LoadAll<IngredientSO>("Ingredients"))
                Assert.IsTrue(ChileEconomyPrices.IsPinned(ingredient), ingredient.name);
        }

        [TestCase(0)]
        [TestCase(10)]
        [TestCase(12340)]
        [TestCase(20000)]
        [TestCase(1987650)]
        public void DineroChileno_PiecesNeverExceedTheAmount(int amount)
        {
            var pieces = DineroChileno.Desglosar(amount);
            int sum = 0;
            foreach (int piece in pieces) { sum += piece; Assert.Contains(piece, DineroChileno.Valores); }
            Assert.LessOrEqual(pieces.Count, 9);
            Assert.LessOrEqual(sum, amount);
            if (amount == 20000) { Assert.AreEqual(amount, sum); Assert.GreaterOrEqual(pieces.Count, 4, "un solo billete se cambia por sencillo"); }
        }

        [Test]
        public void DineroChileno_EveryCoinAndBillHasItsOwnDrawing()
        {
            var seen = new System.Collections.Generic.HashSet<Sprite>();
            foreach (int value in DineroChileno.Valores)
            {
                Sprite sprite = DineroChileno.Dibujo(value);
                Assert.IsNotNull(sprite, value.ToString());
                Assert.IsTrue(seen.Add(sprite), value + " repite dibujo");
            }
            foreach (Sprite sprite in new[] { DineroChileno.Pila, DineroChileno.Bolsa, DineroChileno.Fajo })
                Assert.IsTrue(sprite != null && seen.Add(sprite));
        }

        [TestCase("Preparar Chicharrón de Cerdo Frito", "Vamos a preparar Chicharrón de Cerdo Frito")]
        [TestCase("Amasar churrasca", "Vamos a amasar churrasca")]
        [TestCase("Ensalada Chilena Fresca", "Vamos a preparar Ensalada Chilena Fresca")]
        [TestCase("Costillar al horno", "Vamos a preparar Costillar al horno")]
        public void PrepareLine_DoesNotRepeatTheVerb(string recipe, string expected) =>
            Assert.AreEqual(expected, CookStationUI.PrepareLine(recipe));
    }
}
