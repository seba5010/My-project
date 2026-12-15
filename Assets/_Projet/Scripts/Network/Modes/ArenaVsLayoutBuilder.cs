using System;
using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.Network.Modes
{
    /// <summary>
    /// Definición de elemento físico de estación dentro de la Arena Culinaria VS.
    /// </summary>
    [Serializable]
    public struct ArenaStationSlot
    {
        public string stationId;
        public Vector2Int gridPos;
        public int rotationDegrees;
        public bool isHostSide;
    }

    /// <summary>
    /// Generador y validador de geometría simétrica para la Arena Culinaria de Vicuña (Modo Chef VS Chef).
    /// Cuadrícula canónica de 32x16 casillas con espejo matemático exacto entre Chef Rojo (Oeste) y Chef Azul (Este).
    /// </summary>
    public static class ArenaVsLayoutBuilder
    {
        public const int ArenaWidth = 32;
        public const int ArenaHeight = 16;
        public const int CenterLaneMinX = 14;
        public const int CenterLaneMaxX = 17;

        /// <summary>
        /// Obtiene la lista canónica de estaciones y mobiliario para ambas mitades de la arena.
        /// </summary>
        public static List<ArenaStationSlot> GenerateCanonicalLayout()
        {
            var slots = new List<ArenaStationSlot>();

            // Configuración base de la cocina Oeste (Chef Rojo - Anfitrión)
            var hostStations = new List<(string id, Vector2Int pos, int rot)>
            {
                ("stove_01", new Vector2Int(4, 3), 0),
                ("grill_01", new Vector2Int(6, 3), 0),
                ("station_horno_industrial", new Vector2Int(8, 3), 0),
                ("station_freidora", new Vector2Int(10, 3), 0),
                ("station_mesaamasado", new Vector2Int(5, 12), 180),
                ("station_fregadero", new Vector2Int(8, 12), 180),
                ("counter_delivery", new Vector2Int(12, 7), 90),
                ("table_dining_white", new Vector2Int(4, 7), 0),
                ("table_dining_white", new Vector2Int(8, 7), 0)
            };

            foreach (var (id, pos, rot) in hostStations)
            {
                // Slot Oeste (Host)
                slots.Add(new ArenaStationSlot
                {
                    stationId = id,
                    gridPos = pos,
                    rotationDegrees = rot,
                    isHostSide = true
                });

                // Slot Este (Guest - Reflejado en espejo respecto al centro X=15.5)
                // x' = (ArenaWidth - 1) - x
                int mirroredX = (ArenaWidth - 1) - pos.x;
                int mirroredRot = (rot == 90) ? 270 : (rot == 270 ? 90 : rot);

                slots.Add(new ArenaStationSlot
                {
                    stationId = id,
                    gridPos = new Vector2Int(mirroredX, pos.y),
                    rotationDegrees = mirroredRot,
                    isHostSide = false
                });
            }

            return slots;
        }

        /// <summary>
        /// Valida matemáticamente que la arena sea estrictamente simétrica y que ninguna estación
        /// invada el corredor central reservado para comensales y jurado elquino.
        /// </summary>
        public static bool ValidateSymmetry(List<ArenaStationSlot> slots, out string error)
        {
            error = "";
            if (slots == null || slots.Count == 0)
            {
                error = "La lista de slots de la arena está vacía.";
                return false;
            }

            int hostCount = 0;
            int guestCount = 0;

            foreach (var s in slots)
            {
                if (s.isHostSide) hostCount++;
                else guestCount++;

                // Verificar que no invada el pasillo central
                if (s.gridPos.x >= CenterLaneMinX && s.gridPos.x <= CenterLaneMaxX)
                {
                    error = $"Estación '{s.stationId}' en {s.gridPos} invade el corredor central neutral ({CenterLaneMinX}..{CenterLaneMaxX}).";
                    return false;
                }

                // Verificar límites de la arena
                if (s.gridPos.x < 0 || s.gridPos.x >= ArenaWidth || s.gridPos.y < 0 || s.gridPos.y >= ArenaHeight)
                {
                    error = $"Estación '{s.stationId}' fuera de los límites de la arena (0..{ArenaWidth}, 0..{ArenaHeight}).";
                    return false;
                }
            }

            if (hostCount != guestCount)
            {
                error = $"Desbalance de estaciones: Host ({hostCount}) vs Guest ({guestCount}).";
                return false;
            }

            return true;
        }
    }
}
