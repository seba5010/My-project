#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    [TestFixture]
    [Category("VDC_QA_MUEBLES_GUARDADO")]
    public sealed class MueblesGuardadoEditModeTests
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

            public override void RequestSaveSoon(string motivo)
            {
                isSaveDirty = true;
            }
        }

        private readonly List<Object> createdObjects = new List<Object>();
        private SaveManager previousSaveInstance;
        private GridManager previousGridInstance;
        private BuildManager previousBuildInstance;
        private EconomyManager previousEconomyInstance;
        private CustomerManager previousCustomerManager;
        private List<string> previousTestPending;

        private GridManager grid;
        private BuildManager build;
        private EconomyManager economy;
        private MockSaveManager mockSaveManager;

        private FurnitureSO tableWoodSO;
        private FurnitureSO chairWoodSO;
        private FurnitureSO worktopSO;
        private FurnitureSO cafeteraSO;
        private FurnitureSO microondasSO;
        private FurnitureSO molinoSO;

        [SetUp]
        public void SetUp()
        {
            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousGridInstance = GetStaticField<GridManager>(typeof(GridManager), "<Instance>k__BackingField");
            previousBuildInstance = GetStaticField<BuildManager>(typeof(BuildManager), "<Instance>k__BackingField");
            previousEconomyInstance = GetStaticField<EconomyManager>(typeof(EconomyManager), "_instance");
            previousCustomerManager = GetStaticField<CustomerManager>(typeof(CustomerManager), "<Instance>k__BackingField");

            var pendingField = typeof(BuildManager).GetField("testPendingFurniture", BindingFlags.Static | BindingFlags.NonPublic);
            if (pendingField != null && pendingField.GetValue(null) is List<string> pendingList)
            {
                previousTestPending = new List<string>(pendingList);
                pendingList.Clear();
            }

            SetStaticField(typeof(SaveManager), "_instance", null);
            SetStaticField(typeof(GridManager), "<Instance>k__BackingField", null);
            SetStaticField(typeof(BuildManager), "<Instance>k__BackingField", null);
            SetStaticField(typeof(EconomyManager), "_instance", null);
            SetStaticField(typeof(CustomerManager), "<Instance>k__BackingField", null);
            KitchenRunContinuity.Clear();

            GameObject saveGo = Track(new GameObject("QA_MG_MockSaveManager"));
            mockSaveManager = saveGo.AddComponent<MockSaveManager>();
            mockSaveManager.CurrentSave = new SaveData
            {
                coins = 200000,
                hasStartedGame = true,
                hasSavedFurnitureLayout = true,
                starterLayoutInitialized = true
            };
            SetStaticField(typeof(SaveManager), "_instance", mockSaveManager);

            GameObject gridGo = Track(new GameObject("QA_MG_GridManager"));
            grid = gridGo.AddComponent<GridManager>();
            grid.gridWidth = 32;
            grid.gridHeight = 24;
            grid.cellSize = 1f;
            grid.gridOrigin = new Vector2(-16f, -12f);
            InvokeLifecycle(grid, "Awake");

            GameObject economyGo = Track(new GameObject("QA_MG_EconomyManager"));
            economy = economyGo.AddComponent<EconomyManager>();
            InvokeLifecycle(economy, "Awake");
            FieldInfo coinsField = typeof(EconomyManager).GetField("coins", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(coinsField, "EconomyManager.coins field not found");
            coinsField.SetValue(economy, 200000);

            GameObject buildGo = Track(new GameObject("QA_MG_BuildManager"));
            build = buildGo.AddComponent<BuildManager>();
            InvokeLifecycle(build, "Awake");
            build.InitializeFurnitureLayout();

            tableWoodSO = Resources.Load<FurnitureSO>("Furniture/table_wood");
            chairWoodSO = Resources.Load<FurnitureSO>("Furniture/chair_wood");
            worktopSO = Resources.Load<FurnitureSO>("Furniture/kitchen_worktop");
            cafeteraSO = Resources.Load<FurnitureSO>("Furniture/station_cafetera");
            microondasSO = Resources.Load<FurnitureSO>("Furniture/station_microondas");
            molinoSO = Resources.Load<FurnitureSO>("Furniture/station_molino");

            Assert.IsNotNull(tableWoodSO, "Furniture/table_wood debe existir en Resources.");
            Assert.IsNotNull(chairWoodSO, "Furniture/chair_wood debe existir en Resources.");
            Assert.IsNotNull(worktopSO, "Furniture/kitchen_worktop debe existir en Resources.");
            Assert.IsNotNull(cafeteraSO, "Furniture/station_cafetera debe existir en Resources.");
            Assert.IsNotNull(microondasSO, "Furniture/station_microondas debe existir en Resources.");
            Assert.IsNotNull(molinoSO, "Furniture/station_molino debe existir en Resources.");
        }

        [TearDown]
        public void TearDown()
        {
            try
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
            }
            finally
            {
                KitchenRunContinuity.Clear();
                var pendingField = typeof(BuildManager).GetField("testPendingFurniture", BindingFlags.Static | BindingFlags.NonPublic);
                if (pendingField != null && pendingField.GetValue(null) is List<string> pendingList)
                {
                    pendingList.Clear();
                    if (previousTestPending != null) pendingList.AddRange(previousTestPending);
                }

                SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
                SetStaticField(typeof(GridManager), "<Instance>k__BackingField", previousGridInstance);
                SetStaticField(typeof(BuildManager), "<Instance>k__BackingField", previousBuildInstance);
                SetStaticField(typeof(EconomyManager), "_instance", previousEconomyInstance);
                SetStaticField(typeof(CustomerManager), "<Instance>k__BackingField", previousCustomerManager);
            }
        }

        [Test]
        public void PlaceMoveRotate90_180_270_RoundTripPreservesGridAndVisualFlipXWithoutTransformRotation()
        {
            Vector2Int origin = new Vector2Int(10, 10);
            Vector2Int movedPos = new Vector2Int(13, 10);

            Assert.IsTrue(PlaceAt(tableWoodSO, origin), "Debe poder colocarse table_wood en el comedor.");
            GridObject table = grid.GetCell(origin.x, origin.y).occupyingObject;
            Assert.IsNotNull(table, "La celda origen debe registrar la mesa.");
            string originalId = table.instanceID;

            int[] expectedRotations = { 90, 180, 270 };
            bool[] expectedFlipX = { false, false, true };

            for (int i = 0; i < expectedRotations.Length; i++)
            {
                int targetRot = expectedRotations[i];
                bool shouldFlipX = expectedFlipX[i];

                build.StartMovingObject(table);
                build.RotateSelection();
                Assert.AreEqual(targetRot, build.currentRotation, $"RotateSelection debe avanzar a {targetRot}°.");

                build.UpdateHoverPosition(grid.GridToWorld(movedPos));
                Assert.IsTrue(build.TryPlaceObject(), $"Debe poder mover y confirmar con rotación {targetRot}°.");

                SaveData save = mockSaveManager.CurrentSave;
                build.PopulateSaveData(save);
                Assert.AreEqual(1, save.placedFurniture.Count, "Solo debe haber un mueble guardado.");
                Assert.AreEqual(movedPos.x, save.placedFurniture[0].gridX);
                Assert.AreEqual(movedPos.y, save.placedFurniture[0].gridY);
                Assert.AreEqual(targetRot, save.placedFurniture[0].rotationDegrees);

                build.RestoreFromSave(save);

                Assert.AreEqual(1, build.activeFurniture.Count, "Al recargar debe existir exactamente un mueble.");
                table = build.activeFurniture[0];
                Assert.IsNotNull(table);
                Assert.AreEqual(originalId, table.instanceID, "Debe conservar instanceID.");
                Assert.AreEqual(movedPos, table.gridPosition, $"Posición tras recargar en {targetRot}°.");
                Assert.AreEqual(targetRot, table.rotationDegrees, $"Rotación lógica tras recargar en {targetRot}°.");
                Assert.AreEqual(Quaternion.identity, table.transform.rotation, "Nunca debe rotar el Transform en Z (4.7).");

                SpriteRenderer sr = table.GetComponentInChildren<SpriteRenderer>();
                Assert.IsNotNull(sr, "Debe tener SpriteRenderer.");
                Assert.AreEqual(shouldFlipX, sr.flipX, $"flipX esperado para {targetRot}°.");
                Assert.AreSame(table, grid.GetCell(movedPos.x, movedPos.y).occupyingObject, "La grilla debe apuntar al objeto recargado.");
            }
        }

        [Test]
        public void SellFurniture_ReflectsInSaveAndDoesNotReappearOnReload()
        {
            Vector2Int origin = new Vector2Int(10, 10);
            Assert.IsTrue(PlaceAt(tableWoodSO, origin));
            GridObject table = grid.GetCell(origin.x, origin.y).occupyingObject;
            Assert.IsNotNull(table);

            SaveData save = mockSaveManager.CurrentSave;
            build.PopulateSaveData(save);
            Assert.AreEqual(1, save.placedFurniture.Count);

            Assert.IsTrue(build.SellObject(table), "Vender la mesa libre debe tener éxito.");
            build.PopulateSaveData(save);
            Assert.AreEqual(0, save.placedFurniture.Count, "Tras vender, placedFurniture debe quedar vacío.");

            build.RestoreFromSave(save);
            Assert.AreEqual(0, build.activeFurniture.Count, "Al recargar, el mueble vendido no debe reaparecer.");
            Assert.IsNull(grid.GetCell(origin.x, origin.y).occupyingObject, "La celda debe quedar libre tras recargar.");
        }

        [Test]
        public void MountedCounterAppliances_CafeteraMicroondasMolino_SaveAndReloadOnSameWorktopWithoutFloorOrDuplicates()
        {
            Vector2Int worktop1Pos = new Vector2Int(10, 5);
            Vector2Int worktop2Pos = new Vector2Int(14, 5);

            Assert.IsTrue(PlaceAt(worktopSO, worktop1Pos), "Debe colocarse mesón 1.");
            Assert.IsTrue(PlaceAt(worktopSO, worktop2Pos), "Debe colocarse mesón 2.");

            KitchenWorkSurface worktop1 = grid.GetCell(worktop1Pos.x, worktop1Pos.y).occupyingObject as KitchenWorkSurface;
            KitchenWorkSurface worktop2 = grid.GetCell(worktop2Pos.x, worktop2Pos.y).occupyingObject as KitchenWorkSurface;
            Assert.IsNotNull(worktop1);
            Assert.IsNotNull(worktop2);

            mockSaveManager.CurrentSave.pendingFurnitureToPlace.Add(microondasSO.furnitureID);

            Assert.IsTrue(PlaceAt(cafeteraSO, worktop1Pos), "Cafetera debe montarse en mesón 1.");
            Assert.IsTrue(PlaceAt(molinoSO, worktop1Pos), "Molino debe montarse en mesón 1.");
            Assert.IsTrue(PlaceAt(microondasSO, worktop2Pos), "Microondas debe montarse en mesón 2.");

            GridObject cafetera = build.activeFurniture.Find(o => o != null && o.furnitureData != null && o.furnitureData.furnitureID == cafeteraSO.furnitureID);
            GridObject molino = build.activeFurniture.Find(o => o != null && o.furnitureData != null && o.furnitureData.furnitureID == molinoSO.furnitureID);
            GridObject microondas = build.activeFurniture.Find(o => o != null && o.furnitureData != null && o.furnitureData.furnitureID == microondasSO.furnitureID);
            Assert.IsNotNull(cafetera);
            Assert.IsNotNull(molino);
            Assert.IsNotNull(microondas);

            string cafeteraHostId = cafetera.SurfaceHost.instanceID;
            int cafeteraSlot = cafetera.SurfaceSlot;
            string molinoHostId = molino.SurfaceHost.instanceID;
            int molinoSlot = molino.SurfaceSlot;
            string microHostId = microondas.SurfaceHost.instanceID;
            int microSlot = microondas.SurfaceSlot;

            SaveData save = mockSaveManager.CurrentSave;
            build.PopulateSaveData(save);
            Assert.AreEqual(5, save.placedFurniture.Count, "Deben guardarse exactamente 2 mesones y 3 aparatos sin duplicados.");

            build.RestoreFromSave(save);

            Assert.AreEqual(5, build.activeFurniture.Count, "Al recargar deben existir exactamente 5 muebles sin duplicados.");

            KitchenWorkSurface reloadedW1 = grid.GetCell(worktop1Pos.x, worktop1Pos.y).occupyingObject as KitchenWorkSurface;
            KitchenWorkSurface reloadedW2 = grid.GetCell(worktop2Pos.x, worktop2Pos.y).occupyingObject as KitchenWorkSurface;
            Assert.IsNotNull(reloadedW1, "Mesón 1 debe ocupar su celda en el suelo.");
            Assert.IsNotNull(reloadedW2, "Mesón 2 debe ocupar su celda en el suelo.");

            GridObject reloadedCafetera = build.activeFurniture.Find(o => o != null && o.furnitureData != null && o.furnitureData.furnitureID == cafeteraSO.furnitureID);
            GridObject reloadedMolino = build.activeFurniture.Find(o => o != null && o.furnitureData != null && o.furnitureData.furnitureID == molinoSO.furnitureID);
            GridObject reloadedMicro = build.activeFurniture.Find(o => o != null && o.furnitureData != null && o.furnitureData.furnitureID == microondasSO.furnitureID);

            Assert.IsNotNull(reloadedCafetera);
            Assert.IsNotNull(reloadedMolino);
            Assert.IsNotNull(reloadedMicro);

            Assert.AreSame(reloadedW1, reloadedCafetera.SurfaceHost, "Cafetera debe recargar montada en mesón 1.");
            Assert.AreEqual(cafeteraHostId, reloadedCafetera.SurfaceHost.instanceID);
            Assert.AreEqual(cafeteraSlot, reloadedCafetera.SurfaceSlot);
            Assert.IsFalse(reloadedCafetera.AwaitingSurface);

            Assert.AreSame(reloadedW1, reloadedMolino.SurfaceHost, "Molino debe recargar montado en mesón 1.");
            Assert.AreEqual(molinoHostId, reloadedMolino.SurfaceHost.instanceID);
            Assert.AreEqual(molinoSlot, reloadedMolino.SurfaceSlot);
            Assert.IsFalse(reloadedMolino.AwaitingSurface);

            Assert.AreSame(reloadedW2, reloadedMicro.SurfaceHost, "Microondas debe recargar montado en mesón 2.");
            Assert.AreEqual(microHostId, reloadedMicro.SurfaceHost.instanceID);
            Assert.AreEqual(microSlot, reloadedMicro.SurfaceSlot);
            Assert.IsFalse(reloadedMicro.AwaitingSurface);
        }

        [Test]
        public void SellWorktopWithMountedAppliance_RemainsBlockedAndLeavesNoPhantomCells()
        {
            Vector2Int pos = new Vector2Int(10, 5);
            Assert.IsTrue(PlaceAt(worktopSO, pos));
            KitchenWorkSurface worktop = grid.GetCell(pos.x, pos.y).occupyingObject as KitchenWorkSurface;
            Assert.IsNotNull(worktop);

            Assert.IsTrue(PlaceAt(cafeteraSO, pos));
            GridObject cafetera = build.activeFurniture.Find(o => o != null && o.furnitureData != null && o.furnitureData.furnitureID == cafeteraSO.furnitureID);
            Assert.IsNotNull(cafetera);
            Assert.AreSame(worktop, cafetera.SurfaceHost);

            bool soldBlocked = build.SellObject(worktop);
            Assert.IsFalse(soldBlocked, "Vender un mesón con un aparato montado debe seguir bloqueado.");
            bool removalPending = (bool)typeof(GridObject).GetProperty("RemovalPending", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(worktop);
            Assert.IsFalse(removalPending, "No debe quedar marcado como RemovalPending.");
            Assert.IsTrue(build.activeFurniture.Contains(worktop), "El mesón debe permanecer en activeFurniture.");
            Assert.AreSame(worktop, grid.GetCell(pos.x, pos.y).occupyingObject, "Celda 0 del mesón debe seguir ocupada.");
            Assert.AreSame(worktop, grid.GetCell(pos.x + 1, pos.y).occupyingObject, "Celda 1 del mesón debe seguir ocupada.");
            Assert.AreSame(worktop, cafetera.SurfaceHost, "El aparato debe seguir montado.");

            Assert.IsTrue(build.SellObject(cafetera), "Retirar/vender el aparato primero debe permitirse.");
            Assert.IsTrue(build.SellObject(worktop), "Luego de retirar el aparato, vender el mesón debe permitirse.");
            Assert.IsNull(grid.GetCell(pos.x, pos.y).occupyingObject, "No debe quedar celda fantasma en x.");
            Assert.IsNull(grid.GetCell(pos.x + 1, pos.y).occupyingObject, "No debe quedar celda fantasma en x+1.");
            Assert.IsTrue(grid.GetCell(pos.x, pos.y).isWalkable, "La celda debe volver a ser transitable.");
            Assert.IsTrue(grid.GetCell(pos.x + 1, pos.y).isWalkable, "La celda adyacente debe volver a ser transitable.");
        }

        [Test]
        public void ReloadedTableAndChairs_RelinkAccordingTo46AndPreserveCapacity()
        {
            Vector2Int tablePos = new Vector2Int(10, 10);
            Vector2Int[] chairPositions =
            {
                new Vector2Int(9, 10),
                new Vector2Int(12, 10),
                new Vector2Int(10, 9),
                new Vector2Int(10, 12)
            };

            Assert.IsTrue(PlaceAt(tableWoodSO, tablePos));
            for (int i = 0; i < chairPositions.Length; i++)
            {
                Assert.IsTrue(PlaceAt(chairWoodSO, chairPositions[i]), $"Debe colocarse silla {i} en {chairPositions[i]}.");
            }

            Table tableBefore = grid.GetCell(tablePos.x, tablePos.y).occupyingObject as Table;
            Assert.IsNotNull(tableBefore);
            int expectedCapacity = tableBefore.Capacity;
            Assert.AreEqual(4, expectedCapacity, "Mesa 2x2 debe tener capacidad para 4 comensales según 4.6.");
            Assert.AreEqual(4, tableBefore.chairs.Count, "Las 4 sillas deben vincularse antes de guardar.");

            SaveData save = mockSaveManager.CurrentSave;
            build.PopulateSaveData(save);
            build.RestoreFromSave(save);

            Table tableAfter = grid.GetCell(tablePos.x, tablePos.y).occupyingObject as Table;
            Assert.IsNotNull(tableAfter, "La mesa debe existir tras recargar.");
            Assert.AreEqual(expectedCapacity, tableAfter.Capacity, "La capacidad debe mantenerse igual tras recargar.");
            Assert.AreEqual(4, tableAfter.chairs.Count, "Las 4 sillas deben volver a vincularse tras recargar.");

            for (int i = 0; i < chairPositions.Length; i++)
            {
                Chair chair = grid.GetCell(chairPositions[i].x, chairPositions[i].y).occupyingObject as Chair;
                Assert.IsNotNull(chair, $"Silla {i} debe existir tras recargar.");
                Assert.AreSame(tableAfter, chair.attachedTable, $"Silla {i} debe quedar vinculada a la mesa recargada.");
                Assert.AreEqual(Quaternion.identity, chair.transform.rotation, "Silla no debe rotar Transform en Z.");
            }
        }

        [Test]
        public void SellRefund_MatchesFormulaAndDoesNotChangeAfterReload()
        {
            Vector2Int pos1 = new Vector2Int(10, 10);
            Vector2Int pos2 = new Vector2Int(14, 10);

            Assert.IsTrue(PlaceAt(tableWoodSO, pos1));
            Assert.IsTrue(PlaceAt(tableWoodSO, pos2));

            int expectedRefund = Mathf.Clamp(tableWoodSO.sellPrice, 0, tableWoodSO.cost);

            GridObject table1 = grid.GetCell(pos1.x, pos1.y).occupyingObject;
            Assert.IsNotNull(table1);

            int coinsBeforeFirstSell = economy.Coins;
            Assert.IsTrue(build.SellObject(table1));
            int refundBeforeReload = economy.Coins - coinsBeforeFirstSell;
            Assert.AreEqual(expectedRefund, refundBeforeReload, "El reembolso antes de recargar debe coincidir con la fórmula.");

            SaveData save = mockSaveManager.CurrentSave;
            build.PopulateSaveData(save);
            build.RestoreFromSave(save);

            GridObject table2 = grid.GetCell(pos2.x, pos2.y).occupyingObject;
            Assert.IsNotNull(table2);

            int coinsBeforeSecondSell = economy.Coins;
            Assert.IsTrue(build.SellObject(table2));
            int refundAfterReload = economy.Coins - coinsBeforeSecondSell;
            Assert.AreEqual(expectedRefund, refundAfterReload, "El reembolso tras recargar debe ser exactamente igual.");
        }

        [Test]
        public void MesaDeCaja_QuedaEnElComedor_ConLaCajaEncima_YNoSeVende()
        {
            GridObject desk = build.EnsureCashDesk();
            Assert.IsNotNull(desk, "El comedor vacío debe recibir el mesón de la caja.");
            Assert.AreEqual(DiningLayoutPlan.CashDeskCell, desk.gridPosition);
            Assert.AreSame(desk, build.EnsureCashDesk(), "No debe crearse un segundo mesón.");
            Assert.AreEqual(1, build.activeFurniture.FindAll(BuildManager.IsCashDesk).Count);

            Transform register = desk.transform.Find("Caja_Registradora_Restaurante");
            Assert.IsNotNull(register, "La caja debe estar sobre su mesón.");
            Assert.Greater(register.GetComponent<SpriteRenderer>().sortingOrder, desk.GetComponent<SpriteRenderer>().sortingOrder);

            Assert.IsFalse(BuildManager.CanPurchaseFurniture(BuildManager.CashDeskID, true), "Viene incluido: no se compra.");
            Assert.IsFalse(build.SellObject(desk), "Sin caja no hay cobro.");
            Assert.IsFalse(build.StoreObject(desk));

            SaveData save = mockSaveManager.CurrentSave;
            build.PopulateSaveData(save);
            build.RestoreFromSave(save);
            build.EnsureCashDesk();
            Assert.AreEqual(1, build.activeFurniture.FindAll(BuildManager.IsCashDesk).Count, "Recargar no debe duplicarlo.");
            GridObject restored = build.activeFurniture.Find(BuildManager.IsCashDesk);
            Assert.IsNotNull(restored.transform.Find("Caja_Registradora_Restaurante"));
        }

        [Test]
        public void MesaDeCaja_SiSuLugarEstaOcupado_BuscaOtroSinTaparLaEntrada()
        {
            Assert.IsTrue(PlaceAt(tableWoodSO, DiningLayoutPlan.CashDeskCell));
            GridObject desk = build.EnsureCashDesk();
            Assert.IsNotNull(desk);
            Assert.AreNotEqual(DiningLayoutPlan.CashDeskCell, desk.gridPosition);
            Assert.IsTrue(DiningLayoutPlan.IsInsideDining(desk.gridPosition));
            Assert.IsFalse(DiningLayoutPlan.EntranceThreshold.Overlaps(new RectInt(desk.gridPosition, new Vector2Int(2, 1))));
        }

        [Test]
        public void AparatoDeMeson_SeDibujaDelanteDeSuMeson()
        {
            foreach (string id in new[] { "station_molino", "station_procesador", "station_microondas" })
            {
                var data = Resources.Load<FurnitureSO>("Furniture/" + id);
                var go = new GameObject(id);
                go.AddComponent<SpriteRenderer>().sortingOrder = 3; // como en la escena
                var item = go.AddComponent<GridObject>();
                item.Setup(data, KitchenLayoutPlan.PositionOf(id));
                build.activeFurniture.Add(item);
                Assert.IsTrue(build.EnsureCountertopSupport(item), id);
                int apparatus = item.transform.Find("KitchenVisual").GetComponent<SpriteRenderer>().sortingOrder;
                int counter = item.SurfaceHost.transform.Find("KitchenVisual").GetComponent<SpriteRenderer>().sortingOrder;
                Assert.Greater(apparatus, counter, id + " debe quedar sobre el mesón, no detrás.");
            }
        }

        [Test]
        public void Sillas_RespetanLasCapasDeLaMesa_YElComensalApoyaLaCadera()
        {
            Vector2Int origin = new Vector2Int(12, 10);
            Assert.IsTrue(PlaceAt(tableWoodSO, origin));
            Assert.IsTrue(PlaceAt(chairWoodSO, origin + new Vector2Int(0, 2)));
            Assert.IsTrue(PlaceAt(chairWoodSO, origin + new Vector2Int(0, -1)));
            int table = grid.GetCell(origin.x, origin.y).occupyingObject.GetComponent<SpriteRenderer>().sortingOrder;
            var north = (Chair)grid.GetCell(origin.x, origin.y + 2).occupyingObject;
            var south = (Chair)grid.GetCell(origin.x, origin.y - 1).occupyingObject;
            Assert.Less(north.GetComponent<SpriteRenderer>().sortingOrder, table - 1, "La silla norte va detrás del comensal.");
            Assert.Greater(south.GetComponent<SpriteRenderer>().sortingOrder, table + 4, "El respaldo sur va delante del comensal.");
            foreach (Chair chair in new[] { north, south })
                Assert.Less(chair.GetSitPosition().y, chair.transform.position.y, "Los pies no van sobre el asiento.");
        }

        [Test]
        public void MesonRepetidoEnLaMismaCasilla_SeCargaUnaSolaVez()
        {
            var entries = new List<PlacedFurnitureData>
            {
                new PlacedFurnitureData { furnitureID = "kitchen_worktop", gridX = 16, gridY = 5, instanceID = "a", surfaceSlot = -1 },
                new PlacedFurnitureData { furnitureID = "kitchen_worktop", gridX = 16, gridY = 5, instanceID = "b", surfaceSlot = -1 },
                new PlacedFurnitureData { furnitureID = "kitchen_worktop", gridX = 17, gridY = 1, instanceID = "c", surfaceSlot = -1 }
            };
            Assert.AreEqual(2, BuildManager.SanitizeFurnitureSnapshot(entries).Count);
        }

        private bool PlaceAt(FurnitureSO furniture, Vector2Int origin)
        {
            build.SelectFurnitureToBuild(furniture);
            build.UpdateHoverPosition(grid.GridToWorld(origin));
            return build.TryPlaceObject();
        }

        private T Track<T>(T obj) where T : Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        private static void InvokeLifecycle(MonoBehaviour mb, string method)
        {
            MethodInfo m = mb.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(m, $"{mb.GetType().Name}.{method} method not found");
            m.Invoke(mb, null);
        }

        private static T GetStaticField<T>(System.Type type, string fieldName) where T : class
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} field not found");
            return field.GetValue(null) as T;
        }

        private static void SetStaticField(System.Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"{type.Name}.{fieldName} field not found");
            field.SetValue(null, value);
        }
    }
}
#endif
