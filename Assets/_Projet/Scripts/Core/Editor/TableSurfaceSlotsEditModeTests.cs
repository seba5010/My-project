#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public class TableSurfaceSlotsEditModeTests
    {
        private GameObject _tableGo;
        private Table _table;
        private List<GameObject> _spawnedObjects;

        [SetUp]
        public void SetUp()
        {
            _spawnedObjects = new List<GameObject>();
            _tableGo = new GameObject("TestTable_SimsSurface");
            _spawnedObjects.Add(_tableGo);
            _table = _tableGo.AddComponent<Table>();
            var sr = _tableGo.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var go in _spawnedObjects)
            {
                if (go != null) Object.DestroyImmediate(go);
            }
        }

        private RecipeSO CreateRecipe(string id, string name)
        {
            var r = ScriptableObject.CreateInstance<RecipeSO>();
            r.recipeID = id;
            r.recipeName = name;
            return r;
        }

        private DishInstance CreateDish(string name, RecipeSO recipe)
        {
            var go = new GameObject(name);
            _spawnedObjects.Add(go);
            var dish = go.AddComponent<DishInstance>();
            dish.Setup(recipe);
            return dish;
        }

        private CustomerController CreateCustomer(string name)
        {
            var go = new GameObject(name);
            _spawnedObjects.Add(go);
            go.AddComponent<SpriteRenderer>();
            var cust = go.AddComponent<CustomerController>();
            return cust;
        }

        private Chair CreateChair(string name, Vector3 pos)
        {
            var go = new GameObject(name);
            _spawnedObjects.Add(go);
            go.transform.position = pos;
            var chair = go.AddComponent<Chair>();
            return chair;
        }

        [Test]
        public void T01_EnsureSurfaceSlots_Initializes5SlotsFor2x2Table_WithProperOffsetsAndSorting()
        {
            _table.EnsureSurfaceSlots();

            // Contrato unificado Emplatado_V1 + FurnitureSocketHost:
            // 4 puestos por silla (West, East, North, South). "Center" es la plaza central de
            // superficie (panera/aparatos) y NUNCA una silla adicional; Table puede exponerla.
            Assert.IsNotNull(_table.surfaceSlots);
            Assert.That(_table.surfaceSlots.Count, Is.GreaterThanOrEqualTo(4));

            var socketHost = _table.GetComponent<FurnitureSocketHost>();
            Assert.IsNotNull(socketHost, "Table debe usar FurnitureSocketHost como sistema único de slots.");
            Assert.AreEqual(_table.surfaceSlots.Count, socketHost.SlotCount,
                "Cada TableSurfaceSlot debe tener su socket equivalente en FurnitureSocketHost.");

            var south = _table.surfaceSlots.Find(s => s.slotId == "South");
            var north = _table.surfaceSlots.Find(s => s.slotId == "North");
            var west = _table.surfaceSlots.Find(s => s.slotId == "West");
            var east = _table.surfaceSlots.Find(s => s.slotId == "East");
            var center = _table.surfaceSlots.Find(s => s.slotId == "Center");

            Assert.IsNotNull(south);
            Assert.IsNotNull(north);
            Assert.IsNotNull(west);
            Assert.IsNotNull(east);
            if (center != null)
            {
                Assert.IsNull(center.boundChair, "Center es plaza de superficie, nunca una silla (Emplatado_V1.md).");
                Assert.IsNotNull(socketHost.GetSocket("Center"));
            }

            Assert.IsNotNull(socketHost.GetSocket("South"));
            Assert.IsNotNull(socketHost.GetSocket("North"));
            Assert.IsNotNull(socketHost.GetSocket("West"));
            Assert.IsNotNull(socketHost.GetSocket("East"));

            // Emplatado_V1: todos los puestos de comida usan B+4 y conservan orientación geométrica N/S y W/E
            Assert.AreEqual(4, south.sortingOffset);
            Assert.AreEqual(4, north.sortingOffset);
            Assert.Less(south.localOffset.y, north.localOffset.y);
            Assert.Less(west.localOffset.x, east.localOffset.x);
        }

        [Test]
        public void T02_RebindChairsToSlots_BindsChairsByCardinalDirection()
        {
            _table.transform.position = Vector3.zero;
            _table.EnsureSurfaceSlots();

            var southChair = CreateChair("Chair_South", new Vector3(0f, -1f, 0f));
            var northChair = CreateChair("Chair_North", new Vector3(0f, 1f, 0f));
            var westChair = CreateChair("Chair_West", new Vector3(-1f, 0f, 0f));
            var eastChair = CreateChair("Chair_East", new Vector3(1f, 0f, 0f));

            _table.RegisterChair(southChair);
            _table.RegisterChair(northChair);
            _table.RegisterChair(westChair);
            _table.RegisterChair(eastChair);

            var southSlot = _table.surfaceSlots.Find(s => s.slotId == "South");
            var northSlot = _table.surfaceSlots.Find(s => s.slotId == "North");
            var westSlot = _table.surfaceSlots.Find(s => s.slotId == "West");
            var eastSlot = _table.surfaceSlots.Find(s => s.slotId == "East");

            Assert.AreSame(southChair, southSlot.boundChair);
            Assert.AreSame(northChair, northSlot.boundChair);
            Assert.AreSame(westChair, westSlot.boundChair);
            Assert.AreSame(eastChair, eastSlot.boundChair);
        }

        [Test]
        public void T03_PlaceDish_MultiDiners_PlacesEachDishInSeparateSlotWithoutStacking()
        {
            _table.transform.position = Vector3.zero;
            _table.EnsureSurfaceSlots();

            var chair1 = CreateChair("Chair_1", new Vector3(0f, -1f, 0f)); // South
            var chair2 = CreateChair("Chair_2", new Vector3(0f, 1f, 0f));  // North
            _table.RegisterChair(chair1);
            _table.RegisterChair(chair2);

            var cust1 = CreateCustomer("Cust_1");
            cust1.assignedChair = chair1;
            cust1.assignedTable = _table;

            var cust2 = CreateCustomer("Cust_2");
            cust2.assignedChair = chair2;
            cust2.assignedTable = _table;

            var r1 = CreateRecipe("rec_1", "Rec 1");
            var r2 = CreateRecipe("rec_2", "Rec 2");

            _table.RegisterDinerOrder(cust1, r1);
            _table.RegisterDinerOrder(cust2, r2);

            var dish1 = CreateDish("Dish_1", r1);
            var dish2 = CreateDish("Dish_2", r2);

            _table.PlaceDish(dish1, cust1);
            _table.PlaceDish(dish2, cust2);

            Assert.AreEqual(2, _table.placedDishes.Count);
            Assert.AreSame(dish1, cust1.personalDish);
            Assert.AreSame(dish2, cust2.personalDish);

            // Crucial verification: Dishes MUST NOT be stacked; each lives in its own Socket_<id> at distinct world positions!
            Assert.AreNotSame(dish1.transform.parent, dish2.transform.parent);
            Assert.AreNotEqual(dish1.transform.position, dish2.transform.position);
            Assert.Less(dish1.transform.position.y, dish2.transform.position.y, "South dish must be positioned below North dish.");

            // Emplatado_V1 sorting contract: food sits at B+4 (table baseOrder=10 -> 14) on both slots, above table & underplate (B+3)
            var sr1 = dish1.GetComponent<SpriteRenderer>();
            var sr2 = dish2.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(sr1);
            Assert.IsNotNull(sr2);
            Assert.AreEqual(14, sr1.sortingOrder);
            Assert.AreEqual(14, sr2.sortingOrder);

            // Verify GetDishForCustomer
            Assert.AreSame(dish1, _table.GetDishForCustomer(cust1));
            Assert.AreSame(dish2, _table.GetDishForCustomer(cust2));
        }

        [Test]
        public void T04_FinishCleaning_DestroysAllPlacedDishes_AndResetsSlots()
        {
            _table.EnsureSurfaceSlots();

            var cust1 = CreateCustomer("Cust_A");
            var cust2 = CreateCustomer("Cust_B");
            var r1 = CreateRecipe("rec_A", "Dish A");
            var r2 = CreateRecipe("rec_B", "Dish B");

            _table.RegisterDinerOrder(cust1, r1);
            _table.RegisterDinerOrder(cust2, r2);

            var dish1 = CreateDish("Dish_A", r1);
            var dish2 = CreateDish("Dish_B", r2);

            _table.PlaceDish(dish1, cust1);
            _table.PlaceDish(dish2, cust2);

            Assert.AreEqual(2, _table.placedDishes.Count);
            Assert.AreEqual(TableState.Eating, _table.tableState);

            _table.MarkDirty();
            Assert.AreEqual(TableState.Dirty, _table.tableState);
            Assert.IsTrue(_table.needsCleaning);

            _table.FinishCleaning();

            Assert.AreEqual(0, _table.placedDishes.Count);
            Assert.IsTrue(_table.servedDish == null);
            Assert.IsNull(_table.servedDish);
            Assert.AreEqual(TableState.Available, _table.tableState);
            Assert.IsFalse(_table.needsCleaning);

            // Verify all surface slots are reset to unoccupied
            foreach (var slot in _table.surfaceSlots)
            {
                Assert.IsFalse(slot.IsOccupied);
            }
        }

        [Test]
        public void T05_DeliveryCounter_RealignDishes_AvoidsVisualOverlap()
        {
            var counterGo = new GameObject("TestCounter");
            _spawnedObjects.Add(counterGo);
            var counter = counterGo.AddComponent<DeliveryCounter>();
            var sr = counterGo.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;
            counter.counterLevel = 2; // capacity 4

            var r = CreateRecipe("rec_counter", "Counter Dish");
            var dishes = new List<DishInstance>();
            for (int i = 0; i < 4; i++)
            {
                var d = CreateDish($"CounterDish_{i}", r);
                dishes.Add(d);
                counter.AddDish(d);
            }

            Assert.AreEqual(4, counter.readyDishes.Count);

            // Check distance between consecutive dishes
            for (int i = 0; i < 3; i++)
            {
                float dist = Mathf.Abs(dishes[i + 1].transform.localPosition.x - dishes[i].transform.localPosition.x);
                Assert.GreaterOrEqual(dist, 0.68f, $"Dishes {i} and {i+1} overlap! Distance is {dist}");
            }
        }

        [Test]
        public void T06_MarkDirty_CreatesHighQualityDirtyDishesVisual()
        {
            _table.MarkDirty();

            Assert.IsNotNull(_table.dirtyIndicator);
            Assert.IsTrue(_table.dirtyIndicator.activeSelf);

            var sr = _table.dirtyIndicator.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(sr);
            Assert.Greater(sr.sortingOrder, 10);
        }

        [Test]
        public void T07_BistroTable1x1_HasWestAndEastSlots_AndBindsSideChairs()
        {
            var bistroGo = new GameObject("TestBistro_1x1");
            _spawnedObjects.Add(bistroGo);
            var bistro = bistroGo.AddComponent<Table>();
            bistro.overrideSizeX = 1;
            bistro.overrideSizeY = 1;
            bistro.EnsureSurfaceSlots();

            // Contrato unificado Emplatado_V1: 1x1 tiene los 4 puestos direccionales
            // (West, East, North, South); "Center" (si existe) es plaza de superficie, no silla.
            Assert.That(bistro.surfaceSlots.Count, Is.GreaterThanOrEqualTo(4));
            var bistroHost = bistro.GetComponent<FurnitureSocketHost>();
            Assert.IsNotNull(bistroHost);
            Assert.AreEqual(bistro.surfaceSlots.Count, bistroHost.SlotCount);

            var west = bistro.surfaceSlots.Find(s => s.slotId == "West");
            var east = bistro.surfaceSlots.Find(s => s.slotId == "East");
            Assert.IsNotNull(west, "1x1 bistro table must have West slot for left chair.");
            Assert.IsNotNull(east, "1x1 bistro table must have East slot for right chair.");
            Assert.Less(west.localOffset.x, 0f);
            Assert.Greater(east.localOffset.x, 0f);

            var chairLeft = CreateChair("Chair_Left", new Vector3(-1f, 0f, 0f));
            var chairRight = CreateChair("Chair_Right", new Vector3(1f, 0f, 0f));
            bistro.RegisterChair(chairLeft);
            bistro.RegisterChair(chairRight);

            Assert.AreSame(chairLeft, west.boundChair);
            Assert.AreSame(chairRight, east.boundChair);

            // Verificar que en mesa bistro 1x1 (Capacity=2) no aparece panera central al servir
            var r = CreateRecipe("rec_bistro", "Bistro Dish");
            var dish = CreateDish("Dish_Bistro", r);
            bistro.PlaceDish(dish);
            Transform visualsRoot = bistro.transform.Find("TableServingVisuals");
            Transform panera = visualsRoot != null ? visualsRoot.Find("Panera_Center") : null;
            Assert.IsTrue(panera == null || !panera.gameObject.activeSelf, "Mesa 1x1 no debe mostrar panera central.");
        }

        [Test]
        public void T08_CustomerSeated_SortingOrderLayersCorrectly_NorthVsSouth()
        {
            _table.transform.position = Vector3.zero;
            var tableSR = _table.GetComponent<SpriteRenderer>();
            tableSR.sortingOrder = 2;
            _table.EnsureSurfaceSlots();

            var northChair = CreateChair("Chair_North", new Vector3(0f, 1f, 0f));
            var southChair = CreateChair("Chair_South", new Vector3(0f, -1f, 0f));
            _table.RegisterChair(northChair);
            _table.RegisterChair(southChair);

            var northCust = CreateCustomer("Diner_North");
            northCust.assignedTable = _table;
            northCust.assignedChair = northChair;
            northCust.UpdateSeatedSortingOrder();

            var southCust = CreateCustomer("Diner_South");
            southCust.assignedTable = _table;
            southCust.assignedChair = southChair;
            southCust.UpdateSeatedSortingOrder();

            var northSR = northCust.GetComponentInChildren<SpriteRenderer>();
            var southSR = southCust.GetComponentInChildren<SpriteRenderer>();

            // Diner behind table (North) must have sortingOrder < table (table occludes lap/legs)
            Assert.Less(northSR.sortingOrder, tableSR.sortingOrder);
            Assert.AreEqual(1, northSR.sortingOrder);

            // Diner in front of table (South) must have sortingOrder > table
            Assert.Greater(southSR.sortingOrder, tableSR.sortingOrder);
            Assert.AreEqual(6, southSR.sortingOrder);
        }

        [Test]
        public void T09_DeliveryCounter_Level3_StaggeredRows_BackDishesAreHorizontallyOffset()
        {
            var counterGo = new GameObject("TestCounter_L3");
            _spawnedObjects.Add(counterGo);
            var counter = counterGo.AddComponent<DeliveryCounter>();
            var sr = counterGo.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 10;
            counter.counterLevel = 3; // capacity 6

            var r = CreateRecipe("rec_stagger", "Stagger Dish");
            var dishes = new List<DishInstance>();
            for (int i = 0; i < 6; i++)
            {
                var d = CreateDish($"Dish_{i}", r);
                dishes.Add(d);
                counter.AddDish(d);
            }

            Assert.AreEqual(6, counter.readyDishes.Count);

            // Verify front row (even indices: 0, 2, 4) vs back row (odd indices: 1, 3, 5)
            // Back dishes must NOT have identical X coordinates to front dishes
            for (int frontIdx = 0; frontIdx < 6; frontIdx += 2)
            {
                for (int backIdx = 1; backIdx < 6; backIdx += 2)
                {
                    float xDiff = Mathf.Abs(dishes[frontIdx].transform.localPosition.x - dishes[backIdx].transform.localPosition.x);
                    Assert.Greater(xDiff, 0.10f, $"Dish {frontIdx} and Dish {backIdx} have matching X coordinates! Back dish is occluded.");
                }
            }
        }

        [Test]
        public void T10_PlaceDish_DirectTargetCustomer_AssignsPersonalDishDirectly()
        {
            _table.EnsureSurfaceSlots();
            var cust = CreateCustomer("DirectCust");
            var r = CreateRecipe("rec_direct", "Direct Recipe");
            var dish = CreateDish("DirectDish", r);

            // Place dish with targetCustomer when pendingDinerOrders is empty
            _table.PlaceDish(dish, cust);

            Assert.AreSame(dish, cust.personalDish, "targetCustomer.personalDish must be set even if pendingDinerOrders is empty.");
            Assert.AreSame(dish, _table.GetDishForCustomer(cust));
        }
    }
}
#endif
