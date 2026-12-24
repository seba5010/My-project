#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    public sealed partial class ExpansionesFlujoEditModeTests
    {
        private sealed partial class MockSaveManager
        {
            protected override bool IsLoadingSession => false;
            public int ExpansionRequests { get; private set; }
            public string Snapshot { get; private set; }

            public override void RequestSaveSoon(string motivo)
            {
                if (motivo == "compra_expansion") ExpansionRequests++;
                base.RequestSaveSoon(motivo);
            }

            public override bool SaveGame()
            {
                // Mismo exportador que usa SaveManager en el restaurante, sólo en memoria.
                ExpansionManager.Instance.PopulateSaveData(CurrentSave);
                Snapshot = JsonUtility.ToJson(CurrentSave);
                return true;
            }

            public void AdvanceDebounce() => TickSaveSoon(1.6f);
        }

        [Test]
        public void CompraCompleta_Taller_CobraUnaVez_AbreSala_YRecargaDesdeLaCompra()
        {
            const string id = "exp_crafting";
            const int price = 220300;
            var expansion = Resources.Load<ExpansionSO>("Expansions/" + id);
            Assert.IsNotNull(expansion);
            Assert.AreEqual(price, expansion.costGold);
            mockSave.CurrentSave.hasStartedGame = true;
            var economy = CreateEconomyManager(price - 1);
            CreateProgressionManager(level: 10);
            CreateMasteryManager(stars: 20);
            var manager = CreateExpansionManager();
            var camera = CreateCameraController();
            var bounds = System.Array.Find(FourRooms, def => def.id == id).roomBounds;
            var room = CreateRoom(id, bounds);
            var events = new List<ExpansionSO>();
            GameEvents.OnExpansionUnlocked += events.Add;
            try
            {
                InvokeInstanceMethod(room, "OnEnable");
                InvokeInstanceMethod(room, "Start");
                Assert.IsFalse(manager.UnlockExpansion(expansion));
                Assert.AreEqual(price - 1, economy.Coins);
                Assert.AreEqual(price - 1, mockSave.CurrentSave.coins);
                Assert.IsFalse(manager.IsExpansionUnlocked(id));
                Assert.IsFalse(room.IsUnlocked);
                Assert.IsTrue(room.lockedDoorBlocker.activeSelf);
                Assert.IsTrue(room.lockedInteriorOverlay.activeSelf);
                Assert.IsFalse(room.openDoorVisual.activeSelf);
                Assert.IsFalse(room.openDoorTrigger.enabled);
                Assert.AreEqual(camera.baseMaxBounds, camera.maxBounds);
                Assert.IsEmpty(events);
                Assert.AreEqual(0, mockSave.ExpansionRequests);
                Assert.IsNull(mockSave.Snapshot);

                // Queda saldo para otra compra, de modo que el saldo no impide la recompra.
                economy.RestoreCoinsSnapshot(3 * price);
                Assert.IsTrue(manager.UnlockExpansion(expansion));
                Assert.AreEqual(2 * price, economy.Coins);
                CollectionAssert.AreEqual(new[] { expansion }, events);
                Assert.IsTrue(room.IsUnlocked);
                Assert.IsFalse(room.lockedDoorBlocker.activeSelf);
                Assert.IsFalse(room.lockedInteriorOverlay.activeSelf);
                Assert.IsTrue(room.unlockedInteriorGroup.activeSelf);
                Assert.IsTrue(room.openDoorVisual.activeSelf);
                Assert.IsTrue(room.openDoorTrigger.enabled);
                Assert.AreEqual(bounds.xMax, camera.maxBounds.x);
                Assert.AreEqual(1, mockSave.ExpansionRequests);
                Assert.IsTrue(mockSave.isSaveDirty);
                Assert.IsFalse(manager.UnlockExpansion(expansion));
                Assert.AreEqual(2 * price, economy.Coins);

                mockSave.AdvanceDebounce();
                Assert.IsFalse(mockSave.isSaveDirty);
                mockSave.CurrentSave = JsonUtility.FromJson<SaveData>(mockSave.Snapshot);
                mockSave.CurrentSave.NormalizeCollections();
                Assert.AreEqual(2 * price, mockSave.CurrentSave.coins);
                economy.RestoreCoinsSnapshot(mockSave.CurrentSave.coins);
                room.ApplyLockState(false, notifyCamera: true);
                Assert.AreEqual(camera.baseMaxBounds, camera.maxBounds);
                var restored = CreateExpansionManager();
                Assert.IsFalse(restored.IsExpansionUnlocked(id));
                InvokeInstanceMethod(restored, "Start");
                Assert.IsTrue(restored.IsExpansionUnlocked(id));
                Assert.IsTrue(room.IsUnlocked);
                Assert.IsFalse(room.lockedDoorBlocker.activeSelf);
                Assert.IsTrue(room.openDoorTrigger.enabled);
                Assert.AreEqual(bounds.xMax, camera.maxBounds.x);
                Assert.IsFalse(restored.UnlockExpansion(expansion));
                Assert.AreEqual(2 * price, economy.Coins);
                Assert.AreEqual(1, events.Count);
                Assert.AreEqual(1, mockSave.ExpansionRequests);
            }
            finally
            {
                GameEvents.OnExpansionUnlocked -= events.Add;
                InvokeInstanceMethod(room, "OnDisable");
            }
        }
    }
}
#endif
