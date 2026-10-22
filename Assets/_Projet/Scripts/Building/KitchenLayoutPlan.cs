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

        // Plano Canónico Oficial 16x6 (Cocina_Ordenada_Propuesta.png / BasicPack V4)
        // Línea de Fondo (y = 1): Fregadero, Cocina, Parrilla, Horno, Industrial, Freidora, Refri, Congelador.
        // Pasillo Central (y = 2, 3, 4): Cero obstáculos, 3 casillas completamente libres para Chef y Ayudante.
        // Línea Frontal (y = 5..6): Amasado, Mesones con Batidora/Juguera/Microondas, Pase al comedor (14,6), Procesador, Molino, Prensa, Marmita.
        public static readonly Slot[] Slots =
        {
            // Línea de Fondo (y = 1)
            new Slot("station_fregadero", "Lavado", 8, 1),
            new Slot("stove_01", "Cocina", 10, 1),
            new Slot("grill_01", "Parrilla", 12, 1),
            new Slot("station_horno", "Horno", 14, 1),
            new Slot("station_horno_industrial", "Horno Industrial", 16, 1),
            new Slot("station_freidora", "Freidora", 18, 1),
            new Slot("station_refrigerador", "Refrigeración", 20, 1),
            new Slot("station_congelador", "Congelador", 22, 1),

            // Línea Frontal de Preparación y Pase (y = 5..6)
            new Slot("station_mesaamasado", "Amasado", 8, 5),
            new Slot("kitchen_worktop", "Mesón Batidora/Juguera", 10, 5, 0, new[] { "station_batidora", "station_juguera" }),
            new Slot("kitchen_worktop", "Mesón Microondas", 12, 5, 0, new[] { "station_microondas" }),
            new Slot("counter_delivery", "Pase", 14, 6),
            new Slot("kitchen_worktop", "Mesón Bebidas/Tostadas", 17, 5, 0, new[] { "station_tostadora", "station_cafetera" }),
            new Slot("station_procesador", "Procesador", 19, 5),
            new Slot("station_molino", "Molienda", 20, 5),
            new Slot("station_prensalactea", "Prensa Láctea", 21, 5),
            new Slot("station_marmitadulce", "Marmita Dulce", 22, 5)
        };

        public static readonly string[] StarterFurnitureIDs =
        {
            "station_refrigerador", "station_fregadero", "stove_01", "station_horno",
            "grill_01", "kitchen_worktop", "counter_delivery",
            "station_molino", "station_procesador", "station_mesaamasado",
            "station_horno_industrial", "station_freidora", "station_congelador",
            "station_prensalactea", "station_marmitadulce"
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
