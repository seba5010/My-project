#if UNITY_EDITOR
using NUnit.Framework;
using VillaDelChef.EditorTools;

namespace VillaDelChef.EditorTests
{
    /// <summary>VDC-L3-02: el generador del informe económico produce texto sin excepciones. No escribe en disco.</summary>
    [Category("VDC_L3_02_ECONOMIA")]
    public class EconomySimulatorEditModeTests
    {
        [Test]
        public void BuildReport_WithSyntheticInput_ProducesTableAndProposal()
        {
            var input = new EconomySimulator.SimulationInput();
            input.dishes.Add(new EconomySimulator.DishStat { id = "rec_a", level = 1, inV1Curve = true, price = 5900, cost = 1500, seconds = 30f });
            input.dishes.Add(new EconomySimulator.DishStat { id = "rec_b", level = 2, inV1Curve = true, price = 7900, cost = 2500, seconds = 45f });
            input.expansions.Add(new EconomySimulator.PricedItem { id = "exp_test", level = 2, cost = 280000 });
            input.furniture.Add(new EconomySimulator.PricedItem { id = "table_test", level = 3, cost = 79000 });

            string report = null;
            Assert.DoesNotThrow(() => report = EconomySimulator.BuildReport(input));
            Assert.IsFalse(string.IsNullOrWhiteSpace(report));
            StringAssert.Contains("| 20 |", report);
            StringAssert.Contains("exp_test", report);
            StringAssert.Contains("Propuesta de ajuste", report);
        }

        [Test]
        public void BuildReport_WithProjectAssets_DoesNotThrow()
        {
            string report = null;
            Assert.DoesNotThrow(() => report = EconomySimulator.BuildReport(EconomySimulator.CollectInput()));
            Assert.IsFalse(string.IsNullOrWhiteSpace(report));
        }
    }
}
#endif
