using UnityEngine;

namespace VillaDelChef.Building
{
    /// <summary>
    /// Plano canónico del comedor inicial de 02_Restaurant (16x9 de madera, x = 8..23, y = 7..15).
    /// Es la ÚNICA fuente de coordenadas del comedor para el generador de escena
    /// (RestaurantSceneSetupEditor, propiedad de Codex): aquí solo hay datos y consultas
    /// puras; este archivo no instancia nada, no toca la escena y no se ejecuta al cargar
    /// partidas existentes.
    ///
    /// Reglas de diseño aplicadas:
    /// - Mesas humildes de arranque: table_wood + chair_wood (AGENTS.md 4.6).
    /// - 4 mesas 2x2 en anillo simétrico alrededor del centro (decisión del dueño del
    ///   2026-12-17 registrada en Reports/Dispatch/DECISION_COMEDOR_2026-12-17.txt), que
    ///   prevalece sobre las 5 mesas blancas de AGENTS.md regla 13.8.
    /// - Sillas siempre mirando a su mesa y nunca pegadas a un muro (1 casilla de holgura).
    /// - Pasillo libre de al menos 1 casilla desde la entrada de clientes (16,15) y desde
    ///   la puerta de cocina (13,7) hasta cada mesa, con el eje de servicio x = 13 despejado.
    /// - Decoración en muros y esquinas sin bloquear pasillos.
    /// </summary>
    public static class DiningLayoutPlan
    {
        /// <summary>Versión 2: ajuste a 4 mesas humildes por decisión del dueño (2026-12-17).</summary>
        public const int Version = 2;

        // Arranque humilde (AGENTS.md 4.6): mesa y silla de madera, no las mesas de mantel blanco.
        public const string StarterTableFurnitureId = "table_wood";
        public const string StarterChairFurnitureId = "chair_wood";

        /// <summary>Interior del comedor; coincide con GridManager.diningBounds y con Floor_Dining.</summary>
        public static readonly RectInt DiningBounds = new RectInt(8, 7, 16, 9);

        /// <summary>Celda de la puerta batiente cocina &lt;-&gt; comedor (muro divisor y = 6).</summary>
        public static readonly Vector2Int KitchenDoorCell = new Vector2Int(13, 6);

        /// <summary>Umbral del lado comedor de la puerta de cocina (world (-2.5, -5.0)).</summary>
        public static readonly Vector2Int KitchenDoorApproach = new Vector2Int(13, 7);

        /// <summary>
        /// Mesón de la caja (2x1): contra el muro sur, junto a la puerta de cocina. Queda a la vista
        /// al centro, sin tocar el umbral (13,7), la salida (14,7) ni las sillas de las mesas.
        /// </summary>
        public static readonly Vector2Int CashDeskCell = new Vector2Int(15, 7);

        /// <summary>Fila interior del vano de Entrance_DoubleDoors (x = 14..17, y = 15).</summary>
        public static readonly RectInt EntranceThreshold = new RectInt(14, 15, 4, 1);

        /// <summary>Celda canónica donde CustomerManager hace aparecer y retirar clientes (R1C / R37).</summary>
        public static readonly Vector2Int CustomerEntranceProbe = new Vector2Int(16, 15);

        /// <summary>
        /// Mostrador de despacho (DeliveryCounter) dentro de la cocina. El comedor se conecta
        /// con él por (13,7): el tramo de cocina lo valida el plano de cocina (KitchenLayoutPlan).
        /// </summary>
        public static readonly Vector2Int DeliveryCounterKitchenCell = new Vector2Int(20, 1);

        public enum ChairSide
        {
            South = 0,
            North = 1,
            West = 2,
            East = 3
        }

        public enum DecorationKind
        {
            Wall,
            Floor
        }

        public enum WallSide
        {
            None,
            North,
            South,
            East,
            West
        }

        public sealed class TableSpec
        {
            public readonly string id;
            public readonly string label;
            public readonly string furnitureId;
            public readonly Vector2Int origin;
            public readonly Vector2Int size;
            public readonly int tableNumber;

            public TableSpec(string id, string label, int x, int y, int tableNumber, int sizeX = 2, int sizeY = 2, string furnitureId = StarterTableFurnitureId)
            {
                this.id = id;
                this.label = label;
                this.furnitureId = furnitureId;
                origin = new Vector2Int(x, y);
                size = new Vector2Int(sizeX, sizeY);
                this.tableNumber = tableNumber;
            }

