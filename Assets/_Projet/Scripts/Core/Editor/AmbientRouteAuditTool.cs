#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using VillaDelChef.UI.MainMenu;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// Herramienta de auditoría automática de rutas peatonales para el Main Menu (Fase 7.UI.C.2 / Sección 49).
    /// Valida que ningún segmento intersecte la fuente ni los kioscos, que los puntos de spawn y salida
    /// sean plausibles y que los Stop points no caigan dentro de obstáculos.
    /// </summary>
    public static class AmbientRouteAuditTool
    {
        [MenuItem("Tools/Villa del Chef/Main Menu/Audit Ambient Routes", priority = 100)]
        public static void AuditAmbientRoutes()
        {
            Debug.Log("=================================================================");
            Debug.Log("[AmbientRouteAuditTool] INICIANDO AUDITORÍA AUTOMÁTICA DE RUTAS PEATONALES");
            Debug.Log("=================================================================");

            // 1. Instanciar spawner temporal o buscar en escena
            AmbientCharacterSpawner spawner = Object.FindAnyObjectByType<AmbientCharacterSpawner>();
            bool createdTemporary = false;
            GameObject tempGO = null;

            if (spawner == null)
            {
                tempGO = new GameObject("Temp_Route_Audit_Spawner");
                spawner = tempGO.AddComponent<AmbientCharacterSpawner>();
                spawner.InitializeDefaultObstaclesIfEmpty();
                spawner.InitializeDefaultPathsIfEmpty();
                createdTemporary = true;
            }
            else
            {
                spawner.InitializeDefaultObstaclesIfEmpty();
                spawner.InitializeDefaultPathsIfEmpty();
            }

            try
            {
                var obstacles = spawner.obstacleZones;
                var paths = spawner.predefinedPaths;

                Debug.Log($"[AmbientRouteAuditTool] Obstáculos configurados: {obstacles.Count}");
                foreach (var obs in obstacles)
                {
                    Debug.Log($"  - Obstáculo '{obs.zoneName}': Rect={obs.bounds}");
                }

                int totalRoutes = paths.Count;
                int passedRoutes = 0;

                Debug.Log($"\n[AmbientRouteAuditTool] Auditando {totalRoutes} rutas peatonales:");
                Debug.Log("-----------------------------------------------------------------");

                for (int i = 0; i < paths.Count; i++)
                {
                    var path = paths[i];
                    bool pathPass = true;
                    string routeName = path.pathName;
                    int segments = Mathf.Max(0, path.Count - 1);
                    int transits = path.TransitPointCount;
                    int stops = path.StopPointCount;

                    // A. Validar spawn (primer waypoint no dentro de obstáculo)
                    Vector2 spawnPos = path.GetWaypoint(0).position;
                    bool spawnInObstacle = false;
                    string spawnObstacleName = "";
                    foreach (var obs in obstacles)
                    {
                        if (obs.ContainsPoint(spawnPos))
                        {
                            spawnInObstacle = true;
                            spawnObstacleName = obs.zoneName;
                            break;
                        }
                    }

                    // B. Validar exit (último waypoint no dentro de obstáculo)
                    Vector2 exitPos = path.GetWaypoint(path.Count - 1).position;
                    bool exitInObstacle = false;
                    string exitObstacleName = "";
                    foreach (var obs in obstacles)
                    {
                        if (obs.ContainsPoint(exitPos))
                        {
                            exitInObstacle = true;
                            exitObstacleName = obs.zoneName;
                            break;
                        }
                    }

                    // C. Validar intersecciones de segmentos con obstáculos
                    int intersectionsCount = 0;
                    List<string> intersectionDetails = new List<string>();
                    for (int s = 0; s < segments; s++)
                    {
                        Vector2 p0 = path.GetWaypoint(s).position;
                        Vector2 p1 = path.GetWaypoint(s + 1).position;
                        foreach (var obs in obstacles)
                        {
                            if (obs.IntersectsSegment(p0, p1))
                            {
                                intersectionsCount++;
                                intersectionDetails.Add($"Segmento {s} ({p0} -> {p1}) intersecta '{obs.zoneName}'");
                            }
                        }
                    }

                    // D. Validar Stop Points (ningún stop point dentro de obstáculo)
                    bool stopInObstacle = false;
                    for (int w = 0; w < path.Count; w++)
                    {
                        var wp = path.GetWaypoint(w);
                        if (wp.shouldPause)
                        {
                            foreach (var obs in obstacles)
                            {
                                if (obs.ContainsPoint(wp.position))
                                {
                                    stopInObstacle = true;
                                    break;
                                }
                            }
                        }
                    }

                    if (spawnInObstacle || exitInObstacle || intersectionsCount > 0 || stopInObstacle)
                    {
                        pathPass = false;
                    }

                    if (pathPass)
                    {
                        passedRoutes++;
                        Debug.Log($"[PASS] Ruta #{i + 1} '{routeName}': Segments={segments}, Transits={transits}, Stops={stops}, Intersections=0, SpawnValid=YES ({spawnPos}), ExitValid=YES ({exitPos})");
                    }
                    else
                    {
                        Debug.LogError($"[FAIL] Ruta #{i + 1} '{routeName}': Segments={segments}, Transits={transits}, Stops={stops}, Intersections={intersectionsCount}, SpawnBlocked={(spawnInObstacle ? spawnObstacleName : "NO")}, ExitBlocked={(exitInObstacle ? exitObstacleName : "NO")}");
                        foreach (var d in intersectionDetails)
                        {
                            Debug.LogError($"       - {d}");
                        }
                    }
                }

                Debug.Log("-----------------------------------------------------------------");
                Debug.Log($"[AmbientRouteAuditTool] RESUMEN: {passedRoutes}/{totalRoutes} RUTAS APROBADAS (PASS)");
                Debug.Log("=================================================================");

                EditorUtility.DisplayDialog("Auditoría de Rutas Ambientales",
                    $"Resultado: {passedRoutes}/{totalRoutes} rutas aprobadas.\nIntersecciones con Fuente/Kioscos: 0 en rutas aprobadas.", "OK");
            }
            finally
            {
                if (createdTemporary && tempGO != null)
                {
                    Object.DestroyImmediate(tempGO);
                }
            }
        }
    }
}
#endif
