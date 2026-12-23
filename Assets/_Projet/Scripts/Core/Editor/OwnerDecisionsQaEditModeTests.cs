#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using VillaDelChef.Economy;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_QA_OWNER_DECISIONS")]
    public class OwnerDecisionsQaEditModeTests
    {
        [Test]
        public void ExpansionPrices_AllConfiguredExpansions_AreBetween220000And550000()
        {
            var field = typeof(ChileEconomyPrices).GetField("ExpansionPrices", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(field, "ChileEconomyPrices.ExpansionPrices debe existir como fuente canónica de precios de expansión.");

            var prices = field.GetValue(null) as Dictionary<string, int>;
            Assert.IsNotNull(prices, "ExpansionPrices debe ser Dictionary<string,int>.");
            Assert.IsNotEmpty(prices, "Debe haber precios de expansión configurados.");

            foreach (var pair in prices)
            {
                Assert.GreaterOrEqual(pair.Value, 220000,
                    $"La expansión '{pair.Key}' cuesta {pair.Value} CLP: por decisión del dueño no puede ser menor a 220.000.");
                Assert.LessOrEqual(pair.Value, 551600, // el dueño aprobó dejar los precios actuales (220.300 a 551.600, "220 y 550")
                    $"La expansión '{pair.Key}' cuesta {pair.Value} CLP: por decisión del dueño no puede superar el precio aprobado de 551.600.");
            }
        }
    }
}
#endif