            public RectInt Footprint => new RectInt(origin, size);
        }

        public sealed class ChairSpec
        {
            public readonly string id;
            public readonly string tableId;
            public readonly string furnitureId;
            public readonly Vector2Int cell;
            public readonly ChairSide side;

            public ChairSpec(string id, string tableId, int x, int y, ChairSide side, string furnitureId = StarterChairFurnitureId)
            {
                this.id = id;
                this.tableId = tableId;
                this.furnitureId = furnitureId;
                cell = new Vector2Int(x, y);
                this.side = side;
            }
        }

        public sealed class DecorationSpec
        {
            public readonly string id;
            public readonly string label;
            public readonly string furnitureId;
            public readonly string fallbackFurnitureId;
            public readonly DecorationKind kind;
            public readonly WallSide wall;
            public readonly Vector2Int cell;
            public readonly Vector2Int size;
            public readonly bool blocksWalking;
            public readonly bool requiresArt;

            public DecorationSpec(
                string id,
                string label,
                DecorationKind kind,
                WallSide wall,
                int x,
                int y,
                int sizeX = 1,
                int sizeY = 1,
                string furnitureId = "",
                string fallbackFurnitureId = "",
                bool blocksWalking = false,
                bool requiresArt = false)
            {
                this.id = id;
                this.label = label;
                this.kind = kind;
                this.wall = wall;
                cell = new Vector2Int(x, y);
                size = new Vector2Int(sizeX, sizeY);
                this.furnitureId = furnitureId;
                this.fallbackFurnitureId = fallbackFurnitureId;
                this.blocksWalking = blocksWalking;
                this.requiresArt = requiresArt;
            }

            public RectInt Footprint => new RectInt(cell, size);
        }

        /// <summary>
        /// 4 mesas 2x2 en anillo simétrico alrededor del centro del comedor (decisión del
        /// dueño 2026-12-17): fila sur y = 9..10 y fila norte y = 12..13 (2 filas de margen
        /// hacia cada muro) y columnas oeste x = 11..12 y este x = 19..20, simétricas
        /// respecto a x = 15.5. La mesa central (14,11) de la regla 13.8 ya no existe: el
        /// centro queda como cruce de circulación. El plano se ve igual girado 180°.
        /// </summary>
        public static readonly TableSpec[] Tables =
        {
            new TableSpec("table_1", "Mesa 1 - Suroeste junto a cocina", 11, 9, 1),
            new TableSpec("table_2", "Mesa 2 - Sureste junto a cocina", 19, 9, 2),
            new TableSpec("table_3", "Mesa 3 - Noroeste", 11, 12, 3),
            new TableSpec("table_4", "Mesa 4 - Noreste", 19, 12, 4)
        };

        /// <summary>
        /// 4 sillas por mesa (capacidad de table_wood = 4; 16 en total, el máximo del
        /// arranque): dos en la banda que mira al muro más cercano (sur de la fila sur,
        /// norte de la fila norte) y UNA a cada costado (oeste y este), en la fila más
        /// cercana a ese muro. Antes había dos sillas apiladas en un mismo costado y los
        /// comensales sentados se montaban uno sobre otro (partida del dueño 2026-12-24).
        /// El lado que da al pasillo entre filas de mesas queda libre para que el mesero sirva.
        /// Ninguna silla toca los muros (1 casilla de holgura) ni la fila de entrada.
        /// </summary>
        public static readonly ChairSpec[] Chairs =
        {
            // Mesa 1 (11,9) 2x2 suroeste: una silla al oeste, una al este y dos al sur.
            new ChairSpec("chair_1_w1", "table_1", 10, 9, ChairSide.West),
            new ChairSpec("chair_1_e1", "table_1", 13, 9, ChairSide.East),
            new ChairSpec("chair_1_s1", "table_1", 11, 8, ChairSide.South),
            new ChairSpec("chair_1_s2", "table_1", 12, 8, ChairSide.South),

            // Mesa 2 (19,9) 2x2 sureste: una silla al este, una al oeste y dos al sur.
            new ChairSpec("chair_2_e1", "table_2", 21, 9, ChairSide.East),
            new ChairSpec("chair_2_w1", "table_2", 18, 9, ChairSide.West),
            new ChairSpec("chair_2_s1", "table_2", 19, 8, ChairSide.South),
            new ChairSpec("chair_2_s2", "table_2", 20, 8, ChairSide.South),

            // Mesa 3 (11,12) 2x2 noroeste: una silla al oeste, una al este y dos al norte.
            new ChairSpec("chair_3_w1", "table_3", 10, 13, ChairSide.West),
            new ChairSpec("chair_3_e1", "table_3", 13, 13, ChairSide.East),
            new ChairSpec("chair_3_n1", "table_3", 11, 14, ChairSide.North),
            new ChairSpec("chair_3_n2", "table_3", 12, 14, ChairSide.North),

            // Mesa 4 (19,12) 2x2 noreste: una silla al este, una al oeste y dos al norte.
            new ChairSpec("chair_4_e1", "table_4", 21, 13, ChairSide.East),
            new ChairSpec("chair_4_w1", "table_4", 18, 13, ChairSide.West),
            new ChairSpec("chair_4_n1", "table_4", 19, 14, ChairSide.North),
            new ChairSpec("chair_4_n2", "table_4", 20, 14, ChairSide.North)
        };

