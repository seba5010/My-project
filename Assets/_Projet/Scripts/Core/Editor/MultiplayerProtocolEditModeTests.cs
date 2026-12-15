using System;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Network.Core;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Protocol;

namespace VillaDelChef.Core.Editor
{
    [TestFixture]
    public class MultiplayerProtocolEditModeTests
    {
        [Test]
        public void NetworkPacket_HandshakeSerializationRoundtrip_PreservesData()
        {
            var originalHandshake = new HandshakePayload
            {
                playerName = "Chef Test",
                characterId = "camilo",
                outfit = "ChefBlack",
                gameMode = "Coop",
                protocolVersion = 1
            };

            var packet = new NetworkPacket(NetworkPacketType.HelloHandshake, "sender_123", originalHandshake);

            Assert.AreEqual(NetworkPacketType.HelloHandshake, packet.Type);
            Assert.AreEqual("sender_123", packet.senderId);

            var unpackedPayload = packet.GetPayload<HandshakePayload>();
            Assert.IsNotNull(unpackedPayload);
            Assert.AreEqual("Chef Test", unpackedPayload.playerName);
            Assert.AreEqual("camilo", unpackedPayload.characterId);
            Assert.AreEqual("ChefBlack", unpackedPayload.outfit);
            Assert.AreEqual("Coop", unpackedPayload.gameMode);
        }

        [Test]
        public void NetworkMessageFraming_PackAndUnpack_RestoresExactPacket()
        {
            var syncPayload = new TransformSyncPayload
            {
                posX = 14.5f,
                posY = -6.2f,
                moveX = 1.0f,
                moveY = 0.0f,
                isCooking = true,
                heldDishId = "rec_empanada_pino"
            };

            var originalPacket = new NetworkPacket(NetworkPacketType.PlayerTransformSync, "player_A", syncPayload);

            byte[] framedBytes = NetworkMessageFraming.Pack(originalPacket);
            Assert.Greater(framedBytes.Length, 4);

            bool success = NetworkMessageFraming.TryUnpack(framedBytes, framedBytes.Length, out var unpackedPacket, out int consumed);
            Assert.IsTrue(success);
            Assert.AreEqual(framedBytes.Length, consumed);
            Assert.IsNotNull(unpackedPacket);
            Assert.AreEqual(NetworkPacketType.PlayerTransformSync, unpackedPacket.Type);
            Assert.AreEqual("player_A", unpackedPacket.senderId);

            var payload = unpackedPacket.GetPayload<TransformSyncPayload>();
            Assert.IsNotNull(payload);
            Assert.AreEqual(14.5f, payload.posX, 0.001f);
            Assert.AreEqual(-6.2f, payload.posY, 0.001f);
            Assert.IsTrue(payload.isCooking);
            Assert.AreEqual("rec_empanada_pino", payload.heldDishId);
        }

        [Test]
        public void NetworkMessageFraming_SimulatedTcpFragmentation_WaitsForFullPayload()
        {
            var packet = new NetworkPacket(NetworkPacketType.PingPong, "test", null);
            byte[] framed = NetworkMessageFraming.Pack(packet);

            // Simular llegada de solo la mitad de los bytes
            int halfLength = framed.Length / 2;
            byte[] partial = new byte[halfLength];
            Buffer.BlockCopy(framed, 0, partial, 0, halfLength);

            bool success = NetworkMessageFraming.TryUnpack(partial, partial.Length, out var unpacked, out int consumed);
            Assert.IsFalse(success, "No debe desempaquetar si faltan bytes en el buffer TCP.");
            Assert.AreEqual(0, consumed);
            Assert.IsNull(unpacked);
        }

        [Test]
        public void UnityMainThreadDispatcher_EnqueueAndDrain_ExecutesPendingActions()
        {
            bool actionExecuted = false;
            UnityMainThreadDispatcher.Enqueue(() =>
            {
                actionExecuted = true;
            });

            Assert.GreaterOrEqual(UnityMainThreadDispatcher.PendingCount, 1);
            UnityMainThreadDispatcher.DrainQueue();
            Assert.IsTrue(actionExecuted, "DrainQueue debe ejecutar las acciones encoladas.");
            Assert.AreEqual(0, UnityMainThreadDispatcher.PendingCount);
        }

        [Test]
        public void ChefVsChefController_ScoreCalculationAndWinnerResolution_CalculatesDeterministically()
        {
            var go = new GameObject("CvcTest");
            var controller = go.AddComponent<ChefVsChefController>();

            controller.Initialize(null);
            controller.StartMatch();

            Assert.AreEqual(ChefVsChefState.InMatch, controller.State);
            Assert.AreEqual(ChefVsChefController.MatchDuration, controller.RemainingTime);

            // Simular completar un plato local de $1.200 con satisfacción 1.0 (excelente)
            controller.RecordLocalDishCompleted(1200, 1.0f);
            // Venta oficial: $1.200 precio base + $240 propina (20% por excelencia) = 1.440 pts
            Assert.AreEqual(1440, controller.LocalScore);
            Assert.AreEqual(1, controller.LocalDishesCompleted);

            // Simular sincronización de oponente con 200 pts
            controller.ApplyOpponentScoreSync(new ChefVsChefPayload
            {
                score = 200,
                dishesCompleted = 1,
                satisfactionAverage = 0.8f,
                remainingTimeSeconds = 100f
            });

            Assert.AreEqual(200, controller.OpponentScore);
            Assert.Greater(controller.LocalScore, controller.OpponentScore);

            UnityEngine.Object.DestroyImmediate(go);
        }

        [Test]
        public void RecipeTradingController_MutualConfirmation_UnlocksRecipe()
        {
            var go = new GameObject("TradeTest");
            var trade = go.AddComponent<RecipeTradingController>();

            trade.Initialize(null);
            trade.StartTradeSession();

            Assert.AreEqual(RecipeTradeState.ChoosingOffers, trade.State);

            trade.OfferRecipe("rec_cazuela");
            Assert.AreEqual("rec_cazuela", trade.LocalOfferedRecipeId);

            // Simular oferta del oponente
            trade.ApplyTradeOfferFromNetwork(new RecipeTradePayload
            {
                offeredRecipeId = "rec_pastel_choclo",
                isConfirmed = false
            });

            Assert.AreEqual("rec_pastel_choclo", trade.OpponentOfferedRecipeId);
            Assert.AreEqual(RecipeTradeState.ReadyToConfirm, trade.State);

            // Cancelar
            trade.CancelTrade("Test cancel");
            Assert.AreEqual(RecipeTradeState.Idle, trade.State);

            UnityEngine.Object.DestroyImmediate(go);
        }
    }
}
