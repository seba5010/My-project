#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using VillaDelChef.Cooking;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Restaurant;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Tests.Editor
{
    /// <summary>
    /// VDC-L4-12 / COCINA_CONTINUA: continuidad de la línea de mesones de cocina,
    /// escala modular unificada y apoyo de aparatos de encimera sobre una superficie.
    /// </summary>
    [TestFixture]
    [Category("VDC_COCINA_CONTINUA")]
    public class KitchenContinuityEditModeTests
    {
        private readonly List<UnityEngine.Object> _createdObjects = new List<UnityEngine.Object>();

        [TestCase(90, "este")]
        [TestCase(270, "oeste")]
        public void Lateral_RotacionHuellaUnionYFusion(int rotation, string direction)
        {
            GridObject Module(string id, int y)
            {
                var go = Track(new GameObject(id, typeof(SpriteRenderer)));
                var obj = go.AddComponent<GridObject>();
                obj.gridPosition = new Vector2Int(10, y);
                obj.furnitureData = Resources.Load<FurnitureSO>("Furniture/" + id);
                obj.ApplyRotationVisuals(rotation);
                Assert.AreEqual(Quaternion.identity, go.transform.rotation);
                return obj;
            }
            string Art(GridObject o) => o.transform.Find("KitchenVisual").GetComponent<SpriteRenderer>().sprite.name;
            var a = Module("kitchen_worktop", 1);
            var b = Module("kitchen_worktop", 3);
            var c = Module("kitchen_worktop", 5);
            Assert.AreEqual(1, a.CurrentSizeX);
            Assert.AreEqual(2, a.CurrentSizeY);
            Assert.AreSame(rotation == 90 ? a.furnitureData.spriteSideRight : a.furnitureData.spriteSideLeft,
                a.GetComponent<SpriteRenderer>().sprite);
            Assert.IsFalse(a.GetComponent<SpriteRenderer>().flipX);
            KitchenRunContinuity.InstallForModules(new[] { b, a, c });
            StringAssert.EndsWith(direction + "_arriba", Art(c));
            StringAssert.EndsWith(direction + "_medio", Art(b));
            StringAssert.EndsWith(direction + "_abajo", Art(a));
            KitchenRunContinuity.InstallForModules(new[] { a, c });
            Assert.AreEqual(a.GetComponent<SpriteRenderer>().sprite.name, Art(a));
            var f = Module("station_freidora", 7);
            var g = Module("station_freidora", 8);
            KitchenRunContinuity.InstallForModules(new[] { f, g });
            StringAssert.EndsWith(direction + "_par_arriba", Art(g));
            StringAssert.EndsWith(direction + "_par_abajo", Art(f));
            var bin = Module("kitchen_waste_bin", 10);
            Assert.AreEqual(rotation == 270, bin.GetComponent<SpriteRenderer>().flipX);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
            }
            _createdObjects.Clear();
        }

        [TestCase("station_procesador", 11, 62)]
        [TestCase("station_molino", 21, 62)]
        [TestCase("station_microondas", 22, 54)]
        public void GeneratedCounterStation_RestsOnCounterSurface(string id, int x, int inkBottom)
        {
            var station = CreateRunStation(id, x);
            var sr = station.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(sr.sprite);
            Assert.IsNotNull(station.GetComponent<KitchenFurniturePresentation>());
            try
            {
                Assert.IsTrue(KitchenRunContinuity.InstallForModules(new[] { station }));
                Assert.IsTrue(KitchenRunContinuity.TryGetCounterSurface(station.transform.position, out float plane));
                Assert.IsTrue(KitchenRunContinuity.TryGetCounterTop(station.transform.position, out float steelTop));
                Assert.That(steelTop - plane, Is.EqualTo(KitchenRunContinuity.CounterSurfaceInset).Within(0.001f),
                    "La base debe quedar en el borde frontal de la cubierta, no contra la pared.");
                var visual = station.transform.Find("KitchenVisual");
                var sprite = visual.GetComponent<SpriteRenderer>().sprite;
                float localY = (sprite.rect.height - inkBottom - sprite.pivot.y) / sprite.pixelsPerUnit;
                Assert.AreEqual(plane, visual.TransformPoint(0, localY, 0).y, 0.001f);
                Assert.AreEqual(-7f + KitchenRunContinuity.SupportHeight - KitchenRunContinuity.CounterSurfaceInset, plane, 0.001f);
                Assert.LessOrEqual(visual.GetComponent<SpriteRenderer>().bounds.size.x, 1f);
                bool supported = false;
                var root = GameObject.Find("KitchenRunVisual_North");
                foreach (var chunk in root.GetComponentsInChildren<SpriteRenderer>())
                {
                    Vector3 point = chunk.transform.InverseTransformPoint(new Vector3(station.transform.position.x, plane));
                    Vector2 pixel = (Vector2)point * chunk.sprite.pixelsPerUnit + chunk.sprite.pivot;
                    if (pixel.x < 2 || pixel.x >= 47) continue;
                    Assert.AreEqual("kitchen_worktop_solo", chunk.sprite.name);
                    Assert.That(pixel.y, Is.EqualTo(30f).Within(0.001f));
                    supported = true;
                }
                Assert.IsTrue(supported, "No steel worktop beneath " + id);
                Assert.IsFalse(KitchenRunContinuity.HasCounterUnder(new Vector3(-2.5f, -6.5f)));
                for (int row = 2; row <= 4; row++)
                    Assert.IsFalse(KitchenRunContinuity.HasCounterUnder(new Vector3(x - 15.5f, row - 11.5f)));
            }
            finally { KitchenRunContinuity.Clear(); }
        }

        [Test]
        public void CounterSurface_IsHalfCellInFrontOfSteelTop()
        {
            var station = CreateRunStation("station_microondas", 22);
            try
            {
                Assert.IsTrue(KitchenRunContinuity.InstallForModules(new[] { station }));
                Assert.IsTrue(KitchenRunContinuity.TryGetCounterTop(station.transform.position, out float steelTop));
                Assert.IsTrue(KitchenRunContinuity.TryGetCounterSurface(station.transform.position, out float surface));
                Assert.That(steelTop - surface, Is.EqualTo(KitchenRunContinuity.CounterSurfaceInset).Within(0.001f));
            }
            finally { KitchenRunContinuity.Clear(); }
        }

        [TestCase(2f, 4f, 1f, 0.5f)]
        [TestCase(4f, 8f, 1f, 0.25f)]
        [TestCase(1f, 2f, 1f, 1f)]
        [TestCase(2f, 2f, 1f, 0.5f)]
        public void DoorScale_FitsOneCellWideAndDoorHeight(float width, float height, float cell, float expected)
        {
            float scale = KitchenModuleRules.ComputeDoorScale(new Bounds(Vector3.zero, new Vector3(width, height, 1f)), cell);
            Assert.That(scale, Is.EqualTo(expected).Within(0.0001f));
            Assert.That(width * scale, Is.LessThanOrEqualTo(cell + 0.0001f),
                "La puerta no puede invadir la casilla vecina.");
            Assert.That(height * scale, Is.LessThanOrEqualTo(cell * KitchenModuleRules.DoorHeightCells + 0.0001f),
                "La puerta no puede superar el alto normal de puerta.");
        }

        [Test]
        public void DishRack_SeatsOnDeclaredSocketPlane_OfItsBase()
        {
            GameObject host = Track(new GameObject("DishBase_Test"));
            host.transform.position = new Vector3(3.5f, -10.5f, 0f);
            SpriteRenderer hostSr = host.AddComponent<SpriteRenderer>();
            hostSr.sprite = CreateTestSprite(32, 32, 32f);
            hostSr.sortingOrder = 2;

            GameObject socket = new GameObject("Socket_escurridor");
            socket.transform.SetParent(host.transform, false);
            socket.transform.localPosition = new Vector3(0f, 0.28f, 0f);
            Track(socket);

            GameObject prop = Track(new GameObject("Prop_DishRack"));
            prop.transform.position = new Vector3(3.5f, -9.6f, 0f);
            SpriteRenderer propSr = prop.AddComponent<SpriteRenderer>();
            propSr.sprite = CreateTestSprite(16, 16, 16f);
            propSr.sortingOrder = 5;

            float seatY = VillaDelChef.EditorTools.RestaurantSceneSetupEditor.SeatCountertopProp(
                prop, host, "Socket_escurridor", 0.28f);

            Assert.That(seatY, Is.EqualTo(-10.5f + 0.28f).Within(0.001f),
                "El escurridor debe quedar a la altura declarada del socket de su mueble base.");
            Assert.That(prop.transform.position.y, Is.EqualTo(seatY).Within(0.001f));
            Assert.That(seatY, Is.LessThan(hostSr.bounds.max.y),
                "El escurridor debe quedar por debajo del borde superior del sprite del mueble (sin flotar).");
            Assert.That(seatY, Is.GreaterThan(hostSr.bounds.min.y),
                "El escurridor debe quedar dentro del rango vertical visible del mueble.");
            KitchenSurfaceAnchor anchor = prop.GetComponent<KitchenSurfaceAnchor>();
            Assert.IsNotNull(anchor);
            Assert.AreSame(host.transform, anchor.host);
            Assert.That(anchor.topMargin, Is.EqualTo(hostSr.bounds.max.y - seatY).Within(0.001f),
                "El margen debe compensar el padding transparente del sprite del mueble.");
            Assert.That(propSr.sortingOrder, Is.GreaterThan(hostSr.sortingOrder));
        }

        [Test]
        public void Run_IsBehindAllStationsAndDoesNotCaptureInteractions()
        {
            var mill = CreateRunStation("station_molino", 21);
            var microwave = CreateRunStation("station_microondas", 22);
            var lower = new GameObject("LowerRenderer", typeof(SpriteRenderer));
            lower.transform.SetParent(mill.transform, false);
            lower.GetComponent<SpriteRenderer>().sortingOrder = -3;
            try
            {
                Assert.IsTrue(KitchenRunContinuity.InstallForModules(new[] { microwave, mill }));
                var root = GameObject.Find("KitchenRunVisual_North");
                Assert.IsNotNull(root);
                Assert.IsEmpty(root.GetComponentsInChildren<Collider2D>(true));
                Assert.IsEmpty(root.GetComponentsInChildren<GridObject>(true));
                Assert.IsEmpty(root.GetComponentsInChildren<MonoBehaviour>(true));
                var chunks = root.GetComponentsInChildren<SpriteRenderer>();
                Assert.AreEqual(2, chunks.Length);
                foreach (var chunk in chunks)
                {
                    Assert.Less(chunk.sortingOrder, -3);
                    Assert.AreEqual(0, chunk.sortingLayerID);
                }
                var left = mill.transform.Find("KitchenVisual").GetComponent<SpriteRenderer>();
                var right = microwave.transform.Find("KitchenVisual").GetComponent<SpriteRenderer>();
                Assert.Less(left.bounds.max.x, right.bounds.min.x);
                Assert.IsTrue(mill.GetComponent<BoxCollider2D>().enabled);
            }
            finally { KitchenRunContinuity.Clear(); }
        }

        [TestCase(false, false, "solo")]
        [TestCase(false, true, "izq")]
        [TestCase(true, true, "med")]
        [TestCase(true, false, "der")]
        public void JoinSuffix_ReflectsOpenEnds(bool left, bool right, string suffix)
        {
            Assert.AreEqual(suffix, KitchenModuleJoin.Suffix(left, right));
        }

        [Test]
        public void MissingJoin_PreservesCurrentSprite()
        {
            var original = CreateTestSprite(32, 32);
            Assert.AreSame(original, KitchenModuleJoin.Resolve("stove_01", "missing", original));
            Assert.AreSame(original, KitchenModuleJoin.Resolve("station_refrigerador", "med", original));
        }

        [Test]
        public void Fronts_AlignByLipAcrossWidthsAndStopAtTallUnits()
        {
            var modules = new List<GridObject>();
            foreach (string id in new[] { "grill_01", "kitchen_worktop_compact", "station_horno_industrial",
                "kitchen_worktop", "station_mesaamasado" })
            {
                var go = Track(new GameObject(id));
                var obj = go.AddComponent<GridObject>();
                obj.furnitureData = Resources.Load<FurnitureSO>("Furniture/" + id);
                VillaDelChef.EditorTools.RestaurantSceneSetupEditor.ConfigureCanonicalGridObject(obj, KitchenLayoutPlan.PositionOf(id, id == "kitchen_worktop" ? 1 : (int?)null));
                modules.Add(obj);
            }
            try
            {
                KitchenRunContinuity.InstallForModules(modules.ToArray());
                var names = new[] { "grill_01_izq", "kitchen_worktop_med", "station_horno_industrial_med",
                    "kitchen_worktop_der", "station_mesaamasado_solo" };
                float previous = -4f;
                for (int i = 0; i < modules.Count; i++)
                {
                    var sr = modules[i].transform.Find("KitchenVisual").GetComponent<SpriteRenderer>();
                    Assert.AreEqual(names[i], sr.sprite.name);
                    if (i >= 4) continue;
                    Assert.AreEqual(previous, sr.bounds.min.x, 0.001f);
                    previous = sr.bounds.max.x;
                    float lip = sr.transform.TransformPoint(Vector3.up * ((28f - sr.sprite.pivot.y) / sr.sprite.pixelsPerUnit)).y;
                    Assert.AreEqual(-11f + KitchenModuleJoin.Lip, lip, 0.001f);
                }
                modules[3].gameObject.SetActive(false);
                KitchenRunContinuity.InstallForModules(modules.ToArray());
                Assert.AreEqual("station_horno_industrial_der", modules[2].transform.Find("KitchenVisual").GetComponent<SpriteRenderer>().sprite.name);
                modules[1].gameObject.SetActive(false);
                KitchenRunContinuity.InstallForModules(modules.ToArray());
                Assert.AreEqual("grill_01_solo", modules[0].transform.Find("KitchenVisual").GetComponent<SpriteRenderer>().sprite.name);
            }
            finally { KitchenRunContinuity.Clear(); }
        }

        [Test]
        public void PairedStoves_RetainTwoStations_AndSplitWhenMoved()
        {
            CookingStation MakeStove(int x)
            {
                var go = Track(new GameObject("stove_01", typeof(SpriteRenderer)));
                var stove = go.AddComponent<CookingStation>();
                stove.furnitureData = Resources.Load<FurnitureSO>("Furniture/stove_01");
                VillaDelChef.EditorTools.RestaurantSceneSetupEditor.ConfigureCanonicalGridObject(stove, new Vector2Int(x, 1));
                return stove;
            }
            var first = MakeStove(9);
            var second = MakeStove(11);
            var row = new GridObject[] { second, first };
            string Front(GridObject o) => o.transform.Find("KitchenVisual").GetComponent<SpriteRenderer>().sprite.name;
            try
            {
                KitchenRunContinuity.InstallForModules(row);
                Assert.AreEqual("stove_01_par_izq", Front(first));
                Assert.AreEqual("stove_01_par_der", Front(second));
                Assert.AreEqual(2, first.GetComponentsInChildren<CookingStation>().Length +
                    second.GetComponentsInChildren<CookingStation>().Length);
                var pot = first.transform.Find("KitchenVisual/Olla").GetComponent<SpriteRenderer>();
                var other = second.transform.Find("KitchenVisual/Olla").GetComponent<SpriteRenderer>();
                Assert.AreEqual("olla_00", pot.sprite.name);
                first.currentState = StationState.Cooking;
                KitchenRunContinuity.InstallForModules(row);
                Assert.AreNotEqual("olla_00", pot.sprite.name);
                Assert.AreEqual("olla_00", other.sprite.name);
                first.currentState = StationState.DishReady;
                KitchenRunContinuity.InstallForModules(row);
                Assert.AreEqual("olla_00", pot.sprite.name);
                second.gridPosition += Vector2Int.right;
                KitchenRunContinuity.InstallForModules(row);
                Assert.AreEqual("stove_01_solo", Front(first));
                Assert.AreEqual("stove_01_solo", Front(second));
                second.furnitureData = Resources.Load<FurnitureSO>("Furniture/grill_01");
                second.gridPosition = new Vector2Int(11, 1);
                KitchenRunContinuity.InstallForModules(row);
                Assert.AreEqual("stove_01_izq", Front(first));
                Assert.AreEqual("grill_01_der", Front(second));
            }
            finally { KitchenRunContinuity.Clear(); }
        }

        [TestCase("station_freidora")]
        [TestCase("grill_01")]
        [TestCase("station_horno_industrial")]
        [TestCase("station_fregadero")]
        [TestCase("station_procesador")]
        [TestCase("station_molino")]
        public void Motion_OnlyWhileWorking(string id)
        {
            var go = Track(new GameObject(id, typeof(SpriteRenderer)));
            GridObject station;
            if (id == "station_fregadero") station = go.AddComponent<VillaDelChef.Preservation.WashStation>();
            else if (id == "station_molino" || id == "station_procesador")
                station = go.AddComponent<VillaDelChef.Crafting.CraftingStation>();
            else station = go.AddComponent<CookingStation>();
            station.furnitureData = Resources.Load<FurnitureSO>("Furniture/" + id);
            var work = station is CookingStation ? null : ApplianceWorkstation.Ensure(station);
            VillaDelChef.EditorTools.RestaurantSceneSetupEditor.ConfigureCanonicalGridObject(station, new Vector2Int(9, 1));
            var presentation = go.GetComponent<KitchenFurniturePresentation>();
            var renderer = go.transform.Find("KitchenVisual").GetComponent<SpriteRenderer>();
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance;
            var tick = typeof(KitchenFurniturePresentation).GetMethod("UpdateMotion", flags);
            Sprite At(int f)
            {
                tick.Invoke(presentation, new object[] { (f + .5f) / 9f });
                return renderer.sprite;
            }
            void Active(bool active)
            {
                var state = active ? StationState.Cooking : StationState.Idle;
                if (station is CookingStation cook) cook.currentState = state;
                else if (station is VillaDelChef.Crafting.CraftingStation craft)
                    craft.currentState = active ? VillaDelChef.Crafting.CraftingState.Crafting : VillaDelChef.Crafting.CraftingState.Idle;
                else typeof(ApplianceWorkstation).GetField("state", flags).SetValue(work, state);
            }
            var rest = renderer.sprite;
            Assert.IsNotNull(rest);
            Assert.AreSame(rest, At(0));
            Assert.AreSame(rest, At(5));
            Active(true);
            Assert.AreEqual(8, Enumerable.Range(0,8).Select(At).Distinct().Count());
            Assert.AreSame(At(0), At(8));
            Active(false);
            Assert.AreSame(rest, At(9));
        }

        [Test]
        public void Pot_OnlyMovesDuringCookingOrBurning()
        {
            Assert.AreEqual(17, Resources.LoadAll<Sprite>("Furniture/Unidos/stove_01/olla").Length);
            Assert.AreEqual(0, KitchenFurniturePresentation.PotFrame(StationState.Idle, 0));
            Assert.AreEqual(0, KitchenFurniturePresentation.PotFrame(StationState.Idle, 2));
            for (int i = 0; i < 16; i++)
                Assert.AreEqual(1 + i % 8, KitchenFurniturePresentation.PotFrame(StationState.Cooking, (i + .5f) / 9));
            Assert.AreEqual(0, KitchenFurniturePresentation.PotFrame(StationState.DishReady, 3));
            Assert.AreEqual(9, KitchenFurniturePresentation.PotFrame(StationState.Burnt, 0));
            Assert.AreEqual(0, KitchenFurniturePresentation.PotFrame(StationState.Idle, 4));
        }

        private GridObject CreateRunStation(string id, int x)
        {
            var go = new GameObject(id, typeof(SpriteRenderer), typeof(BoxCollider2D));
            _createdObjects.Add(go);
            var station = go.AddComponent<GridObject>();
            station.furnitureData = Resources.Load<FurnitureSO>("Furniture/" + id);
            Assert.IsNotNull(station.furnitureData);
            station.gridPosition = new Vector2Int(x, 5);
            station.transform.position = new Vector3(x - 15.5f, -6.5f);
            VillaDelChef.EditorTools.RestaurantSceneSetupEditor.ConfigureCounterStation(station);
            return station;
        }

        private FurnitureSO CreateFurniture(string id, FurnitureCategory category)
        {
            FurnitureSO so = ScriptableObject.CreateInstance<FurnitureSO>();
            so.furnitureID = id;
            so.furnitureName = id;
            so.category = category;
            _createdObjects.Add(so);
            return so;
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

        // ------------------------------------------------------------------
        // Escala modular unificada
        // ------------------------------------------------------------------

        [Test]
        public void ComputeModuleSize_LowModule_SharesCounterHeight()
        {
            FurnitureSO sink = CreateFurniture("station_fregadero", FurnitureCategory.Cocina);
            Bounds square = new Bounds(Vector3.zero, Vector3.one);

            Vector2 size = KitchenModuleRules.ComputeModuleSize(sink, square, footprintWidthCells: 2, cell: 1f, mounted: false);

            Assert.That(size.y, Is.EqualTo(KitchenModuleRules.CounterTopHeight).Within(0.001f),
                "Todo mueble bajo debe compartir la misma altura de encimera.");
            Assert.That(size.x, Is.LessThanOrEqualTo(2f + 0.001f),
                "El ancho nunca debe exceder la huella en celdas del módulo.");
        }

        [Test]
        public void ComputeModuleSize_WideModule_NeverExceedsFootprintWidth()
        {
            FurnitureSO counter = CreateFurniture("counter_delivery", FurnitureCategory.MesaEntrega);
            Bounds wide = new Bounds(Vector3.zero, new Vector3(4f, 1f, 1f));

            Vector2 size = KitchenModuleRules.ComputeModuleSize(counter, wide, footprintWidthCells: 1, cell: 1f, mounted: false);

            Assert.That(size.x, Is.LessThanOrEqualTo(1f + 0.001f),
                "Un sprite muy ancho no debe invadir la casilla vecina.");
        }

        [Test]
        public void ComputeModuleSize_TallModule_IsCappedBelowLegacyHeight()
        {
            FurnitureSO fridge = CreateFurniture("station_refrigerador", FurnitureCategory.Cocina);
            Bounds tall = new Bounds(Vector3.zero, new Vector3(0.5f, 1f, 1f));

            Vector2 size = KitchenModuleRules.ComputeModuleSize(fridge, tall, footprintWidthCells: 2, cell: 1f, mounted: false);

            Assert.That(size.y, Is.EqualTo(KitchenModuleRules.TallModuleHeight).Within(0.001f),
                "El refrigerador no debe superar el tope de mueble alto (antes 2.3).");
            Assert.That(size.x, Is.LessThanOrEqualTo(2f + 0.001f));
        }

        [Test]
        public void ComputeModuleSize_CounterAppliance_IsSmallAndRestsLow()
        {
            FurnitureSO microwave = CreateFurniture("station_microondas", FurnitureCategory.Cocina);
            Bounds bounds = new Bounds(Vector3.zero, new Vector3(2f, 1f, 1f));

            Vector2 size = KitchenModuleRules.ComputeModuleSize(microwave, bounds, footprintWidthCells: 1, cell: 1f, mounted: false);

            Assert.That(size.y, Is.LessThanOrEqualTo(KitchenModuleRules.CounterApplianceHeight + 0.001f),
                "Un aparato de encimera debe ser pequeño, no un mueble de piso.");
            Assert.That(size.x, Is.LessThanOrEqualTo(0.85f + 0.001f));
        }

        [Test]
        public void IsCounterAppliance_FlagsMicrowaveProcessorMill()
        {
            Assert.IsTrue(KitchenModuleRules.IsCounterAppliance(CreateFurniture("station_microondas", FurnitureCategory.Cocina)));
            Assert.IsTrue(KitchenModuleRules.IsCounterAppliance(CreateFurniture("station_procesador", FurnitureCategory.EstacionCrafting)));
            Assert.IsTrue(KitchenModuleRules.IsCounterAppliance(CreateFurniture("station_molino", FurnitureCategory.EstacionCrafting)));
            Assert.IsFalse(KitchenModuleRules.IsCounterAppliance(CreateFurniture("station_refrigerador", FurnitureCategory.Cocina)),
                "El refrigerador es mueble alto, no un aparato de encimera.");
        }

        // ------------------------------------------------------------------
        // Línea continua y R15
        // ------------------------------------------------------------------

        [Test]
        public void ComputeSegments_ExcludesInteriorDoorAndStaysContinuous()
        {
            List<Vector2Int> ranges = KitchenRunContinuity.ComputeSegments(8, 23, KitchenRunContinuity.InteriorDoorX);

            CollectionAssert.AreEqual(
                new[] { new Vector2Int(8, 12), new Vector2Int(14, 23) },
                ranges,
                "La franja debe cortarse solo en la puerta interior (13,5) y cubrir el resto de la pared.");
            for (int i = 0; i < ranges.Count; i++)
            {
                Assert.AreNotEqual(KitchenRunContinuity.InteriorDoorX, ranges[i].x, "La puerta no puede quedar cubierta.");
                Assert.AreNotEqual(KitchenRunContinuity.InteriorDoorX, ranges[i].y, "La puerta no puede quedar cubierta.");
            }
        }

        [Test]
        public void ComputeSegments_SouthWallIsOneContinuousRun()
        {
            List<Vector2Int> ranges = KitchenRunContinuity.ComputeSegments(8, 23, int.MinValue);
            Assert.AreEqual(1, ranges.Count, "La pared sur no tiene puerta: un solo tramo continuo.");
            Assert.AreEqual(new Vector2Int(8, 23), ranges[0]);
        }

        [Test]
        public void WoodOven_RequiresCropsAndIsNeverStarterEquipment()
        {
            foreach (var id in new[] { "station_horno", "station_horno_stone" })
            {
                Assert.IsFalse(BuildManager.CanPurchaseFurniture(id, false));
                Assert.IsTrue(BuildManager.CanPurchaseFurniture(id, true));
                Assert.IsFalse(KitchenLayoutPlan.IsStarterFurniture(id));
                Assert.IsFalse(KitchenLayoutPlan.Slots.Any(s => s.id == id));
            }
        }

        [Test]
        public void InitialRecipes_HaveAStationAndAllOvenRecipesWorkOnIndustrial()
        {
            var industrial = Resources.Load<StationSO>("Stations/station_horno_industrial");
            Assert.AreEqual(StationType.HornoIndustrial, industrial.stationType);
            Assert.IsTrue(KitchenLayoutPlan.Slots.Any(s => s.id == "station_horno_industrial"));
            var types = new List<StationType> { industrial.stationType };
            foreach (var pair in new[] { ("stove_01", StationType.Cocina), ("grill_01", StationType.Parrilla),
                ("station_freidora", StationType.Freidora) })
                if (KitchenLayoutPlan.Slots.Any(s => s.id == pair.Item1)) types.Add(pair.Item2);

            // Bebidas y tostadas se elaboran con aparatos de catálogo de nivel 1.
            var devices = Resources.LoadAll<FurnitureSO>("Furniture")
                .Where(f => f.unlockLevel <= 1 && f.useExplicitCraftStation && BuildManager.CanPurchaseFurniture(f.furnitureID, false))
                .Select(f => f.craftStationType).ToList();
            var crafts = Resources.LoadAll<CraftingRecipeSO>("CraftingRecipes");
            int ovenRecipes = 0;
            foreach (var recipe in Resources.LoadAll<RecipeSO>("Recipes"))
            {
                if (recipe.requiredStation == StationType.Horno)
                {
                    ovenRecipes++;
                    Assert.IsTrue(ProductionProfiles.CanCook(industrial.stationType, recipe.requiredStation), recipe.name);
                }
                if (recipe.unlockLevel > 1 || recipe.hiddenInV1) continue;
                Assert.IsTrue(types.Any(t => ProductionProfiles.CanCook(t, recipe.requiredStation)) ||
                    crafts.Any(c => c.resultDish == recipe && c.requiredPlayerLevel <= 1 && devices.Contains(c.requiredStation)),
                    recipe.name);
            }
            Assert.GreaterOrEqual(ovenRecipes, 18);
        }

        [Test]
        public void CanonicalKitchenLayout_KeepsCentralAisleFree()
        {
            foreach (KitchenLayoutPlan.Slot slot in KitchenLayoutPlan.Slots)
            {
                Assert.That(slot.position.y, Is.Not.EqualTo(2));
                Assert.That(slot.position.y, Is.Not.EqualTo(3));
                Assert.That(slot.position.y, Is.Not.EqualTo(4));
            }
            Assert.AreEqual(3, KitchenRunContinuity.RowSouth + 2, "El corredor central empieza tras la pared sur (y=1).");
            Assert.AreEqual(5, KitchenRunContinuity.RowNorth, "La pared norte de la cocina es y=5.");
        }

        [Test]
        public void CanonicalKitchenLayout_KeepsInteriorDoorCellClear()
        {
            foreach (KitchenLayoutPlan.Slot slot in KitchenLayoutPlan.Slots)
            {
                if (slot.position.y != KitchenRunContinuity.RowNorth) continue;
                FurnitureSO furniture = Resources.Load<FurnitureSO>("Furniture/" + slot.id);
                int furnitureWidth = KitchenModuleRules.Dimensions(furniture).x;
                int xMax = slot.position.x + Mathf.Max(1, furnitureWidth) - 1;
                Assert.IsFalse(
                    KitchenRunContinuity.InteriorDoorX >= slot.position.x && KitchenRunContinuity.InteriorDoorX <= xMax,
                    $"'{slot.id}' no puede ocupar la celda de la puerta interior ({KitchenRunContinuity.InteriorDoorX},5).");
            }
        }

        [Test]
        public void CounterAppliances_AreOnWallRunRowsInsideKitchen()
        {
            var counterIDs = new HashSet<string> { "station_microondas", "station_procesador", "station_molino" };
            foreach (KitchenLayoutPlan.Slot slot in KitchenLayoutPlan.Slots)
            {
                if (!counterIDs.Contains(slot.id)) continue;
                Assert.IsTrue(slot.position.y == KitchenRunContinuity.RowNorth || slot.position.y == KitchenRunContinuity.RowSouth,
                    $"'{slot.id}' debe estar en una fila con mesón continuo.");
                Assert.IsTrue(slot.position.x >= 8 && slot.position.x <= 23,
                    $"'{slot.id}' debe estar dentro de la cocina 16x6.");

                List<Vector2Int> ranges = KitchenRunContinuity.ComputeSegments(8, 23,
                    slot.position.y == KitchenRunContinuity.RowNorth ? KitchenRunContinuity.InteriorDoorX : int.MinValue);
                bool covered = ranges.Exists(r => slot.position.x >= r.x && slot.position.x <= r.y);
                Assert.IsTrue(covered, $"'{slot.id}' debe quedar sobre un tramo de mesón continuo (superficie asignada).");
            }
        }

        // ------------------------------------------------------------------
        // Apoyo real sobre un socket de mesón
        // ------------------------------------------------------------------

        [Test]
        public void Microwave_OnWorktopSocket_RestsOnSupportAndSortsAbove()
        {
            GameObject worktopGo = Track(new GameObject("Worktop_Continuidad_Test"));
            worktopGo.transform.position = new Vector3(1f, -6.5f, 0f);

            Sprite worktopSprite = CreateTestSprite(32, 16, 16f);
            SpriteRenderer worktopSr = worktopGo.AddComponent<SpriteRenderer>();
            worktopSr.sprite = worktopSprite;
            worktopSr.sortingOrder = 3;

            FurnitureSO worktopSO = CreateFurniture("kitchen_worktop", FurnitureCategory.Decoracion);
            worktopSO.sockets = new List<FurnitureSocket>
            {
                new FurnitureSocket("Center", SocketKind.Cubierta, Vector2.zero, 6)
            };

            GridObject worktopGrid = worktopGo.AddComponent<GridObject>();
            worktopGrid.furnitureData = worktopSO;
            FurnitureSocketHost host = worktopGo.AddComponent<FurnitureSocketHost>();
            host.EnsureSockets(allowPresentationRefresh: false);

            GameObject microwaveGo = Track(new GameObject("Microondas_Continuidad_Test"));
            microwaveGo.transform.position = new Vector3(1f, -6.5f, 0f);
            SpriteRenderer microwaveSr = microwaveGo.AddComponent<SpriteRenderer>();
            microwaveSr.sprite = CreateTestSprite(16, 8, 16f);
            microwaveSr.sortingOrder = 0;

            FurnitureSO microwaveSO = CreateFurniture("station_microondas", FurnitureCategory.Cocina);
            microwaveSO.requiresWorkSurface = true;
            GridObject microwaveGrid = microwaveGo.AddComponent<GridObject>();
            microwaveGrid.furnitureData = microwaveSO;

            Assert.IsTrue(host.MountGridObject(microwaveGrid, "Center"),
                "El microondas debe poder montarse en la superficie del mesón.");
            Assert.AreSame(host, microwaveGrid.SocketSurfaceHost);
            Assert.AreEqual("Center", microwaveGrid.SocketSurfaceSlotId);
            Assert.IsFalse(microwaveGrid.AwaitingSurface, "Con superficie asignada el aparato ya no espera una.");

            Transform socket = host.GetSocket("Center");
            Assert.That(microwaveSr.bounds.min.y, Is.EqualTo(socket.position.y).Within(0.001f),
                "La base del microondas debe apoyarse en la cubierta, no flotar.");
            Assert.That(microwaveSr.sortingOrder, Is.GreaterThan(worktopSr.sortingOrder),
                "El aparato debe dibujarse por delante del mesón.");
        }

        [Test]
        public void RemoveMountedObject_ClearsSurfaceReference_AndKeepsObjectAlive()
        {
            GameObject worktopGo = Track(new GameObject("Worktop_Remove_Test"));
            worktopGo.transform.position = new Vector3(-2f, -6.5f, 0f);

            SpriteRenderer worktopSr = worktopGo.AddComponent<SpriteRenderer>();
            worktopSr.sprite = CreateTestSprite(32, 16, 16f);
            worktopSr.sortingOrder = 3;

            FurnitureSO worktopSO = CreateFurniture("kitchen_worktop", FurnitureCategory.Decoracion);
            worktopSO.sockets = new List<FurnitureSocket>
            {
                new FurnitureSocket("Center", SocketKind.Cubierta, Vector2.zero, 6)
            };
            GridObject worktopGrid = worktopGo.AddComponent<GridObject>();
            worktopGrid.furnitureData = worktopSO;
            FurnitureSocketHost host = worktopGo.AddComponent<FurnitureSocketHost>();
            host.EnsureSockets(allowPresentationRefresh: false);

            GameObject microwaveGo = Track(new GameObject("Microondas_Remove_Test"));
            microwaveGo.transform.position = new Vector3(-2f, -6.5f, 0f);
            SpriteRenderer microwaveSr = microwaveGo.AddComponent<SpriteRenderer>();
            microwaveSr.sprite = CreateTestSprite(16, 8, 16f);

            FurnitureSO microwaveSO = CreateFurniture("station_microondas", FurnitureCategory.Cocina);
            microwaveSO.requiresWorkSurface = true;
            GridObject microwaveGrid = microwaveGo.AddComponent<GridObject>();
            microwaveGrid.furnitureData = microwaveSO;

            Assert.IsTrue(host.MountGridObject(microwaveGrid, "Center"));
            Assert.IsTrue(host.Remove(microwaveGo));

            Assert.IsTrue(microwaveGo != null, "El objeto retirado no debe destruirse.");
            Assert.IsNull(microwaveGo.transform.parent, "Debe desvincularse del socket.");
            Assert.IsNull(microwaveGrid.SocketSurfaceHost, "La referencia a la superficie debe limpiarse.");
            Assert.IsTrue(microwaveGrid.AwaitingSurface, "Un aparato de encimera queda a la espera de otra superficie.");
        }
    }
}
#endif
