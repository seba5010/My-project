using System;
using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.UI.MainMenu
{
    /// <summary>
    /// Define una ruta peatonal predefinida para personajes ambientales en el Main Menu (Fase 7.UI.C.2).
    /// Controla la trayectoria sobre calzadas seguras, velocidad base, y valida ausencia de colisión
    /// contra zonas de obstáculos (fuente de agua, monumentos, kioscos).
    /// </summary>
    [Serializable]
    public class AmbientPath
    {
        public string pathName = "Path";
        public List<AmbientWaypoint> waypoints = new List<AmbientWaypoint>();
        public float defaultSpeed = 50f;

        [Header("Occupancy")]
        [Tooltip("Cantidad máxima de actores simultáneos permitidos en esta ruta")]
        public int maxConcurrentActors = 2;

        public int Count => waypoints != null ? waypoints.Count : 0;

        public int TransitPointCount
        {
            get
            {
                if (waypoints == null) return 0;
                int count = 0;
                for (int i = 0; i < waypoints.Count; i++)
                {
                    if (waypoints[i] != null && !waypoints[i].shouldPause) count++;
                }
                return count;
            }
        }

        public int StopPointCount
        {
            get
            {
                if (waypoints == null) return 0;
                int count = 0;
                for (int i = 0; i < waypoints.Count; i++)
                {
                    if (waypoints[i] != null && waypoints[i].shouldPause) count++;
                }
                return count;
            }
        }

        public AmbientWaypoint GetWaypoint(int index)
        {
            if (waypoints == null || index < 0 || index >= waypoints.Count) return null;
            return waypoints[index];
        }

        /// <summary>
        /// Comprueba si algún segmento de esta ruta intersecta con alguna zona de obstáculo.
        /// </summary>
        public bool ValidateRouteAgainstObstacles(List<AmbientObstacleZone> obstacles, out string violationMessage)
        {
            violationMessage = null;
            if (waypoints == null || waypoints.Count < 2 || obstacles == null || obstacles.Count == 0) return true;

            for (int i = 0; i < waypoints.Count - 1; i++)
            {
                var wp0 = waypoints[i];
                var wp1 = waypoints[i + 1];
                if (wp0 == null || wp1 == null) continue;

                Vector2 p0 = wp0.position;
                Vector2 p1 = wp1.position;

                foreach (var obs in obstacles)
                {
                    if (obs == null) continue;
                    if (obs.IntersectsSegment(p0, p1))
                    {
                        violationMessage = $"Ruta '{pathName}': Segmento {i} ({p0} -> {p1}) intersecta con obstáculo '{obs.zoneName}' ({obs.bounds}).";
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
