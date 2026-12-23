using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VillaDelChef.Building
{
    /// <summary>
    /// Plano canónico de la cocina inicial. Es la ÚNICA fuente de coordenadas para la
    /// organización de arranque; no se ejecuta al cargar partidas existentes.
    /// La cocina ocupa x=8..23, y=1..6 y conserva pasillos libres en y=2..4 y en el acceso (13,5).
    /// </summary>
    public static class KitchenLayoutPlan
    {
        public const int Version = 1;

        /// <summary>Celda libre usada por QA y por la validación de accesibilidad.</summary>
        public static readonly Vector2Int AisleProbe = new Vector2Int(12, 3);
        public static readonly Vector3 PlayerSpawnWorld = new Vector3(-3.5f, -8.5f, 0f);

        public sealed class Slot
        {
            public string id;
            public string label;
            public Vector2Int position;
            public int rotation;
            public string[] appliances;

            public Slot(string id, string label, int x, int y, int rotation = 0, string[] appliances = null)
            {
                this.id = id;
                this.label = label;
                position = new Vector2Int(x, y);
                this.rotation = rotation;
                this.appliances = appliances;
            }
        }

        // Plano Canónico Oficial 16x6 por Zonas Funcionales (media_1792713176376.jpg / BasicPack V4)
        // 1. Zona de Cocción (Pared Sur, y = 1, x: 8..17): Cocina gas, freidora, parrilla carbón, horno industrial, mesón sur.
        // 2. Zona de Emplatado / Despacho (Pared Sur, y = 1, x: 18..23): DeliveryCounter, carrito despacho.
        // 3. Pasillo Central (y = 2, 3, 4): Cero obstáculos, 3 casillas completamente libres para Chef y Ayudante.
        // 4. Zona de Lavado (Pared Norte, y = 5, x: 8..12): Fregadero doble, procesador, papelera residuos.
        // 5. Puerta Interior (Centro, x: 13, y: 6): Pasillo libre de entrada en x: 13, y: 5.
        // 6. Zona de Preparación (Pared Norte, y = 5, x: 14..18): Mesa amasado y picado, mesón mise-en-place.
        // 7. Zona de Almacenamiento (Pared Norte, y = 5, x: 19..23): Arcón congelador, refrigerador alto, molino, microondas.
        public static readonly Slot[] Slots =
        {
            // --- ZONA DE COCCIÓN (Pared Sur, y = 1, x: 8..17) ---
            new Slot("stove_01", "Cocina a Gas", 9, 1),
            new Slot("station_freidora", "Freidora Profesional", 11, 1),
            new Slot("grill_01", "Parrilla de Hierro", 12, 1),
            new Slot("kitchen_worktop_compact", "Mesón auxiliar", 14, 1),
            new Slot("station_horno_industrial", "Horno Industrial", 15, 1),
            new Slot("kitchen_worktop", "Mesón sur", 17, 1),

            // --- ZONA DE EMPLATADO / DESPACHO (Pared Sur, y = 1, x: 18..23) ---
            new Slot("counter_delivery", "Mostrador de Despacho", 20, 1),

            // --- ZONA DE LAVADO (Pared Norte, y = 5, x: 8..12) ---
            new Slot("station_fregadero", "Fregadero Doble", 9, 5),
            new Slot("station_procesador", "Procesador Culinario", 11, 5),

            // --- ZONA DE PREPARACIÓN (Pared Norte, y = 5, x: 14..18) ---
            new Slot("station_mesaamasado", "Mesa de Amasado", 14, 5),
            new Slot("kitchen_worktop", "Mesa de Preparación", 16, 5),

            // --- ZONA DE ALMACENAMIENTO (Pared Norte, y = 5, x: 19..23) ---
            new Slot("station_congelador", "Arcón Congelador", 18, 5),
            new Slot("station_refrigerador", "Refrigerador Alto", 19, 5),
            new Slot("station_molino", "Molino de Grano", 21, 5),
            new Slot("station_microondas", "Microondas Gourmet", 22, 5)
        };

        public static Vector2Int PositionOf(string id, int? row = null)
        {
            // Sin fila se conserva el mesón de preparación del norte.
            if (id == "kitchen_worktop" && !row.HasValue) row = 5;
            return Slots.Single(slot => slot.id == id && (!row.HasValue || slot.position.y == row.Value)).position;
        }

        public static readonly string[] StarterFurnitureIDs =
        {
            "station_refrigerador", "station_fregadero", "stove_01",
            "grill_01", "kitchen_worktop_compact", "kitchen_worktop", "counter_delivery",
            "station_molino", "station_procesador", "station_mesaamasado",
            "station_horno_industrial", "station_freidora", "station_congelador",
            "station_prensalactea", "station_marmitadulce", "station_microondas"
        };

        public static bool IsStarterFurniture(string furnitureID)
        {
            if (string.IsNullOrEmpty(furnitureID)) return false;
            return StarterFurnitureIDs.Contains(furnitureID);
        }

        public static bool IsInsideKitchen(GridObject obj)
        {
            if (obj == null || GridManager.Instance == null) return false;
            return GridManager.Instance.IsInsideKitchen(obj.gridPosition);
        }

        /// <summary>
        /// Herramienta manual del Editor: reordena SOLO los módulos presentes hacia las
        /// posiciones del plano. Nunca crea, borra ni compra mobiliario y nunca se llama
        /// automáticamente al cargar una partida.
        /// </summary>
        public static bool TryArrange(IEnumerable<GridObject> objects, out string message)
        {
            if (objects == null)
            {
                message = "No hay mobiliario para ordenar.";
                return false;
            }

            if (GridManager.Instance == null)
            {
                message = "No hay GridManager activo.";
                return false;
            }

            var candidates = objects
                .Where(o => o != null && !o.IsBeingDestroyed && o.furnitureData != null)
                .Where(o => IsInsideKitchen(o) || o is VillaDelChef.Restaurant.DeliveryCounter)
                .ToList();

            foreach (var obj in candidates) obj.UnregisterFromGrid();

            var used = new HashSet<GridObject>();
            int placed = 0;
            foreach (var slot in Slots)
            {
                var target = candidates.FirstOrDefault(o => !used.Contains(o) && o.furnitureData.furnitureID == slot.id);
                if (target == null) continue;

                target.Setup(target.furnitureData, slot.position, slot.rotation);
                used.Add(target);
                placed++;
            }

            // Los módulos no contemplados se quedan donde estaban, sin destruirse.
            foreach (var obj in candidates)
            {
                if (!used.Contains(obj)) obj.RegisterWithGrid();
            }

            KitchenRunContinuity.InstallForModules(candidates.ToArray());
            message = placed == 0
                ? "No se encontró ningún módulo del plano básico para ordenar."
                : $"Plano aplicado a {placed} módulo(s). Los módulos avanzados no se movieron.";
            return placed > 0;
        }
    }
}
