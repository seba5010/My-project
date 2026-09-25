using System;
using UnityEngine;

namespace VillaDelChef.UI.MainMenu
{
    public enum AmbientAction
    {
        Walk,
        Idle,
        Think,
        Celebrate
    }

    /// <summary>
    /// Tipo de waypoint en la coreografía peatonal (Fase 7.UI.C.1F / 7.UI.C.2).
    /// Transit: punto de curvatura o paso continuo sin pausas, sin cambio a Idle, sin reinicio de ciclo de caminata.
    /// Stop: punto intencional de parada donde el actor detiene su marcha, pasa a Idle y espera pauseDuration.
    /// </summary>
    public enum AmbientWaypointType
    {
        Transit,
        Stop
    }

    [Serializable]
    public class AmbientWaypoint
    {
        [Tooltip("Posición en coordenadas locales del Canvas")]
        public Vector2 position;

        [Tooltip("Tipo de waypoint: Transit (paso continuo) o Stop (detención intencional)")]
        public AmbientWaypointType waypointType = AmbientWaypointType.Transit;

        [Tooltip("Tiempo de pausa al llegar a este waypoint (segundos, solo aplica si es Stop o pauseDuration > 0)")]
        public float pauseDuration = 0f;

        [Tooltip("Acción a ejecutar durante la pausa")]
        public AmbientAction actionOnArrival = AmbientAction.Idle;

        /// <summary>
        /// Determina si este waypoint debe pausar al personaje y cambiar a Idle.
        /// Un Transit Waypoint NUNCA pausa ni cambia a Idle.
        /// </summary>
        public bool shouldPause => waypointType == AmbientWaypointType.Stop || pauseDuration > 0.001f;

        public AmbientWaypoint()
        {
            position = Vector2.zero;
            waypointType = AmbientWaypointType.Transit;
            pauseDuration = 0f;
            actionOnArrival = AmbientAction.Idle;
        }

        public AmbientWaypoint(Vector2 pos)
        {
            position = pos;
            waypointType = AmbientWaypointType.Transit;
            pauseDuration = 0f;
            actionOnArrival = AmbientAction.Idle;
        }

        public AmbientWaypoint(Vector2 pos, float pause, AmbientAction action = AmbientAction.Idle)
        {
            position = pos;
            pauseDuration = pause;
            actionOnArrival = action;
            waypointType = (pause > 0.001f) ? AmbientWaypointType.Stop : AmbientWaypointType.Transit;
        }

        public AmbientWaypoint(Vector2 pos, AmbientWaypointType type, float pause = 0f, AmbientAction action = AmbientAction.Idle)
        {
            position = pos;
            waypointType = type;
            pauseDuration = pause;
            actionOnArrival = action;
        }
    }
}
