#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;

namespace VillaDelChef.Tests.Editor
{
    /// <summary>
    /// VDC-L4-12 / Superficies: objetos apoyados sobre muebles (estilo Sims).
    /// Cubre el punto de apoyo, el orden de dibujo, la desvinculación al retirar
    /// la mesa y la conservación del apoyo al rotar.
    /// </summary>
    [TestFixture]
    [Category("VDC_SUPERFICIES")]
    public class SuperficiesEditModeTests
    {
        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();

        [SetUp]
        public void SetUp()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
                }
            }
            _createdObjects.Clear();
        }

        private Sprite CreateTestSprite(int widthPx, int heightPx, float ppu = 16f)
        {
            Texture2D tex = new Texture2D(widthPx, heightPx, TextureFormat.RGBA32, false);
            tex.Apply();
            Sprite sprite = Sprite.Create(tex, new Rect(0, 0, widthPx, heightPx), new Vector2(0.5f, 0.5f), ppu);
            _createdObjects.Add(sprite);
            _createdObjects.Add(tex);
            return sprite;
        }

        private GameObject Track(GameObject go)
        {
            _createdObjects.Add(go);
            return go;
        }

        private T TrackAsset<T>(T asset) where T : UnityEngine.Object
        {
            _createdObjects.Add(asset);
            return asset;
        }

        private Table CreateTestTable(Vector3 worldPos, Sprite front, Sprite side, out SpriteRenderer tableRenderer, float supportHeight = -1f)
        {
            GameObject tableGo = Track(new GameObject("Table_Superficies_Test"));
            tableGo.transform.position = worldPos;

            tableRenderer = tableGo.AddComponent<SpriteRenderer>();
            tableRenderer.sprite = front;
            tableRenderer.sortingOrder = 10;

            FurnitureSO tableSO = TrackAsset(ScriptableObject.CreateInstance<FurnitureSO>());
            tableSO.furnitureID = "table_wood";
            tableSO.category = FurnitureCategory.Mesa;
            tableSO.sizeX = 2;
            tableSO.sizeY = 2;
            tableSO.spriteFront = front;
            tableSO.spriteSideRight = side;
            if (supportHeight > 0f) tableSO.surfaceSupportHeight = supportHeight;

            Table table = tableGo.AddComponent<Table>();
            table.furnitureData = tableSO;
            table.EnsureSurfaceSlots();
            return table;
        }

        private GridObject CreateMicrowaveObject(out SpriteRenderer microwaveRenderer)
        {
            GameObject microwaveGo = Track(new GameObject("Microondas_Superficies_Test"));
            microwaveRenderer = microwaveGo.AddComponent<SpriteRenderer>();
            microwaveRenderer.sprite = CreateTestSprite(16, 16, 16f); // 1x1 unidad de mundo, pivote central
            microwaveRenderer.sortingOrder = 0;

            FurnitureSO microwaveSO = TrackAsset(ScriptableObject.CreateInstance<FurnitureSO>());
            microwaveSO.furnitureID = "station_microondas";
            microwaveSO.category = FurnitureCategory.Cocina;
            microwaveSO.requiresWorkSurface = true;
            microwaveSO.spriteFront = microwaveRenderer.sprite;

            GridObject microwave = microwaveGo.AddComponent<GridObject>();
            microwave.furnitureData = microwaveSO;
            return microwave;
        }

        private BuildManager CreateBuildManager()
        {
            GameObject buildGo = Track(new GameObject("BuildManager_Superficies_Test"));
            return buildGo.AddComponent<BuildManager>();
        }

        private static void InvokeLifecycle(MonoBehaviour behaviour, string methodName)
        {
            MethodInfo method = behaviour.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (method != null) method.Invoke(behaviour, null);
        }

        private static void SetStaticPropertyBacking(System.Type type, string propertyName, object value)
        {
            FieldInfo backing = type.GetField($"<{propertyName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (backing != null)
            {
                backing.SetValue(null, value);
                return;
            }
            PropertyInfo prop = type.GetProperty(propertyName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null) prop.SetValue(null, value);
        }

        [Test]
        public void Microwave_OnTable_RestsOnSupport_AndSortsAboveTable()
        {
            Sprite front = CreateTestSprite(32, 32, 16f);
            Table table = CreateTestTable(new Vector3(2f, -6.5f, 0f), front, front, out SpriteRenderer tableSr);
            FurnitureSocketHost host = table.GetComponent<FurnitureSocketHost>();

            Assert.IsNotNull(host, "La mesa debe tener un FurnitureSocketHost.");
            Assert.IsNotNull(host.GetSocket("Center"), "La mesa debe exponer la plaza central de superficie.");

            GridObject microwave = CreateMicrowaveObject(out SpriteRenderer microwaveSr);

            bool mounted = host.MountGridObject(microwave, "Center");

            Assert.IsTrue(mounted, "El microondas debe quedar montado en la plaza central.");
            Assert.AreSame(host, microwave.SocketSurfaceHost, "El objeto debe quedar asignado a esa superficie.");
            Assert.AreEqual("Center", microwave.SocketSurfaceSlotId);
            Assert.AreSame(host.GetSocket("Center"), microwave.transform.parent);

            // Apoyo: la base visual del microondas descansa sobre el socket, no su pivote.
            Assert.That(microwaveSr.bounds.min.y, Is.EqualTo(host.GetSocket("Center").position.y).Within(0.001f),
                "El microondas debe apoyarse sobre la cubierta de la mesa, sin hundirse ni flotar.");

            // Orden de dibujo: por encima de la mesa.
            Assert.That(microwaveSr.sortingOrder, Is.GreaterThan(tableSr.sortingOrder),
                "El microondas debe renderizarse delante de la mesa.");
            Assert.That(microwaveSr.sortingLayerID, Is.EqualTo(tableSr.sortingLayerID));
        }

        [Test]
        public void RemovingTable_DetachesSurfaceObject()
        {
            Sprite front = CreateTestSprite(32, 32, 16f);
            Table table = CreateTestTable(new Vector3(2f, -6.5f, 0f), front, front, out _);
            FurnitureSocketHost host = table.GetComponent<FurnitureSocketHost>();

            GridObject microwave = CreateMicrowaveObject(out _);
            Assert.IsTrue(host.MountGridObject(microwave, "Center"));
            Assert.AreSame(host.GetSocket("Center"), microwave.transform.parent);

            BuildManager build = CreateBuildManager();
            build.activeFurniture.Add(table);
            build.activeFurniture.Add(microwave);

            // RUTA REAL del juego: el jugador vende la mesa desde el modo construcción.
            // El objeto apoyado debe desvincularse ANTES de destruir la superficie.
            build.SellObject(table);

            Assert.IsTrue(table == null, "La mesa vendida debe retirarse del mundo.");
            Assert.IsTrue(microwave != null, "El objeto apoyado no debe morir con la superficie.");
            Assert.IsNull(microwave.transform.parent, "Al retirar la superficie el objeto debe desvincularse de su socket.");
            Assert.IsNull(microwave.SocketSurfaceHost, "La referencia a la superficie retirada debe limpiarse.");
            Assert.IsTrue(microwave.AwaitingSurface, "Un aparato de cubierta queda a la espera de una nueva superficie.");
        }

        [Test]
        public void StoringTable_DetachesSurfaceObject_AndReturnsTableToWarehouse()
        {
            Sprite front = CreateTestSprite(32, 32, 16f);
            Table table = CreateTestTable(new Vector3(2f, -6.5f, 0f), front, front, out _);
            FurnitureSocketHost host = table.GetComponent<FurnitureSocketHost>();

            GridObject microwave = CreateMicrowaveObject(out _);
            Assert.IsTrue(host.MountGridObject(microwave, "Center"));

            BuildManager build = CreateBuildManager();
            build.activeFurniture.Add(table);
            build.activeFurniture.Add(microwave);

            string furnitureID = table.furnitureData.furnitureID;
            int pendingBefore = BuildManager.GetPendingCount(furnitureID);
            bool stored = false;
            try
            {
                // RUTA REAL: el jugador guarda la mesa en el almacén.
                stored = build.StoreObject(table);

                Assert.IsTrue(stored, "La mesa debe poder almacenarse tras desvincular sus objetos.");
                Assert.IsTrue(table == null, "La mesa almacenada debe retirarse del mundo.");
                Assert.AreEqual(pendingBefore + 1, BuildManager.GetPendingCount(furnitureID),
                    "La mesa almacenada debe volver al inventario de pendientes.");
                Assert.IsTrue(microwave != null, "El objeto apoyado no debe morir con la superficie.");
                Assert.IsNull(microwave.transform.parent, "El objeto debe desvincularse de su socket.");
                Assert.IsNull(microwave.SocketSurfaceHost, "La referencia a la superficie retirada debe limpiarse.");
                Assert.IsTrue(microwave.AwaitingSurface, "El aparato queda a la espera de una nueva superficie.");
            }
            finally
            {
                if (stored) BuildManager.ConsumePendingFurniture(furnitureID);
            }
        }

        [Test]
        public void CancelMove_RestoresSocketOccupant()
        {
            GridManager previousGrid = GridManager.Instance;
            SetStaticPropertyBacking(typeof(GridManager), "Instance", null);

            GridManager grid = Track(new GameObject("Grid_Superficies_Test")).AddComponent<GridManager>();
            grid.gridWidth = 32;
            grid.gridHeight = 24;
            grid.cellSize = 1f;
            grid.gridOrigin = new Vector2(-16f, -12f);
            InvokeLifecycle(grid, "Awake");

            try
            {
                Sprite front = CreateTestSprite(32, 32, 16f);
                Table table = CreateTestTable(grid.GridToWorld(new Vector2Int(4, 4), 2, 2), front, front, out _);
                table.gridPosition = new Vector2Int(4, 4);
                FurnitureSocketHost host = table.GetComponent<FurnitureSocketHost>();

                GridObject microwave = CreateMicrowaveObject(out _);
                Assert.IsTrue(host.MountGridObject(microwave, "Center"));

                BuildManager build = CreateBuildManager();
                build.activeFurniture.Add(table);
                build.activeFurniture.Add(microwave);

                build.StartMovingObject(table);
                Assert.IsTrue(microwave.AwaitingSurface);
                build.CancelSelection();
                Assert.AreSame(host, microwave.SocketSurfaceHost);
                Assert.AreSame(microwave.gameObject, host.GetOccupant("Center"));
                Assert.IsFalse(microwave.AwaitingSurface);
            }
            finally
            {
                SetStaticPropertyBacking(typeof(GridManager), "Instance", previousGrid);
            }
        }

        [Test]
        public void MovingTable_DetachesSurfaceObject_BeforeRelocating()
        {
            GridManager previousGrid = GridManager.Instance;
            SetStaticPropertyBacking(typeof(GridManager), "Instance", null);

            GridManager grid = Track(new GameObject("Grid_Superficies_Test")).AddComponent<GridManager>();
            grid.gridWidth = 32;
            grid.gridHeight = 24;
            grid.cellSize = 1f;
            grid.gridOrigin = new Vector2(-16f, -12f);
            InvokeLifecycle(grid, "Awake");

            try
            {
                Sprite front = CreateTestSprite(32, 32, 16f);
                Table table = CreateTestTable(grid.GridToWorld(new Vector2Int(4, 4), 2, 2), front, front, out _);
                table.gridPosition = new Vector2Int(4, 4);
                FurnitureSocketHost host = table.GetComponent<FurnitureSocketHost>();

                GridObject microwave = CreateMicrowaveObject(out _);
                Assert.IsTrue(host.MountGridObject(microwave, "Center"));

                BuildManager build = CreateBuildManager();
                build.activeFurniture.Add(table);
                build.activeFurniture.Add(microwave);

                // RUTA REAL: el jugador toma la mesa para recolocarla.
                build.StartMovingObject(table);

                Assert.IsFalse(table.gameObject.activeSelf, "La mesa en movimiento se oculta mientras se recoloca.");
                Assert.IsTrue(microwave != null, "El objeto apoyado no debe morir al mover la superficie.");
                Assert.IsNull(microwave.transform.parent, "El objeto debe desvincularse antes de mover la superficie.");
                Assert.IsNull(microwave.SocketSurfaceHost, "La referencia al socket debe limpiarse al mover.");
                Assert.IsTrue(microwave.AwaitingSurface, "El aparato queda a la espera de una nueva superficie.");

                Vector2Int target = new Vector2Int(10, 10);
                Vector3 targetWorld = grid.GridToWorld(target, table.CurrentSizeX, table.CurrentSizeY);
                Vector2Int expected = grid.WorldToGrid(targetWorld);
                build.UpdateHoverPosition(targetWorld);

                Assert.IsTrue(build.IsCurrentPosValid, "La nueva posición de la mesa debe ser válida.");
                Assert.IsTrue(build.TryPlaceObject(), "La mesa debe poder recolocarse en la nueva celda.");
                Assert.AreEqual(expected, table.gridPosition, "La mesa debe quedar en la celda destino.");
                Assert.IsTrue(microwave != null, "El objeto desvinculado sigue vivo tras recolocar la mesa.");
                Assert.IsNull(microwave.transform.parent, "Colocar la mesa no debe re-emparentar el objeto desvinculado.");
            }
            finally
            {
                SetStaticPropertyBacking(typeof(GridManager), "Instance", previousGrid);
            }
        }

        [Test]
        public void RotatingTable_KeepsSurfaceObjectAttached_AndSupported()
        {
            Sprite front = CreateTestSprite(32, 32, 16f);
            Sprite side = CreateTestSprite(32, 48, 16f); // perfil más alto: cambia la geometría del socket
            Table table = CreateTestTable(new Vector3(2f, -6.5f, 0f), front, side, out SpriteRenderer tableSr);
            FurnitureSocketHost host = table.GetComponent<FurnitureSocketHost>();

            GridObject microwave = CreateMicrowaveObject(out SpriteRenderer microwaveSr);
            Assert.IsTrue(host.MountGridObject(microwave, "Center"));

            Transform socket = host.GetSocket("Center");
            float localOffsetY = microwave.transform.localPosition.y;
            int sortingBefore = microwaveSr.sortingOrder;

            table.ApplyRotationVisuals(90);

            Assert.AreSame(socket, microwave.transform.parent,
                "La rotación no debe desemparentar el objeto del socket.");
            Assert.AreSame(host, microwave.SocketSurfaceHost);
            Assert.AreEqual("Center", microwave.SocketSurfaceSlotId);
            Assert.That(microwave.transform.localPosition.y, Is.EqualTo(localOffsetY).Within(0.001f),
                "El desplazamiento local de apoyo debe conservarse al rotar.");
            Assert.That(microwaveSr.bounds.min.y, Is.EqualTo(socket.position.y).Within(0.002f),
                "Tras rotar, el objeto debe seguir apoyado en la cubierta.");
            Assert.That(microwaveSr.sortingOrder, Is.EqualTo(sortingBefore),
                "El orden de capas del ocupante no debe cambiar al rotar el mueble.");
            Assert.That(microwaveSr.sortingOrder, Is.GreaterThan(tableSr.sortingOrder));
        }

        [Test]
        public void Table_UsesPerSurfaceSupportHeight_WhenFurnitureSOProvidesIt()
        {
            Sprite front = CreateTestSprite(32, 32, 16f);
            const float calibratedHeight = 0.4f;
            Table table = CreateTestTable(new Vector3(1f, -2f, 0f), front, front, out _, supportHeight: calibratedHeight);
            FurnitureSocketHost host = table.GetComponent<FurnitureSocketHost>();

            Transform center = host.GetSocket("Center");
            Assert.IsNotNull(center);
            Assert.That(center.position.y, Is.EqualTo(table.transform.position.y + calibratedHeight).Within(0.001f),
                "surfaceSupportHeight del FurnitureSO debe mandar sobre la calibración por tipo de mesa.");
        }

        [Test]
        public void AutoSocket_UsesPerSurfaceTopMarginAndSortingOffset_FromFurnitureSO()
        {
            Sprite hostSprite = CreateTestSprite(32, 32, 16f);
            GameObject hostGo = Track(new GameObject("Worktop_Superficies_Auto"));
            hostGo.transform.position = Vector3.zero;
            SpriteRenderer hostSr = hostGo.AddComponent<SpriteRenderer>();
            hostSr.sprite = hostSprite;
            hostSr.sortingOrder = 5;

            FurnitureSO so = TrackAsset(ScriptableObject.CreateInstance<FurnitureSO>());
            so.furnitureID = "kitchen_worktop_test";
            so.category = FurnitureCategory.Cocina;
            so.surfaceTopMargin = 0.1f;
            so.surfaceSortingOffset = 3;

            GridObject gridObj = hostGo.AddComponent<GridObject>();
            gridObj.furnitureData = so;

            FurnitureSocketHost host = hostGo.AddComponent<FurnitureSocketHost>();
            host.autoTopMargin = 0.22f;
            host.EnsureSockets(allowPresentationRefresh: false);

            Transform auto = host.GetSocket(FurnitureSocketHost.AutoSocketId);
            Assert.IsNotNull(auto);
            Assert.That(auto.position.y, Is.EqualTo(hostSr.bounds.max.y - 0.1f).Within(0.001f),
                "surfaceTopMargin del SO debe tener prioridad sobre autoTopMargin del host.");

            GameObject prop = Track(new GameObject("Prop_AutoShelf"));
            SpriteRenderer propSr = prop.AddComponent<SpriteRenderer>();
            propSr.sprite = CreateTestSprite(8, 8, 16f);
            Assert.IsTrue(host.AttachDecorativeProp(FurnitureSocketHost.AutoSocketId, prop, applySorting: true));
            Assert.AreEqual(5 + 3, propSr.sortingOrder,
                "surfaceSortingOffset del SO debe aplicarse al sorting del ocupante.");
        }

        [Test]
        public void Table_FindSlotForCustomer_SkipsSocketWithGenericObject()
        {
            Sprite front = CreateTestSprite(32, 32, 16f);
            Table table = CreateTestTable(Vector3.zero, front, front, out _);
            FurnitureSocketHost host = table.GetComponent<FurnitureSocketHost>();

            GridObject microwave = CreateMicrowaveObject(out _);
            Assert.IsTrue(host.MountGridObject(microwave, "West"));

            TableSurfaceSlot slot = table.FindSlotForCustomer(null);
            Assert.IsNotNull(slot);
            Assert.AreNotEqual("West", slot.slotId,
                "La plaza con un objeto montado no debe ofrecerse para servir un plato.");
            Assert.AreEqual("East", slot.slotId);
        }

        [Test]
        public void Remove_FromHost_ClearsGridObjectSurfaceLink()
        {
            Sprite front = CreateTestSprite(32, 32, 16f);
            Table table = CreateTestTable(Vector3.zero, front, front, out _);
            FurnitureSocketHost host = table.GetComponent<FurnitureSocketHost>();

            GridObject microwave = CreateMicrowaveObject(out _);
            Assert.IsTrue(host.MountGridObject(microwave, "West"));
            Assert.AreSame(host, microwave.SocketSurfaceHost);

            Assert.IsTrue(host.Remove(microwave.gameObject));

            Assert.IsNull(microwave.SocketSurfaceHost, "Remove debe limpiar la referencia del GridObject al socket.");
            Assert.IsNull(microwave.SocketSurfaceSlotId);
            Assert.IsTrue(microwave.AwaitingSurface, "Un aparato de cubierta queda a la espera de otra superficie.");
            Assert.IsNull(microwave.transform.parent, "El objeto debe quedar fuera de la jerarquía del mueble.");
        }

        [Test]
        public void WorkerCardinalDirection_Hysteresis_PreventsAxisFlickerNearDiagonal()
        {
            Vector2 previous = Vector2.right;
            Vector2 almostVertical = new Vector2(0.45f, 0.55f);
            Assert.That(WorkerController.QuantizeCardinalDirection(almostVertical, previous),
                Is.EqualTo(previous), "Con componentes casi empatadas debe conservarse el eje anterior.");

            Vector2 clearlyVertical = new Vector2(0.1f, 1f);
            Assert.That(WorkerController.QuantizeCardinalDirection(clearlyVertical, previous),
                Is.EqualTo(Vector2.up), "Cuando el eje nuevo domina claramente sí debe girarse.");

            Assert.That(WorkerController.QuantizeCardinalDirection(new Vector2(-0.05f, -0.99f), Vector2.up),
                Is.EqualTo(Vector2.down), "En el mismo eje se permite el cambio de sentido real.");

            Assert.That(WorkerController.QuantizeCardinalDirection(Vector2.zero, Vector2.up),
                Is.EqualTo(Vector2.up), "Sin dirección válida se conserva la última.");
        }
    }
}
#endif
