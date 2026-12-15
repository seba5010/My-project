#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Generador de la Plaza Gabriela Mistral a partir del plano de composición aprobado
    /// (VDC-L6-03-DEV).
    ///
    /// Lee <c>PLANO_COMPOSICION_PLAZA_V1.csv</c> y compone la plaza dentro de
    /// <c>02_Restaurant</c> bajo un único raíz <c>Plaza_Mistral_Composicion</c>, agrupando
    /// los objetos por capa (Suelo, Borde, Vegetacion, Mobiliario, Hito, Luz).
    ///
    /// Reglas respetadas:
    /// - Idempotencia: si el raíz ya existe en la escena se destruye con
    ///   <see cref="UnityEngine.Object.DestroyImmediate"/> y se recrea.
    ///   No se toca ningún otro objeto (Torre Bauer, memorial, restaurante ni calles).
    /// - Las filas con prefijo <c>REF_</c> son patrimonio blindado y nunca se instancian.
    /// - R27: si el sprite no carga se registra una advertencia y el SpriteRenderer queda
    ///   desactivado; nunca se renderiza un cuadro blanco.
    /// - R30: este archivo no invoca <c>EditorApplication.Exit</c>.
    /// </summary>
    public static class PlazaCompositionBuilder
    {
        /// <summary>Ruta del plano de composición, relativa a la raíz del proyecto.</summary>
        public const string CsvPath =
            "Assets/_Projet/Documentation/PlanLanzamiento/Arte/Plaza/PLANO_COMPOSICION_PLAZA_V1.csv";

        /// <summary>Nombre canónico del raíz que agrupa toda la composición.</summary>
        public const string RootName = "Plaza_Mistral_Composicion";

        /// <summary>Escena de destino del horneado por lotes.</summary>
        public const string ScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";

        /// <summary>Prefijo de carpeta usado por el plano para resolver los sprites.</summary>
        public const string AssetRoot = "Assets/_Projet/";

        /// <summary>Prefijo de las filas que solo son referencia patrimonial.</summary>
        public const string ProtectedPrefix = "REF_";

        /// <summary>Subobjetos de agrupación por capa, en el orden canónico.</summary>
        public static readonly string[] LayerGroups =
        {
            "Suelo",
            "Borde",
            "Vegetacion",
            "Mobiliario",
            "Hito",
            "Luz"
        };

        /// <summary>Grupo de respaldo para capas no reconocidas del plano.</summary>
        public const string FallbackLayerGroup = "Otros";

        /// <summary>
        /// Una fila del plano de composición. Los nombres coinciden con las columnas del CSV:
        /// <c>nombre_go, sprite_candidato, x, y, sortingOrder, collider, size_x, size_y, capa</c>.
        /// </summary>
        public class Row
        {
            public string nombre_go;
            public string sprite_candidato;
            public float x;
            public float y;
            public int sortingOrder;
            public string collider;
            public float size_x;
            public float size_y;
            public string capa;

            public override string ToString()
            {
                return nombre_go + " (" + x.ToString(CultureInfo.InvariantCulture) + ", " +
                       y.ToString(CultureInfo.InvariantCulture) + ")";
            }
        }

        /// <summary>
        /// Lee el plano CSV con <see cref="CultureInfo.InvariantCulture"/> (decimales con punto).
        /// La primera fila es el encabezado. Devuelve una lista vacía si el archivo no existe.
        /// </summary>
        public static List<Row> ReadPlan(string csvPath)
        {
            List<Row> rows = new List<Row>();

            if (string.IsNullOrEmpty(csvPath))
            {
                Debug.LogWarning("[PlazaCompositionBuilder] La ruta del plano CSV está vacía.");
                return rows;
            }

            if (!File.Exists(csvPath))
            {
                Debug.LogWarning("[PlazaCompositionBuilder] No existe el plano CSV: " + csvPath);
                return rows;
            }

            string[] lines = File.ReadAllLines(csvPath);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrEmpty(line) || line.Trim().Length == 0)
                    continue;

                string[] parts = line.Split(',');
                if (parts.Length < 9)
                {
                    Debug.LogWarning("[PlazaCompositionBuilder] Fila " + (i + 1) +
                                     " ignorada: se esperaban 9 columnas y hay " + parts.Length + ".");
                    continue;
                }

                string name = parts[0].Trim();
                if (i == 0 || string.Equals(name, "nombre_go", StringComparison.OrdinalIgnoreCase))
                    continue; // encabezado

                Row row = new Row
                {
                    nombre_go = name,
                    sprite_candidato = parts[1].Trim(),
                    x = ParseFloat(parts[2], i + 1, "x"),
                    y = ParseFloat(parts[3], i + 1, "y"),
                    sortingOrder = ParseInt(parts[4], i + 1, "sortingOrder"),
                    collider = parts[5].Trim(),
                    size_x = ParseFloat(parts[6], i + 1, "size_x"),
                    size_y = ParseFloat(parts[7], i + 1, "size_y"),
                    capa = parts[8].Trim()
                };

                rows.Add(row);
            }

            return rows;
        }

        /// <summary>
        /// Construye (o reconstruye) la plaza dentro de <paramref name="scene"/>.
        /// Solo destruye el raíz <see cref="RootName"/> si ya existía, de modo que la
        /// operación es idempotente y no altera el resto de la escena.
        /// </summary>
        public static GameObject BuildInScene(Scene scene, List<Row> rows)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                throw new ArgumentException("La escena indicada no es válida o no está cargada.", "scene");

            // Idempotencia: eliminar únicamente nuestro raíz anterior.
            GameObject[] previousRoots = scene.GetRootGameObjects();
            for (int i = 0; i < previousRoots.Length; i++)
            {
                GameObject previous = previousRoots[i];
                if (previous != null && string.Equals(previous.name, RootName, StringComparison.Ordinal))
                    UnityEngine.Object.DestroyImmediate(previous);
            }

            GameObject root = new GameObject(RootName);
            if (root.scene != scene)
                SceneManager.MoveGameObjectToScene(root, scene);

            Dictionary<string, Transform> groups = new Dictionary<string, Transform>(StringComparer.Ordinal);
            for (int i = 0; i < LayerGroups.Length; i++)
                groups[LayerGroups[i]] = CreateGroup(root.transform, LayerGroups[i]);

            int created = 0;
            int protectedSkipped = 0;
            int missingSprites = 0;

            if (rows != null)
            {
                for (int i = 0; i < rows.Count; i++)
                {
                    Row row = rows[i];
                    if (row == null)
                        continue;

                    string name = row.nombre_go == null ? string.Empty : row.nombre_go.Trim();
                    if (name.Length == 0)
                        continue;

                    // Patrimonio blindado: nunca se instancia.
                    if (name.StartsWith(ProtectedPrefix, StringComparison.Ordinal))
                    {
                        protectedSkipped++;
                        continue;
                    }

                    Transform group = GetOrCreateGroup(groups, root.transform, LayerGroupName(row.capa));

                    GameObject go = new GameObject(name);
                    go.transform.SetParent(group, false);
                    go.transform.localPosition = new Vector3(row.x, row.y, 0f);
                    go.transform.localRotation = Quaternion.identity;
                    go.transform.localScale = Vector3.one;

                    SpriteRenderer renderer = go.AddComponent<SpriteRenderer>();
                    renderer.sortingOrder = row.sortingOrder;

                    string relative = row.sprite_candidato == null ? string.Empty : row.sprite_candidato.Trim();
                    string assetPath = AssetRoot + relative;
                    Sprite sprite = string.IsNullOrEmpty(relative)
                        ? null
                        : AssetDatabase.LoadAssetAtPath<Sprite>(assetPath);

                    if (sprite != null)
                    {
                        renderer.sprite = sprite;
                    }
                    else
                    {
                        // R27: nada de cuadros blancos.
                        renderer.sprite = null;
                        renderer.enabled = false;
                        missingSprites++;
                        Debug.LogWarning("[PlazaCompositionBuilder] No se pudo cargar el sprite '" + assetPath +
                                         "' para '" + name + "'. SpriteRenderer desactivado (R27).");
                    }

                    ApplyCollider(go, row);
                    created++;
                }
            }

            Debug.Log("[PlazaCompositionBuilder] Plaza construida en la escena '" + scene.name + "'. Objetos creados: " +
                      created + ", filas REF_ omitidas: " + protectedSkipped +
                      ", sprites no encontrados: " + missingSprites + ".");

            return root;
        }

        /// <summary>
        /// Hornea la plaza en <c>02_Restaurant.unity</c>: abre la escena, lee el plano,
        /// construye la composición, marca la escena como modificada y la guarda.
        /// No termina el proceso de Unity (R30).
        /// </summary>
        public static void BuildBatch()
        {
            if (!File.Exists(ScenePath))
            {
                Debug.LogError("[PlazaCompositionBuilder] No existe la escena de destino: " + ScenePath);
                return;
            }

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            List<Row> rows = ReadPlan(CsvPath);
            GameObject root = BuildInScene(scene, rows);

            int created = root == null ? 0 : root.GetComponentsInChildren<SpriteRenderer>(true).Length;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);

            Debug.Log("[PlazaCompositionBuilder] Plaza guardada en " + ScenePath + ". Filas leídas: " +
                      rows.Count + ", objetos con SpriteRenderer creados: " + created + ".");
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Construir Plaza desde Plano", false, 211)]
        public static void BuildPlazaFromPlanMenu()
        {
            BuildBatch();
        }

        private static Transform CreateGroup(Transform parent, string groupName)
        {
            GameObject groupObject = new GameObject(groupName);
            groupObject.transform.SetParent(parent, false);
            groupObject.transform.localPosition = Vector3.zero;
            groupObject.transform.localRotation = Quaternion.identity;
            groupObject.transform.localScale = Vector3.one;
            return groupObject.transform;
        }

        private static Transform GetOrCreateGroup(Dictionary<string, Transform> groups, Transform root, string groupName)
        {
            Transform group;
            if (groups.TryGetValue(groupName, out group) && group != null)
                return group;

            group = CreateGroup(root, groupName);
            groups[groupName] = group;
            return group;
        }

        /// <summary>Traduce la capa del plano al subobjeto canónico de agrupación.</summary>
        public static string LayerGroupName(string capa)
        {
            string normalized = capa == null ? string.Empty : capa.Trim().ToLowerInvariant();
            switch (normalized)
            {
                case "suelo":
                    return "Suelo";
                case "borde":
                    return "Borde";
                case "vegetacion":
                    return "Vegetacion";
                case "mobiliario":
                    return "Mobiliario";
                case "hito":
                    return "Hito";
                case "luz":
                    return "Luz";
                default:
                    return FallbackLayerGroup;
            }
        }

        private static void ApplyCollider(GameObject go, Row row)
        {
            string collider = row.collider == null ? string.Empty : row.collider.Trim().ToLowerInvariant();

            if (collider == "box")
            {
                BoxCollider2D box = go.AddComponent<BoxCollider2D>();
                box.size = new Vector2(row.size_x, row.size_y);
                box.offset = Vector2.zero;
                box.isTrigger = false;
            }
            else if (collider == "polygon")
            {
                PolygonCollider2D polygon = go.AddComponent<PolygonCollider2D>();
                polygon.isTrigger = false;
            }
        }

        private static float ParseFloat(string raw, int lineNumber, string column)
        {
            float value;
            if (float.TryParse((raw ?? string.Empty).Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                return value;

            Debug.LogWarning("[PlazaCompositionBuilder] Valor no numérico en la columna '" + column +
                             "' de la fila " + lineNumber + ": '" + raw + "'. Se usa 0.");
            return 0f;
        }

        private static int ParseInt(string raw, int lineNumber, string column)
        {
            int value;
            if (int.TryParse((raw ?? string.Empty).Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out value))
                return value;

            Debug.LogWarning("[PlazaCompositionBuilder] Valor entero no válido en la columna '" + column +
                             "' de la fila " + lineNumber + ": '" + raw + "'. Se usa 0.");
            return 0;
        }
    }
}
#endif
