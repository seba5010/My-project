#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Tilemaps;
using VillaDelChef.Characters;
using VillaDelChef.Farming;
using VillaDelChef.Managers;
using VillaDelChef.PlayerInput;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_BORDES_230")]
    public class SalasCerradasEditModeTests
    {
        private EditModeStaticScope staticScope;
        private readonly List<GameObject> createdObjects = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            staticScope = new EditModeStaticScope(
                typeof(ExpansionManager),
                typeof(SaveManager),
                typeof(CameraController2D)
            );
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();
            staticScope?.Dispose();
            staticScope = null;
        }

        private GameObject Track(GameObject go)
        {
            createdObjects.Add(go);
            return go;
        }

        [Test]
        public void LockedRoom_HidesAllRendererTypesAndWorldCanvas_WithoutDisablingObjectsOrColliders()
        {
            GameObject roomGO = Track(new GameObject("Room_exp_crops"));
            RestaurantExpansionRoom room = roomGO.AddComponent<RestaurantExpansionRoom>();
            room.expansionID = "exp_crops";
            room.roomBounds = new Rect(-20f, -12f, 10f, 10f);

            GameObject blockerGO = Track(new GameObject("LockedDoorBlocker"));
            blockerGO.transform.SetParent(roomGO.transform, false);
            BoxCollider2D blockerCol = blockerGO.AddComponent<BoxCollider2D>();
            room.lockedDoorBlocker = blockerGO;

            GameObject spriteChild = new GameObject("RoomSprite");
            spriteChild.transform.SetParent(roomGO.transform, false);
            SpriteRenderer sr = spriteChild.AddComponent<SpriteRenderer>();

            GameObject tileChild = new GameObject("RoomTilemap");
            tileChild.transform.SetParent(roomGO.transform, false);
            tileChild.AddComponent<Tilemap>();
            TilemapRenderer tr = tileChild.AddComponent<TilemapRenderer>();

            GameObject lineChild = new GameObject("RoomLine");
            lineChild.transform.SetParent(roomGO.transform, false);
            LineRenderer lr = lineChild.AddComponent<LineRenderer>();

            GameObject meshChild = new GameObject("RoomTextMesh");
            meshChild.transform.SetParent(roomGO.transform, false);
            MeshRenderer mr = meshChild.AddComponent<MeshRenderer>();

            GameObject worldCanvasChild = new GameObject("RoomWorldCanvas");
            worldCanvasChild.transform.SetParent(roomGO.transform, false);
            Canvas worldCanvas = worldCanvasChild.AddComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace;

            // CropPlot dentro de roomBounds (fuera de la jerarquía de la sala).
            GameObject plotGO = Track(new GameObject("CropPlot_Test"));
            plotGO.transform.position = new Vector3(-15f, -7f, 0f);
            BoxCollider2D plotCol = plotGO.AddComponent<BoxCollider2D>();
            SpriteRenderer plotSr = plotGO.AddComponent<SpriteRenderer>();
            CropPlot plot = plotGO.AddComponent<CropPlot>();
            plot.plotBaseRenderer = plotSr;

            room.ApplyLockState(false, notifyCamera: false);

            Assert.IsTrue(sr.forceRenderingOff);
            Assert.IsTrue(tr.forceRenderingOff);
            Assert.IsTrue(lr.forceRenderingOff);
            Assert.IsTrue(mr.forceRenderingOff);
            Assert.IsFalse(worldCanvas.enabled);
            Assert.IsTrue(plotSr.forceRenderingOff);

            // No desactiva GameObjects, colisionadores ni el script de cultivo.
            Assert.IsTrue(plotGO.activeSelf);
            Assert.IsTrue(plotCol.enabled);
            Assert.IsTrue(plot.enabled);
            Assert.IsTrue(blockerGO.activeSelf);
            Assert.IsTrue(blockerCol.enabled);

            // Si un hijo vuelve a encender enabled o se crea uno nuevo y se refresca, sigue oculto.
            plotSr.enabled = true;
            GameObject runtimeGlow = new GameObject("RuntimeGlow");
            runtimeGlow.transform.SetParent(plotGO.transform, false);
            SpriteRenderer glowSr = runtimeGlow.AddComponent<SpriteRenderer>();

            GameObject runtimeBorder = Track(new GameObject("RuntimeBorder"));
            runtimeBorder.transform.position = new Vector3(-14f, -6f, 0f);
            LineRenderer borderLr = runtimeBorder.AddComponent<LineRenderer>();
            borderLr.SetPositions(new[] { new Vector3(-14f, -6f, 0f), new Vector3(-13f, -6f, 0f) });

            room.RefreshLockedVisibility();

            Assert.IsTrue(plotSr.forceRenderingOff);
            Assert.IsTrue(glowSr.forceRenderingOff);
            Assert.IsTrue(borderLr.forceRenderingOff);
        }

        [Test]
        public void UnlockRoom_RestoresPreviousRendererAndCanvasStates_WithoutEnablingPreDisabledOnes()
        {
            GameObject roomGO = Track(new GameObject("Room_exp_market"));
            RestaurantExpansionRoom room = roomGO.AddComponent<RestaurantExpansionRoom>();
            room.expansionID = "exp_market";
            room.roomBounds = new Rect(10f, -12f, 10f, 10f);

            GameObject visibleChild = new GameObject("VisibleWall");
            visibleChild.transform.SetParent(roomGO.transform, false);
            SpriteRenderer visibleSr = visibleChild.AddComponent<SpriteRenderer>();
            visibleSr.enabled = true;
            visibleSr.forceRenderingOff = false;

            GameObject alreadyHiddenChild = new GameObject("AlreadyOff");
            alreadyHiddenChild.transform.SetParent(roomGO.transform, false);
            SpriteRenderer alreadyOffSr = alreadyHiddenChild.AddComponent<SpriteRenderer>();
            alreadyOffSr.enabled = false;
            alreadyOffSr.forceRenderingOff = true;

            GameObject disabledCanvasGO = new GameObject("DisabledWorldCanvas");
            disabledCanvasGO.transform.SetParent(roomGO.transform, false);
            Canvas disabledCanvas = disabledCanvasGO.AddComponent<Canvas>();
            disabledCanvas.renderMode = RenderMode.WorldSpace;
            disabledCanvas.enabled = false;

            GameObject enabledCanvasGO = new GameObject("EnabledWorldCanvas");
            enabledCanvasGO.transform.SetParent(roomGO.transform, false);
            Canvas enabledCanvas = enabledCanvasGO.AddComponent<Canvas>();
            enabledCanvas.renderMode = RenderMode.WorldSpace;
            enabledCanvas.enabled = true;

            room.ApplyLockState(false, notifyCamera: false);
            Assert.IsTrue(visibleSr.forceRenderingOff);
            Assert.IsTrue(alreadyOffSr.forceRenderingOff);
            Assert.IsFalse(enabledCanvas.enabled);
            Assert.IsFalse(disabledCanvas.enabled);

            room.ApplyLockState(true, notifyCamera: false);
            Assert.IsFalse(visibleSr.forceRenderingOff);
            Assert.IsTrue(visibleSr.enabled);
            Assert.IsTrue(alreadyOffSr.forceRenderingOff);
            Assert.IsFalse(alreadyOffSr.enabled);
            Assert.IsTrue(enabledCanvas.enabled);
            Assert.IsFalse(disabledCanvas.enabled);
        }

        [Test]
        public void LockedRoom_NeverHidesBaseWallsFloorsPlayerOrExpansionSign()
        {
            GameObject roomGO = Track(new GameObject("Room_exp_crafting"));
            RestaurantExpansionRoom room = roomGO.AddComponent<RestaurantExpansionRoom>();
            room.expansionID = "exp_crafting";
            room.sharedWallName = "Wall_Right";
            room.roomBounds = new Rect(-5f, -5f, 10f, 10f);

            GameObject wallRight = Track(new GameObject("Wall_Right"));
            wallRight.transform.position = Vector3.zero;
            SpriteRenderer wallRightSr = wallRight.AddComponent<SpriteRenderer>();

            GameObject wallLeft = Track(new GameObject("Wall_Left"));
            wallLeft.transform.position = Vector3.zero;
            SpriteRenderer wallLeftSr = wallLeft.AddComponent<SpriteRenderer>();

            GameObject wallTop = Track(new GameObject("Wall_Top"));
            wallTop.transform.position = Vector3.zero;
            SpriteRenderer wallTopSr = wallTop.AddComponent<SpriteRenderer>();

            GameObject floorDining = Track(new GameObject("Floor_Dining"));
            floorDining.transform.position = Vector3.zero;
            SpriteRenderer floorDiningSr = floorDining.AddComponent<SpriteRenderer>();

            GameObject floorKitchen = Track(new GameObject("Floor_Kitchen"));
            floorKitchen.transform.position = Vector3.zero;
            SpriteRenderer floorKitchenSr = floorKitchen.AddComponent<SpriteRenderer>();

            GameObject player = Track(new GameObject("PlayerAvatar_Chef"));
            player.tag = "Player";
            player.transform.position = Vector3.zero;
            SpriteRenderer playerSr = player.AddComponent<SpriteRenderer>();

            GameObject sign = Track(new GameObject("ExpansionSign_Crafting"));
            sign.transform.SetParent(roomGO.transform, false);
            sign.transform.position = Vector3.zero;
            SpriteRenderer signSr = sign.AddComponent<SpriteRenderer>();

            // Muro oscuro propio de la sala: sí debe ocultarse.
            GameObject darkRoomWall = new GameObject("DarkRoomWall");
            darkRoomWall.transform.SetParent(roomGO.transform, false);
            SpriteRenderer darkRoomWallSr = darkRoomWall.AddComponent<SpriteRenderer>();

            room.ApplyLockState(false, notifyCamera: false);

            Assert.IsFalse(wallRightSr.forceRenderingOff);
            Assert.IsFalse(wallLeftSr.forceRenderingOff);
            Assert.IsFalse(wallTopSr.forceRenderingOff);
            Assert.IsFalse(floorDiningSr.forceRenderingOff);
            Assert.IsFalse(floorKitchenSr.forceRenderingOff);
            Assert.IsFalse(playerSr.forceRenderingOff);
            Assert.IsFalse(signSr.forceRenderingOff);
            Assert.IsTrue(darkRoomWallSr.forceRenderingOff);
        }
    }
}
#endif
