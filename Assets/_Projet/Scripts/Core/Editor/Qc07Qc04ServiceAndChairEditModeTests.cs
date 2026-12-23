#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Customers;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_L4_12_QC07_QC04")]
    public sealed class Qc07Qc04ServiceAndChairEditModeTests
    {
        private readonly List<Object> createdObjects = new List<Object>();
        private GridManager previousGridInstance;
        private GridManager grid;

        [SetUp]
        public void SetUp()
        {
            previousGridInstance = GridManager.Instance;
            SetStaticPropertyBacking(typeof(GridManager), "Instance", null);

            var gridGo = Track(new GameObject("QC_GridManager"));
            grid = gridGo.AddComponent<GridManager>();
            grid.gridWidth = 32;
            grid.gridHeight = 24;
            grid.cellSize = 1f;
            grid.gridOrigin = new Vector2(-16f, -12f);
            InvokeLifecycle(grid, "Awake");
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

            SetStaticPropertyBacking(typeof(GridManager), "Instance", previousGridInstance);
        }

        // ------------------------------------------------------------------
        // QC-07: Chair/Table linking and orientation
        // ------------------------------------------------------------------

        [Test]
        public void QC07_ChairWithoutAdjacentTable_DefaultFrontAndUnlinked()
        {
            FurnitureSO chairSO = CreateFurnitureSO("chair_wood", 1, 1, FurnitureCategory.Silla, 0);
            Chair chair = CreateChairDetached("QC_Isolated");
            chair.Setup(chairSO, new Vector2Int(5, 5), 180);

            Assert.IsNull(chair.attachedTable, "La silla sin mesa adyacente debe quedar desvinculada.");
            Assert.AreEqual(0, chair.rotationDegrees, "La silla sin mesa adyacente debe quedar con orientación frontal por defecto.");
        }

        [Test]
        public void QC07_AutoDetectAdjacentTable_FullTable_ExtraChairStaysUnlinkedButFacesNearestTable()
        {
            FurnitureSO tableSO = CreateFurnitureSO("table_bistro", 1, 1, FurnitureCategory.Mesa, 1);
            FurnitureSO chairSO = CreateFurnitureSO("chair_wood", 1, 1, FurnitureCategory.Silla, 0);

            Table table = CreateTable(tableSO, new Vector2Int(10, 10));
            Chair first = CreateChair(chairSO, new Vector2Int(10, 11));  // north, should link
            Chair extra = CreateChair(chairSO, new Vector2Int(10, 9));
            Assert.IsNull(extra.attachedTable);
            extra.ApplyRotationVisuals(0);
            extra.AutoDetectAdjacentTable();

            Assert.AreEqual(1, table.chairs.Count, "La mesa llena no debe aceptar sillas extra.");
            Assert.AreSame(table, first.attachedTable);
            Assert.IsNull(extra.attachedTable, "La silla sobrante debe quedar desvinculada.");
            Assert.AreEqual(180, extra.rotationDegrees,
                "La silla sobrante al sur debe orientarse hacia la mesa más cercana (mirando al norte = espalda).");
        }

        [Test]
        public void QC07_CapacityFrees_OrphanChairRetriesAndLinks()
        {
            FurnitureSO tableSO = CreateFurnitureSO("table_bistro", 1, 1, FurnitureCategory.Mesa, 1);
            FurnitureSO chairSO = CreateFurnitureSO("chair_wood", 1, 1, FurnitureCategory.Silla, 0);

            Table table = CreateTable(tableSO, new Vector2Int(10, 10));
            Chair first = CreateChair(chairSO, new Vector2Int(10, 9));   // links
            Chair extra = CreateChair(chairSO, new Vector2Int(10, 11));  // orphan, faces nearest

            Assert.IsNull(extra.attachedTable, "Precondición: la silla extra debe empezar desvinculada.");

            Assert.AreSame(table, first.attachedTable);
            first.UnregisterFromGrid();
            table.UnregisterChair(first);

            Assert.AreSame(table, extra.attachedTable,
                "Al liberarse capacidad, la silla huérfana adyacente debe reintentar y vincularse.");
            Assert.IsTrue(table.chairs.Contains(extra));
            Assert.AreEqual(0, extra.rotationDegrees,
                "Al vincularse desde el norte, la silla debe mirar hacia la mesa (frente/sur).");
        }

        [Test]
        public void QC07_TableSetupMove_AdoptsOrphanChairNearby()
        {
            FurnitureSO tableSO = CreateFurnitureSO("table_bistro", 1, 1, FurnitureCategory.Mesa, 1);
            FurnitureSO chairSO = CreateFurnitureSO("chair_wood", 1, 1, FurnitureCategory.Silla, 0);

            Table table = CreateTable(tableSO, new Vector2Int(20, 20)); // far away
            Chair orphan = CreateChair(chairSO, new Vector2Int(10, 9));

            Assert.IsNull(orphan.attachedTable, "Precondición: silla sin mesa cercana.");

            // Move/setup table next to orphan chair.
            table.UnregisterFromGrid();
            table.Setup(tableSO, new Vector2Int(10, 10), 0);

            Assert.AreSame(table, orphan.attachedTable,
                "Al mover/colocar la mesa cerca, debe vincular la silla huérfana adyacente.");
            Assert.AreEqual(180, orphan.rotationDegrees,
                "La silla al sur de la mesa debe mirar hacia el norte (espalda) tras vincularse.");
        }

        // ------------------------------------------------------------------
        // QC-04: ServiceRecoveryPresenter group handling
        // ------------------------------------------------------------------

        [Test]
        public void QC04_NotifyPolitely_OnGroup_ReleasesOnlyAffectedMemberChair()
        {
            ServiceRecoveryPresenter presenter = CreatePresenter();
            Table table = Track(new GameObject("QC_Table")).AddComponent<Table>();
            FurnitureSO tableSO = CreateFurnitureSO("table_group", 2, 2, FurnitureCategory.Mesa, 4);
            table.Setup(tableSO, Vector2Int.zero, 0);

            Chair chairA = CreateChairDetached("QC_ChairA");
            Chair chairB = CreateChairDetached("QC_ChairB");
            Assert.IsTrue(table.RegisterChair(chairA));
            Assert.IsTrue(table.RegisterChair(chairB));

            CustomerController affected = CreateCustomer("QC_Affected");
            CustomerController other = CreateCustomer("QC_Other");

            var partyGo = Track(new GameObject("QC_Party"));
            CustomerPartyController party = partyGo.AddComponent<CustomerPartyController>();
            party.members = new List<CustomerController> { affected, other };

            table.currentParty = party;
            table.tableState = TableState.WaitingFood;
            table.isReserved = true;

            affected.isPartyMember = true;
            affected.partyController = party;
            affected.assignedTable = table;
            affected.assignedChair = chairA;
            chairA.SetOccupied(true);

            other.isPartyMember = true;
            other.partyController = party;
            other.assignedTable = table;
            other.assignedChair = chairB;
            chairB.SetOccupied(true);

            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_qc04";
            recipe.recipeName = "Receta QC04";
            table.RegisterDinerOrder(affected, recipe);
            table.RegisterDinerOrder(other, recipe);

            presenter.ShowRecoveryOptions(affected, recipe, "ing_test", new List<ServiceRecoveryPresenter.RecoveryOption>
            {
                new ServiceRecoveryPresenter.RecoveryOption
                {
                    id = "notify_politely",
                    title = "Avisar cortésmente",
                    description = "test",
                    actionType = ServiceRecoveryPresenter.RecoveryActionType.NotifyPolitely,
                    isAvailable = true
                }
            });

            presenter.OnOptionSelected(0);

            Assert.IsFalse(chairA.isOccupied, "La silla del cliente afectado debe liberarse.");
            Assert.IsTrue(chairB.isOccupied, "La silla del otro miembro del grupo NO debe liberarse.");
            Assert.AreSame(table, other.assignedTable, "El otro miembro debe conservar su mesa.");
            Assert.AreSame(chairB, other.assignedChair, "El otro miembro debe conservar su silla.");
            Assert.AreSame(party, table.currentParty, "La reserva de grupo debe seguir activa mientras queden miembros.");
            Assert.IsNull(affected.assignedTable, "El cliente afectado debe quedar sin mesa.");
        }

        [Test]
        public void QC04_PostponeWithoutPenalty_ReleasesReservationWhenCustomerLeaves()
        {
            ServiceRecoveryPresenter presenter = CreatePresenter();
            Table table = Track(new GameObject("QC_Table2")).AddComponent<Table>();
            FurnitureSO tableSO = CreateFurnitureSO("table_single", 1, 1, FurnitureCategory.Mesa, 2);
            table.Setup(tableSO, Vector2Int.zero, 0);

            CustomerController customer = CreateCustomer("QC_Postpone");
            customer.assignedTable = table;
            customer.currentState = CustomerState.WaitingForFood;
            customer.currentPatience = 5f;
            customer.maxPatience = 20f;
            table.currentCustomer = customer;
            table.isReserved = false;
            table.tableState = TableState.WaitingFood;

            RecipeSO recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_qc04_postpone";
            recipe.recipeName = "Receta Posponer";

            presenter.ShowRecoveryOptions(customer, recipe, "ing_test", new List<ServiceRecoveryPresenter.RecoveryOption>
            {
                new ServiceRecoveryPresenter.RecoveryOption
                {
                    id = "postpone_order",
                    title = "Posponer",
                    description = "test",
                    actionType = ServiceRecoveryPresenter.RecoveryActionType.PostponeWithoutPenalty,
                    isAvailable = true
                }
            });

            presenter.OnOptionSelected(0);

            Assert.AreEqual(TableState.Reserved, table.tableState, "Postponer debe reservar la mesa de inmediato.");
            Assert.IsTrue(table.isReserved, "Postponer debe marcar la mesa como reservada.");

            // Simular salida/expiración: el cliente se va y la corutina de liberación debe actuar.
            customer.currentState = CustomerState.Leaving;

            // En EditMode las corutinas no avanzan solas; invocar el IEnumerator manualmente.
            var routine = InvokePrivateIEnumerator(presenter, "ReleaseReservationWhenCustomerLeavesOrExpires", customer, table);
            Assert.IsNotNull(routine, "Debe existir la rutina de liberación diferida.");
            routine.MoveNext(); // evalúa condición de salida (cliente Leaving) y libera

            Assert.AreEqual(TableState.Available, table.tableState, "La mesa no debe quedar Reserved huérfana al irse el cliente.");
            Assert.IsFalse(table.isReserved, "La reserva debe liberarse al irse el cliente.");
            Assert.IsNull(customer.assignedTable, "La referencia de mesa del cliente debe limpiarse en la liberación.");
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private Table CreateTable(FurnitureSO so, Vector2Int pos)
        {
            var go = Track(new GameObject($"Table_{pos.x}_{pos.y}"));
            var table = go.AddComponent<Table>();
            table.Setup(so, pos, 0);
            return table;
        }

        private Chair CreateChair(FurnitureSO so, Vector2Int pos)
        {
            var go = Track(new GameObject($"Chair_{pos.x}_{pos.y}"));
            var chair = go.AddComponent<Chair>();
            chair.Setup(so, pos, 0);
            return chair;
        }

        private Chair CreateChairDetached(string name)
        {
            var go = Track(new GameObject(name));
            return go.AddComponent<Chair>();
        }

        private CustomerController CreateCustomer(string name)
        {
            var go = Track(new GameObject(name));
            var customer = go.AddComponent<CustomerController>();
            customer.OnSpawnFromPool();
            return customer;
        }

        private ServiceRecoveryPresenter CreatePresenter()
        {
            // ShowRecoveryOptions admite opciones sin plantilla visual en EditMode.
            var go = Track(new GameObject("QC_ServiceRecoveryPresenter", typeof(RectTransform)));
            return go.AddComponent<ServiceRecoveryPresenter>();
        }

        private FurnitureSO CreateFurnitureSO(string id, int w, int h, FurnitureCategory category, int maxDiners)
        {
            var so = ScriptableObject.CreateInstance<FurnitureSO>();
            so.furnitureID = id;
            so.furnitureName = id;
            so.sizeX = w;
            so.sizeY = h;
            so.category = category;
            so.cost = 0;
            so.sellPrice = 0;
            so.maxDinersCapacity = maxDiners;
            so.shopIcon = CreateTestSprite(16, 16);
            so.spriteFront = so.shopIcon;
            so.spriteBack = so.shopIcon;
            so.spriteSideRight = so.shopIcon;
            return Track(so);
        }

        private Sprite CreateTestSprite(int widthPx, int heightPx, float ppu = 16f)
        {
            var tex = new Texture2D(widthPx, heightPx, TextureFormat.RGBA32, false);
            tex.hideFlags = HideFlags.DontSave;
            tex.Apply();
            Track(tex);
            var sprite = Sprite.Create(tex, new Rect(0, 0, widthPx, heightPx), new Vector2(0.5f, 0.5f), ppu);
            return Track(sprite);
        }

        private T Track<T>(T obj) where T : Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        private static void InvokeLifecycle(MonoBehaviour mb, string method)
        {
            var m = mb.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (m != null) m.Invoke(mb, null);
        }

        private static System.Collections.IEnumerator InvokePrivateIEnumerator(object target, string methodName, params object[] args)
        {
            var method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"Método privado '{methodName}' no encontrado en {target.GetType().Name}");
            return method.Invoke(target, args) as System.Collections.IEnumerator;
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
            Assert.IsNotNull(prop, $"{type.Name}.{propertyName} not found");
            prop.SetValue(null, value);
        }
    }
}
#endif
