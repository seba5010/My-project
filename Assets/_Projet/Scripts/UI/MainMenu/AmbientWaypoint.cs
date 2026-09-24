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

    [Serializable]
    public class AmbientWaypoint
    {
        [Tooltip("Posición en coordenadas locales del Canvas")]
        public Vector2 position;

        [Tooltip("Tiempo de pausa al llegar a este waypoint (segundos)")]
        public float pauseDuration = 0f;

        [Tooltip("Acción a ejecutar durante la pausa")]
        public AmbientAction actionOnArrival = AmbientAction.Idle;

        public AmbientWaypoint(Vector2 pos, float pause = 0f, AmbientAction action = AmbientAction.Idle)
        {
            position = pos;
            pauseDuration = pause;
            actionOnArrival = action;
        }
    }
}
