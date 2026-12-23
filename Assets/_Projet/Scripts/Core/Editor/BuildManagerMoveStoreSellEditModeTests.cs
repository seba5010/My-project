#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_L4_12_BUILD_MOVE_STORE_SELL")]
    public sealed class BuildManagerMoveStoreSellEditModeTests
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

        public readonly List<Object> createdObjects = new List<Object>();
        public SaveManager previousSaveInstance;
        public GridManager previousGridInstance;
        public BuildManager previousBuildInstance;
        public EconomyManager previousEconomyInstance;
        public CustomerManager previousCustomerManager;

        public GridManager grid;
        public BuildManager build;
        public EconomyManager economy;
        public MockSaveManager mockSaveManager;

        public FurnitureSO worktopSO;
        public FurnitureSO microwaveSO;

        [SetUp]
        public void SetUp()
        {
            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousGridInstance = GridManager.Instance;
            previousBuildInstance = BuildManager.Instance;
            previousEconomyInstance = EconomyManager.Instance;
            previousCustomerManager = CustomerManager.Instance;

            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticPropertyBacking(typeof(GridManager), "Instance", null);
            SetStaticPropertyBacking(typeof(BuildManager), "Instance", null);
            SetStaticPropertyBacking(typeof(EconomyManager), "Instance", null);
            SetStaticPropertyBacking(typeof(CustomerManager), "Instance", null);
            KitchenRunContinuity.Clear();

            GameObject saveGo = Track(new GameObject("L412_MockSaveManager"));
            mockSaveManager = saveGo.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData { coins = 50000, hasStartedGame = true };
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            GameObject gridGo = Track(new GameObject("L412_GridManager"));
            grid = gridGo.AddComponent<GridManager>();
            grid.gridWidth = 32;
            grid.gridHeight = 24;
            grid.cellSize = 1f;
            grid.gridOrigin = new Vector2(-16f, -12f);
            InvokeLifecycle(grid, "Awake");

            GameObject economyGo = Track(new GameObject("L412_EconomyManager"));
            economy = economyGo.AddComponent<EconomyManager>();
            InvokeLifecycle(economy, "Awake");
            FieldInfo coinsField = typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(coinsField, "EconomyManager.coins field not found");
            coinsField.SetValue(economy, 50000);

            GameObject buildGo = Track(new GameObject("L412_BuildManager"));
            build = buildGo.AddComponent<BuildManager>();
            InvokeLifecycle(build, "Awake");

            worktopSO = CreateTestFurnitureSO("kitchen_worktop_test", 2, 1, FurnitureCategory.Cocina, new List<ZoneType> { ZoneType.Kitchen });
            worktopSO.workSurfaceSlots = 2;
            worktopSO.useKitchenModules = true;
            worktopSO.kitchenModuleWidth = 2;
            worktopSO.kitchenModuleDepth = 1;

            microwaveSO = CreateTestFurnitureSO("station_microondas", 1, 1, FurnitureCategory.Cocina, new List<ZoneType> { ZoneType.Kitchen });
        }

        [TearDown]
        public void TearDown()
        {
            if (build != null)
            {
                build.SetBuildMode(false);
                List<GridObject> snapshot = new List<GridObject>(build.activeFurniture);
                for (int i = 0; i < snapshot.Count; i++)
                {
                    GridObject obj = snapshot[i];
                    if (obj != null) Track(obj.gameObject);
                }
            }

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                Object obj = createdObjects[i];
                if (obj != null)
                {
                    Object.DestroyImmediate(obj);
                }
            }
            createdObjects.Clear();

            SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
            SetStaticPropertyBacking(typeof(GridManager), "Instance", previousGridInstance);
            SetStaticPropertyBacking(typeof(BuildManager), "Instance", previousBuildInstance);
            SetStaticPropertyBacking(typeof(EconomyManager), "Instance", previousEconomyInstance);
            SetStaticPropertyBacking(typeof(CustomerManager), "Instance", previousCustomerManager);
        }

        [Test]
        public void SellBlockedDuringMove_RestoresFurnitureToOriginalPlace()
        {
            Vector2Int origin = new Vector2Int(10, 5);
            bool placedWorktop = PlaceAt(worktopSO, origin);
            Assert.IsTrue(placedWorktop, "El mesón debe colocarse.");

            KitchenWorkSurface worktop = grid.GetCell(origin.x, origin.y).occupyingObject as KitchenWorkSurface;
            Assert.IsNotNull(worktop, "Debe existir el mesón en la celda origen.");

            bool placedMicrowave = PlaceAt(microwaveSO, origin);
            Assert.IsTrue(placedMicrowave, "El microondas debe montarse en el mesón.");

            GridObject microwave = build.activeFurniture.Find(o => o != null && o.furnitureData == microwaveSO);
            Assert.IsNotNull(microwave, "El microondas debe quedar en activeFurniture.");
            Assert.AreSame(worktop, microwave.SurfaceHost, "El microondas debe estar montado en el mesón.");

            build.StartMovingObject(worktop);

            Assert.IsNotNull(build.MovingObject, "El mesón debe estar en movimiento.");
            Assert.IsFalse(worktop.gameObject.activeSelf, "El mesón se oculta durante el movimiento.");
            Assert.IsNull(grid.GetCell(origin.x, origin.y).occupyingObject, "La celda origen debe liberarse al mover.");
            Assert.IsFalse(worktop.HasMounted, "El mesón debe desmontar temporalmente sus aparatos al iniciar el movimiento.");

            build.SellCurrentMovingObject();

            Assert.IsNull(build.MovingObject, "La venta bloqueada debe cancelar el estado de movimiento.");
            Assert.IsFalse(build.HasSelection, "La selección debe limpiarse tras restaurar.");
            Assert.IsTrue(worktop != null, "El mesón no debe perderse.");
            Assert.IsTrue(worktop.gameObject.activeSelf, "El mesón debe reactivarse en su lugar original.");
            Assert.IsTrue(build.activeFurniture.Contains(worktop), "El mesón debe seguir en activeFurniture.");
            Assert.AreSame(worktop, grid.GetCell(origin.x, origin.y).occupyingObject, "El mesón debe volver a su celda original.");
            Assert.AreSame(worktop, grid.GetCell(origin.x + 1, origin.y).occupyingObject, "La huella completa del mesón debe restaurarse.");

            GridObject microwaveAfter = build.activeFurniture.Find(o => o != null && o.furnitureData == microwaveSO);
            Assert.IsNotNull(microwaveAfter, "El microondas no debe perderse.");
            Assert.AreSame(worktop, microwaveAfter.SurfaceHost, "El microondas debe remontarse al mesón original.");
            Assert.IsFalse(microwaveAfter.AwaitingSurface, "El microondas no debe quedar huérfano esperando superficie.");
            Assert.AreEqual(origin, microwaveAfter.gridPosition, "El microondas debe volver a la celda del mesón.");
        }

        [Test]
        public void MoveWorktopWithMountedAppliance_RemountsApplianceOnConfirm()
        {
            Vector2Int origin = new Vector2Int(10, 5);
            Vector2Int destination = new Vector2Int(14, 5);

            bool placedWorktop = PlaceAt(worktopSO, origin);
            Assert.IsTrue(placedWorktop, "El mesón debe colocarse.");

            KitchenWorkSurface worktop = grid.GetCell(origin.x, origin.y).occupyingObject as KitchenWorkSurface;
            Assert.IsNotNull(worktop, "Debe existir el mesón.");

            bool placedMicrowave = PlaceAt(microwaveSO, origin);
            Assert.IsTrue(placedMicrowave, "El microondas debe montarse en el mesón.");

            GridObject microwave = build.activeFurniture.Find(o => o != null && o.furnitureData == microwaveSO);
            Assert.IsNotNull(microwave, "Debe existir el microondas.");
            Assert.AreSame(worktop, microwave.SurfaceHost, "El microondas debe iniciar montado.");

            build.StartMovingObject(worktop);
            build.UpdateHoverPosition(grid.GridToWorld(destination));
            bool moved = build.TryPlaceObject();

            Assert.IsTrue(moved, "Mover el mesón a una celda libre debe confirmarse.");
            Assert.IsNull(build.MovingObject, "No debe quedar movimiento pendiente.");
            Assert.AreSame(worktop, grid.GetCell(destination.x, destination.y).occupyingObject, "El mesón debe quedar en la nueva celda.");
            Assert.AreSame(worktop, grid.GetCell(destination.x + 1, destination.y).occupyingObject, "La huella del mesón debe quedar en la nueva posición.");
            Assert.IsNull(grid.GetCell(origin.x, origin.y).occupyingObject, "La celda original debe quedar libre.");

            GridObject microwaveAfter = build.activeFurniture.Find(o => o != null && o.furnitureData == microwaveSO);
            Assert.IsNotNull(microwaveAfter, "El microondas no debe desaparecer.");
            Assert.AreSame(worktop, microwaveAfter.SurfaceHost, "El microondas debe viajar con el mesón.");
            Assert.IsFalse(microwaveAfter.AwaitingSurface, "El microondas no debe quedar huérfano tras mover el mesón.");
            Assert.AreEqual(destination, microwaveAfter.gridPosition, "El microondas debe actualizar su celda lógica con el mesón.");
        }

        [Test]
        public void StoreWorktopWithMountedAppliance_DetachesAppliancesAndStoresWorktop()
        {
            Vector2Int origin = new Vector2Int(10, 5);
            bool placedWorktop = PlaceAt(worktopSO, origin);
            Assert.IsTrue(placedWorktop, "El mesón debe colocarse.");

            KitchenWorkSurface worktop = grid.GetCell(origin.x, origin.y).occupyingObject as KitchenWorkSurface;
            Assert.IsNotNull(worktop, "Debe existir el mesón.");

            bool placedMicrowave = PlaceAt(microwaveSO, origin);
            Assert.IsTrue(placedMicrowave, "El microondas debe montarse en el mesón.");

            GridObject microwave = build.activeFurniture.Find(o => o != null && o.furnitureData == microwaveSO);
            Assert.IsNotNull(microwave, "Debe existir el microondas.");
            Assert.AreSame(worktop, microwave.SurfaceHost, "El microondas debe iniciar montado.");

            string worktopID = worktop.furnitureData.furnitureID;
            int pendingBefore = BuildManager.GetPendingCount(worktopID);
            bool stored = false;
            try
            {
                stored = build.StoreObject(worktop);

                Assert.IsTrue(stored, "Almacenar un mesón con aparatos montados debe desmontarlos y permitir el guardado.");
                Assert.IsTrue(worktop == null, "El mesón almacenado debe retirarse del mundo.");
                Assert.AreEqual(pendingBefore + 1, BuildManager.GetPendingCount(worktopID),
                    "El mesón almacenado debe volver al inventario de pendientes.");

                GridObject microwaveAfter = build.activeFurniture.Find(o => o != null && o.furnitureData == microwaveSO);
                Assert.IsNotNull(microwaveAfter, "El microondas no debe morir con el mesón.");
                Assert.IsTrue(build.activeFurniture.Contains(microwaveAfter), "El microondas debe seguir en activeFurniture.");
                Assert.IsNull(microwaveAfter.SurfaceHost, "El microondas debe quedar desmontado del mesón almacenado.");
                Assert.IsTrue(microwaveAfter.AwaitingSurface, "El microondas debe quedar en AwaitingSurface esperando una nueva superficie.");
                Assert.IsNull(microwaveAfter.transform.parent, "El microondas no debe seguir emparentado al mesón.");
            }
            finally
            {
                if (stored) BuildManager.ConsumePendingFurniture(worktopID);
            }
        }

        [Test]
        public void FailedCountertopReposition_RestoresPreviousState()
        {
            Vector2Int origin = new Vector2Int(10, 5);
            bool placedWorktop = PlaceAt(worktopSO, origin);
            Assert.IsTrue(placedWorktop, "El mesón debe colocarse.");

            KitchenWorkSurface worktop = grid.GetCell(origin.x, origin.y).occupyingObject as KitchenWorkSurface;
            Assert.IsNotNull(worktop, "Debe existir el mesón.");

            bool placedMicrowave = PlaceAt(microwaveSO, origin);
            Assert.IsTrue(placedMicrowave, "El microondas debe montarse en el mesón.");

            GridObject microwave = build.activeFurniture.Find(o => o != null && o.furnitureData == microwaveSO);
            Assert.IsNotNull(microwave, "Debe existir el microondas.");

            int previousSlot = microwave.SurfaceSlot;
            Vector2Int previousGridPos = microwave.gridPosition;
            int previousRotation = microwave.rotationDegrees;
            Vector3 previousWorldPos = microwave.transform.position;

            bool removedFromSurface = false;
            if (microwave.SurfaceHost is KitchenWorkSurface currentHost && currentHost != null)
            {
                currentHost.Detach(microwave);
                removedFromSurface = true;
            }
            Assert.IsTrue(removedFromSurface, "La prueba debe poder desmontar temporalmente el microondas para simular el fallo.");

            microwave.gameObject.SetActive(false);

            MethodInfo restoreMethod = typeof(BuildManager).GetMethod(
                "RestoreCountertopPreviousState",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(restoreMethod, "Debe existir el método de restauración de aparatos de encimera.");

            object[] args = new object[]
            {
                microwave,
                worktop,
                previousSlot,
                null,
                null,
                previousGridPos,
                previousRotation,
                false
            };
            restoreMethod.Invoke(build, args);

            Assert.AreSame(worktop, microwave.SurfaceHost, "El microondas debe volver a su mesón original.");
            Assert.AreEqual(previousSlot, microwave.SurfaceSlot, "El microondas debe conservar su plaza original.");
            Assert.AreEqual(previousGridPos, microwave.gridPosition, "El microondas debe conservar su celda original.");
            Assert.AreEqual(previousRotation, microwave.rotationDegrees, "El microondas debe conservar su rotación original.");
            Assert.IsFalse(microwave.AwaitingSurface, "El microondas no debe quedar esperando superficie.");
            Assert.IsTrue(microwave.gameObject.activeSelf, "El microondas debe quedar activo tras restaurarse.");
            Assert.AreEqual(previousWorldPos, microwave.transform.position, "El microondas debe volver a su posición anterior.");
        }

        public bool PlaceAt(FurnitureSO furniture, Vector2Int origin)
        {
            build.SelectFurnitureToBuild(furniture);
            build.UpdateHoverPosition(grid.GridToWorld(origin));
            bool placed = build.TryPlaceObject();
            return placed;
        }

        public T Track<T>(T obj) where T : Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        public FurnitureSO CreateTestFurnitureSO(string id, int w, int h, FurnitureCategory category, List<ZoneType> zones, Sprite sprite = null)
        {
            FurnitureSO so = ScriptableObject.CreateInstance<FurnitureSO>();
            so.furnitureID = id;
            so.furnitureName = id;
            so.sizeX = w;
            so.sizeY = h;
            so.category = category;
            so.allowedZones = zones;
            so.cost = 100;
            so.sellPrice = 50;
            so.shopIcon = sprite != null ? sprite : CreateTestSprite(16, 16);
            so.spriteFront = so.shopIcon;
            so.spriteBack = so.shopIcon;
            so.spriteSideRight = so.shopIcon;
            return Track(so);
        }

        public Sprite CreateTestSprite(int widthPx, int heightPx, float ppu = 16f)
        {
            Texture2D tex = new Texture2D(widthPx, heightPx, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.DontSave;
            tex.Apply();
            Track(tex);
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, widthPx, heightPx), new Vector2(0.5f, 0.5f), ppu);
            return Track(sprite);
        }

        public static void InvokeLifecycle(MonoBehaviour mb, string method)
        {
            MethodInfo m = mb.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(m, $"{mb.GetType().Name}.{method} method not found");
            m.Invoke(mb, null);
        }

        public static T GetStaticField<T>(System.Type type, string fieldName) where T : class
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} field not found");
            return field.GetValue(null) as T;
        }

        public static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} field not found");
            field.SetValue(null, value);
        }

        public static void SetStaticPropertyBacking(System.Type type, string propertyName, object value)
        {
            FieldInfo backing = type.GetField($"<{propertyName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (backing != null)
            {
                backing.SetValue(null, value);
                return;
            }
            PropertyInfo prop = type.GetProperty(propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(prop, $"{type.Name}.{propertyName} property not found");
            prop.SetValue(null, value);
        }
    }
}
#endif