        /// <summary>
        /// Decoración del comedor. Las piezas de muro no ocupan piso; las de piso van en las
        /// 4 esquinas interiores para no bloquear ningún pasillo.
        /// </summary>
        public static readonly DecorationSpec[] Decorations =
        {
            // --- Muros (no ocupan piso; el vano 14..17 de Entrance_DoubleDoors queda libre) ---
            new DecorationSpec("decor_menu_board", "Pizarra de menú del comedor", DecorationKind.Wall, WallSide.North, 18, 16, sizeX: 2, furnitureId: "decor_menu_board", requiresArt: true),
            new DecorationSpec("decor_painting_north", "Cuadro muro norte", DecorationKind.Wall, WallSide.North, 11, 16, sizeX: 2, furnitureId: "decor_wall_painting", requiresArt: true),
            new DecorationSpec("decor_painting_west", "Cuadro muro oeste", DecorationKind.Wall, WallSide.West, 7, 13, sizeY: 2, furnitureId: "decor_wall_painting", requiresArt: true),
            new DecorationSpec("decor_painting_east", "Cuadro muro este", DecorationKind.Wall, WallSide.East, 24, 10, sizeY: 2, furnitureId: "decor_wall_painting", requiresArt: true),

            // --- Esquinas interiores (buganvilias esquineras de la regla 13.8) ---
            new DecorationSpec("decor_planter_sw", "Buganvilia esquina suroeste", DecorationKind.Floor, WallSide.None, 8, 7, furnitureId: "decor_planter_bougainvillea", fallbackFurnitureId: "plant_potted", blocksWalking: true),
            new DecorationSpec("decor_planter_se", "Buganvilia esquina sureste", DecorationKind.Floor, WallSide.None, 22, 7, furnitureId: "decor_planter_bougainvillea", fallbackFurnitureId: "plant_potted", blocksWalking: true),
            new DecorationSpec("decor_planter_nw", "Buganvilia esquina noroeste", DecorationKind.Floor, WallSide.None, 8, 15, furnitureId: "decor_planter_bougainvillea", fallbackFurnitureId: "plant_potted", blocksWalking: true),
            new DecorationSpec("decor_planter_ne", "Buganvilia esquina noreste", DecorationKind.Floor, WallSide.None, 23, 15, furnitureId: "decor_planter_bougainvillea", fallbackFurnitureId: "plant_potted", blocksWalking: true)
        };

        public static TableSpec FindTable(string id)
        {
            for (int i = 0; i < Tables.Length; i++)
            {
                if (Tables[i].id == id) return Tables[i];
            }
            return null;
        }

        public static bool IsInsideDining(Vector2Int cell)
        {
            return DiningBounds.Contains(cell);
        }

        /// <summary>
        /// Muro decorable que rodea el comedor: x = 7 (oeste), x = 24 (este) y y = 16 (norte,
        /// sin contar el vano x = 14..17 de Entrance_DoubleDoors). El muro divisor sur (y = 6)
        /// se omite a propósito: la decoración de muro va en muros exteriores del comedor.
        /// </summary>
        public static bool IsDecorWallCell(Vector2Int cell)
        {
            if (cell.x == 7 && cell.y >= DiningBounds.yMin && cell.y < DiningBounds.yMax) return true;
            if (cell.x == 24 && cell.y >= DiningBounds.yMin && cell.y < DiningBounds.yMax) return true;
            if (cell.y == 16)
            {
                return (cell.x >= 7 && cell.x <= 13) || (cell.x >= 18 && cell.x <= 24);
            }
            return false;
        }

