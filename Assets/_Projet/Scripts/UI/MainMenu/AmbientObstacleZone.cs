using System;
using UnityEngine;

namespace VillaDelChef.UI.MainMenu
{
    /// <summary>
    /// Delimita una zona no caminable u obstáculo en el Main Menu (Fase 7.UI.C.2).
    /// Define volúmenes ocupados (fuente de agua, monumentos, kioscos, mobiliario urbano)
    /// contra los cuales se auditan los segmentos de las rutas peatonales.
    /// </summary>
    [Serializable]
    public class AmbientObstacleZone
    {
        public string zoneName = "Obstacle";

        [Tooltip("Rectángulo delimitador en coordenadas locales del Canvas (X, Y, Ancho, Alto)")]
        public Rect bounds;

        public AmbientObstacleZone()
        {
            zoneName = "Obstacle";
            bounds = Rect.zero;
        }

        public AmbientObstacleZone(string name, Rect rect)
        {
            zoneName = name;
            bounds = rect;
        }

        public AmbientObstacleZone(string name, float x, float y, float width, float height)
        {
            zoneName = name;
            bounds = new Rect(x, y, width, height);
        }

        /// <summary>
        /// Comprueba si un punto dado está dentro de la zona de obstáculo.
        /// </summary>
        public bool ContainsPoint(Vector2 point)
        {
            return bounds.Contains(point);
        }

        /// <summary>
        /// Comprueba si un segmento de línea (p0 -> p1) atraviesa este obstáculo.
        /// </summary>
        public bool IntersectsSegment(Vector2 p0, Vector2 p1)
        {
            // 1. Si algún punto extremo está dentro del rectángulo, hay intersección directa
            if (bounds.Contains(p0) || bounds.Contains(p1)) return true;

            // 2. Comprobar si el segmento intersecta alguno de los 4 bordes del rectángulo
            Vector2 tl = new Vector2(bounds.xMin, bounds.yMax);
            Vector2 tr = new Vector2(bounds.xMax, bounds.yMax);
            Vector2 bl = new Vector2(bounds.xMin, bounds.yMin);
            Vector2 br = new Vector2(bounds.xMax, bounds.yMin);

            if (LineSegmentsIntersect(p0, p1, tl, tr)) return true;
            if (LineSegmentsIntersect(p0, p1, tr, br)) return true;
            if (LineSegmentsIntersect(p0, p1, br, bl)) return true;
            if (LineSegmentsIntersect(p0, p1, bl, tl)) return true;

            return false;
        }

        private static bool CCW(Vector2 a, Vector2 b, Vector2 c)
        {
            return (c.y - a.y) * (b.x - a.x) > (b.y - a.y) * (c.x - a.x);
        }

        private static bool LineSegmentsIntersect(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            return CCW(a, c, d) != CCW(b, c, d) && CCW(a, b, c) != CCW(a, b, d);
        }
    

        /// <summary>
        /// Verifica si un punto (waypoint) dado está dentro de los límites de esta zona de obstáculo.
        /// </summary>
        public bool WaypointInObstacle(Vector2 wpPos)
        {
            return bounds.Contains(wpPos);
        }
    }
}
