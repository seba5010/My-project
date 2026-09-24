using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.UI.MainMenu
{
    /// <summary>
    /// Define una ruta peatonal predefinida para personajes ambientales en el Main Menu.
    /// Evita que los personajes caminen sobre agua, tejados, botones o elementos fuera de lugar.
    /// </summary>
    [System.Serializable]
    public class AmbientPath
    {
        public string pathName = "Path";
        public List<AmbientWaypoint> waypoints = new List<AmbientWaypoint>();
        public float defaultSpeed = 65f;

        public int Count => waypoints != null ? waypoints.Count : 0;

        public AmbientWaypoint GetWaypoint(int index)
        {
            if (waypoints == null || index < 0 || index >= waypoints.Count) return null;
            return waypoints[index];
        }
    }
}
