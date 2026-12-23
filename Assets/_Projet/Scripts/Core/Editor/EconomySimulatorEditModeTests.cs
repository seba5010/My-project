#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VillaDelChef.EditorTools;
using VillaDelChef.Progression;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-L3-02: pruebas EditMode del simulador económico. Todas construyen sus propios datos
    /// sintéticos; ninguna escribe en disco ni ejecuta el menú. El segundo test heredado sí lee
    /// los assets reales del proyecto, pero solo para comprobar que el informe se construye.
    /// </summary>
    [Category("VDC_L3_02_ECONOMIA")]
    public class EconomySimulatorEditModeTests
    {
        // ------------------------------------------------------------------ Datos sintéticos

        private static EconomySimulator.SimulationInput BuildSyntheticInput()
        {
            var input = new EconomySimulator.SimulationInput
            {
                minSpawnInterval = 10f,
                maxSpawnInterval = 10f,
                initialCapital = 0,
                tableCount = 4,
                seatsPerTable = 4,
                xpRequiredForLevel = level => 100,
            };
            input.dishes.Add(new EconomySimulator.DishStat { id = "rec_a", level = 1, inV1Curve = true, price = 1000, assetPrice = 140, cost = 400, seconds = 30f, xpReward = 10 });
            input.dishes.Add(new EconomySimulator.DishStat { id = "rec_b", level = 2, inV1Curve = true, price = 2000, assetPrice = 340, cost = 900, seconds = 40f, xpReward = 20 });
            input.expansions.Add(new EconomySimulator.PricedItem { id = "exp_a", level = 1, cost = 1000, assetCost = 100 });
            input.expansions.Add(new EconomySimulator.PricedItem { id = "exp_b", level = 2, cost = 2000, assetCost = 200 });
            input.furniture.Add(new EconomySimulator.PricedItem { id = "table_a", level = 3, cost = 500 });
            input.furniture.Add(new EconomySimulator.PricedItem { id = "chair_a", level = 3, cost = 700 });
            input.quests.Add(new EconomySimulator.QuestStat { id = "q_hist", category = QuestCategory.Historia, requiredLevel = 2, rewardCoins = 100 });
            input.quests.Add(new EconomySimulator.QuestStat { id = "q_daily", category = QuestCategory.Diaria, requiredLevel = 2, rewardCoins = 100 });
            return input;
        }

        // ------------------------------------------------------------------ Heredadas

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

        // ------------------------------------------------------------------ Simulación

        [Test]
        public void Simulate_ComputesMarginsCostsAndXp_FromSyntheticDishes()
        {
            var rows = EconomySimulator.Simulate(BuildSyntheticInput());

            Assert.AreEqual(EconomySimulator.MaxLevel, rows.Count);
            Assert.AreEqual(600f, rows[0].avgMargin, 0.001f);
            Assert.AreEqual(400f, rows[0].averageIngredientCost, 0.001f);
            Assert.AreEqual(850f, rows[1].avgMargin, 0.001f);
            Assert.AreEqual(100, rows[0].xpToNextLevel);
            Assert.Greater(rows[1].xpPerHour, 0f);
            Assert.AreEqual(100f / rows[1].xpPerHour, rows[1].hoursToNextLevel, 0.001f);
            Assert.AreEqual(400f * rows[0].dishesPerHour, rows[0].ingredientCostPerHour, 0.001f);
        }

        [Test]
        public void Seats_FollowInitialTables()
        {
            var input = BuildSyntheticInput();
            input.tableCount = 1;
            input.seatsPerTable = 2;

            var rows = EconomySimulator.Simulate(input);

            Assert.AreEqual(2, rows[0].seats);
            Assert.AreEqual(2, rows[rows.Count - 1].seats);
        }

        [Test]
        public void ExpansionHours_AppearOnlyFromUnlockLevel_AndEqualCostOverIncome()
        {
            var rows = EconomySimulator.Simulate(BuildSyntheticInput());

            Assert.IsTrue(rows[0].expansionHours.ContainsKey("exp_a"));
            Assert.IsFalse(rows[0].expansionHours.ContainsKey("exp_b"));
            Assert.AreEqual(1000f / rows[0].incomePerHourV1, rows[0].expansionHours["exp_a"], 0.001f);
            Assert.AreEqual(2000f / rows[1].incomePerHourV1, rows[1].expansionHours["exp_b"], 0.001f);
        }

        [Test]
        public void Furniture_CostAtLevel_IsSummedAndConvertedToHours()
        {
            var rows = EconomySimulator.Simulate(BuildSyntheticInput());

            Assert.AreEqual(0, rows[1].newFurniture);
            Assert.AreEqual(2, rows[2].newFurniture);
            Assert.AreEqual(1200, rows[2].newFurnitureCost);
            Assert.AreEqual(1200f / rows[2].incomePerHourV1, rows[2].furnitureHours, 0.001f);
        }

        [Test]
        public void CumulativeHoursToAfford_UsesInitialCapitalAndAccumulatedIncome()
        {
            var input = BuildSyntheticInput();
            var rows = EconomySimulator.Simulate(input);

            float hours = EconomySimulator.CumulativeHoursToAfford(input, rows, 1000);
            Assert.Greater(hours, 0f);
            Assert.Less(hours, 1f, "El primer nivel ya genera más de $1.000/h.");

            input.initialCapital = 1000000;
            Assert.AreEqual(0f, EconomySimulator.CumulativeHoursToAfford(input, rows, 1000), 0.0001f);
        }

        // ------------------------------------------------------------------ CSV

        [Test]
        public void BuildCsv_HasHeaderAndOneRowPerLevel_WithExpansionColumns()
        {
            string csv = EconomySimulator.BuildCsv(BuildSyntheticInput());
            string[] lines = csv.Split(new[] { '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);

            Assert.AreEqual(EconomySimulator.MaxLevel + 1, lines.Length);
            string[] header = lines[0].Split(',');
            CollectionAssert.Contains(header, "horas_exp_a");
            CollectionAssert.Contains(header, "horas_exp_b");
            CollectionAssert.Contains(header, "xp_por_hora");
            CollectionAssert.Contains(header, "margen_medio");
            for (int i = 0; i < lines.Length; i++)
                Assert.AreEqual(header.Length, lines[i].Split(',').Length, "Fila con columnas distintas: " + lines[i]);
        }

        // ------------------------------------------------------------------ RESUMEN y propuestas

        [Test]
        public void BuildEconomySummary_ContainsCitedSourcesAndProposalSections()
        {
            string summary = EconomySimulator.BuildEconomySummary(BuildSyntheticInput());

            StringAssert.Contains("## 1. Fuentes de datos", summary);
            StringAssert.Contains("ProgressionManager.cs:45", summary);
            StringAssert.Contains("ChileEconomyPrices.cs:110", summary);
            StringAssert.Contains("## 7. Propuesta de curva", summary);
            StringAssert.Contains("exp_a", summary);
            StringAssert.Contains("q_hist", summary);
        }

        [Test]
        public void QuestProposal_ScalesWithCategoryMinutes_AndStaysInClamp()
        {
            var input = BuildSyntheticInput();
            var rows = EconomySimulator.Simulate(input);
            int history = EconomySimulator.ProposeQuestReward(input, rows, input.quests[0]);
            int daily = EconomySimulator.ProposeQuestReward(input, rows, input.quests[1]);

            Assert.Greater(history, daily, "Historia propone más minutos de ingreso que Diaria.");
            Assert.GreaterOrEqual(daily, EconomySimulator.MinQuestReward);
            Assert.LessOrEqual(history, EconomySimulator.MaxQuestReward);
        }

        [Test]
        public void EffectiveQuestCoins_ReplicatesCurrentClamp()
        {
            Assert.AreEqual(0, EconomySimulator.EffectiveQuestCoins(0));
            Assert.AreEqual(2500, EconomySimulator.EffectiveQuestCoins(10));
            Assert.AreEqual(8000, EconomySimulator.EffectiveQuestCoins(200));
            Assert.AreEqual(40000, EconomySimulator.EffectiveQuestCoins(1500));
            Assert.AreEqual(2500, EconomySimulator.EffectiveQuestCoins(2500));
        }

        // ------------------------------------------------------------------ Curva real

        [Test]
        public void RealProgressionCurve_MatchesDocumentedFormula()
        {
            var go = new GameObject("EconomySimulator_Test_Progression");
            go.SetActive(false);
            try
            {
                var progression = go.AddComponent<ProgressionManager>();
                Assert.AreEqual(180, progression.GetExperienceRequiredForLevel(1));
                Assert.AreEqual(180 + 200 + 35, progression.GetExperienceRequiredForLevel(2));
                Assert.AreEqual(180 + 19 * 200 + 19 * 19 * 35, progression.GetExperienceRequiredForLevel(20));
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        // ------------------------------------------------------------------ R30

        [Test]
        public void EconomySimulator_NeverCallsEditorApplicationExit()
        {
            var methods = typeof(EconomySimulator).GetMethods(
                BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance | BindingFlags.DeclaredOnly);

            foreach (var method in methods)
            {
                MethodBody body = method.GetMethodBody();
                if (body == null) continue;
                byte[] il = body.GetILAsByteArray();
                if (il == null) continue;

                for (int i = 0; i + 4 < il.Length; i++)
                {
                    byte opcode = il[i];
                    // call (0x28), callvirt (0x6F) y newobj (0x73) llevan un token de 4 bytes.
                    if (opcode != 0x28 && opcode != 0x6F && opcode != 0x73) continue;
                    int token = BitConverter.ToInt32(il, i + 1);
                    MethodBase callee = null;
                    try { callee = method.Module.ResolveMethod(token, null, null); }
                    catch { /* token que no es un método: bytes de un operando anterior */ }
                    if (callee == null) continue;
                    Assert.IsFalse(
                        callee.DeclaringType == typeof(EditorApplication) && callee.Name == "Exit",
                        $"{method.Name} no debe llamar a EditorApplication.Exit (R30).");
                }
            }
        }
    }
}
#endif
