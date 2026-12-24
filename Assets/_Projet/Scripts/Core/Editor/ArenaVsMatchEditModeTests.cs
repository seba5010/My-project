using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Network.Modes;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.Core.Editor
{
    [TestFixture]
    public class ArenaVsMatchEditModeTests
    {
        [Test]
        public void ArenaVs_LayoutSymmetry_MirroredEquallyAndNeutralCorridorPreserved()
        {
            var slots = ArenaVsLayoutBuilder.GenerateCanonicalLayout();
            Assert.IsNotNull(slots);
            Assert.Greater(slots.Count, 0);

            // Validar simetría matemática exacta
            bool isValid = ArenaVsLayoutBuilder.ValidateSymmetry(slots, out string error);
            Assert.IsTrue(isValid, $"La arena debe ser simétrica y válida: {error}");

            int hostStations = 0;
            int guestStations = 0;

            foreach (var slot in slots)
            {
                if (slot.isHostSide)
                {
                    hostStations++;
                    Assert.Less(slot.gridPos.x, ArenaVsLayoutBuilder.CenterLaneMinX, "Estación del host debe estar al oeste del corredor central");
                }
                else
                {
                    guestStations++;
                    Assert.Greater(slot.gridPos.x, ArenaVsLayoutBuilder.CenterLaneMaxX, "Estación del guest debe estar al este del corredor central");
                }
            }

            Assert.AreEqual(hostStations, guestStations, "Ambos chefs deben tener exactamente la misma cantidad de estaciones.");
        }

        [Test]
        public void ArenaVs_SandboxInventory_ProvidesIdenticalEqualStock()
        {
            var inv = ArenaVsSandboxInventory.CreateNormalizedStartingInventory();
            Assert.IsNotNull(inv);

            foreach (var ingId in ArenaVsSandboxInventory.NormalizedIngredientIDs)
            {
                Assert.IsTrue(inv.ContainsKey(ingId), $"Inventario sandbox debe contener '{ingId}'.");
                Assert.AreEqual(ArenaVsSandboxInventory.DefaultInitialQuantity, inv[ingId], $"Cantidad inicial de '{ingId}' debe ser 20.");
            }

            // Validar recetas autorizadas
            Assert.IsTrue(ArenaVsSandboxInventory.IsRecipeAllowedInArena("rec_completo_italiano"));
            Assert.IsTrue(ArenaVsSandboxInventory.IsRecipeAllowedInArena("rec_cazuela_vacuno"));
            Assert.IsTrue(ArenaVsSandboxInventory.IsRecipeAllowedInArena("rec_pan_amasado"));
            Assert.IsTrue(ArenaVsSandboxInventory.IsRecipeAllowedInArena("rec_fries"));
            Assert.IsFalse(ArenaVsSandboxInventory.IsRecipeAllowedInArena("rec_receta_trampa_no_permitida"));
        }

        [Test]
        public void LiveSalesScoreboardUI_ReflectsSalesAndIdentifiesLeaderCorrectly()
        {
            var go = new GameObject("ScoreboardTest");
            try
            {
                var scoreboard = go.AddComponent<LiveSalesScoreboardUI>();

                var timerText = new GameObject("Timer", typeof(Text)).GetComponent<Text>();
                var localSalesText = new GameObject("LocalSales", typeof(Text)).GetComponent<Text>();
                var oppSalesText = new GameObject("OppSales", typeof(Text)).GetComponent<Text>();
                var leadText = new GameObject("Lead", typeof(Text)).GetComponent<Text>();

                scoreboard.BindFields(timerText, localSalesText, oppSalesText, leadText);

                // Caso 1: Local liderando por $500
                scoreboard.RefreshDisplay(1500, 1000, 120f);
                StringAssert.Contains("02:00", timerText.text);
                StringAssert.Contains("1.500", localSalesText.text);
                StringAssert.Contains("1.000", oppSalesText.text);
                StringAssert.Contains("liderando", leadText.text);

                // Caso 2: Empate
                scoreboard.RefreshDisplay(2000, 2000, 60f);
                StringAssert.Contains("01:00", timerText.text);
                StringAssert.Contains("Empate", leadText.text);

                // Caso 3: Rival liderando
                scoreboard.RefreshDisplay(1000, 2500, 10f);
                StringAssert.Contains("00:10", timerText.text);
                StringAssert.Contains("Rival", leadText.text);

                Object.DestroyImmediate(timerText.gameObject);
                Object.DestroyImmediate(localSalesText.gameObject);
                Object.DestroyImmediate(oppSalesText.gameObject);
                Object.DestroyImmediate(leadText.gameObject);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void PlayerController_TouchAndGamepadInput_NormalizesDirectionCorrectly()
        {
            var go = new GameObject("PlayerInputTest");
            try
            {
                var pc = go.AddComponent<PlayerController>();

                // Vector que excede magnitud 1
                pc.SetTouchInput(new Vector2(2f, 0f));
                Assert.LessOrEqual(pc.touchMoveInput.magnitude, 1.001f, "El input táctil debe clampearse a magnitud máxima 1.");

                pc.SetTouchInput(new Vector2(0f, -0.5f));
                Assert.AreEqual(-0.5f, pc.touchMoveInput.y);

                pc.SetTouchInput(Vector2.zero);
                Assert.AreEqual(Vector2.zero, pc.touchMoveInput);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
