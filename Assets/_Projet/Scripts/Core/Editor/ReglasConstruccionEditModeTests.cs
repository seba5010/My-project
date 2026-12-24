#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Economy;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("QA_REGLAS_CONSTRUCCION")]
    public sealed class ReglasConstruccionEditModeTests
    {
        public sealed class MockSaveManager : SaveManager
        {
            public SaveData mockData = new SaveData();

            public override SaveData CurrentSave
            {
                get => mockData;
                set => mockData = value;
            }

            public override SaveData SaveData => mockData;

            public override void MarkDirty()
            {
                isSaveDirty = true;
            }
        }

        private readonly List<Object> createdObjects = new List<Object>();
        private SaveManager previousSaveInstance;
        private GridManager previousGridInstance;
        private BuildManager previousBuildInstance;
        private EconomyManager previousEconomyInstance;

        private GridManager grid;
        private BuildManager build;
        private EconomyManager economy;
        private MockSaveManager mockSaveManager;

        [SetUp]
        public void SetUp()
        {
            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousGridInstance = GridManager.Instance;
            previousBuildInstance = BuildManager.Instance;
            previousEconomyInstance = EconomyManager.Instance;

            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticPropertyBacking(typeof(GridManager), "Instance", null);
            SetStaticPropertyBacking(typeof(BuildManager), "Instance", null);
            SetStaticPropertyBacking(typeof(EconomyManager), "Instance", null);

            GameObject saveGo = Track(new GameObject("QA_Reglas_MockSaveManager"));
            mockSaveManager = saveGo.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData { coins = 50000, hasStartedGame = true };
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            GameObject gridGo = Track(new GameObject("QA_Reglas_GridManager"));
            grid = gridGo.AddComponent<GridManager>();
            grid.gridWidth = 32;
            grid.gridHeight = 24;
            grid.cellSize = 1f;
            grid.gridOrigin = new Vector2(-16f, -12f);
            InvokeLifecycle(grid, "Awake");

            GameObject economyGo = Track(new GameObject("QA_Reglas_EconomyManager"));
            economy = economyGo.AddComponent<EconomyManager>();
            InvokeLifecycle(economy, "Awake");
            FieldInfo coinsField = typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(coinsField, "EconomyManager.coins field not found");
            coinsField.SetValue(economy, 50000);

            GameObject buildGo = Track(new GameObject("QA_Reglas_BuildManager"));
            build = buildGo.AddComponent<BuildManager>();
            InvokeLifecycle(build, "Awake");
        }

        [TearDown]
        public void TearDown()
        {
            if (build != null)
            {
                build.SetBuildMode(false);
                List<GridObject> snapshot = new List<GridObject>(build.activeFurniture);
                int maxCount = Mathf.Min(snapshot.Count, 256);
                for (int i = 0; i < maxCount; i++)
                {
                    if (snapshot[i] != null) Track(snapshot[i].gameObject);
                }
            }

            int maxCreated = Mathf.Min(createdObjects.Count, 512);
            for (int i = maxCreated - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
            SetStaticPropertyBacking(typeof(GridManager), "Instance", previousGridInstance);
            SetStaticPropertyBacking(typeof(BuildManager), "Instance", previousBuildInstance);
            SetStaticPropertyBacking(typeof(EconomyManager), "Instance", previousEconomyInstance);
        }

        [Test]
        public void R15_KitchenCentralCorridorAndInteriorDoorway_RemainFree()
        {
            FurnitureSO station = CreateFurnitureSO("station_freidora", 1, 1, FurnitureCategory.Cocina, new List<ZoneType> { ZoneType.Kitchen });
            FurnitureSO door = CreateFurnitureSO("door_kitchen_test", 1, 1, FurnitureCategory.Pared, new List<ZoneType> { ZoneType.Kitchen, ZoneType.Dining });
            FurnitureSO chair = CreateFurnitureSO("chair_wood", 1, 1, FurnitureCategory.Silla, new List<ZoneType> { ZoneType.Dining });

            // Corredor central y = 2, 3, 4 entre x = 8..23 debe rechazar estaciones y puertas.
            for (int x = 8; x <= 23; x++)
            {
                for (int y = 2; y <= 4; y++)
                {
                    Assert.IsFalse(TryPlaceAt(station, new Vector2Int(x, y)), $"R15: No debe permitir estación en corredor ({x},{y}).");
                    Assert.IsFalse(TryPlaceAt(door, new Vector2Int(x, y)), $"R15: No debe permitir puerta en corredor ({x},{y}).");
                }
            }

            // Puerta interior (13,5)-(13,6) y pasillo (13,7) deben rechazar muebles/estaciones.
            Assert.IsFalse(TryPlaceAt(station, new Vector2Int(13, 5)), "R15: Pasillo interior (13,5) debe quedar libre.");
            Assert.IsFalse(TryPlaceAt(station, new Vector2Int(13, 6)), "R15: Puerta interior (13,6) debe quedar libre.");
            Assert.IsFalse(TryPlaceAt(chair, new Vector2Int(13, 7)), "R15: Umbral comedor (13,7) debe quedar libre.");
        }

        [Test]
        public void R18_CannotPlaceOutsideRestaurantFootprintOrOnWalls()
        {
            // Incluso sin allowedZones declaradas, no debe permitir colocar fuera de la huella del restaurante.
            FurnitureSO decorNoZones = CreateFurnitureSO("decor_test", 1, 1, FurnitureCategory.Decoracion, new List<ZoneType>());
            FurnitureSO floorNoZones = CreateFurnitureSO("floor_test", 1, 1, FurnitureCategory.Piso, new List<ZoneType>());
            FurnitureSO stationNoZones = CreateFurnitureSO("station_test", 1, 1, FurnitureCategory.Cocina, new List<ZoneType>());

            // Exterior (vacío negro fuera de muros)
            Assert.IsFalse(TryPlaceAt(decorNoZones, new Vector2Int(3, 5)), "R18: No debe colocar decoración en Exterior (3,5).");
            Assert.IsFalse(TryPlaceAt(floorNoZones, new Vector2Int(26, 10)), "R18: No debe colocar piso en Exterior (26,10).");
            Assert.IsFalse(TryPlaceAt(stationNoZones, new Vector2Int(12, 18)), "R18: No debe colocar estación en Exterior (12,18).");

            // Muros estáticos del edificio
            Assert.IsFalse(TryPlaceAt(decorNoZones, new Vector2Int(7, 5)), "R18: No debe colocar sobre muro izquierdo (7,5).");
            Assert.IsFalse(TryPlaceAt(decorNoZones, new Vector2Int(24, 5)), "R18: No debe colocar sobre muro derecho (24,5).");
            Assert.IsFalse(TryPlaceAt(decorNoZones, new Vector2Int(12, 0)), "R18: No debe colocar sobre muro sur (12,0).");
            Assert.IsFalse(TryPlaceAt(floorNoZones, new Vector2Int(10, 16)), "R18: No debe colocar piso sobre muro norte (10,16).");

            // Dentro del comedor sí debe permitir colocar.
            Assert.IsTrue(TryPlaceAt(decorNoZones, new Vector2Int(10, 10)), "R18: Debe permitir colocar dentro del comedor (10,10).");
        }

        [Test]
        public void Section47_ApplyRotationVisuals_UsesFlipXWithoutRotatingTransform()
        {
            FurnitureSO chairSO = CreateFurnitureSO("chair_wood_rot", 1, 1, FurnitureCategory.Silla, new List<ZoneType> { ZoneType.Dining });
            chairSO.spriteFront = CreateSprite(16, 16);
            chairSO.spriteBack = CreateSprite(16, 16);
            chairSO.spriteSideRight = CreateSprite(16, 16);
            chairSO.spriteSideLeft = null; // 270° debe reutilizar spriteSideRight con flipX = true

            GameObject go = Track(new GameObject("RotTestObj"));
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            GridObject obj = go.AddComponent<GridObject>();
            obj.Setup(chairSO, new Vector2Int(10, 10), 0);

            int[] rotations = { 0, 90, 180, 270 };
            for (int i = 0; i < rotations.Length; i++)
            {
                int rot = rotations[i];
                obj.ApplyRotationVisuals(rot);
                Assert.AreEqual(Quaternion.identity, obj.transform.rotation, $"4.7: transform.rotation debe ser identity en {rot}°.");
                Assert.AreEqual(rot, obj.rotationDegrees);
                if (rot == 270)
                {
                    Assert.IsTrue(sr.flipX, "4.7: 270° sin spriteSideLeft debe activar flipX.");
                    Assert.AreSame(chairSO.spriteSideRight, sr.sprite);
                }
                else
                {
                    Assert.IsFalse(sr.flipX, $"4.7: {rot}° no debe activar flipX.");
                }
            }
        }

        [Test]
        public void Section46_ChairsLinkToNearestTableUpToCapacity_AndUnlinkOnMoveOrSell()
        {
            FurnitureSO tableSO = CreateFurnitureSO("table_wood", 2, 2, FurnitureCategory.Mesa, new List<ZoneType> { ZoneType.Dining });
            tableSO.maxDinersCapacity = 4;
            FurnitureSO chairSO = CreateFurnitureSO("chair_wood", 1, 1, FurnitureCategory.Silla, new List<ZoneType> { ZoneType.Dining });

            Assert.IsTrue(TryPlaceAt(tableSO, new Vector2Int(10, 10)));
            Table table = grid.GetCell(10, 10).occupyingObject as Table;
            Assert.IsNotNull(table);
            Track(table.gameObject);

            // Colocar 5 sillas alrededor de la mesa 2x2 (capacidad 4)
            Vector2Int[] chairPositions =
            {
                new Vector2Int(9, 10),
                new Vector2Int(12, 10),
                new Vector2Int(10, 9),
                new Vector2Int(10, 12),
                new Vector2Int(11, 9)
            };
            List<Chair> chairs = new List<Chair>();
            for (int i = 0; i < chairPositions.Length; i++)
            {
                Assert.IsTrue(TryPlaceAt(chairSO, chairPositions[i]));
                Chair c = grid.GetCell(chairPositions[i].x, chairPositions[i].y).occupyingObject as Chair;
                Assert.IsNotNull(c);
                Track(c.gameObject);
                chairs.Add(c);
            }

            Assert.AreEqual(4, table.chairs.Count, "4.6: La mesa 2x2 no debe exceder su capacidad de 4 sillas.");
            Assert.IsNull(chairs[4].attachedTable, "4.6: La 5ta silla no debe vincularse a una mesa llena.");

            // Al mover la mesa lejos, las sillas originales quedan desvinculadas.
            build.StartMovingObject(table);
            for (int i = 0; i < chairs.Count; i++)
            {
                Assert.IsNull(chairs[i].attachedTable, "4.6: Al iniciar movimiento de mesa, sus sillas deben desvincularse.");
            }

            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(18, 10)));
            Assert.IsTrue(build.TryPlaceObject(), "Debe poder mover la mesa a (18,10).");
            for (int i = 0; i < chairs.Count; i++)
            {
                Assert.IsNull(chairs[i].attachedTable, "4.6: Sillas dejadas atrás deben permanecer desvinculadas.");
            }

            // Colocar una nueva silla junto a la mesa movida y luego vender la mesa.
            Assert.IsTrue(TryPlaceAt(chairSO, new Vector2Int(17, 10)));
            Chair newChair = grid.GetCell(17, 10).occupyingObject as Chair;
            Assert.IsNotNull(newChair);
            Track(newChair.gameObject);
            Assert.AreSame(table, newChair.attachedTable, "4.6: Silla nueva debe vincularse a la mesa movida.");

            Assert.IsTrue(build.SellObject(table), "Debe poder vender la mesa.");
            Assert.IsNull(newChair.attachedTable, "4.6: Al vender la mesa, la silla debe quedar desvinculada.");
        }

        [Test]
        public void R37_BuildModeAllowedOnlyIn02Restaurant()
        {
            Assert.IsTrue(BuildManager.IsBuildModeAllowedInScene("02_Restaurant"));
            Assert.IsFalse(BuildManager.IsBuildModeAllowedInScene("05_Vicuna"));
            Assert.IsFalse(BuildManager.IsBuildModeAllowedInScene("04_ShopInterior"));
            Assert.IsFalse(BuildManager.IsBuildModeAllowedInScene("01_MainMenu"));
            Assert.IsFalse(BuildManager.IsBuildModeAllowedInScene("03_Prologue"));
        }

        [Test]
        public void MovingAndSelling_LeaveNoPhantomOccupiedCells()
        {
            FurnitureSO tableSO = CreateFurnitureSO("table_wood", 2, 2, FurnitureCategory.Mesa, new List<ZoneType> { ZoneType.Dining });
            Assert.IsTrue(TryPlaceAt(tableSO, new Vector2Int(10, 10)));
            GridObject tableObj = grid.GetCell(10, 10).occupyingObject;
            Assert.IsNotNull(tableObj);
            Track(tableObj.gameObject);

            // Mover de (10,10) a (14,10)
            build.StartMovingObject(tableObj);
            AssertAreaFree(10, 10, 2, 2);

            build.UpdateHoverPosition(grid.GridToWorld(new Vector2Int(14, 10)));
            Assert.IsTrue(build.TryPlaceObject());
            AssertAreaFree(10, 10, 2, 2);
            for (int x = 14; x < 16; x++)
            {
                for (int y = 10; y < 12; y++)
                {
                    Assert.AreSame(tableObj, grid.GetCell(x, y).occupyingObject, $"Celda ({x},{y}) debe apuntar al objeto movido.");
                }
            }

            // Vender en (14,10)
            Assert.IsTrue(build.SellObject(tableObj));
            AssertAreaFree(14, 10, 2, 2);
        }

        private void AssertAreaFree(int startX, int startY, int sizeX, int sizeY)
        {
            for (int x = startX; x < startX + sizeX; x++)
            {
                for (int y = startY; y < startY + sizeY; y++)
                {
                    GridCell cell = grid.GetCell(x, y);
                    Assert.IsNotNull(cell);
                    Assert.IsNull(cell.occupyingObject, $"Celda fantasma ocupada en ({x},{y}).");
                    Assert.IsTrue(cell.isWalkable, $"Celda ({x},{y}) debe volver a ser transitable.");
                }
            }
        }

        private bool TryPlaceAt(FurnitureSO so, Vector2Int origin)
        {
            build.SelectFurnitureToBuild(so);
            Vector3 world = grid.GridToWorld(origin);
            build.UpdateHoverPosition(world);
            // Confirmar compra directa en la misma casilla (OperatingCashConfirmation requiere 2do intento)
            if (!build.TryPlaceObject())
            {
                return build.TryPlaceObject();
            }
            return true;
        }

        private FurnitureSO CreateFurnitureSO(string id, int w, int h, FurnitureCategory category, List<ZoneType> zones)
        {
            FurnitureSO so = Track(ScriptableObject.CreateInstance<FurnitureSO>());
            so.furnitureID = id;
            so.furnitureName = id;
            so.category = category;
            so.sizeX = w;
            so.sizeY = h;
            so.useKitchenModules = false;
            so.allowedZones = zones;
            so.cost = 100;
            so.sellPrice = 50;
            so.unlockLevel = 1;
            return so;
        }

        private Sprite CreateSprite(int w, int h)
        {
            Texture2D tex = Track(new Texture2D(w, h));
            return Track(Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0f), 32f));
        }

        private T Track<T>(T obj) where T : Object
        {
            if (obj != null) createdObjects.Add(obj);
            return obj;
        }

        private static T GetStaticField<T>(System.Type type, string fieldName) where T : class
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            return field != null ? field.GetValue(null) as T : null;
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(null, value);
        }

        private static void SetStaticPropertyBacking(System.Type type, string propName, object value)
        {
            FieldInfo field = type.GetField($"<{propName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null) field.SetValue(null, value);
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (method != null) method.Invoke(target, null);
        }
    }
}
#endif
