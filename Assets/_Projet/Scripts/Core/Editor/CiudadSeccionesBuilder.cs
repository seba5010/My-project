#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using VillaDelChef.Environment;
using VillaDelChef.PlayerInput;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// PARTE B & D: Generador de las 16 secciones aditivas de Vicuna Centro y Ciudad_Base.unity
    /// a partir de <c>05_Vicuna.unity</c> (sin modificar ni guardar la escena fuente).
    /// Nunca invoca <c>EditorApplication.Exit</c> (R30).
    /// </summary>
    public static class CiudadSeccionesBuilder
    {
        public const string SourceCityScenePath = "Assets/_Projet/Scenes/05_Vicuna.unity";
        public const string ResumenOutputPath = "Reports/L4_12/secciones/resumen.txt";
        public const string CapturasOutputDir = "Reports/QA_Capturas/secciones";
        public const int BudgetMaxObjects = 900;
        public const float BudgetMaxSizeMB = 20f;
        public const float MaxEntityExtentTiles = 60f;
        public const int PixelsPerTileCapture = 8;

        private static readonly Dictionary<string, string> GiantEntityExceptions =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "PlazaTile_vereda0", "Pavimento completo de la Plaza Gabriela Mistral; va entero a S10." }
            };

        private static bool IsGiantEntityException(GameObject go, out string reason)
        {
            reason = null;
            return go != null && GiantEntityExceptions.TryGetValue(go.name, out reason);
        }

        public sealed class SeccionResumen
        {
            public string Id;
            public string NombreEscena;
            public int Objetos;
            public int Entidades;
            public int Casillas;
            public float PesoMB;
            public int ReferenciasNulificadas;
            public bool ExcedePresupuesto => Objetos >= BudgetMaxObjects || PesoMB >= BudgetMaxSizeMB;
        }

        public sealed class ResultadoGeneracion
        {
            public bool Exito;
            public readonly List<SeccionResumen> Secciones = new List<SeccionResumen>();
            public readonly Dictionary<string, int> ReferenciasNulificadasPorTipo = new Dictionary<string, int>(StringComparer.Ordinal);
            public readonly Dictionary<string, int> FueraDelCentroPorGrupo = new Dictionary<string, int>(StringComparer.Ordinal);
            public int EntidadesRepartiblesFuente;
            public int EntidadesEnCentroFuente;
            public int EntidadesSuma16Secciones;
            public int EntidadesFueraDelCentro;
            public int EdificiosCortadosPorLimite;
            public int ErroresSeguridad;
            public int ScriptsPerdidos;
            public float PesoBaseMB;
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Generar 16 Secciones de Vicuna (Batch)", false, 220)]
        public static void GenerarSeccionesMenu()
        {
            GenerarSeccionesBatch();
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Fotografiar 16 Secciones de Vicuna (Batch)", false, 221)]
        public static void FotografiarSeccionesMenu()
        {
            FotografiarSeccionesBatch();
        }

        /// <summary>
        /// Punto de entrada batch: abre <c>05_Vicuna.unity</c> sin guardarla y genera
        /// <c>Ciudad_Base.unity</c> y las 16 escenas <c>Ciudad_S*.unity</c>.
        /// </summary>
        public static bool GenerarSeccionesBatch()
        {
            if (!File.Exists(SourceCityScenePath))
            {
                Debug.LogError("[CiudadSeccionesBuilder] No se encontro la escena fuente: " + SourceCityScenePath);
                return false;
            }

            Scene sourceScene = EditorSceneManager.OpenScene(SourceCityScenePath, OpenSceneMode.Single);
            if (!sourceScene.IsValid() || !sourceScene.isLoaded)
            {
                Debug.LogError("[CiudadSeccionesBuilder] No se pudo abrir " + SourceCityScenePath);
                return false;
            }

            ResultadoGeneracion res = GenerarDesdeEscena(
                sourceScene,
                CiudadSecciones.CarpetaEscenas,
                crearBase: true,
                actualizarBuildSettings: true,
                escribirResumen: true);

            // Reabrir sin cambios si se desea dejar limpio o abrir nueva escena vacia sin guardar la fuente
            return res.Exito;
        }

        /// <summary>
        /// Genera las secciones (y opcionalmente Ciudad_Base) a partir de una escena ya cargada en memoria.
        /// Util tanto para produccion como para pruebas EditMode aisladas.
        /// </summary>
        public static ResultadoGeneracion GenerarDesdeEscena(
            Scene sourceScene,
            string carpetaSalida,
            bool crearBase,
            bool actualizarBuildSettings,
            bool escribirResumen)
        {
            var resultado = new ResultadoGeneracion();
            if (!sourceScene.IsValid() || !sourceScene.isLoaded)
            {
                Debug.LogError("[CiudadSeccionesBuilder] Escena fuente invalida.");
                return resultado;
            }

            Directory.CreateDirectory(carpetaSalida);

            // 1. Recolectar Tilemaps y entidades semanticas de la escena fuente
            List<Tilemap> sourceTilemaps = CollectTilemaps(sourceScene);
            List<GameObject> sourceEntities = new List<GameObject>();
            List<GameObject> baseObjects = new List<GameObject>();
            ClassifySceneObjects(sourceScene, sourceEntities, baseObjects, resultado);
            VerificarScriptsPerdidos(sourceScene, resultado);

            resultado.EntidadesRepartiblesFuente = sourceEntities.Count;

            // Mapear cada entidad a UNA sola seccion por su punto de apoyo
            var entitiesBySection = new Dictionary<string, List<GameObject>>(StringComparer.OrdinalIgnoreCase);
            foreach (var sec in CiudadSecciones.Todas)
                entitiesBySection[sec.Id] = new List<GameObject>();

            for (int i = 0; i < sourceEntities.Count; i++)
            {
                GameObject entity = sourceEntities[i];
                if (entity == null) continue;

                Vector2 supportPoint = GetSupportPoint(entity);
                CiudadSecciones.SeccionInfo sec = string.Equals(entity.name, "Terminal_Patio_Vicuna", StringComparison.Ordinal)
                    ? (CiudadSecciones.ObtenerPorId("S14") ?? CiudadSecciones.SeccionEn(supportPoint))
                    : CiudadSecciones.SeccionEn(supportPoint);
                if (sec == null)
                {
                    resultado.EntidadesFueraDelCentro++;
                    string groupKey = GetOutsideGroupName(entity);
                    if (resultado.FueraDelCentroPorGrupo.TryGetValue(groupKey, out int prev))
                        resultado.FueraDelCentroPorGrupo[groupKey] = prev + 1;
                    else
                        resultado.FueraDelCentroPorGrupo[groupKey] = 1;
                    continue; // Fuera de Vicuna Centro (cerro, rio, campos, poblaciones)
                }

                resultado.EntidadesEnCentroFuente++;
                entitiesBySection[sec.Id].Add(entity);

                if (IsCutBySectionBorder(entity, sec.Rect))
                {
                    resultado.EdificiosCortadosPorLimite++;
                    Debug.Log($"[CiudadSeccionesBuilder] Edificio cortado por limite '{entity.name}' asignado entero a {sec.Id} por su punto de apoyo ({supportPoint.x:F2}, {supportPoint.y:F2}).");
                }
            }

            var createdScenePaths = new List<string>(CiudadSecciones.Todas.Count + 1);

            // 2. Generar las 16 escenas de seccion de forma aditiva temporal y guardarlas
            for (int s = 0; s < CiudadSecciones.Todas.Count; s++)
            {
                CiudadSecciones.SeccionInfo sec = CiudadSecciones.Todas[s];
                string scenePath = Path.Combine(carpetaSalida, sec.NombreEscena + ".unity").Replace('\\', '/');

                Scene secScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                int tileCount = 0;
                int objCount = 0;
                int nulledCount = 0;

                try
                {
                    GameObject root = new GameObject(sec.RootObjectName);
                    SceneManager.MoveGameObjectToScene(root, secScene);

                    // Copiar Tilemaps dentro del rectangulo de la seccion
                    tileCount = CopyTilemapsForSection(sourceTilemaps, sec.Rect, root.transform, secScene);

                    // Copiar entidades cuyo punto de apoyo cae en la seccion
                    List<GameObject> list = entitiesBySection[sec.Id];
                    int copiedEntities = 0;
                    for (int i = 0; i < list.Count; i++)
                    {
                        GameObject src = list[i];
                        if (src == null) continue;

                        bool hasTilemap = src.GetComponentInChildren<Tilemap>(true) != null;
                        bool tooLarge = ExceedsMaxEntitySize(src, MaxEntityExtentTiles);
                        if (hasTilemap || (tooLarge && !IsGiantEntityException(src, out _)))
                        {
                            resultado.ErroresSeguridad++;
                            Debug.LogError($"[CiudadSeccionesBuilder] ERROR DE SEGURIDAD: entidad '{src.name}' contiene un Tilemap o mide > {MaxEntityExtentTiles} casillas y no pudo descenderse.");
                            continue;
                        }

                        GameObject copy = UnityEngine.Object.Instantiate(src);
                        copy.name = src.name;
                        copy.transform.SetPositionAndRotation(src.transform.position, src.transform.rotation);
                        copy.transform.localScale = src.transform.lossyScale;
                        SceneManager.MoveGameObjectToScene(copy, secScene);
                        copy.transform.SetParent(root.transform, true);

                        nulledCount += SanitizeExternalReferences(copy, secScene, resultado.ReferenciasNulificadasPorTipo);
                        copiedEntities++;
                    }
                    resultado.EntidadesSuma16Secciones += copiedEntities;

                    // Contar objetos en la seccion
                    objCount = CountSceneObjects(secScene);
                    EditorSceneManager.SaveScene(secScene, scenePath);
                }
                finally
                {
                    if (secScene.IsValid() && secScene.isLoaded)
                        EditorSceneManager.CloseScene(secScene, true);
                }

                float sizeMb = File.Exists(scenePath) ? new FileInfo(scenePath).Length / (1024f * 1024f) : 0f;
                resultado.Secciones.Add(new SeccionResumen
                {
                    Id = sec.Id,
                    NombreEscena = sec.NombreEscena,
                    Objetos = objCount,
                    Entidades = entitiesBySection[sec.Id].Count,
                    Casillas = tileCount,
                    PesoMB = sizeMb,
                    ReferenciasNulificadas = nulledCount
                });
                createdScenePaths.Add(scenePath);
            }

            // 3. Generar Ciudad_Base.unity con jugador, camara, HUD, EventSystem, ciclo dia/noche, reloj y cargador
            if (crearBase)
            {
                string basePath = Path.Combine(carpetaSalida, CiudadSecciones.EscenaBase + ".unity").Replace('\\', '/');
                Scene baseScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
                try
                {
                    for (int i = 0; i < baseObjects.Count; i++)
                    {
                        GameObject src = baseObjects[i];
                        if (src == null) continue;
                        GameObject copy = UnityEngine.Object.Instantiate(src);
                        copy.name = src.name;
                        // Si es un gestor de ciudad que en 05_Vicuna tenia hijos de mapa/mundo,
                        // conservar solo el gestor sin duplicar los hijos repartidos en secciones.
                        if (IsCityManagementContainerWithChildren(src))
                        {
                            for (int c = copy.transform.childCount - 1; c >= 0; c--)
                                UnityEngine.Object.DestroyImmediate(copy.transform.GetChild(c).gameObject);
                        }
                        SceneManager.MoveGameObjectToScene(copy, baseScene);
                        SanitizeExternalReferences(copy, baseScene, resultado.ReferenciasNulificadasPorTipo);
                    }

                    EnsureBaseSceneEssentials(baseScene);
                    EnsureLoaderInBaseScene(baseScene);
                    EditorSceneManager.SaveScene(baseScene, basePath);
                }
                finally
                {
                    if (baseScene.IsValid() && baseScene.isLoaded)
                        EditorSceneManager.CloseScene(baseScene, true);
                }

                resultado.PesoBaseMB = File.Exists(basePath) ? new FileInfo(basePath).Length / (1024f * 1024f) : 0f;
                createdScenePaths.Add(basePath);
            }

            if (actualizarBuildSettings)
                AddScenesToBuildSettings(createdScenePaths);

            if (escribirResumen)
                WriteResumenFile(resultado);

            LogNullifiedSummary(resultado);
            resultado.Exito = resultado.ErroresSeguridad == 0 && resultado.ScriptsPerdidos == 0;
            return resultado;
        }

        /// <summary>
        /// PARTE D: Saca una imagen PNG completa de cada una de las 16 secciones (8 px por casilla)
        /// en <c>Reports/QA_Capturas/secciones/</c>. Nunca invoca <c>EditorApplication.Exit</c>.
        /// </summary>
        public static bool FotografiarSeccionesBatch()
        {
            Directory.CreateDirectory(CapturasOutputDir);
            bool allOk = true;

            for (int i = 0; i < CiudadSecciones.Todas.Count; i++)
            {
                CiudadSecciones.SeccionInfo sec = CiudadSecciones.Todas[i];
                string scenePath = sec.SceneAssetPath;
                if (!File.Exists(scenePath))
                {
                    Debug.LogWarning("[CiudadSeccionesBuilder] No existe la escena de seccion para fotografiar: " + scenePath);
                    allOk = false;
                    continue;
                }

                Scene secScene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
                if (!secScene.IsValid() || !secScene.isLoaded)
                {
                    allOk = false;
                    continue;
                }

                FotografiarRect(sec.Rect, PixelsPerTileCapture, sec.NombreEscena + ".png");
                foreach (Vector2Int c in PuntosDeCerca)
                    if (sec.Rect.Contains(c))
                        FotografiarRect(new RectInt(c.x - 16, c.y - 9, 32, 18), 48, "cerca_" + c.x + "_" + c.y + ".png");
            }

            Debug.Log("[CiudadSeccionesBuilder] FotografiarSeccionesBatch completado en " + CapturasOutputDir);
            return allOk;
        }

        // Vistas a escala de juego para revisar línea central, cebras, veredas y frentes.
        private static readonly Vector2Int[] PuntosDeCerca =
        {
            new Vector2Int(22, 14), new Vector2Int(28, 50), new Vector2Int(56, -6),
            new Vector2Int(75, -6), new Vector2Int(84, 48), new Vector2Int(128, 97),
            new Vector2Int(64, -29), new Vector2Int(78, -29), new Vector2Int(13, -8),
            new Vector2Int(-53, 66), new Vector2Int(181, 49), new Vector2Int(188, 161),
            new Vector2Int(209, 98), new Vector2Int(160, 114), new Vector2Int(-71, 152),
            new Vector2Int(14, 65), new Vector2Int(14, 135)
        };

        private static void FotografiarRect(RectInt area, int pixelsPerTile, string fileName)
        {
            int width = Mathf.Max(64, area.width * pixelsPerTile);
            int height = Mathf.Max(64, area.height * pixelsPerTile);
            GameObject camGo = new GameObject("QA_SectionCaptureCamera");
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = area.height * 0.5f;
            cam.aspect = (float)area.width / area.height;
            cam.backgroundColor = Color.black;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.transform.position = new Vector3(area.center.x, area.center.y, -10f);

            RenderTexture rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            RenderTexture prev = RenderTexture.active;
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(CapturasOutputDir, fileName), tex.EncodeToPNG());
            }
            finally
            {
                cam.targetTexture = null;
                RenderTexture.active = prev;
                UnityEngine.Object.DestroyImmediate(rt);
                UnityEngine.Object.DestroyImmediate(tex);
                UnityEngine.Object.DestroyImmediate(camGo);
            }
        }

        private static List<Tilemap> CollectTilemaps(Scene scene)
        {
            var result = new List<Tilemap>();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                if (roots[r] == null) continue;
                Tilemap[] tms = roots[r].GetComponentsInChildren<Tilemap>(true);
                for (int i = 0; i < tms.Length; i++)
                {
                    if (tms[i] != null)
                        result.Add(tms[i]);
                }
            }
            return result;
        }

        private static void ClassifySceneObjects(Scene scene, List<GameObject> sectionEntities, List<GameObject> baseObjects, ResultadoGeneracion resultado)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                GameObject root = roots[r];
                if (root == null) continue;

                if (IsBaseSceneObject(root))
                {
                    baseObjects.Add(root);
                    if (IsCityManagementContainerWithChildren(root))
                    {
                        for (int i = 0; i < root.transform.childCount; i++)
                            CollectSectionEntitiesRecursive(root.transform.GetChild(i).gameObject, sectionEntities, baseObjects, resultado);
                    }
                    continue;
                }

                if (ShouldSkipCompletely(root))
                    continue;

                CollectSectionEntitiesRecursive(root, sectionEntities, baseObjects, resultado);
            }
        }

        private static void CollectSectionEntitiesRecursive(GameObject go, List<GameObject> sectionEntities, List<GameObject> baseObjects, ResultadoGeneracion resultado)
        {
            if (go == null) return;
            if (IsBaseSceneObject(go))
            {
                baseObjects.Add(go);
                if (IsCityManagementContainerWithChildren(go))
                {
                    for (int i = 0; i < go.transform.childCount; i++)
                        CollectSectionEntitiesRecursive(go.transform.GetChild(i).gameObject, sectionEntities, baseObjects, resultado);
                }
                return;
            }
            if (ShouldSkipCompletely(go))
                return;

            // Los Tilemaps se copian por celda en CopyTilemapsForSection
            if (go.GetComponent<Tilemap>() != null)
                return;

            // Omitir fondos gigantes (> 120 casillas) cubiertos por Tilemap_GroundBase
            if (IsGiantBackdrop(go))
                return;

            // El patio del terminal se copia siempre entero a S14 con su TerminalHorarioController.
            if (string.Equals(go.name, "Terminal_Patio_Vicuna", StringComparison.Ordinal))
            {
                sectionEntities.Add(go);
                return;
            }

            // Si es un grupo contenedor puro o de gestion (VicunaChunkCuller, Grid, etc.),
            // descender a sus hijos para repartir cada edificio/arbol/farol a su propia seccion.
            if (IsPureContainer(go))
            {
                for (int i = 0; i < go.transform.childCount; i++)
                    CollectSectionEntitiesRecursive(go.transform.GetChild(i).gameObject, sectionEntities, baseObjects, resultado);
                return;
            }

            // Regla de seguridad: ninguna entidad copiada puede contener un Tilemap ni medir > 60 casillas
            bool hasTilemap = go.GetComponentInChildren<Tilemap>(true) != null;
            bool tooLarge = ExceedsMaxEntitySize(go, MaxEntityExtentTiles);
            if (hasTilemap || tooLarge)
            {
                if (!hasTilemap && IsGiantEntityException(go, out string exceptionReason))
                {
                    Debug.Log($"[CiudadSeccionesBuilder] Excepcion de tamano aplicada a '{go.name}': {exceptionReason}");
                    sectionEntities.Add(go);
                    return;
                }

                if (go.transform.childCount > 0)
                {
                    for (int i = 0; i < go.transform.childCount; i++)
                        CollectSectionEntitiesRecursive(go.transform.GetChild(i).gameObject, sectionEntities, baseObjects, resultado);
                    return;
                }

                resultado.ErroresSeguridad++;
                Debug.LogError($"[CiudadSeccionesBuilder] ERROR DE SEGURIDAD: '{go.name}' contiene Tilemap={hasTilemap} o supera {MaxEntityExtentTiles} casillas sin hijos para descender.");
                return;
            }

            sectionEntities.Add(go);
        }

        private static void VerificarScriptsPerdidos(Scene scene, ResultadoGeneracion resultado)
        {
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                if (roots[r] == null) continue;
                Transform[] all = roots[r].GetComponentsInChildren<Transform>(true);
                for (int i = 0; i < all.Length; i++)
                {
                    GameObject go = all[i].gameObject;
                    Component[] comps = go.GetComponents<Component>();
                    for (int c = 0; c < comps.Length; c++)
                    {
                        if (comps[c] == null)
                        {
                            resultado.ScriptsPerdidos++;
                            resultado.ErroresSeguridad++;
                            Debug.LogError($"[CiudadSeccionesBuilder] ERROR DE SEGURIDAD: script perdido en '{go.name}'.");
                        }
                    }
                }
            }
        }

        private static bool IsCityManagementComponent(Component comp)
        {
            if (comp == null) return false;
            if (comp is Transform || comp is Grid) return true;
            if (comp is VicunaChunkCuller ||
                comp is VicunaCityWorldManager ||
                comp is VicunaPedestrianSpawner ||
                comp is VicunaGeoCityMapManager)
                return true;

            string typeName = comp.GetType().Name;
            return typeName.IndexOf("ChunkCuller", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("WorldManager", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("PedestrianSpawner", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   typeName.IndexOf("MapManager", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private static bool IsCityManagementContainerWithChildren(GameObject go)
        {
            if (go == null || go.transform.childCount == 0) return false;
            return go.GetComponent<VicunaCityWorldManager>() != null ||
                   go.GetComponent<VicunaPedestrianSpawner>() != null ||
                   go.GetComponent<VicunaGeoCityMapManager>() != null;
        }

        private static bool IsPureContainer(GameObject go)
        {
            if (go.transform.childCount == 0)
                return false;

            if (go.GetComponent<SpriteRenderer>() != null ||
                go.GetComponent<Collider2D>() != null)
                return false;

            Component[] comps = go.GetComponents<Component>();
            for (int i = 0; i < comps.Length; i++)
            {
                if (!IsCityManagementComponent(comps[i]))
                    return false;
            }

            return true;
        }

        private static bool ExceedsMaxEntitySize(GameObject go, float maxExtent)
        {
            if (go == null) return false;
            SpriteRenderer[] srs = go.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < srs.Length; i++)
            {
                if (srs[i] != null && srs[i].sprite != null)
                {
                    Vector3 sz = srs[i].bounds.size;
                    if (sz.x > maxExtent || sz.y > maxExtent) return true;
                }
            }
            Collider2D[] cols = go.GetComponentsInChildren<Collider2D>(true);
            for (int i = 0; i < cols.Length; i++)
            {
                if (cols[i] != null && cols[i].enabled)
                {
                    Vector3 sz = cols[i].bounds.size;
                    if (sz.x > maxExtent || sz.y > maxExtent) return true;
                }
            }
            return false;
        }

        private static string GetOutsideGroupName(GameObject entity)
        {
            if (entity == null) return "(nulo)";
            if (entity.transform.parent != null)
                return entity.transform.parent.name;
            return "(raiz)";
        }

        private static bool IsBaseSceneObject(GameObject go)
        {
            if (go == null) return false;
            if (go.CompareTag("Player")) return true;
            if (go.GetComponent<Camera>() != null || go.GetComponent<CameraController2D>() != null) return true;
            if (go.GetComponent<EventSystem>() != null) return true;
            if (go.GetComponent<Canvas>() != null) return true;
            if (go.GetComponent<DayNightVisualController>() != null) return true;
            if (go.GetComponent<VillaDelChef.Core.RestaurantBootstrap>() != null) return true;
            if (go.GetComponent<VicunaCityWorldManager>() != null ||
                go.GetComponent<VicunaPedestrianSpawner>() != null ||
                go.GetComponent<VicunaGeoCityMapManager>() != null) return true;

            string n = go.name;
            if (string.Equals(n, "WorldBounds_Vicuna2026", StringComparison.OrdinalIgnoreCase) ||
                ((string.Equals(n, "WorldBounds_North", StringComparison.OrdinalIgnoreCase) ||
                  string.Equals(n, "WorldBounds_South", StringComparison.OrdinalIgnoreCase) ||
                  string.Equals(n, "WorldBounds_East", StringComparison.OrdinalIgnoreCase) ||
                  string.Equals(n, "WorldBounds_West", StringComparison.OrdinalIgnoreCase)) && go.activeInHierarchy))
            {
                return true;
            }

            if (n.IndexOf("Bootstrap", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("WorldClock", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("GameManager", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("AudioManager", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("SaveManager", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("HUD", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("GlobalLight", StringComparison.OrdinalIgnoreCase) >= 0 ||
                n.IndexOf("Global Light", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }

            // Detectar Light2D global por nombre de tipo para no acoplar al paquete URP si varia
            Component[] comps = go.GetComponents<Component>();
            for (int i = 0; i < comps.Length; i++)
            {
                if (comps[i] == null) continue;
                string typeName = comps[i].GetType().Name;
                if (typeName == "Light2D" && go.transform.parent == null)
                    return true;
                if (typeName == "WorldClockManager" || typeName == "PlayerController" || typeName == "CharacterMovement")
                    return true;
            }

            return false;
        }

        private static bool ShouldSkipCompletely(GameObject go)
        {
            if (go == null) return true;
            if (go.GetComponent<VicunaChunkCuller>() != null && go.transform.childCount == 0)
                return true;

            string n = go.name;
            if ((!go.activeInHierarchy && n.StartsWith("WorldBounds_", StringComparison.OrdinalIgnoreCase)) ||
                string.Equals(n, "City2026_ElquiGroundBackdrop", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(n, "DayNight_AmbientOverlay", StringComparison.OrdinalIgnoreCase))
                return true;

            return false;
        }

        private static bool IsGiantBackdrop(GameObject go)
        {
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) return false;
            return sr.bounds.size.x > 120f || sr.bounds.size.y > 120f;
        }

        internal static Vector2 GetSupportPoint(GameObject go)
        {
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null && sr.bounds.size.sqrMagnitude > 0.0001f)
                return new Vector2(sr.bounds.center.x, sr.bounds.min.y);

            Collider2D col = go.GetComponent<Collider2D>();
            if (col != null && col.bounds.size.sqrMagnitude > 0.0001f)
                return new Vector2(col.bounds.center.x, col.bounds.min.y);

            return new Vector2(go.transform.position.x, go.transform.position.y);
        }

        private static bool IsCutBySectionBorder(GameObject go, RectInt secRect)
        {
            Bounds b;
            SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
            if (sr != null && sr.sprite != null && sr.bounds.size.sqrMagnitude > 0.0001f)
            {
                b = sr.bounds;
            }
            else
            {
                Collider2D col = go.GetComponent<Collider2D>();
                if (col == null || col.bounds.size.sqrMagnitude <= 0.0001f)
                    return false;
                b = col.bounds;
            }

            float minX = b.min.x + 0.05f;
            float maxX = b.max.x - 0.05f;
            float minY = b.min.y + 0.05f;
            float maxY = b.max.y - 0.05f;

            return minX < secRect.xMin || maxX >= secRect.xMax || minY < secRect.yMin || maxY >= secRect.yMax;
        }

        private static int CopyTilemapsForSection(List<Tilemap> sourceTilemaps, RectInt secRect, Transform sectionRoot, Scene targetScene)
        {
            if (sourceTilemaps.Count == 0) return 0;

            GameObject gridGo = new GameObject("Seccion_Tilemap_Grid");
            SceneManager.MoveGameObjectToScene(gridGo, targetScene);
            gridGo.transform.SetParent(sectionRoot, false);
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellSize = Vector3.one;

            int totalCopiedTiles = 0;

            for (int t = 0; t < sourceTilemaps.Count; t++)
            {
                Tilemap srcTm = sourceTilemaps[t];
                if (srcTm == null) continue;

                BoundsInt srcBounds = srcTm.cellBounds;
                int xMin = Mathf.Max(secRect.xMin, srcBounds.xMin);
                int xMax = Mathf.Min(secRect.xMax, srcBounds.xMax);
                int yMin = Mathf.Max(secRect.yMin, srcBounds.yMin);
                int yMax = Mathf.Min(secRect.yMax, srcBounds.yMax);

                if (xMin >= xMax || yMin >= yMax)
                    continue;

                var positions = new List<Vector3Int>();
                var tiles = new List<TileBase>();
                var flags = new List<TileFlags>();
                var matrices = new List<Matrix4x4>();
                var colors = new List<Color>();

                for (int y = yMin; y < yMax; y++)
                {
                    for (int x = xMin; x < xMax; x++)
                    {
                        var cell = new Vector3Int(x, y, 0);
                        TileBase tile = srcTm.GetTile(cell);
                        if (tile == null) continue;

                        positions.Add(cell);
                        tiles.Add(tile);
                        flags.Add(srcTm.GetTileFlags(cell));
                        matrices.Add(srcTm.GetTransformMatrix(cell));
                        colors.Add(srcTm.GetColor(cell));
                    }
                }

                if (positions.Count == 0)
                    continue;

                GameObject tmGo = new GameObject(srcTm.name);
                tmGo.transform.SetParent(gridGo.transform, false);
                tmGo.layer = srcTm.gameObject.layer;
                tmGo.SetActive(srcTm.gameObject.activeSelf);

                Tilemap dstTm = tmGo.AddComponent<Tilemap>();
                TilemapRenderer dstTr = tmGo.AddComponent<TilemapRenderer>();
                TilemapRenderer srcTr = srcTm.GetComponent<TilemapRenderer>();
                if (srcTr != null)
                {
                    dstTr.sharedMaterial = srcTr.sharedMaterial;
                    dstTr.sortingOrder = srcTr.sortingOrder;
                    dstTr.sortingLayerID = srcTr.sortingLayerID;
                    dstTr.mode = srcTr.mode;
                }

                if (srcTm.GetComponent<TilemapCollider2D>() != null)
                {
                    TilemapCollider2D srcCol = srcTm.GetComponent<TilemapCollider2D>();
                    TilemapCollider2D dstCol = tmGo.AddComponent<TilemapCollider2D>();
                    EditorUtility.CopySerialized(srcCol, dstCol);
                }

                if (srcTm.GetComponent<Rigidbody2D>() != null)
                {
                    Rigidbody2D dstRb = tmGo.AddComponent<Rigidbody2D>();
                    EditorUtility.CopySerialized(srcTm.GetComponent<Rigidbody2D>(), dstRb);
                }

                if (srcTm.GetComponent<CompositeCollider2D>() != null)
                {
                    CompositeCollider2D dstComp = tmGo.AddComponent<CompositeCollider2D>();
                    EditorUtility.CopySerialized(srcTm.GetComponent<CompositeCollider2D>(), dstComp);
                }

                dstTm.SetTiles(positions.ToArray(), tiles.ToArray());
                for (int i = 0; i < positions.Count; i++)
                {
                    dstTm.SetTileFlags(positions[i], TileFlags.None);
                    dstTm.SetTransformMatrix(positions[i], matrices[i]);
                    dstTm.SetColor(positions[i], colors[i]);
                    dstTm.SetTileFlags(positions[i], flags[i]);
                }

                totalCopiedTiles += positions.Count;
            }

            return totalCopiedTiles;
        }

        private static int SanitizeExternalReferences(
            GameObject root,
            Scene targetScene,
            Dictionary<string, int> countsByType)
        {
            int nulled = 0;
            Component[] components = root.GetComponentsInChildren<Component>(true);
            for (int c = 0; c < components.Length; c++)
            {
                Component comp = components[c];
                if (comp == null) continue;

                SerializedObject so = new SerializedObject(comp);
                SerializedProperty prop = so.GetIterator();
                bool modified = false;

                while (prop.NextVisible(true))
                {
                    if (prop.propertyType != SerializedPropertyType.ObjectReference)
                        continue;

                    UnityEngine.Object val = prop.objectReferenceValue;
                    if (val == null || EditorUtility.IsPersistent(val))
                        continue;

                    Scene refScene = default;
                    if (val is GameObject goRef) refScene = goRef.scene;
                    else if (val is Component compRef) refScene = compRef.gameObject.scene;
                    else continue;

                    if (refScene.IsValid() && refScene != targetScene)
                    {
                        string typeName = val.GetType().Name;
                        prop.objectReferenceValue = null;
                        modified = true;
                        nulled++;
                        if (countsByType.TryGetValue(typeName, out int prev))
                            countsByType[typeName] = prev + 1;
                        else
                            countsByType[typeName] = 1;
                    }
                }

                if (modified)
                    so.ApplyModifiedPropertiesWithoutUndo();
            }

            return nulled;
        }

        private static void EnsureBaseSceneEssentials(Scene baseScene)
        {
            bool hasCamera = false;
            bool hasEventSystem = false;
            bool hasBootstrap = false;
            bool hasDayNight = false;
            bool hasClock = false;

            GameObject[] roots = baseScene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                GameObject r = roots[i];
                if (r == null) continue;
                if (r.GetComponentInChildren<Camera>(true) != null) hasCamera = true;
                if (r.GetComponentInChildren<EventSystem>(true) != null) hasEventSystem = true;
                if (r.GetComponentInChildren<VillaDelChef.Core.RestaurantBootstrap>(true) != null) hasBootstrap = true;
                if (r.GetComponentInChildren<DayNightVisualController>(true) != null) hasDayNight = true;
                if (r.GetComponentInChildren<VillaDelChef.Managers.WorldClockManager>(true) != null) hasClock = true;
            }

            if (!hasCamera)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                SceneManager.MoveGameObjectToScene(camGo, baseScene);
                var cam = camGo.AddComponent<Camera>();
                cam.orthographic = true;
                cam.orthographicSize = 9f;
                cam.backgroundColor = Color.black;
                cam.clearFlags = CameraClearFlags.SolidColor;
                camGo.transform.position = new Vector3(56f, -5f, -10f);
                camGo.AddComponent<AudioListener>();
                camGo.AddComponent<CameraController2D>();
            }

            if (!hasEventSystem)
            {
                var esGo = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
                SceneManager.MoveGameObjectToScene(esGo, baseScene);
            }

            if (!hasBootstrap)
            {
                var bootGo = new GameObject("RestaurantBootstrap");
                SceneManager.MoveGameObjectToScene(bootGo, baseScene);
                bootGo.AddComponent<VillaDelChef.Core.RestaurantBootstrap>();
            }

            if (!hasDayNight)
            {
                var dnGo = new GameObject("DayNightVisualController");
                SceneManager.MoveGameObjectToScene(dnGo, baseScene);
                dnGo.AddComponent<DayNightVisualController>();
            }

            if (!hasClock)
            {
                var clkGo = new GameObject("WorldClockManager");
                SceneManager.MoveGameObjectToScene(clkGo, baseScene);
                clkGo.AddComponent<VillaDelChef.Managers.WorldClockManager>();
            }
        }

        private static void EnsureLoaderInBaseScene(Scene baseScene)
        {
            GameObject[] roots = baseScene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null && roots[i].GetComponentInChildren<CiudadSeccionLoader>(true) != null)
                    return;
            }

            GameObject loaderGo = new GameObject("[CiudadSeccionLoader]");
            SceneManager.MoveGameObjectToScene(loaderGo, baseScene);
            loaderGo.AddComponent<CiudadSeccionLoader>();
        }

        private static int CountSceneObjects(Scene scene)
        {
            int count = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null)
                    count += roots[i].GetComponentsInChildren<Transform>(true).Length;
            }
            return count;
        }

        private static void AddScenesToBuildSettings(List<string> scenePaths)
        {
            var existing = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            var knownPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < existing.Count; i++)
            {
                if (!string.IsNullOrEmpty(existing[i].path))
                    knownPaths.Add(existing[i].path.Replace('\\', '/'));
            }

            for (int i = 0; i < scenePaths.Count; i++)
            {
                string p = scenePaths[i].Replace('\\', '/');
                if (knownPaths.Add(p))
                    existing.Add(new EditorBuildSettingsScene(p, true));
            }

            EditorBuildSettings.scenes = existing.ToArray();
        }

        private static void WriteResumenFile(ResultadoGeneracion res)
        {
            string dir = Path.GetDirectoryName(ResumenOutputPath);
            if (!string.IsNullOrEmpty(dir))
                Directory.CreateDirectory(dir);

            var sb = new StringBuilder();
            sb.AppendLine("=== RESUMEN DE SECCIONES DE VICUNA CENTRO ===");
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "Ciudad_Base.unity: {0:F2} MB", res.PesoBaseMB));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "Entidades repartibles en centro (suma de 16 secciones / fuente): {0} / {1}", res.EntidadesSuma16Secciones, res.EntidadesEnCentroFuente));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "Entidades fuera del centro: {0} (total fuente: {1})", res.EntidadesFueraDelCentro, res.EntidadesRepartiblesFuente));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "Edificios cortados asignados por punto de apoyo: {0}", res.EdificiosCortadosPorLimite));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "Errores de seguridad: {0}", res.ErroresSeguridad));
            sb.AppendLine(string.Format(CultureInfo.InvariantCulture, "Scripts perdidos: {0}", res.ScriptsPerdidos));
            sb.AppendLine();

            for (int i = 0; i < res.Secciones.Count; i++)
            {
                SeccionResumen s = res.Secciones[i];
                string alerta = s.ExcedePresupuesto ? " [ALERTA PRESUPUESTO]" : string.Empty;
                sb.AppendLine(string.Format(
                    CultureInfo.InvariantCulture,
                    "{0} ({1}): objetos={2}, entidades={3}, casillas={4}, peso={5:F2} MB, refsNulificadas={6}{7}",
                    s.Id, s.NombreEscena, s.Objetos, s.Entidades, s.Casillas, s.PesoMB, s.ReferenciasNulificadas, alerta));
            }

            if (res.FueraDelCentroPorGrupo.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Objetos fuera del centro por grupo:");
                foreach (var kvp in res.FueraDelCentroPorGrupo)
                    sb.AppendLine($"  - {kvp.Key}: {kvp.Value}");
            }

            if (res.ReferenciasNulificadasPorTipo.Count > 0)
            {
                sb.AppendLine();
                sb.AppendLine("Referencias externas nulificadas por tipo:");
                foreach (var kvp in res.ReferenciasNulificadasPorTipo)
                    sb.AppendLine($"  - {kvp.Key}: {kvp.Value}");
            }

            File.WriteAllText(ResumenOutputPath, sb.ToString(), Encoding.UTF8);
        }

        private static void LogNullifiedSummary(ResultadoGeneracion res)
        {
            if (res.ReferenciasNulificadasPorTipo.Count == 0)
            {
                Debug.Log("[CiudadSeccionesBuilder] 0 referencias externas nulificadas.");
                return;
            }

            var parts = new List<string>();
            int total = 0;
            foreach (var kvp in res.ReferenciasNulificadasPorTipo)
            {
                total += kvp.Value;
                parts.Add($"{kvp.Key}={kvp.Value}");
            }
            Debug.Log($"[CiudadSeccionesBuilder] Referencias externas nulificadas: total={total} ({string.Join(", ", parts)}).");
        }
    }
}
#endif
