#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-KITCHEN-STARTER-001. These tests protect the editable room bounds, static
    /// wall occupancy, floor overlays and the canonical starter slot geometry.
    /// </summary>
    [Category("VDC_KITCHEN_STARTER_001")]
    public class KitchenStarterLayoutEditModeTests
    {
        private readonly List<GameObject> created = new List<GameObject>();
        private readonly List<ScriptableObject> assets = new List<ScriptableObject>();
        private GridManager grid;
        private GameObject gridObject;

        [SetUp]
        public void SetUp()
        {
            gridObject = Track(new GameObject("QA_StarterGrid"));
            grid = gridObject.AddComponent<GridManager>();
            grid.gridWidth = 32;
            grid.gridHeight = 24;
            grid.InitializeGrid();
            SetGridInstance(grid);
        }

        [TearDown]
        public void TearDown()
        {
            SetGridInstance(null);
            for (int i = created.Count - 1; i >= 0; i--)
                if (created[i] != null) Object.DestroyImmediate(created[i]);
            created.Clear();
            for (int i = assets.Count - 1; i >= 0; i--)
                if (assets[i] != null) Object.DestroyImmediate(assets[i]);
            assets.Clear();
        }

        [Test]
        public void Zones_UseEditableRoomBounds_AndNeverClassifyStreetAsKitchen()
        {
            Assert.AreEqual(ZoneType.Kitchen, grid.GetZoneAt(8, 1));
            Assert.AreEqual(ZoneType.Kitchen, grid.GetZoneAt(23, 6));
            Assert.AreEqual(ZoneType.Dining, grid.GetZoneAt(8, 7));
            Assert.AreEqual(ZoneType.Dining, grid.GetZoneAt(23, 15));
            Assert.AreEqual(ZoneType.Exterior, grid.GetZoneAt(5, 4));
            Assert.AreEqual(ZoneType.Exterior, grid.GetZoneAt(25, 4));
            Assert.AreEqual(ZoneType.Exterior, grid.GetZoneAt(12, 0));
        }

        [Test]
        public void SetRoomBounds_ReclassifiesRoomsWithoutTouchingExpansionZones()
        {
            grid.SetRoomBounds(new RectInt(8, 1, 16, 7), new RectInt(8, 8, 16, 8));

            Assert.AreEqual(ZoneType.Kitchen, grid.GetZoneAt(8, 7));
            Assert.AreEqual(ZoneType.Dining, grid.GetZoneAt(8, 8));
            Assert.AreEqual(ZoneType.Dining, grid.GetZoneAt(8, 15));
            Assert.AreEqual(ZoneType.Exterior, grid.GetZoneAt(5, 4));

            grid.SetRoomBounds(new RectInt(8, 1, 16, 6), new RectInt(8, 7, 16, 9));
            Assert.AreEqual(ZoneType.Dining, grid.GetZoneAt(8, 7));
        }

        [Test]
        public void StaticOuterWalls_RemainBlockedAfterObjectUnregisters()
        {
            Assert.IsTrue(grid.GetCell(7, 4).isStaticObstacle);
            Assert.IsFalse(grid.IsWalkable(7, 4));

            GridObject probe = MakeGridObject(MakeFurniture("probe", FurnitureCategory.Decoracion, 1, 1));
            grid.SetOccupancy(7, 4, 1, 1, probe, false);
            grid.ClearOccupancyForObject(7, 4, 1, 1, probe);

            Assert.IsFalse(grid.IsWalkable(7, 4), "A wall hole must never appear when furniture unregisters.");
            Assert.IsTrue(grid.GetCell(7, 4).isStaticObstacle);

            grid.SetOccupancy(10, 3, 1, 1, probe, true);
            Assert.IsFalse(grid.IsWalkable(10, 3));
            grid.ClearOccupancyForObject(10, 3, 1, 1, probe);
            Assert.IsTrue(grid.IsWalkable(10, 3));
        }

        [Test]
        public void Floors_AreOverlays_AndDoNotBlockFurnitureOrClearOtherOwners()
        {
            FurnitureSO floorSO = MakeFurniture("qa_floor", FurnitureCategory.Piso, 1, 1);
            GridObject floor = MakeGridObject(floorSO);
            var floorRenderer = floor.gameObject.AddComponent<SpriteRenderer>();
            floor.Setup(floorSO, new Vector2Int(10, 3));

            Assert.Greater(floorRenderer.sortingOrder, -50,
                "Custom floors must render above the base restaurant floor layer.");
            Assert.IsNull(grid.GetCell(10, 3).occupyingObject, "Floors must not own grid cells.");
            Assert.IsTrue(grid.IsAreaAvailable(10, 3, 1, 1), "Furniture can be placed over a floor.");

            FurnitureSO stationSO = MakeFurniture("qa_station", FurnitureCategory.Cocina, 1, 1);
            GridObject station = MakeGridObject(stationSO);
            station.Setup(stationSO, new Vector2Int(10, 3));

            Assert.AreEqual(station, grid.GetCell(10, 3).occupyingObject);
            floor.UnregisterFromGrid();
            Assert.AreEqual(station, grid.GetCell(10, 3).occupyingObject,
                "Removing a floor must not clear the furniture that sits on it.");
        }

        [Test]
        public void FloorAndWallAssets_AllowKitchenPlacement()
        {
            string[] ids = { "floor_wood_oak", "floor_terracotta", "wall_kitchen_aqua", "wall_kitchen_partition" };
            foreach (string id in ids)
            {
                var asset = AssetDatabase.LoadAssetAtPath<FurnitureSO>(
                    "Assets/_Projet/Resources/Furniture/" + id + ".asset");
                Assert.IsNotNull(asset, id);
                CollectionAssert.Contains(asset.allowedZones, ZoneType.Kitchen, id);
            }
        }

        [Test]
        public void StarterSlots_StayInsideKitchen_AndNeverOverlap()
        {
            var used = new HashSet<Vector2Int>();
            var bounds = new RectInt(8, 1, 16, 6);

            foreach (var slot in KitchenLayoutPlan.Slots)
            {
                var asset = AssetDatabase.LoadAssetAtPath<FurnitureSO>(
                    "Assets/_Projet/Resources/Furniture/" + slot.id + ".asset");
                Assert.IsNotNull(asset, "Missing starter asset: " + slot.id);
                int width = asset.GridWidth;
                int depth = asset.GridDepth;

                for (int x = slot.position.x; x < slot.position.x + width; x++)
                {
                    for (int y = slot.position.y; y < slot.position.y + depth; y++)
                    {
                        var cell = new Vector2Int(x, y);
                        Assert.IsTrue(bounds.Contains(cell),
                            "Starter slot outside kitchen: " + slot.id + " at " + cell);
                        Assert.IsTrue(used.Add(cell),
                            "Starter slots overlap at " + cell + " (" + slot.id + ")");
                    }
                }
            }
        }

        private GameObject Track(GameObject go)
        {
            created.Add(go);
            return go;
        }

        private GridObject MakeGridObject(FurnitureSO data)
        {
            var go = Track(new GameObject("QA_" + data.furnitureID));
            var obj = go.AddComponent<GridObject>();
            obj.furnitureData = data;
            return obj;
        }

        private FurnitureSO MakeFurniture(string id, FurnitureCategory category, int width, int depth)
        {
            var so = ScriptableObject.CreateInstance<FurnitureSO>();
            so.furnitureID = id;
            so.furnitureName = id;
            so.category = category;
            so.sizeX = width;
            so.sizeY = depth;
            so.useKitchenModules = false;
            assets.Add(so);
            return so;
        }

        private static void SetGridInstance(GridManager value)
        {
            var field = typeof(GridManager).GetField(
                "<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(null, value);
                return;
            }

            var property = typeof(GridManager).GetProperty(
                "Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(property, "GridManager.Instance not found");
            property.SetValue(null, value);
        }
    }
}
#endif
