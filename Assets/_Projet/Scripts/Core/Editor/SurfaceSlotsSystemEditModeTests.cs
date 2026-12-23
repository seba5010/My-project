#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Cooking;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTools.Tests
{
    /// <summary>
    /// VDC-K5: Suite EditMode para el sistema único de slots de superficie estilo Los Sims
    /// (FurnitureSocketHost: Place/Remove/IsFull, sin Collider2D en objetos ni mutación del
    /// collider/bounds/GridObject del mueble anfitrión, persistencia SaveManager null-safe R19,
    /// y catálogo de slots para FurnitureSO/StationSO).
    /// </summary>
    [Category("VDC_K5_SURFACE_SLOTS")]
    public class SurfaceSlotsSystemEditModeTests
    {
        private readonly List<UnityEngine.Object> _created = new List<UnityEngine.Object>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(_created[i]);
                }
            }
            _created.Clear();
        }

        private GameObject CreateCounterHost(
            string name,
            Vector3 worldPos,
            Vector2Int gridPos,
            List<FurnitureSocket> sockets,
            int baseSortingOrder = 6)
        {
            var go = new GameObject(name);
            _created.Add(go);
            go.transform.position = worldPos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = baseSortingOrder;
            var tex = new Texture2D(64, 32, TextureFormat.RGBA32, false);
            _created.Add(tex);
            var sp = Sprite.Create(tex, new Rect(0, 0, 64, 32), new Vector2(0.5f, 0.5f), 32f);
            _created.Add(sp);
            sr.sprite = sp;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1.8f, 0.85f);
            col.offset = new Vector2(0f, -0.05f);
            col.isTrigger = false;

            var fData = ScriptableObject.CreateInstance<FurnitureSO>();
            _created.Add(fData);
            fData.furnitureID = "kitchen_worktop";
            fData.sizeX = 2;
            fData.sizeY = 1;
            fData.sockets = new List<FurnitureSocket>(sockets);

            var gridObj = go.AddComponent<GridObject>();
            gridObj.furnitureData = fData;
            gridObj.gridPosition = gridPos;
            gridObj.rotationDegrees = 0;
            gridObj.instanceID = $"k5_host_{Guid.NewGuid():N}";

            var host = go.AddComponent<FurnitureSocketHost>();
            host.EnsureSockets(allowPresentationRefresh: false);
            return go;
        }

        private GameObject CreatePlaceableProp(string name, Vector3 worldPos, string itemKind = "Prop", string itemId = null)
        {
            var go = new GameObject(name);
            _created.Add(go);
            go.transform.position = worldPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 1;
            var meta = go.AddComponent<SurfaceSlotItem>();
            meta.itemKind = itemKind;
            meta.itemID = string.IsNullOrEmpty(itemId) ? name : itemId;
            return go;
        }

        [Test]
        public void Place_DoesNotAddCollider2D_AndLeavesHostColliderBoundsAndGridObjectIdentical()
        {
            var sockets = new List<FurnitureSocket>
            {
                new FurnitureSocket("slot_izq", SocketKind.Cubierta, new Vector2(-0.55f, 0.22f), 2),
                new FurnitureSocket("slot_cen", SocketKind.Cubierta, new Vector2(0f, 0.22f), 2),
                new FurnitureSocket("slot_der", SocketKind.Cubierta, new Vector2(+0.55f, 0.22f), 2)
            };

            GameObject hostGo = CreateCounterHost("Worktop_K5_ColliderTest", new Vector3(3f, -6.5f, 0f), new Vector2Int(16, 5), sockets, baseSortingOrder: 6);
            BoxCollider2D hostCol = hostGo.GetComponent<BoxCollider2D>();
            GridObject gridObj = hostGo.GetComponent<GridObject>();
            FurnitureSocketHost host = hostGo.GetComponent<FurnitureSocketHost>();

            // Snapshot ANTES de colocar objetos
            Vector2 sizeBefore = hostCol.size;
            Vector2 offsetBefore = hostCol.offset;
            bool triggerBefore = hostCol.isTrigger;
            Bounds boundsBefore = hostCol.bounds;
            Vector2Int gridPosBefore = gridObj.gridPosition;
            int sizeXBefore = gridObj.CurrentSizeX;
            int sizeYBefore = gridObj.CurrentSizeY;
            int rotBefore = gridObj.rotationDegrees;
            int colliderCountBefore = hostGo.GetComponentsInChildren<Collider2D>(true).Length;

            GameObject propA = CreatePlaceableProp("Prop_Tabla", new Vector3(2.4f, -6.3f, 0f));
            GameObject propB = CreatePlaceableProp("Prop_Bowl", new Vector3(3.6f, -6.3f, 0f));

            Transform slotA = host.Place(propA, SocketKind.Cubierta);
            Transform slotB = host.Place(propB, SocketKind.Cubierta);

            Assert.IsNotNull(slotA);
            Assert.IsNotNull(slotB);
            Assert.AreEqual("Socket_slot_izq", slotA.name, "Place debe elegir el slot libre más cercano (izquierdo).");
            Assert.AreEqual("Socket_slot_der", slotB.name, "Place debe elegir el slot libre más cercano (derecho).");
            Assert.AreSame(slotA, propA.transform.parent);
            Assert.AreSame(slotB, propB.transform.parent);
            Assert.AreEqual(Vector3.zero, propA.transform.localPosition, "Objeto colocado debe tener localPosition exacta (0,0,0).");
            Assert.AreEqual(Vector3.zero, propB.transform.localPosition, "Objeto colocado debe tener localPosition exacta (0,0,0).");
            Assert.AreEqual(8, propA.GetComponent<SpriteRenderer>().sortingOrder, "sortingOrder fijo = base(6) + offset(2) = 8.");
            Assert.AreEqual(8, propB.GetComponent<SpriteRenderer>().sortingOrder);

            // Verificación crítica: cero Collider2D agregados a objetos o sockets
            Assert.AreEqual(0, propA.GetComponentsInChildren<Collider2D>(true).Length, "Objetos en slots NO deben tener Collider2D.");
            Assert.AreEqual(0, propB.GetComponentsInChildren<Collider2D>(true).Length, "Objetos en slots NO deben tener Collider2D.");
            Assert.AreEqual(0, slotA.GetComponents<Collider2D>().Length);
            Assert.AreEqual(0, slotB.GetComponents<Collider2D>().Length);
            Assert.AreEqual(colliderCountBefore, hostGo.GetComponentsInChildren<Collider2D>(true).Length,
                "La cantidad total de Collider2D en la jerarquía del mueble no debe cambiar.");

            // Verificación crítica: collider, bounds y GridObject del mueble anfitrión idénticos
            Assert.AreEqual(sizeBefore, hostCol.size);
            Assert.AreEqual(offsetBefore, hostCol.offset);
            Assert.AreEqual(triggerBefore, hostCol.isTrigger);
            Assert.AreEqual(boundsBefore.center, hostCol.bounds.center);
            Assert.AreEqual(boundsBefore.size, hostCol.bounds.size);
            Assert.AreEqual(gridPosBefore, gridObj.gridPosition);
            Assert.AreEqual(sizeXBefore, gridObj.CurrentSizeX);
            Assert.AreEqual(sizeYBefore, gridObj.CurrentSizeY);
            Assert.AreEqual(rotBefore, gridObj.rotationDegrees);
        }

        [Test]
        public void Place_WhenFull_ReturnsNull_AndRemoveFreesSlot()
        {
            var sockets = new List<FurnitureSocket>
            {
                new FurnitureSocket("h1", SocketKind.Hornilla, new Vector2(-0.4f, 0.3f), 1),
                new FurnitureSocket("h2", SocketKind.Hornilla, new Vector2(+0.4f, 0.3f), 1)
            };

            GameObject hostGo = CreateCounterHost("Stove_K5_FullTest", Vector3.zero, new Vector2Int(9, 1), sockets);
            FurnitureSocketHost host = hostGo.GetComponent<FurnitureSocketHost>();

            Assert.IsFalse(host.IsFull());
            Assert.IsFalse(host.IsFull(SocketKind.Hornilla));
            Assert.IsTrue(host.IsFull(SocketKind.Bandeja), "No existen sockets Bandeja en esta cocina.");

            GameObject p1 = CreatePlaceableProp("Olla_1", new Vector3(-0.5f, 0.3f, 0f));
            GameObject p2 = CreatePlaceableProp("Olla_2", new Vector3(+0.5f, 0.3f, 0f));
            GameObject p3 = CreatePlaceableProp("Olla_Extra", Vector3.zero);

            Assert.IsNotNull(host.Place(p1, SocketKind.Hornilla));
            Assert.IsFalse(host.IsFull(SocketKind.Hornilla));

            Assert.IsNotNull(host.Place(p2, SocketKind.Hornilla));
            Assert.IsTrue(host.IsFull(SocketKind.Hornilla));
            Assert.IsTrue(host.IsFull());

            // Con todos los slots ocupados, Place debe devolver null sin expulsar ocupantes
            Transform overflow = host.Place(p3, SocketKind.Hornilla);
            Assert.IsNull(overflow, "Place debe devolver null cuando todos los slots del kind están llenos.");
            Assert.AreSame(p1, host.GetOccupant("h1"));
            Assert.AreSame(p2, host.GetOccupant("h2"));

            // Remove libera la ranura y permite colocar el tercer objeto
            Assert.IsTrue(host.Remove(p1));
            Assert.IsFalse(host.IsFull(SocketKind.Hornilla));
            Assert.IsNull(host.GetOccupant("h1"));
            Assert.AreNotSame(host.GetSocket("h1"), p1.transform.parent);

            Transform reused = host.Place(p3, SocketKind.Hornilla);
            Assert.AreSame(host.GetSocket("h1"), reused);
            Assert.IsTrue(host.IsFull());
        }

        [Test]
        public void SaveLoad_PreservesSurfaceSlotContents_AndNullSafeMigrationHandlesLegacySave()
        {
            var sockets = new List<FurnitureSocket>
            {
                new FurnitureSocket("frascos", SocketKind.Cubierta, new Vector2(-0.55f, 0.22f), 2),
                new FurnitureSocket("plato", SocketKind.Cubierta, new Vector2(+0.55f, 0.22f), 2)
            };

            GameObject hostGo = CreateCounterHost("Worktop_K5_SaveLoad", new Vector3(4f, -6.5f, 0f), new Vector2Int(17, 5), sockets, baseSortingOrder: 6);
            FurnitureSocketHost host = hostGo.GetComponent<FurnitureSocketHost>();

            GameObject propIng = CreatePlaceableProp("TomatePicado", new Vector3(3.4f, -6.3f, 0f), "Ingredient", "ing_tomate_picado");
            GameObject dishGo = new GameObject("Dish_Completo_Slot");
            _created.Add(dishGo);
            dishGo.transform.position = new Vector3(4.6f, -6.3f, 0f);
            var dish = dishGo.AddComponent<DishInstance>();
            RecipeSO rec = Resources.Load<RecipeSO>("Recipes/rec_completo_italiano");
            if (rec == null)
            {
                rec = ScriptableObject.CreateInstance<RecipeSO>();
                _created.Add(rec);
                rec.recipeID = "rec_completo_italiano";
                rec.recipeName = "Completo Italiano";
            }
            dish.Setup(rec);

            Transform s1 = host.Place(propIng, SocketKind.Cubierta);
            Transform s2 = host.Place(dishGo, SocketKind.Cubierta);
            Assert.AreEqual("Socket_frascos", s1.name);
            Assert.AreEqual("Socket_plato", s2.name);

            // Guardar -> JSON -> Cargar
            var saveData = new SaveData();
            FurnitureSocketHost.PopulateAllSurfaceSlotsSaveData(saveData);
            Assert.IsNotNull(saveData.surfaceSlotHosts);
            Assert.GreaterOrEqual(saveData.surfaceSlotHosts.Count, 1);

            string json = JsonUtility.ToJson(saveData);
            SaveData loaded = JsonUtility.FromJson<SaveData>(json);
            Assert.IsNotNull(loaded);
            Assert.IsNotNull(loaded.surfaceSlotHosts);

            // Limpiar ocupantes y restaurar
            host.ClearAllPlacedOccupants();
            Assert.AreEqual(0, host.GetOccupiedSlotCount());
            Assert.IsFalse(host.IsFull());

            FurnitureSocketHost.RestoreAllSurfaceSlotsFromSave(loaded);

            Assert.AreEqual(2, host.GetOccupiedSlotCount(), "Ambos objetos deben restaurarse tras cargar la partida.");
            GameObject restoredIng = host.GetOccupant("frascos");
            GameObject restoredDish = host.GetOccupant("plato");
            Assert.IsNotNull(restoredIng);
            Assert.IsNotNull(restoredDish);
            Assert.AreEqual("ing_tomate_picado", restoredIng.GetComponent<SurfaceSlotItem>()?.itemID);
            Assert.IsNotNull(restoredDish.GetComponent<DishInstance>());
            // PlaceInSlot alinea la BASE VISUAL del ocupante con el socket (apoyo, no pivote):
            // X/Z quedan exactos en 0 y Y absorbe el delta de apoyo del sprite.
            Assert.AreEqual(0f, restoredIng.transform.localPosition.x, 0.001f);
            Assert.AreEqual(0f, restoredIng.transform.localPosition.z, 0.001f);
            Assert.AreEqual(0f, restoredDish.transform.localPosition.x, 0.001f);
            Assert.AreEqual(0f, restoredDish.transform.localPosition.z, 0.001f);

            var restoredIngRenderer = restoredIng.GetComponent<SpriteRenderer>();
            if (restoredIngRenderer != null && restoredIngRenderer.sprite != null)
            {
                Vector3 size = restoredIngRenderer.bounds.size;
                Assert.That(Mathf.Max(size.x, size.y), Is.EqualTo(0.68f).Within(0.001f));
                Assert.That(restoredIngRenderer.bounds.min.y,
                    Is.EqualTo(host.GetSocket("frascos").position.y).Within(0.001f),
                    "El ingrediente restaurado debe descansar sobre la cubierta del socket.");
            }
            Assert.AreEqual(0, restoredIng.GetComponentsInChildren<Collider2D>(true).Length, "Objeto restaurado no debe tener Collider2D.");
            Assert.AreEqual(0, restoredDish.GetComponentsInChildren<Collider2D>(true).Length, "Plato restaurado no debe tener Collider2D.");

            // Verificar migración null-safe (R19) con un SaveData antiguo sin surfaceSlotHosts
            var legacySave = new SaveData { surfaceSlotHosts = null };
            var smGo = new GameObject("SaveManager_NullSafeCheck");
            _created.Add(smGo);
            var sm = smGo.AddComponent<SaveManager>();
            MethodInfo normMethod = typeof(SaveManager).GetMethod("NormalizeCollections", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(normMethod);
            normMethod.Invoke(sm, new object[] { legacySave });
            Assert.IsNotNull(legacySave.surfaceSlotHosts, "NormalizeCollections debe inicializar surfaceSlotHosts de forma null-safe (R19).");
        }

        [Test]
        public void DefaultSocketCatalog_ConfiguresKitchenAndDiningSOs_AndSkipsNonSurfaces()
        {
            var tableWood = ScriptableObject.CreateInstance<FurnitureSO>();
            _created.Add(tableWood);
            tableWood.furnitureID = "table_wood";
            tableWood.category = FurnitureCategory.Mesa;
            tableWood.sizeX = 2;
            tableWood.sizeY = 2;
            var tableSockets = ScenePositioningAndTilemapRepairEditor.BuildDefaultSocketsForFurniture(tableWood);
            Assert.IsNotNull(tableSockets);
            Assert.AreEqual(4, tableSockets.Count);

            var worktop = ScriptableObject.CreateInstance<FurnitureSO>();
            _created.Add(worktop);
            worktop.furnitureID = "kitchen_worktop";
            worktop.category = FurnitureCategory.Cocina;
            var worktopSockets = ScenePositioningAndTilemapRepairEditor.BuildDefaultSocketsForFurniture(worktop);
            Assert.IsNotNull(worktopSockets);
            Assert.AreEqual(3, worktopSockets.Count);

            var chair = ScriptableObject.CreateInstance<FurnitureSO>();
            _created.Add(chair);
            chair.furnitureID = "chair_wood";
            chair.category = FurnitureCategory.Silla;
            Assert.IsNull(ScenePositioningAndTilemapRepairEditor.BuildDefaultSocketsForFurniture(chair));

            var stoveStation = ScriptableObject.CreateInstance<StationSO>();
            _created.Add(stoveStation);
            stoveStation.stationID = "station_cocina";
            stoveStation.stationType = StationType.Cocina;
            var stoveSockets = ScenePositioningAndTilemapRepairEditor.BuildDefaultSocketsForStation(stoveStation);
            Assert.IsNotNull(stoveSockets);
            Assert.AreEqual(2, stoveSockets.Count);
            Assert.AreEqual(SocketKind.Hornilla, stoveSockets[0].kind);
        }
    }
}
#endif
