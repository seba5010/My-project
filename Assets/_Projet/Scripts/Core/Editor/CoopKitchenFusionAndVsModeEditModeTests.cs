using System;
using System.Collections.Generic;
using NUnit.Framework;
using VillaDelChef.EditorTools;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Protocol;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    [TestFixture]
    public class CoopKitchenFusionAndVsModeEditModeTests
    {
        private GameObject _holder;

        [SetUp]
        public void SetUp()
        {
            _holder = new GameObject("TestCoopKitchenFusionHolder");
        }

        [TearDown]
        public void TearDown()
        {
            if (_holder != null) UnityEngine.Object.DestroyImmediate(_holder);
        }

        [Test]
        public void CoopKitchenFusion_CreateLocalKitchenExportPayload_ConstructsValidPayload()
        {
            var payload = CoopKitchenFusionService.CreateLocalKitchenExportPayload();
            Assert.IsNotNull(payload);
            Assert.IsNotNull(payload.furnitureItems);
        }

        [Test]
        public void CoopKitchenFusion_ApplyGuestKitchenLayout_ExpandsKitchenAndRecordsGuest()
        {
            var service = _holder.AddComponent<CoopKitchenFusionService>();

            var payload = new CoopKitchenLayoutPayload
            {
                chefName = "Chef Andrea",
                kitchenTheme = "Campestre",
                furnitureItems = new List<CoopFurnitureItem>
                {
                    new CoopFurnitureItem { furnitureID = "station_mesaamasado", gridX = 14, gridY = 5, rotationDegrees = 0 },
                    new CoopFurnitureItem { furnitureID = "station_freidora", gridX = 11, gridY = 1, rotationDegrees = 0 }
                }
            };

            bool applied = service.ApplyGuestKitchenLayout(payload);
            Assert.IsTrue(applied);
            Assert.IsTrue(service.IsFusionActive);
            Assert.AreEqual("Chef Andrea", service.GuestChefName);

            service.RestoreSoloKitchen();
            Assert.IsFalse(service.IsFusionActive);
            Assert.AreEqual("", service.GuestChefName);
            Assert.AreEqual(0, service.MergedItemCount);
        }

        [Test]
        public void ChefVsChef_CerradoEnNivel4_AbiertoEnNivel5()
        {
            // Decisión del dueño 2026-12-27: el VS se abre con el multijugador al nivel 5.
            using (var nivel = new NivelDePrueba(4))
            {
                Assert.IsFalse(ChefVsChefController.IsVsModeUnlocked);
                Assert.AreEqual(MultijugadorAcceso.MensajeNivel, ChefVsChefController.VsLockedReason);

                var controller = _holder.AddComponent<ChefVsChefController>();
                Assert.IsFalse(controller.TryStartMatch(out string reason));
                Assert.IsNotEmpty(reason);
                Assert.AreEqual(ChefVsChefState.Idle, controller.State);

                nivel.Nivel = 5;
                Assert.IsTrue(controller.TryStartMatch(out _));
                Assert.AreEqual(ChefVsChefState.InMatch, controller.State);
            }
        }

        [Test]
        public void ChefVsChef_RecordLocalDishSale_TracksRevenueAndDeterminesWinnerByCoins()
        {
            var controller = _holder.AddComponent<ChefVsChefController>();
            controller.Initialize(packet => { });

            controller.StartMatch();
            Assert.AreEqual(ChefVsChefState.InMatch, controller.State);

            // Chef Local vende 2 platos por 350 monedas en total
            controller.RecordLocalDishSale(150, 20, 1.0f); // 170
            controller.RecordLocalDishSale(150, 30, 1.0f); // 180 -> Total 350
            Assert.AreEqual(350, controller.LocalSalesCoins);
            Assert.AreEqual(350, controller.LocalScore);
            Assert.AreEqual(2, controller.LocalDishesCompleted);

            // Oponente vende platos por 250 monedas
            var oppPayload = new ChefVsChefPayload
            {
                score = 250,
                totalSalesCoins = 250,
                dishesCompleted = 3,
                satisfactionAverage = 0.95f,
                remainingTimeSeconds = 10f,
                isMatchOver = false
            };
            controller.ApplyOpponentScoreSync(oppPayload);
            Assert.AreEqual(250, controller.OpponentSalesCoins);
            Assert.AreEqual(250, controller.OpponentScore);

            // Finalizar por tiempo: gana el que venda más monedas (Local: 350 > Oponente: 250)
            oppPayload.isMatchOver = true;
            oppPayload.winnerId = "Local";
            controller.ApplyOpponentScoreSync(oppPayload);
            Assert.AreEqual(ChefVsChefState.RoundEnded, controller.State);
            Assert.AreEqual(1, controller.RondasLocal);

            controller.SiguienteRonda();
            controller.RecordLocalDishSale(150, 200, 1.0f);
            controller.ApplyOpponentScoreSync(oppPayload);
            Assert.AreEqual(ChefVsChefState.MatchEnded, controller.State);
            Assert.AreEqual("Local", controller.WinnerId);
            Assert.IsTrue(controller.IsLocalWinner);
        }

        [Test]
        public void NetworkPacket_CoopKitchenLayoutPayload_SerializesCorrectly()
        {
            var layout = new CoopKitchenLayoutPayload
            {
                chefName = "Chef Diego",
                kitchenTheme = "Moderno",
                furnitureItems = new List<CoopFurnitureItem>
                {
                    new CoopFurnitureItem { furnitureID = "station_horno_industrial", gridX = 15, gridY = 1, rotationDegrees = 90 }
                }
            };

            var packet = new NetworkPacket(NetworkPacketType.CoopKitchenLayoutSync, "guest_client", layout);
            Assert.AreEqual(NetworkPacketType.CoopKitchenLayoutSync, packet.Type);

            var unpacked = packet.GetPayload<CoopKitchenLayoutPayload>();
            Assert.IsNotNull(unpacked);
            Assert.AreEqual("Chef Diego", unpacked.chefName);
            Assert.AreEqual(1, unpacked.furnitureItems.Count);
            Assert.AreEqual("station_horno_industrial", unpacked.furnitureItems[0].furnitureID);
            Assert.AreEqual(15, unpacked.furnitureItems[0].gridX);
            Assert.AreEqual(1, unpacked.furnitureItems[0].gridY);
            Assert.AreEqual(90, unpacked.furnitureItems[0].rotationDegrees);
        }
    }
}