        public static bool IsEntranceThreshold(Vector2Int cell)
        {
            return EntranceThreshold.Contains(cell);
        }

        /// <summary>True para la celda de la puerta de cocina y su umbral del lado comedor.</summary>
        public static bool IsKitchenDoorClearance(Vector2Int cell)
        {
            return cell == KitchenDoorCell || cell == KitchenDoorApproach;
        }

        /// <summary>True si la celda está ocupada por mesa, silla o decoración de piso del plano.</summary>
        public static bool IsOccupiedByFurniture(Vector2Int cell)
        {
            for (int i = 0; i < Tables.Length; i++)
            {
                if (Tables[i].Footprint.Contains(cell)) return true;
            }
            for (int i = 0; i < Chairs.Length; i++)
            {
                if (Chairs[i].cell == cell) return true;
            }
            for (int i = 0; i < Decorations.Length; i++)
            {
                DecorationSpec decoration = Decorations[i];
                if (decoration.kind == DecorationKind.Floor && decoration.Footprint.Contains(cell)) return true;
            }
            return false;
        }

        /// <summary>
        /// True si la celda bloquea el tránsito para la búsqueda de caminos del plano: mesas,
        /// sillas (en juego son triggers, pero aquí se modelan como obstáculo para exigir
        /// pasillos reales) y decoraciones de piso con blocksWalking.
        /// </summary>
        public static bool BlocksMovement(Vector2Int cell)
        {
            for (int i = 0; i < Tables.Length; i++)
            {
                if (Tables[i].Footprint.Contains(cell)) return true;
            }
            for (int i = 0; i < Chairs.Length; i++)
            {
                if (Chairs[i].cell == cell) return true;
            }
            for (int i = 0; i < Decorations.Length; i++)
            {
                DecorationSpec decoration = Decorations[i];
                if (decoration.kind == DecorationKind.Floor && decoration.blocksWalking && decoration.Footprint.Contains(cell)) return true;
            }
            return false;
        }

        /// <summary>Centro de la mesa en coordenadas de grilla, con la convención de Chair.UpdateChairFacing.</summary>
        public static Vector2 TableCenter(TableSpec table)
        {
            if (table == null) return Vector2.zero;
            return new Vector2(table.origin.x + (table.size.x - 1) * 0.5f, table.origin.y + (table.size.y - 1) * 0.5f);
        }

        /// <summary>
        /// Rotación visual de la silla según el lado donde está sentada, replicando
        /// Chair.UpdateChairFacing: 0 = frente (mira al sur), 90 = este, 180 = espalda
        /// (mira al norte) y 270 = oeste.
        /// </summary>
        public static int RotationDegreesFor(ChairSide side)
        {
            switch (side)
            {
                case ChairSide.North: return 0;
                case ChairSide.East: return 270;
                case ChairSide.South: return 180;
                case ChairSide.West: return 90;
                default: return 0;
            }
        }

        /// <summary>Vista ASCII del comedor (norte arriba): T mesa, c silla, P decoración, E entrada, D puerta de cocina.</summary>
        public static string ToAsciiMap()
        {
            var builder = new System.Text.StringBuilder();
            for (int y = DiningBounds.yMax - 1; y >= DiningBounds.yMin; y--)
            {
                for (int x = DiningBounds.xMin; x < DiningBounds.xMax; x++)
                {
                    builder.Append(SymbolAt(new Vector2Int(x, y)));
                }
                builder.Append('\n');
            }
            return builder.ToString();
        }

        private static char SymbolAt(Vector2Int cell)
        {
            for (int i = 0; i < Tables.Length; i++)
            {
                if (Tables[i].Footprint.Contains(cell)) return 'T';
            }
            for (int i = 0; i < Chairs.Length; i++)
            {
                if (Chairs[i].cell == cell) return 'c';
            }
            for (int i = 0; i < Decorations.Length; i++)
            {
                DecorationSpec decoration = Decorations[i];
                if (decoration.kind == DecorationKind.Floor && decoration.Footprint.Contains(cell)) return 'P';
            }
            if (EntranceThreshold.Contains(cell)) return 'E';
            if (cell == KitchenDoorApproach) return 'D';
            return '.';
        }
    }
}
