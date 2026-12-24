#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Building;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-L4-12 / ORDEN_COMEDOR: valida el plano canónico del comedor (DiningLayoutPlan).
    /// Comprueba pasillos libres con una búsqueda de camino simple en grilla, sillas
    /// adyacentes a su mesa y mirando hacia ella, puertas y entrada despejadas, y que
    /// nada quede fuera del comedor.
    /// </summary>
    [TestFixture]
    [Category("VDC_L4_12_DINING_LAYOUT")]
    public sealed class DiningLayoutPlanEditModeTests
    {
        private static readonly Vector2Int[] CardinalDirections =
        {
            Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
        };

        // --- Búsqueda de camino simple en grilla (4 vecinos) ---

        private static HashSet<Vector2Int> FloodFill(Vector2Int start)
        {
            var visited = new HashSet<Vector2Int>();
            if (!DiningLayoutPlan.IsInsideDining(start)) return visited;
            if (DiningLayoutPlan.BlocksMovement(start)) return visited;

            var pending = new Queue<Vector2Int>();
            visited.Add(start);
            pending.Enqueue(start);

            while (pending.Count > 0)
            {
                Vector2Int current = pending.Dequeue();
                for (int i = 0; i < CardinalDirections.Length; i++)
                {
                    Vector2Int next = current + CardinalDirections[i];
                    if (!DiningLayoutPlan.IsInsideDining(next)) continue;
                    if (visited.Contains(next)) continue;
                    if (DiningLayoutPlan.BlocksMovement(next)) continue;
                    visited.Add(next);
                    pending.Enqueue(next);
                }
            }
            return visited;
        }

        private static bool IsOrthogonallyAdjacent(RectInt footprint, Vector2Int cell)
        {
            if (footprint.Contains(cell)) return false;
            bool withinX = cell.x >= footprint.xMin && cell.x < footprint.xMax;
            bool withinY = cell.y >= footprint.yMin && cell.y < footprint.yMax;
            if (withinX && (cell.y == footprint.yMin - 1 || cell.y == footprint.yMax)) return true;
            if (withinY && (cell.x == footprint.xMin - 1 || cell.x == footprint.xMax)) return true;
            return false;
        }

        private static IEnumerable<Vector2Int> CellsOf(RectInt rect)
        {
            for (int x = rect.xMin; x < rect.xMax; x++)
            {
                for (int y = rect.yMin; y < rect.yMax; y++)
                {
                    yield return new Vector2Int(x, y);
                }
            }
        }

        private static int CountChar(string text, char symbol)
        {
            int count = 0;
            for (int i = 0; i < text.Length; i++)
            {
                if (text[i] == symbol) count++;
            }
            return count;
        }

        private static DiningLayoutPlan.TableSpec RequireTable(string tableId)
        {
            DiningLayoutPlan.TableSpec table = DiningLayoutPlan.FindTable(tableId);
            Assert.IsNotNull(table, $"La silla apunta a una mesa inexistente: {tableId}.");
            return table;
        }

        private static bool CanReachTable(string tableId, Vector2Int start)
        {
            RectInt footprint = RequireTable(tableId).Footprint;
            HashSet<Vector2Int> reachable = FloodFill(start);
            foreach (Vector2Int cell in reachable)
            {
                if (IsOrthogonallyAdjacent(footprint, cell)) return true;
            }
            return false;
        }

        // --- Mesas ---

        [Test]
        public void Tables_MatchOwnerDecisionFourTableLayout()
        {
            var expected = new[]
            {
                new Vector2Int(11, 9),
                new Vector2Int(19, 9),
                new Vector2Int(11, 12),
                new Vector2Int(19, 12)
            };

            Assert.AreEqual(expected.Length, DiningLayoutPlan.Tables.Length,
                "El comedor inicial tiene exactamente 4 mesas (decisión del dueño 2026-12-17).");
            for (int i = 0; i < expected.Length; i++)
            {
                Assert.AreEqual(expected[i], DiningLayoutPlan.Tables[i].origin,
                    $"La mesa {i + 1} debe estar en {expected[i]} según el plano de 4 mesas aprobado.");
                Assert.AreEqual(new Vector2Int(2, 2), DiningLayoutPlan.Tables[i].size, "Las mesas iniciales son de 2x2.");
            }
        }

        [Test]
        public void Tables_UseHumbleStarterFurniture_AndFourChairs()
        {
            Assert.AreEqual(4, DiningLayoutPlan.Tables.Length, "El comedor inicial tiene exactamente 4 mesas.");
            Assert.LessOrEqual(DiningLayoutPlan.Chairs.Length, 16,
                "El comedor inicial no puede superar 16 sillas (4 por mesa).");

            foreach (DiningLayoutPlan.TableSpec table in DiningLayoutPlan.Tables)
            {
                Assert.AreEqual(DiningLayoutPlan.StarterTableFurnitureId, table.furnitureId,
                    "La mesa inicial debe ser la humilde de madera (AGENTS.md 4.6).");

                int chairCount = 0;
                foreach (DiningLayoutPlan.ChairSpec chair in DiningLayoutPlan.Chairs)
                {
                    if (chair.tableId == table.id) chairCount++;
                }
                Assert.AreEqual(4, chairCount, $"La mesa {table.id} necesita 4 sillas (capacidad 4 de table_wood).");
            }

            foreach (DiningLayoutPlan.ChairSpec chair in DiningLayoutPlan.Chairs)
            {
                Assert.AreEqual(DiningLayoutPlan.StarterChairFurnitureId, chair.furnitureId,
                    "Las sillas iniciales son de madera (AGENTS.md 4.6).");
            }
        }

        [Test]
        public void Center_IsKeptAsCirculation_WithoutTables()
        {
            // El dueño retiró la mesa central (14,11): el corazón del comedor queda libre.
            var centerHub = new RectInt(13, 10, 4, 2);
            foreach (DiningLayoutPlan.TableSpec table in DiningLayoutPlan.Tables)
            {
                foreach (Vector2Int cell in CellsOf(table.Footprint))
                {
                    Assert.IsFalse(centerHub.Contains(cell),
                        $"La mesa {table.id} invade el centro en {cell}; el centro es cruce de circulación.");
                }
            }
        }

        [Test]
        public void Layout_IsSymmetricUnderHalfTurnAboutRoomCenter()
        {
            // Anillo de 4 mesas: el plano se ve igual girado 180° respecto al centro del comedor.
            RectInt bounds = DiningLayoutPlan.DiningBounds;
            int mirrorX = bounds.xMin + bounds.xMax - 1;
            int mirrorY = bounds.yMin + bounds.yMax - 1;

            var occupied = new HashSet<Vector2Int>();
            foreach (DiningLayoutPlan.TableSpec table in DiningLayoutPlan.Tables)
            {
                foreach (Vector2Int cell in CellsOf(table.Footprint)) occupied.Add(cell);
            }
            foreach (DiningLayoutPlan.ChairSpec chair in DiningLayoutPlan.Chairs)
            {
                occupied.Add(chair.cell);
            }

            foreach (Vector2Int cell in occupied)
            {
                var mirrored = new Vector2Int(mirrorX - cell.x, mirrorY - cell.y);
                Assert.IsTrue(occupied.Contains(mirrored),
                    $"La celda {cell} no tiene su simétrica de 180° en {mirrored}: el anillo queda descuadrado.");
            }
        }

        [Test]
        public void Tables_AreInsideDiningRoom()
        {
            foreach (DiningLayoutPlan.TableSpec table in DiningLayoutPlan.Tables)
            {
                foreach (Vector2Int cell in CellsOf(table.Footprint))
                {
                    Assert.IsTrue(DiningLayoutPlan.IsInsideDining(cell),
                        $"La mesa {table.id} ocupa {cell}, fuera del comedor {DiningLayoutPlan.DiningBounds}.");
                }
            }
        }

        [Test]
        public void Tables_KeepAtLeastOneCellBetweenThem()
        {
            for (int i = 0; i < DiningLayoutPlan.Tables.Length; i++)
            {
                for (int j = i + 1; j < DiningLayoutPlan.Tables.Length; j++)
                {
                    RectInt a = DiningLayoutPlan.Tables[i].Footprint;
                    RectInt b = DiningLayoutPlan.Tables[j].Footprint;

                    int horizontalGap = Mathf.Max(0, Mathf.Max(a.xMin, b.xMin) - Mathf.Min(a.xMax, b.xMax));
                    int verticalGap = Mathf.Max(0, Mathf.Max(a.yMin, b.yMin) - Mathf.Min(a.yMax, b.yMax));

                    Assert.IsTrue(horizontalGap >= 1 || verticalGap >= 1,
                        $"Las mesas {DiningLayoutPlan.Tables[i].id} y {DiningLayoutPlan.Tables[j].id} no dejan pasillo entre ellas.");
                }
            }
        }

        // --- Sillas ---

        [Test]
        public void Chairs_AreInsideDiningRoom()
        {
            foreach (DiningLayoutPlan.ChairSpec chair in DiningLayoutPlan.Chairs)
            {
                Assert.IsTrue(DiningLayoutPlan.IsInsideDining(chair.cell),
                    $"La silla {chair.id} en {chair.cell} queda fuera del comedor {DiningLayoutPlan.DiningBounds}.");
            }
        }

        [Test]
        public void Chairs_KeepClearOfWalls()
        {
            RectInt bounds = DiningLayoutPlan.DiningBounds;
            foreach (DiningLayoutPlan.ChairSpec chair in DiningLayoutPlan.Chairs)
            {
                Assert.Greater(chair.cell.x, bounds.xMin, $"La silla {chair.id} se pega al muro oeste.");
                Assert.Less(chair.cell.x, bounds.xMax - 1, $"La silla {chair.id} se pega al muro este.");
                Assert.Greater(chair.cell.y, bounds.yMin, $"La silla {chair.id} se pega al muro divisor de la cocina.");
                Assert.Less(chair.cell.y, bounds.yMax - 1, $"La silla {chair.id} se pega al muro de la entrada.");
            }
        }

        [Test]
        public void Chairs_AreAdjacentToTheirOwnTable_AndMatchDeclaredSide()
        {
            foreach (DiningLayoutPlan.ChairSpec chair in DiningLayoutPlan.Chairs)
            {
                RectInt footprint = RequireTable(chair.tableId).Footprint;

                Assert.IsTrue(IsOrthogonallyAdjacent(footprint, chair.cell),
                    $"La silla {chair.id} en {chair.cell} no es adyacente a la mesa {chair.tableId} {footprint}.");

                switch (chair.side)
                {
                    case DiningLayoutPlan.ChairSide.North:
                        Assert.AreEqual(footprint.yMax, chair.cell.y, $"La silla {chair.id} declara lado norte pero no está arriba de su mesa.");
                        break;
                    case DiningLayoutPlan.ChairSide.South:
                        Assert.AreEqual(footprint.yMin - 1, chair.cell.y, $"La silla {chair.id} declara lado sur pero no está abajo de su mesa.");
                        break;
                    case DiningLayoutPlan.ChairSide.West:
                        Assert.AreEqual(footprint.xMin - 1, chair.cell.x, $"La silla {chair.id} declara lado oeste pero no está a la izquierda de su mesa.");
                        break;
                    case DiningLayoutPlan.ChairSide.East:
                        Assert.AreEqual(footprint.xMax, chair.cell.x, $"La silla {chair.id} declara lado este pero no está a la derecha de su mesa.");
                        break;
                }
            }
        }

        [Test]
        public void Chairs_FacingRotation_MatchesChairRuntimeRule()
        {
            foreach (DiningLayoutPlan.ChairSpec chair in DiningLayoutPlan.Chairs)
            {
                DiningLayoutPlan.TableSpec table = RequireTable(chair.tableId);
                Vector2 center = DiningLayoutPlan.TableCenter(table);

                // Réplica literal de Chair.UpdateChairFacing (Assets/_Projet/Scripts/Restaurant/Chair.cs).
                float diffX = center.x - chair.cell.x;
                float diffY = center.y - chair.cell.y;
                int expectedRotation;
                if (Mathf.Abs(diffY) >= Mathf.Abs(diffX))
                {
                    expectedRotation = diffY > 0 ? 180 : 0;
                }
                else
                {
                    expectedRotation = diffX > 0 ? 90 : 270;
                }

                Assert.AreEqual(expectedRotation, DiningLayoutPlan.RotationDegreesFor(chair.side),
                    $"La silla {chair.id} ({chair.side}) no mira a su mesa como lo hará Chair.UpdateChairFacing ({expectedRotation}°).");
            }
        }

        // --- Puertas y entrada ---

        [Test]
        public void NothingBlocksKitchenDoor()
        {
            Assert.IsFalse(DiningLayoutPlan.IsInsideDining(DiningLayoutPlan.KitchenDoorCell),
                "La celda de la puerta (13,6) pertenece a la cocina, no al comedor.");

            Assert.IsFalse(DiningLayoutPlan.IsOccupiedByFurniture(DiningLayoutPlan.KitchenDoorCell),
                $"No puede haber mobiliario en la puerta cocina<->comedor {DiningLayoutPlan.KitchenDoorCell}.");
            Assert.IsFalse(DiningLayoutPlan.IsOccupiedByFurniture(DiningLayoutPlan.KitchenDoorApproach),
                $"No puede haber mobiliario en el umbral del comedor {DiningLayoutPlan.KitchenDoorApproach}.");

            Assert.IsTrue(BuildManager.IsDiningDoorwayCell(13, 6), "BuildManager debe seguir protegiendo la puerta de cocina (13,6).");
            Assert.IsTrue(BuildManager.IsDiningDoorwayCell(13, 7), "BuildManager debe seguir protegiendo el umbral (13,7).");
        }

        [Test]
        public void NothingBlocksMainEntrance()
        {
            RectInt threshold = DiningLayoutPlan.EntranceThreshold;
            for (int x = threshold.xMin; x < threshold.xMax; x++)
            {
                var cell = new Vector2Int(x, threshold.yMin);
                Assert.IsFalse(DiningLayoutPlan.IsOccupiedByFurniture(cell), $"La entrada de clientes {cell} debe quedar libre.");
                Assert.IsFalse(DiningLayoutPlan.BlocksMovement(cell), $"La entrada de clientes {cell} no puede bloquear el paso.");
                Assert.IsTrue(BuildManager.IsDiningDoorwayCell(x, threshold.yMin), "BuildManager debe seguir protegiendo el vano de entrada.");
            }

            Assert.AreEqual(new Vector2Int(16, 15), DiningLayoutPlan.CustomerEntranceProbe,
                "CustomerManager hace aparecer y salir a los clientes en (16,15) (R1C / R37).");
            Assert.IsFalse(DiningLayoutPlan.IsOccupiedByFurniture(DiningLayoutPlan.CustomerEntranceProbe),
                "La celda canónica del cliente (16,15) debe estar libre.");
        }

        [Test]
        public void ServiceSpine_DoorExitAndX14_AreClear()
        {
            // 2026-12-24: las mesas 1 y 3 tienen una silla al este en x=13 (sin sillas
            // apiladas en un costado). La salida de la puerta (13,7)-(13,8) sigue libre y el
            // eje continuo del mesero pasa a ser la columna x=14, junto a la circulación central.
            for (int y = DiningLayoutPlan.KitchenDoorApproach.y; y <= DiningLayoutPlan.KitchenDoorApproach.y + 1; y++)
            {
                var approach = new Vector2Int(DiningLayoutPlan.KitchenDoorApproach.x, y);
                Assert.IsFalse(DiningLayoutPlan.IsOccupiedByFurniture(approach),
                    $"La salida de la puerta de cocina debe estar libre; {approach} está ocupado.");
            }
            int spineX = DiningLayoutPlan.KitchenDoorApproach.x + 1;
            for (int y = DiningLayoutPlan.DiningBounds.yMin; y < DiningLayoutPlan.DiningBounds.yMax; y++)
            {
                var cell = new Vector2Int(spineX, y);
                Assert.IsFalse(DiningLayoutPlan.IsOccupiedByFurniture(cell),
                    $"El eje de servicio x={spineX} del mesero debe estar libre; {cell} está ocupado.");
            }
        }

        // --- Pasillos con búsqueda de camino ---

        [Test]
        public void PathFromCustomerEntrance_ReachesEveryTable()
        {
            Assert.IsFalse(DiningLayoutPlan.BlocksMovement(DiningLayoutPlan.CustomerEntranceProbe),
                "El umbral de entrada (16,15) no puede estar bloqueado.");

            foreach (DiningLayoutPlan.TableSpec table in DiningLayoutPlan.Tables)
            {
                Assert.IsTrue(CanReachTable(table.id, DiningLayoutPlan.CustomerEntranceProbe),
                    $"No hay pasillo libre desde la entrada {DiningLayoutPlan.CustomerEntranceProbe} hasta la mesa {table.id}.");
            }
        }

        [Test]
        public void PathFromKitchenDoor_ReachesEveryTable()
        {
            foreach (DiningLayoutPlan.TableSpec table in DiningLayoutPlan.Tables)
            {
                Assert.IsTrue(CanReachTable(table.id, DiningLayoutPlan.KitchenDoorApproach),
                    $"No hay pasillo libre desde la puerta de cocina {DiningLayoutPlan.KitchenDoorApproach} hasta la mesa {table.id}.");
            }
        }

        [Test]
        public void PathFromEntrance_ReachesKitchenDoor_ForServiceAndDeliveryCounter()
        {
            HashSet<Vector2Int> reachable = FloodFill(DiningLayoutPlan.CustomerEntranceProbe);
            Assert.IsTrue(reachable.Contains(DiningLayoutPlan.KitchenDoorApproach),
                "El mesero debe poder ir de la entrada al mostrador de despacho pasando por la puerta de cocina (13,7).");
        }

        // --- Integridad general ---

        [Test]
        public void NoFurnitureOverlaps()
        {
            var occupied = new Dictionary<Vector2Int, string>();

            foreach (DiningLayoutPlan.TableSpec table in DiningLayoutPlan.Tables)
            {
                foreach (Vector2Int cell in CellsOf(table.Footprint)) Register(occupied, cell, table.id);
            }
            foreach (DiningLayoutPlan.ChairSpec chair in DiningLayoutPlan.Chairs)
            {
                Register(occupied, chair.cell, chair.id);
            }
            foreach (DiningLayoutPlan.DecorationSpec decoration in DiningLayoutPlan.Decorations)
            {
                if (decoration.kind != DiningLayoutPlan.DecorationKind.Floor) continue;
                foreach (Vector2Int cell in CellsOf(decoration.Footprint)) Register(occupied, cell, decoration.id);
            }
        }

        private static void Register(Dictionary<Vector2Int, string> occupied, Vector2Int cell, string id)
        {
            string previous;
            bool alreadyOccupied = occupied.TryGetValue(cell, out previous);
            Assert.IsFalse(alreadyOccupied, $"La celda {cell} está ocupada dos veces: {id} choca con {previous}.");
            occupied[cell] = id;
        }

        [Test]
        public void Ids_AreUnique()
        {
            var ids = new HashSet<string>();
            foreach (DiningLayoutPlan.TableSpec table in DiningLayoutPlan.Tables)
            {
                Assert.IsTrue(ids.Add(table.id), $"Id de mesa duplicado: {table.id}.");
            }
            foreach (DiningLayoutPlan.ChairSpec chair in DiningLayoutPlan.Chairs)
            {
                Assert.IsTrue(ids.Add(chair.id), $"Id de silla duplicado: {chair.id}.");
            }
            foreach (DiningLayoutPlan.DecorationSpec decoration in DiningLayoutPlan.Decorations)
            {
                Assert.IsTrue(ids.Add(decoration.id), $"Id de decoración duplicado: {decoration.id}.");
            }
        }

        [Test]
        public void FloorDecorations_AreInsideDiningRoom()
        {
            int floorCount = 0;
            foreach (DiningLayoutPlan.DecorationSpec decoration in DiningLayoutPlan.Decorations)
            {
                if (decoration.kind != DiningLayoutPlan.DecorationKind.Floor) continue;
                floorCount++;
                foreach (Vector2Int cell in CellsOf(decoration.Footprint))
                {
                    Assert.IsTrue(DiningLayoutPlan.IsInsideDining(cell),
                        $"La decoración {decoration.id} ocupa {cell}, fuera del comedor {DiningLayoutPlan.DiningBounds}.");
                }
            }
            Assert.GreaterOrEqual(floorCount, 4, "Deben existir al menos las 4 buganvilias esquineras (regla 13.8).");
        }

        [Test]
        public void WallDecorations_AreAnchoredOnWalls_NotInDoorway()
        {
            int wallCount = 0;
            foreach (DiningLayoutPlan.DecorationSpec decoration in DiningLayoutPlan.Decorations)
            {
                if (decoration.kind != DiningLayoutPlan.DecorationKind.Wall) continue;
                wallCount++;

                Assert.AreNotEqual(DiningLayoutPlan.WallSide.None, decoration.wall,
                    $"La decoración de muro {decoration.id} debe declarar su muro.");
                Assert.IsFalse(DiningLayoutPlan.IsInsideDining(decoration.cell),
                    $"La decoración de muro {decoration.id} no debe ocupar piso del comedor.");

                foreach (Vector2Int cell in CellsOf(decoration.Footprint))
                {
                    Assert.IsTrue(DiningLayoutPlan.IsDecorWallCell(cell),
                        $"{decoration.id} debe colgar de un muro del comedor; {cell} no es muro decorable.");
                    Assert.IsFalse(BuildManager.IsDiningDoorwayCell(cell.x, cell.y),
                        $"{decoration.id} invade el vano de Entrance_DoubleDoors en {cell}.");
                }
            }
            Assert.GreaterOrEqual(wallCount, 3, "Regla 13.8: cuadros en paredes y pizarra de menú.");
        }

        [Test]
        public void DiningBounds_MatchGridManagerDefaults()
        {
            var host = new GameObject("DiningLayoutPlan_GridManagerHost");
            try
            {
                GridManager grid = host.AddComponent<GridManager>();
                Assert.AreEqual(DiningLayoutPlan.DiningBounds, grid.diningBounds,
                    "DiningLayoutPlan debe cubrir exactamente el comedor declarado en GridManager.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void AsciiMap_ShowsFourTablesSixteenChairsAndClearDoorways()
        {
            string map = DiningLayoutPlan.ToAsciiMap();

            Assert.AreEqual(DiningLayoutPlan.Tables.Length * 4, CountChar(map, 'T'), "Cada mesa 2x2 debe dibujar 4 celdas T.");
            Assert.AreEqual(16, CountChar(map, 'T'), "Las 4 mesas 2x2 dibujan exactamente 16 celdas T.");
            Assert.AreEqual(DiningLayoutPlan.Chairs.Length, CountChar(map, 'c'), "Cada silla debe dibujar una celda c.");
            Assert.LessOrEqual(CountChar(map, 'c'), 16, "El plano no dibuja más de 16 sillas.");
            Assert.AreEqual(4, CountChar(map, 'P'), "Deben verse las 4 decoraciones de esquina.");
            Assert.AreEqual(4, CountChar(map, 'E'), "Debe verse la fila de entrada de 4 celdas.");
            Assert.AreEqual(1, CountChar(map, 'D'), "Debe verse el umbral de la puerta de cocina.");
            Assert.AreEqual(9, map.Split('\n').Length - 1, "El mapa debe tener las 9 filas del comedor.");
        }
    }
}
#endif
