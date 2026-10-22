using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace VillaDelChef.Building
{
    /// <summary>
    /// Plano canónico de la cocina inicial. Es la ÚNICA fuente de coordenadas para la
    /// organización de arranque; no se ejecuta al cargar partidas existentes.
    /// La cocina ocupa x=8..23, y=1..6 y conserva pasillos libres en y=3, y=5 y x=12.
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

        // Equipo básico de cocina y estaciones de elaboración iniciales (Molino, Procesador, Amasado).
        // Los equipos avanzados de cocción pesada (horno industrial, freidora, microondas, congelador) NO forman parte del arranque.
        public static readonly Slot[] Slots =
        {
            new Slot("station_refrigerador", "Refrigeración", 8, 1),
            new Slot("station_fregadero", "Lavado", 10, 1),
            new Slot("stove_01", "Cocina", 12, 1),
            new Slot("station_horno", "Horno", 14, 1),
            new Slot("grill_01", "Parrilla", 16, 1),
            new Slot("kitchen_worktop", "Apoyo", 18, 1),
            new Slot("station_molino", "Molienda", 20, 1),
            new Slot("station_procesador", "Procesador", 22, 1),
            new Slot("kitchen_worktop", "Preparación", 13, 4, 0, new[] { "station_batidora", "station_juguera" }),
            new Slot("kitchen_worktop", "Preparación", 17, 4),
            new Slot("station_mesaamasado", "Amasado", 20, 4),
            new Slot("counter_delivery", "Pase", 15, 6)
        };

        public static readonly string[] StarterFurnitureIDs =
        {
            "station_refrigerador", "station_fregadero", "stove_01", "station_horno",
            "grill_01", "kitchen_worktop", "counter_delivery",
            "station_molino", "station_procesador", "station_mesaamasado"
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

            message = placed == 0
                ? "No se encontró ningún módulo del plano básico para ordenar."
                : $"Plano aplicado a {placed} módulo(s). Los módulos avanzados no se movieron.";
            return placed > 0;
        }
    }
}
