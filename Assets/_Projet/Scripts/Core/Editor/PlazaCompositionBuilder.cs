#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using VillaDelChef.Environment;
using VillaDelChef.PlayerInput;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Generador de la Plaza Gabriela Mistral V2 grande a partir del plano de composición
    /// aprobado (<c>PLANO_COMPOSICION_PLAZA_V2.csv</c>, secciones 8 y 9 de <c>DISENO_PLAZA_V2.md</c>).
    ///
    /// Reglas respetadas:
    /// - Idempotencia: si el raíz <c>Plaza_Mistral_Composicion</c> ya existe en la escena se
    ///   destruye con <see cref="UnityEngine.Object.DestroyImmediate"/> y se recrea.
    /// - Las filas con prefijo <c>REF_</c> son patrimonio blindado y nunca se instancian como
    ///   duplicados; solo se reubica el objeto existente en escena sin tocar su PNG, .meta ni GUID.
    /// - R18: nada dentro de la huella inviolable del restaurante (X -8.5..8.5, Y -11.5..5.0).
    /// - R24: sin asfalto dentro de la plaza (X 26..72, Y 2..40) y escenario en (49, 6), orden 8,
    ///   GUID cb3d8148638a480da9a7a1abceb1c836.
    /// - R25: WorldBounds en X -14.5..90.5, Y -22.5..60.5; todo pavimentado sin zonas negras;
    ///   Gabriela Mistral en Y 41..45 incluyendo su tramo oeste X -14.5..18.
    /// - R27: si un sprite no carga se registra advertencia y el SpriteRenderer queda desactivado.
    /// - R30: este archivo nunca invoca <c>EditorApplication.Exit</c>.
    /// - R33: sincroniza variantes horarias cromáticas (_dawn, _sunset, _night) a Art/Environment
    ///   y Resources con PPU 16, Point y sin compresión.
    /// </summary>
    public static partial class PlazaCompositionBuilder
    {
        /// <summary>Ruta del plano de composición vigente (V2 grande, rev. B).</summary>
        public const string CsvPath =
            "Assets/_Projet/Documentation/PlanLanzamiento/Arte/Plaza/PLANO_COMPOSICION_PLAZA_V2.csv";

        /// <summary>Alias explícito del plano V2 grande.</summary>
        public const string CsvPathV2 = CsvPath;

        /// <summary>Ruta histórica del plano V1 conservada por compatibilidad.</summary>
        public const string CsvPathV1 =
            "Assets/_Projet/Documentation/PlanLanzamiento/Arte/Plaza/PLANO_COMPOSICION_PLAZA_V1.csv";

        /// <summary>Nombre canónico del raíz que agrupa toda la composición.</summary>
        public const string RootName = "Plaza_Mistral_Composicion";

        /// <summary>Escena de destino de la ciudad de Vicuña (R1 / R37).</summary>
        public const string CityScenePath = "Assets/_Projet/Scenes/05_Vicuna.unity";

        /// <summary>Escena interior del restaurante (R1 / R37).</summary>
        public const string RestaurantScenePath = "Assets/_Projet/Scenes/02_Restaurant.unity";

        /// <summary>Escena de destino del horneado por lotes de ciudad/plaza (apunta a 05_Vicuna).</summary>
        public const string ScenePath = CityScenePath;

        /// <summary>Prefijo de carpeta usado por el plano para resolver los sprites.</summary>
        public const string AssetRoot = "Assets/_Projet/";

        /// <summary>Prefijo de las filas que solo son referencia patrimonial.</summary>
        public const string ProtectedPrefix = "REF_";

        /// <summary>Carpeta de destino en Art/Environment para sprites nuevos de Plaza V2.</summary>
        public const string ArtEnvironmentPlazaV2Folder = "Assets/_Projet/Art/Environment/PlazaV2";

        /// <summary>Carpeta de destino en Resources para sprites nuevos de Plaza V2.</summary>
        public const string ResourcesPlazaV2Folder = "Assets/_Projet/Resources/Decorations/PlazaV2";

        /// <summary>GUID canónico protegido del escenario cultural (R24).</summary>
        public const string EscenarioGuid = "cb3d8148638a480da9a7a1abceb1c836";

        /// <summary>Límites canónicos del cuadrante peatonal de Plaza V2 grande (sección 8).</summary>
        public const float PlazaMinX = 26f;
        public const float PlazaMaxX = 72f;
        public const float PlazaMinY = 2f;
        public const float PlazaMaxY = 40f;

        /// <summary>Límites canónicos de la alameda oeste (sección 8).</summary>
        public const float AlamedaMinX = -14.5f;
        public const float AlamedaMaxX = 18f;
        public const float AlamedaMinY = 27f;
        public const float AlamedaMaxY = 40f;

        /// <summary>Límites canónicos del mundo tras ampliación Plaza V2 (R25).</summary>
        public const float WorldMinX = -14.5f;
        public const float WorldMaxX = 90.5f;
        public const float WorldMinY = -22.5f;
        public const float WorldMaxY = 60.5f;

        /// <summary>Escala visual canónica de los árboles con sufijo _Joven y sus sombras.</summary>
        public const float YoungTreeVisualScale = 0.75f;

        /// <summary>Posición y escala canónicas del memorial v5 en el centro (sección 9).</summary>
        public static readonly Vector3 CanonicalMemorialPosition = new Vector3(49f, 21f, 0f);
        public static readonly Vector3 CanonicalMemorialScale = new Vector3(1.25f, 1.25f, 1f);

        /// <summary>Posición canónica de la Torre Bauer v4 al norte de Gabriela Mistral (sección 8).</summary>
        public static readonly Vector3 CanonicalTorreBauerPosition = new Vector3(17f, 46f, 0f);

        /// <summary>Posición canónica del escenario cultural en el jardín sur (sección 8 / R24).</summary>
        public static readonly Vector3 CanonicalEscenarioPosition = new Vector3(49f, 6f, 0f);

        /// <summary>Posición canónica de la pileta en el jardín noroeste (sección 9).</summary>
        public static readonly Vector3 CanonicalPiletaPosition = new Vector3(35f, 26.2f, 0f);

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

        private static readonly string[] TimeOfDaySuffixes = { "_dawn", "_sunset", "_night" };

        private static readonly HashSet<string> ProtectedAssetFileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "decor_monumento_mistral.png",
            "decor_torre_bauer.png",
            "decor_torre_bauer_night_lit.png",
            "cand_memorial_rostro_mistral_v5.png",
            "cand_torre_bauer_almenada_v4.png",
            "cand_decor_escenario_plaza_mistral.png"
        };

        private static readonly Dictionary<string, Vector3> PlazaV2LandmarkPositions =
            new Dictionary<string, Vector3>(StringComparer.Ordinal)
            {
                // Norte de Calle Gabriela Mistral (Y 46..58)
                { "Hotel_Terral_and_Spa",                   new Vector3(-4.5f, 46.5f, 0f) },
                { "Landmark_Teatro_Municipal",              new Vector3(3.5f,  48.0f, 0f) },
                { "Landmark_Municipalidad_Vicuna",          new Vector3(10.5f, 46.5f, 0f) },
                { "Landmark_Torre_Bauer",                   new Vector3(17.0f, 46.0f, 0f) },
                { "Landmark_Iglesia_Inmaculada_Concepcion", new Vector3(30.5f, 49.5f, 0f) },
                { "Landmark_Museo_Arte_Sacro",              new Vector3(39.0f, 49.0f, 0f) },
                { "Landmark_Pueblito_de_los_Artesanos",     new Vector3(49.0f, 49.0f, 0f) },
                { "Store_Heladeria_La_Bilbaina",            new Vector3(58.5f, 46.5f, 0f) },
                { "Casona_Colonial_1",                      new Vector3(67.5f, 49.0f, 0f) },

                // Este de Calle Arturo Prat (X 78..88)
                { "Casona_Colonial_2",                      new Vector3(82.0f, 36.0f, 0f) },
                { "Casona_Colonial_3",                      new Vector3(82.0f, 22.0f, 0f) },
                { "Casona_Colonial_4",                      new Vector3(82.0f, 8.0f,  0f) },

                // Sur de Calle Chacabuco (Y -10..-5, sin solapes >= 4.5u)
                { "Store_Farmacia_Cruz_Verde",              new Vector3(28.5f, -10.0f, 0f) },
                { "Casona_Colonial_6",                      new Vector3(35.5f, -7.5f,  0f) },
                { "Landmark_Casa_de_la_Cultura",            new Vector3(49.5f, -7.5f,  0f) },
                { "Casona_Colonial_5",                      new Vector3(56.5f, -7.5f,  0f) }
            };

        private struct FacadeSpec
        {
            public string Name;
            public string SpriteAssetPath;
            public Vector3 Position;
            public int SortingOrder;
            public bool BottomCenterPivot;
        }

        private static readonly FacadeSpec[] PlazaV2AdditionalFacades =
        {
            // Norte de Calle Gabriela Mistral (R22)
            new FacadeSpec
            {
                Name = "Store_Cafe_Zamora",
                SpriteAssetPath = "Assets/_Projet/Art/Environment/SectoresV1/casa_hoy_verde.png",
                Position = new Vector3(-11.5f, 46.5f, 0f),
                SortingOrder = 12,
                BottomCenterPivot = true
            },
            new FacadeSpec
            {
                Name = "Store_Chivato_Negro",
                SpriteAssetPath = "Assets/_Projet/Art/Environment/SectoresV1/casa_hoy_porton.png",
                Position = new Vector3(82.0f, 46.5f, 0f),
                SortingOrder = 12,
                BottomCenterPivot = true
            },

            // Este de Calle Arturo Prat (X 78..88, R22)
            new FacadeSpec
            {
                Name = "Store_Fuente_El_Cobre",
                SpriteAssetPath = "Assets/_Projet/Art/Environment/SectoresV1/casa_hoy_balcon.png",
                Position = new Vector3(82.0f, 27.0f, 0f),
                SortingOrder = 12,
                BottomCenterPivot = true
            },
            new FacadeSpec
            {
                Name = "Store_BancoPatito_Vicuna",
                SpriteAssetPath = "Assets/_Projet/Art/Exterior/Facades/facade_banco_patito_vicuna.png",
                Position = new Vector3(82.0f, 15.0f, 0f),
                SortingOrder = 11,
                BottomCenterPivot = false
            },
            new FacadeSpec
            {
                Name = "Store_La_Casona_234",
                SpriteAssetPath = "Assets/_Projet/Art/Exterior/Facades/facade_casona_colonial_vicuna.png",
                Position = new Vector3(82.0f, 1.0f, 0f),
                SortingOrder = 11,
                BottomCenterPivot = false
            },
            new FacadeSpec
            {
                Name = "Store_Supermercado_Unimarc",
                SpriteAssetPath = "Assets/_Projet/Art/Environment/SectoresV1/casa_hoy_ocre.png",
                Position = new Vector3(82.0f, -10.0f, 0f),
                SortingOrder = 12,
                BottomCenterPivot = true
            },

            // Manzana Sur de Calle Chacabuco (Y -10..-5, R22)
            new FacadeSpec
            {
                Name = "Store_Cafe_Elqui_Chacabuco",
                SpriteAssetPath = "Assets/_Projet/Art/Environment/SectoresV1/edificio_hoy_locales.png",
                Position = new Vector3(42.5f, -10.0f, 0f),
                SortingOrder = 12,
                BottomCenterPivot = true
            },
            new FacadeSpec
            {
                Name = "Store_Emporio_Chacabuco",
                SpriteAssetPath = "Assets/_Projet/Art/Exterior/Facades/facade_casona_colonial_blanca.png",
                Position = new Vector3(63.5f, -7.5f, 0f),
                SortingOrder = 11,
                BottomCenterPivot = false
            },
            new FacadeSpec
            {
                Name = "Casona_Colonial_7",
                SpriteAssetPath = "Assets/_Projet/Art/Exterior/Facades/facade_casona_colonial_vicuna.png",
                Position = new Vector3(70.0f, -7.5f, 0f),
                SortingOrder = 11,
                BottomCenterPivot = false
            }
        };

        /// <summary>GUID del material canónico URP Sprite-Lit-Default usado en 02_Restaurant.</summary>
        public const string CanonicalUrpSpriteMaterialGuid = "a97c105638bdf8b4a8650670310a4cd3";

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
        /// Copia los sprites candidatos de Plaza V2 (y sus variantes horarias _dawn/_sunset/_night)
        /// a <c>Assets/_Projet/Art/Environment/PlazaV2</c> y <c>Assets/_Projet/Resources/Decorations/PlazaV2</c>,
        /// configurando su .meta con PPU = 16, FilterMode.Point y sin compresión.
        /// Nunca sobrescribe archivos protegidos ni archivos existentes de otro nombre.
        /// </summary>
        public static int SyncPlazaV2SpritesToProject(List<Row> rows)
        {
            if (rows == null || rows.Count == 0)
                return 0;

            EnsureDirectoryExists(ArtEnvironmentPlazaV2Folder);
            EnsureDirectoryExists(ResourcesPlazaV2Folder);

            HashSet<string> processedRelativePaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> importedPaths = new List<string>();
            int copiedCount = 0;

            for (int i = 0; i < rows.Count; i++)
            {
                Row row = rows[i];
                if (row == null || string.IsNullOrEmpty(row.sprite_candidato))
                    continue;

                string rel = row.sprite_candidato.Trim().Replace('\\', '/');
                if (!IsCandidatePlazaSpritePath(rel))
                    continue;

                if (!processedRelativePaths.Add(rel))
                    continue;

                string fileName = Path.GetFileName(rel);
                if (string.IsNullOrEmpty(fileName) || ProtectedAssetFileNames.Contains(fileName))
                    continue;

                bool useCenterPivot = ShouldUseCenterPivot(row);
                string sourceAssetPath = AssetRoot + rel;

                // Copiar base + variantes horarias R33 (_dawn, _sunset, _night)
                copiedCount += CopySingleSpriteAndVariants(sourceAssetPath, useCenterPivot, importedPaths);
            }

            if (importedPaths.Count > 0)
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
                for (int i = 0; i < importedPaths.Count; i++)
                {
                    string assetPath = importedPaths[i];
                    bool useCenter = IsCenterPivotFileName(Path.GetFileNameWithoutExtension(assetPath));
                    ConfigurePixelArtSpriteImporter(assetPath, useCenter);
                }
            }

            Debug.Log("[PlazaCompositionBuilder] Sincronización Plaza V2 completada. Archivos copiados/verificados: " +
                      copiedCount + " (Art/Environment/PlazaV2 y Resources/Decorations/PlazaV2).");
            return copiedCount;
        }

        /// <summary>
        /// Construye (o reconstruye) la plaza V2 dentro de <paramref name="scene"/>.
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

                    // Patrimonio blindado: nunca se instancia como duplicado.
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

                    bool isYoungTree = IsYoungTreeRow(name);
                    bool hasBoxCollider = string.Equals(
                        row.collider == null ? string.Empty : row.collider.Trim(),
                        "box",
                        StringComparison.OrdinalIgnoreCase);

                    Sprite sprite = ResolveRowSprite(row, out string resolvedAssetPath);
                    bool needsVisualChild = isYoungTree && hasBoxCollider;

                    GameObject visualTarget = go;
                    if (needsVisualChild)
                    {
                        visualTarget = new GameObject("Visual");
                        visualTarget.transform.SetParent(go.transform, false);
                        visualTarget.transform.localPosition = Vector3.zero;
                        visualTarget.transform.localRotation = Quaternion.identity;
                        visualTarget.transform.localScale = new Vector3(YoungTreeVisualScale, YoungTreeVisualScale, 1f);
                    }
                    else if (isYoungTree)
                    {
                        // Sombra_*_Joven sin collider: escala visual 0.75 directa
                        go.transform.localScale = new Vector3(YoungTreeVisualScale, YoungTreeVisualScale, 1f);
                    }

                    SpriteRenderer renderer = visualTarget.AddComponent<SpriteRenderer>();
                    renderer.sortingOrder = row.sortingOrder;

                    if (sprite != null)
                    {
                        renderer.sprite = sprite;
                        WireTimeOfDayVariants(visualTarget, sprite, resolvedAssetPath);
                    }
                    else
                    {
                        // R27: nada de cuadros blancos.
                        renderer.sprite = null;
                        renderer.enabled = false;
                        missingSprites++;
                        Debug.LogWarning("[PlazaCompositionBuilder] No se pudo cargar el sprite '" + resolvedAssetPath +
                                         "' para '" + name + "'. SpriteRenderer desactivado (R27).");
                    }

                    ApplyCollider(go, row);
                    created++;
                }
            }

            Debug.Log("[PlazaCompositionBuilder] Plaza V2 construida en la escena '" + scene.name +
                      "'. Objetos creados: " + created + ", filas REF_ omitidas: " + protectedSkipped +
                      ", sprites no encontrados: " + missingSprites + ".");

            return root;
        }

        /// <summary>
        /// Aplica la ampliación urbana de Plaza V2 sobre <paramref name="scene"/>:
        /// - WorldBounds a X -14.5..90.5, Y -22.5..60.5.
        /// - Pavimento continuo sin zonas negras (R25) preservando huella del restaurante (R18).
        /// - Calle Arturo Prat movida a X 73..77 y Calle Gabriela Mistral a Y 41..45 (con tramo oeste X -14.5..18).
        /// - Sin asfalto dentro de la plaza X 26..72, Y 2..40 (R24).
        /// - Limpieza de utilería/árboles/baldosas heredadas V1 en la plaza y calles movidas.
        /// - Reubicación del Memorial v5 al centro (49,21) escala 1.25 y Torre Bauer v4 a (17,46)
        ///   (solo posición/escala en escena; sus PNG, .meta y GUID son patrimonio intocable).
        /// - Reubicación de Municipalidad, Teatro, Iglesia, Museo, Pueblito, Heladería y Casonas
        ///   sin solapes (distancia >= 4.5u) y manteniendo Plantas Sofía libre de la Torre.
        /// - Actualización de NPCs en conflicto, waypoints de peatones y límites de cámara.
        /// </summary>
        public static void ApplyPlazaV2UrbanExpansion(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                throw new ArgumentException("La escena indicada no es válida o no está cargada.", "scene");

            List<Transform> all = CollectAllTransforms(scene);
            GameObject cityRoot = FindByName(all, "[City_Vicuna_World]");
            if (cityRoot == null)
            {
                cityRoot = new GameObject("[City_Vicuna_World]");
                if (cityRoot.scene != scene)
                    SceneManager.MoveGameObjectToScene(cityRoot, scene);
            }

            VicunaCityWorldManager cityManager = cityRoot.GetComponent<VicunaCityWorldManager>();
            if (cityManager != null)
            {
                cityManager.plazaCenterGrid = new Vector2Int(49, 21);
                cityManager.plazaSize = new Vector2Int(46, 38);
                EditorUtility.SetDirty(cityManager);
            }

            Transform boundsRoot = GetOrCreateChild(cityRoot.transform, "00_World_Boundaries");
            Transform streetsRoot = GetOrCreateChild(cityRoot.transform, "01_Streets_Calzadas_Veredas");
            Transform plazaRoot = GetOrCreateChild(cityRoot.transform, "02_Plaza_Gabriela_Mistral");
            Transform buildingsRoot = GetOrCreateChild(cityRoot.transform, "03_Landmarks_Facades_Stores");
            Transform vegetationRoot = GetOrCreateChild(cityRoot.transform, "04_Botanical_Trees_Planters");
            Transform furnitureRoot = GetOrCreateChild(cityRoot.transform, "05_Street_Furniture_Lamps");
            Transform pedestriansRoot = GetOrCreateChild(cityRoot.transform, "06_Citizens_Pedestrians");

            // 1. WorldBounds (X -14.5..90.5, Y -22.5..60.5) y niebla perimetral fuera de los límites
            UpdateWorldBoundaries(boundsRoot);
            UpdateOuterPerimeterFog(all);

            // 2. Limpiar legado V1 de 02_Plaza_Gabriela_Mistral preservando el Memorial protegido
            CleanLegacyPlazaAndRelocateMemorial(plazaRoot, all);

            // 3. Limpiar árboles/mobiliario heredado de la plaza y calles movidas (preservando Fence_Rustic_Garden_*)
            CleanLegacyCityProps(vegetationRoot, furnitureRoot);

            // 4. Reconstruir red vial V2, pavimento continuo sin zonas negras (R25) y Tilemap SRPBatch
            RebuildStreetsAndBasePavementV2(streetsRoot);

            // 5. Reubicar Torre Bauer v4 (solo posición), Municipalidad, Teatro, Hotel Terral y fachadas norte/este/sur
            RelocateLandmarksAndFacadesV2(all, buildingsRoot);

            // 6. Reubicar NPCs que quedaron en conflicto con la plaza V2 y actualizar waypoints/cámara
            RelocateNpcsWaypointsAndCameraV2(scene, all, pedestriansRoot);

            // 7. Reparar materiales rotos / shader faltante (magenta) en toda la escena (ej. CropPlot_West_Row2_*)
            RepairBrokenRendererMaterials(scene);

            Debug.Log("[PlazaCompositionBuilder] Expansión urbana Plaza V2 aplicada en '" + scene.name + "'.");
        }

        /// <summary>
        /// Punto de entrada único por lotes para construir la Plaza V2 grande completa en
        /// <c>02_Restaurant.unity</c>: sincroniza sprites V2 a Art/Environment y Resources,
        /// aplica la expansión urbana y calles/límites/hitos, construye la composición desde el CSV V2
        /// y guarda la escena. Nunca invoca <c>EditorApplication.Exit</c> (R30).
        /// </summary>
        public static void BuildPlazaV2Batch()
        {
            if (!File.Exists(ScenePath))
            {
                Debug.Log("[PlazaCompositionBuilder] 05_Vicuna.unity aún no existe; ejecutando SplitRestaurantAndCityBatch() primero.");
                if (!SplitRestaurantAndCityBatch() || !File.Exists(ScenePath))
                {
                    Debug.LogError("[PlazaCompositionBuilder] No existe la escena de destino: " + ScenePath);
                    return;
                }
            }

            List<Row> rows = ReadPlan(CsvPathV2);
            if (rows.Count == 0)
            {
                Debug.LogError("[PlazaCompositionBuilder] El plano V2 no contiene filas: " + CsvPathV2);
                return;
            }

            SyncPlazaV2SpritesToProject(rows);

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ApplyPlazaV2UrbanExpansion(scene);
            GameObject root = BuildInScene(scene, rows);

            int created = root == null ? 0 : root.GetComponentsInChildren<SpriteRenderer>(true).Length;

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);

            Debug.Log("[PlazaCompositionBuilder] Plaza V2 guardada en " + ScenePath +
                      " (saved=" + saved + "). Filas leídas: " + rows.Count +
                      ", objetos con SpriteRenderer creados: " + created + ".");
        }

        /// <summary>
        /// Hornea la plaza en <c>02_Restaurant.unity</c> (alias de compatibilidad que ejecuta V2).
        /// No termina el proceso de Unity (R30).
        /// </summary>
        public static void BuildBatch()
        {
            BuildPlazaV2Batch();
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Construir Plaza desde Plano", false, 211)]
        public static void BuildPlazaFromPlanMenu()
        {
            BuildPlazaV2Batch();
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Construir Plaza V2 Grande (Batch)", false, 212)]
        public static void BuildPlazaV2Menu()
        {
            BuildPlazaV2Batch();
        }

        #region Sprite Sync & Resolution

        private static bool IsCandidatePlazaSpritePath(string relativePath)
        {
            if (string.IsNullOrEmpty(relativePath))
                return false;
            return relativePath.StartsWith("Documentation/PlanLanzamiento/Arte/Candidatos/Plaza_V2/", StringComparison.OrdinalIgnoreCase) ||
                   relativePath.StartsWith("Documentation/PlanLanzamiento/Arte/Candidatos/Plaza/", StringComparison.OrdinalIgnoreCase);
        }

        private static int CopySingleSpriteAndVariants(string sourceBaseAssetPath, bool useCenterPivot, List<string> importedPaths)
        {
            int copied = 0;
            if (!File.Exists(sourceBaseAssetPath))
            {
                Debug.LogWarning("[PlazaCompositionBuilder] No existe el sprite fuente candidato: " + sourceBaseAssetPath);
                return 0;
            }

            string dir = Path.GetDirectoryName(sourceBaseAssetPath);
            string stem = Path.GetFileNameWithoutExtension(sourceBaseAssetPath);
            string ext = Path.GetExtension(sourceBaseAssetPath);

            List<string> filesToCopy = new List<string> { sourceBaseAssetPath };
            for (int i = 0; i < TimeOfDaySuffixes.Length; i++)
            {
                string variantPath = Path.Combine(dir ?? string.Empty, stem + TimeOfDaySuffixes[i] + ext).Replace('\\', '/');
                if (File.Exists(variantPath))
                    filesToCopy.Add(variantPath);
            }

            for (int i = 0; i < filesToCopy.Count; i++)
            {
                string src = filesToCopy[i];
                string fileName = Path.GetFileName(src);
                if (ProtectedAssetFileNames.Contains(fileName))
                    continue;

                string artDest = ArtEnvironmentPlazaV2Folder + "/" + fileName;
                string resDest = ResourcesPlazaV2Folder + "/" + fileName;

                if (CopyIfChanged(src, artDest))
                {
                    importedPaths.Add(artDest);
                    copied++;
                }
                else if (File.Exists(artDest))
                {
                    importedPaths.Add(artDest);
                }

                if (CopyIfChanged(src, resDest))
                {
                    importedPaths.Add(resDest);
                    copied++;
                }
                else if (File.Exists(resDest))
                {
                    importedPaths.Add(resDest);
                }
            }

            return copied;
        }

        private static bool CopyIfChanged(string sourcePath, string destPath)
        {
            if (!File.Exists(sourcePath))
                return false;

            if (File.Exists(destPath))
            {
                byte[] srcBytes = File.ReadAllBytes(sourcePath);
                byte[] dstBytes = File.ReadAllBytes(destPath);
                if (srcBytes.Length == dstBytes.Length)
                {
                    bool equal = true;
                    for (int i = 0; i < srcBytes.Length; i++)
                    {
                        if (srcBytes[i] != dstBytes[i])
                        {
                            equal = false;
                            break;
                        }
                    }
                    if (equal)
                        return false;
                }
            }

            string parent = Path.GetDirectoryName(destPath);
            if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent))
                Directory.CreateDirectory(parent);

            File.Copy(sourcePath, destPath, true);
            return true;
        }

        private static void EnsureDirectoryExists(string assetFolder)
        {
            if (!Directory.Exists(assetFolder))
                Directory.CreateDirectory(assetFolder);
        }

        private static void ConfigurePixelArtSpriteImporter(string assetPath, bool useCenterPivot)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
                return;

            Vector2 desiredPivot = useCenterPivot ? new Vector2(0.5f, 0.5f) : new Vector2(0.5f, 0f);
            SpriteAlignment desiredAlignment = useCenterPivot ? SpriteAlignment.Center : SpriteAlignment.BottomCenter;

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                dirty = true;
            }
            if (importer.spriteImportMode != SpriteImportMode.Single)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                dirty = true;
            }
            if (!Mathf.Approximately(importer.spritePixelsPerUnit, 16f))
            {
                importer.spritePixelsPerUnit = 16f;
                dirty = true;
            }
            if (importer.filterMode != FilterMode.Point)
            {
                importer.filterMode = FilterMode.Point;
                dirty = true;
            }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed)
            {
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                dirty = true;
            }
            if (!importer.alphaIsTransparency)
            {
                importer.alphaIsTransparency = true;
                dirty = true;
            }

            TextureImporterSettings settings = new TextureImporterSettings();
            importer.ReadTextureSettings(settings);
            if (settings.spriteAlignment != (int)desiredAlignment ||
                Vector2.Distance(settings.spritePivot, desiredPivot) > 0.001f)
            {
                settings.spriteAlignment = (int)desiredAlignment;
                settings.spritePivot = desiredPivot;
                importer.SetTextureSettings(settings);
                dirty = true;
            }

            if (dirty)
                importer.SaveAndReimport();
        }

        private static bool ShouldUseCenterPivot(Row row)
        {
            if (row == null)
                return false;

            string capa = row.capa == null ? string.Empty : row.capa.Trim().ToLowerInvariant();
            if (capa == "suelo")
                return true;

            string name = row.nombre_go == null ? string.Empty : row.nombre_go.Trim();
            if (string.Equals(name, "jardinera_mistral", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(name, "Pileta", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Sombra_", StringComparison.OrdinalIgnoreCase) ||
                name.StartsWith("Alameda_Sombra_", StringComparison.OrdinalIgnoreCase))
                return true;

            return false;
        }

        private static bool IsCenterPivotFileName(string fileStem)
        {
            if (string.IsNullOrEmpty(fileStem))
                return false;

            string lower = fileStem.ToLowerInvariant();
            foreach (string s in TimeOfDaySuffixes)
            {
                if (lower.EndsWith(s, StringComparison.Ordinal))
                    lower = lower.Substring(0, lower.Length - s.Length);
            }

            return lower.Contains("vereda") ||
                   lower.Contains("jardin") ||
                   lower.Contains("diagonales") ||
                   lower.Contains("cruz") ||
                   lower.Contains("explanada") ||
                   lower.Contains("anillo") ||
                   lower.Contains("alameda") ||
                   lower.Contains("ronda_mistral") ||
                   lower.Contains("jardinera_mistral") ||
                   lower.Contains("sombra_copa") ||
                   lower.Contains("pileta");
        }

        private static bool IsYoungTreeRow(string nombreGo)
        {
            return !string.IsNullOrEmpty(nombreGo) &&
                   nombreGo.EndsWith("_Joven", StringComparison.OrdinalIgnoreCase);
        }

        private static Sprite ResolveRowSprite(Row row, out string resolvedAssetPath)
        {
            string name = row.nombre_go == null ? string.Empty : row.nombre_go.Trim();

            // R24: Escenario cultural siempre por su GUID canónico cb3d8148638a480da9a7a1abceb1c836
            if (string.Equals(name, "Decor_Escenario_Plaza_Mistral", StringComparison.OrdinalIgnoreCase))
            {
                string guidPath = AssetDatabase.GUIDToAssetPath(EscenarioGuid);
                if (!string.IsNullOrEmpty(guidPath))
                {
                    Sprite byGuid = AssetDatabase.LoadAssetAtPath<Sprite>(guidPath);
                    if (byGuid != null)
                    {
                        resolvedAssetPath = guidPath;
                        return byGuid;
                    }
                }
            }

            string relative = row.sprite_candidato == null ? string.Empty : row.sprite_candidato.Trim().Replace('\\', '/');
            if (string.IsNullOrEmpty(relative))
            {
                resolvedAssetPath = string.Empty;
                return null;
            }

            if (IsCandidatePlazaSpritePath(relative))
            {
                string fileName = Path.GetFileName(relative);
                string syncedPath = ArtEnvironmentPlazaV2Folder + "/" + fileName;
                Sprite synced = AssetDatabase.LoadAssetAtPath<Sprite>(syncedPath);
                if (synced != null)
                {
                    resolvedAssetPath = syncedPath;
                    return synced;
                }
            }

            resolvedAssetPath = AssetRoot + relative;
            return AssetDatabase.LoadAssetAtPath<Sprite>(resolvedAssetPath);
        }

        private static void WireTimeOfDayVariants(GameObject target, Sprite daySprite, string resolvedAssetPath)
        {
            if (target == null || daySprite == null || string.IsNullOrEmpty(resolvedAssetPath))
                return;

            string dir = Path.GetDirectoryName(resolvedAssetPath);
            string stem = Path.GetFileNameWithoutExtension(resolvedAssetPath);
            string ext = Path.GetExtension(resolvedAssetPath);
            if (string.IsNullOrEmpty(dir) || string.IsNullOrEmpty(stem))
                return;

            Sprite dawn = LoadVariantSprite(dir, stem + "_dawn" + ext);
            Sprite sunset = LoadVariantSprite(dir, stem + "_sunset" + ext);
            Sprite night = LoadVariantSprite(dir, stem + "_night" + ext);
            Sprite nightLit = LoadVariantSprite(dir, stem + "_night_lit" + ext);
            Sprite nightUnlit = LoadVariantSprite(dir, stem + "_night_unlit" + ext);

            if (nightLit != null || nightUnlit != null)
            {
                NightVariantController existingNvc = target.GetComponent<NightVariantController>();
                if (existingNvc != null)
                    UnityEngine.Object.DestroyImmediate(existingNvc);

                WindowLightController wlc = target.GetComponent<WindowLightController>();
                if (wlc == null)
                    wlc = target.AddComponent<WindowLightController>();

                wlc.dayFacade = daySprite;
                wlc.dawnFacade = dawn;
                wlc.sunsetFacade = sunset;
                wlc.nightLitFacade = nightLit != null ? nightLit : night;
                wlc.nightUnlitFacade = nightUnlit != null ? nightUnlit : daySprite;
                return;
            }

            if (dawn == null && sunset == null && night == null)
                return;

            NightVariantController nvc = target.GetComponent<NightVariantController>();
            if (nvc == null)
                nvc = target.AddComponent<NightVariantController>();

            nvc.daySprite = daySprite;
            nvc.dawnSprite = dawn;
            nvc.sunsetSprite = sunset;
            nvc.nightSprite = night;
        }

        private static Sprite LoadVariantSprite(string directory, string fileName)
        {
            string path = Path.Combine(directory, fileName).Replace('\\', '/');
            Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (s != null)
                return s;

            // Respaldo en Resources/Exterior, Resources/Decorations y Art/Environment/Decorations
            s = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Resources/Exterior/" + fileName);
            if (s != null)
                return s;

            s = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Resources/Decorations/" + fileName);
            if (s != null)
                return s;

            return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/" + fileName);
        }

        #endregion

        #region Urban Expansion (Streets, WorldBounds, Landmarks, Waypoints)

        private static void UpdateWorldBoundaries(Transform boundsRoot)
        {
            float centerX = (WorldMinX + WorldMaxX) * 0.5f;   // 38.0
            float width = (WorldMaxX - WorldMinX) + 2f;       // 107.0
            float centerY = (WorldMinY + WorldMaxY) * 0.5f;   // 19.0
            float height = (WorldMaxY - WorldMinY) + 2f;      // 85.0

            SetOrCreateBoundary(boundsRoot, "WorldBounds_North", new Vector3(centerX, WorldMaxY, 0f), new Vector2(width, 2f));
            SetOrCreateBoundary(boundsRoot, "WorldBounds_South", new Vector3(centerX, WorldMinY, 0f), new Vector2(width, 2f));
            SetOrCreateBoundary(boundsRoot, "WorldBounds_East",  new Vector3(WorldMaxX, centerY, 0f), new Vector2(2f, height));
            SetOrCreateBoundary(boundsRoot, "WorldBounds_West",  new Vector3(WorldMinX, centerY, 0f), new Vector2(2f, height));
        }

        private static void SetOrCreateBoundary(Transform parent, string name, Vector3 pos, Vector2 size)
        {
            Transform existing = parent.Find(name);
            GameObject go;
            if (existing != null)
            {
                go = existing.gameObject;
            }
            else
            {
                go = new GameObject(name);
                go.transform.SetParent(parent, false);
            }

            go.transform.position = pos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            BoxCollider2D col = go.GetComponent<BoxCollider2D>();
            if (col == null)
                col = go.AddComponent<BoxCollider2D>();
            col.size = size;
            col.offset = Vector2.zero;
            col.isTrigger = false;
            EditorUtility.SetDirty(go);
        }

        /// <summary>
        /// Reubica los bancos de niebla perimetral (<c>00_Outer_Dense_Perimeter_Fog</c>) estrictamente
        /// fuera de los nuevos límites del mundo (X -14.5..90.5, Y -22.5..60.5; oeste más allá de -33.5),
        /// evitando que la niebla antigua en sortingOrder 35-36 tape Gabriela Mistral, Torre Bauer,
        /// Municipalidad, Teatro Municipal o Calle Arturo Prat.
        /// </summary>
        private static void UpdateOuterPerimeterFog(List<Transform> all)
        {
            GameObject fogRoot = FindByName(all, "00_Outer_Dense_Perimeter_Fog");
            if (fogRoot == null)
                return;

            // Centro X que abarca desde -34 hasta 92 (~29), ancho 180 para cubrir sobrado ambos lados.
            const float horizCenterX = 32f;
            const float horizWidth = 180f;
            const float vertCenterY = 19f;
            const float vertHeight = 160f;

            ConfigureFogPiece(fogRoot.transform, "Fog_Edge_North_Fading", new Vector3(horizCenterX, WorldMaxY + 1f, 0f), new Vector2(horizWidth, 2f));
            ConfigureFogPiece(fogRoot.transform, "Fog_Bank_North_Solid",  new Vector3(horizCenterX, WorldMaxY + 18f, 0f), new Vector2(horizWidth, 32f));

            ConfigureFogPiece(fogRoot.transform, "Fog_Edge_South_Fading", new Vector3(horizCenterX, WorldMinY - 1f, 0f), new Vector2(horizWidth, 2f));
            ConfigureFogPiece(fogRoot.transform, "Fog_Bank_South_Solid",  new Vector3(horizCenterX, WorldMinY - 18f, 0f), new Vector2(horizWidth, 32f));

            // Fog_Edge_East/West están rotados 90° en la escena, así que su eje X de sprite es la altura vertical.
            ConfigureFogPiece(fogRoot.transform, "Fog_Edge_East_Fading",  new Vector3(WorldMaxX + 1f, vertCenterY, 0f), new Vector2(vertHeight, 2f));
            ConfigureFogPiece(fogRoot.transform, "Fog_Bank_East_Solid",   new Vector3(WorldMaxX + 22f, vertCenterY, 0f), new Vector2(40f, vertHeight));

            ConfigureFogPiece(fogRoot.transform, "Fog_Edge_West_Fading",  new Vector3(-33.5f, vertCenterY, 0f), new Vector2(vertHeight, 2f));
            ConfigureFogPiece(fogRoot.transform, "Fog_Bank_West_Solid",   new Vector3(-54.5f, vertCenterY, 0f), new Vector2(40f, vertHeight));

            EditorUtility.SetDirty(fogRoot);
        }

        private static void ConfigureFogPiece(Transform fogRoot, string childName, Vector3 worldPos, Vector2 tiledSize)
        {
            Transform child = fogRoot.Find(childName);
            if (child == null)
                return;

            child.position = worldPos;
            SpriteRenderer sr = child.GetComponent<SpriteRenderer>();
            if (sr != null)
            {
                if (sr.drawMode == SpriteDrawMode.Tiled || sr.drawMode == SpriteDrawMode.Sliced)
                    sr.size = tiledSize;
                EditorUtility.SetDirty(sr);
            }
            EditorUtility.SetDirty(child.gameObject);
        }

        private static void CleanLegacyPlazaAndRelocateMemorial(Transform plazaRoot, List<Transform> all)
        {
            GameObject memorial = FindByName(all, "Memorial_Plaza_Reviewed_Override");

            for (int i = plazaRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = plazaRoot.GetChild(i);
                if (child == null)
                    continue;

                if (string.Equals(child.name, "Memorial_Plaza_Reviewed_Override", StringComparison.Ordinal))
                {
                    memorial = child.gameObject;
                    continue;
                }

                // Eliminar baldosas/pircas/escenario duplicado/soleras heredadas V1
                UnityEngine.Object.DestroyImmediate(child.gameObject);
            }

            if (memorial != null)
            {
                // Sección 9: rostro de Gabriela Mistral al centro (49, 21), escala 1.25.
                // Solo se cambia posición/escala/orden; su sprite, PNG, .meta y GUID son intocables.
                memorial.transform.position = CanonicalMemorialPosition;
                memorial.transform.localScale = CanonicalMemorialScale;
                SpriteRenderer sr = memorial.GetComponent<SpriteRenderer>();
                if (sr != null)
                    sr.sortingOrder = 9;
                EditorUtility.SetDirty(memorial);
            }
            else
            {
                Debug.LogWarning("[PlazaCompositionBuilder] No se encontró Memorial_Plaza_Reviewed_Override en la escena.");
            }
        }

        private static void CleanLegacyCityProps(Transform vegetationRoot, Transform furnitureRoot)
        {
            if (vegetationRoot != null)
            {
                for (int i = vegetationRoot.childCount - 1; i >= 0; i--)
                {
                    Transform child = vegetationRoot.GetChild(i);
                    if (child != null)
                        UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
            }

            if (furnitureRoot != null)
            {
                for (int i = furnitureRoot.childCount - 1; i >= 0; i--)
                {
                    Transform child = furnitureRoot.GetChild(i);
                    if (child == null)
                        continue;

                    // Preservar cercas rústicas del huerto oeste (R20)
                    if (child.name.StartsWith("Fence_Rustic_Garden_", StringComparison.Ordinal))
                        continue;

                    UnityEngine.Object.DestroyImmediate(child.gameObject);
                }
            }
        }

        private static void RebuildStreetsAndBasePavementV2(Transform streetsRoot)
        {
            for (int i = streetsRoot.childCount - 1; i >= 0; i--)
            {
                Transform child = streetsRoot.GetChild(i);
                if (child != null)
                    UnityEngine.Object.DestroyImmediate(child.gameObject);
            }

            Sprite cement = LoadFloorSprite("floor_cement_vicuna") ?? LoadFloorSprite("floor_vereda_vicuna");
            Sprite road = LoadFloorSprite("road_asphalt_vicuna") ?? LoadFloorSprite("road_asphalt");
            Sprite solera = LoadFloorSprite("floor_solera_vicuna");
            Sprite crosswalk = LoadFloorSprite("road_crosswalk_vicuna");

            // 0. Pavimento base continuo de cemento gris neutro (sortingOrder = -60) cubriendo todo
            // el mundo visible (X -36..92, Y -26..62), recortado exactamente alrededor de la huella
            // inviolable del restaurante X [-8.5, 8.5], Y [-11.5, 5.0] (R18 y R25).
            Transform baseRoot = GetOrCreateChild(streetsRoot, "00_UrbanBase_Pavement");
            if (cement != null)
            {
                const float restMinX = -8.5f;
                const float restMaxX = 8.5f;
                const float restMinY = -11.5f;
                const float restMaxY = 5.0f;

                for (int x = -36; x < 92; x += 4)
                {
                    for (int y = -26; y < 62; y += 4)
                    {
                        float x0 = x;
                        float x1 = x + 4f;
                        float y0 = y;
                        float y1 = y + 4f;

                        bool overlapsRestaurant = x1 > restMinX && x0 < restMaxX && y1 > restMinY && y0 < restMaxY;
                        if (!overlapsRestaurant)
                        {
                            CreateUrbanTile("Urban_Base_Cement", cement, new Vector3(x0 + 2f, y0 + 2f, 0f), 4f, 4f, -60, baseRoot);
                            continue;
                        }

                        // Recortar en hasta 4 franjas exactas fuera del restaurante para evitar huecos y respetar R18.
                        if (x0 < restMinX)
                        {
                            float w = restMinX - x0;
                            if (w > 0.05f)
                                CreateUrbanTile("Urban_Base_Cement", cement, new Vector3(x0 + w * 0.5f, y0 + 2f, 0f), w, 4f, -60, baseRoot);
                        }
                        if (x1 > restMaxX)
                        {
                            float w = x1 - restMaxX;
                            if (w > 0.05f)
                                CreateUrbanTile("Urban_Base_Cement", cement, new Vector3(restMaxX + w * 0.5f, y0 + 2f, 0f), w, 4f, -60, baseRoot);
                        }

                        float midX0 = Mathf.Max(x0, restMinX);
                        float midX1 = Mathf.Min(x1, restMaxX);
                        float midW = midX1 - midX0;
                        if (midW > 0.05f)
                        {
                            if (y0 < restMinY)
                            {
                                float h = restMinY - y0;
                                if (h > 0.05f)
                                    CreateUrbanTile("Urban_Base_Cement", cement, new Vector3(midX0 + midW * 0.5f, y0 + h * 0.5f, 0f), midW, h, -60, baseRoot);
                            }
                            if (y1 > restMaxY)
                            {
                                float h = y1 - restMaxY;
                                if (h > 0.05f)
                                    CreateUrbanTile("Urban_Base_Cement", cement, new Vector3(midX0 + midW * 0.5f, restMaxY + h * 0.5f, 0f), midW, h, -60, baseRoot);
                            }
                        }
                    }
                }
            }

            // 0b. Bulevar de expansión del mercado este (X 9..17, Y -12..6, sortingOrder = -55, R16)
            Transform marketAlleyRoot = GetOrCreateChild(streetsRoot, "02_EastMarket_Expansion_Bulevar");
            if (cement != null)
            {
                for (int x = 9; x <= 17; x += 2)
                {
                    for (int y = -12; y <= 6; y += 2)
                    {
                        CreateUrbanTile("MarketExpansion_Ground", cement, new Vector3(x, y, 0f), 2f, 2f, -55, marketAlleyRoot);
                    }
                }
            }
            if (solera != null)
                CreateCurbLine("MarketExpansion_BoundaryCurb", solera, 18f, -12f, 6f, true, marketAlleyRoot);

            // 1. Calle San Martín (Oeste, sin mover: X 20..24, Y -20..44 rematando en Gabriela Mistral)
            for (int y = -20; y <= 42; y += 2)
            {
                CreateUrbanTile("SanMartin_Road", road, new Vector3(22f, y + 1f, 0f), 4f, 2f, -12, streetsRoot);
                CreateUrbanTile("SanMartin_Sidewalk_West", cement, new Vector3(19f, y + 1f, 0f), 2f, 2f, -11, streetsRoot);
                CreateUrbanTile("SanMartin_Sidewalk_East", cement, new Vector3(25f, y + 1f, 0f), 2f, 2f, -11, streetsRoot);
            }
            CreateCurbLine("SanMartin_Curb_West", solera, 20f, -20f, 45f, true, streetsRoot);
            CreateCurbLine("SanMartin_Curb_East", solera, 24f, -20f, 45f, true, streetsRoot);

            // 2. Calle Arturo Prat (Movida al este: X 73..77, Y -20..44; vereda este acotada a X 77..79 para
            // no tapar los interiores de manzana y parronales de Sectores V1 en X 85..90.5)
            for (int y = -20; y <= 42; y += 2)
            {
                CreateUrbanTile("ArturoPrat_Road", road, new Vector3(75f, y + 1f, 0f), 4f, 2f, -12, streetsRoot);
                CreateUrbanTile("ArturoPrat_Sidewalk_West", cement, new Vector3(72.5f, y + 1f, 0f), 1f, 2f, -11, streetsRoot);
                CreateUrbanTile("ArturoPrat_Sidewalk_East", cement, new Vector3(78f, y + 1f, 0f), 2f, 2f, -11, streetsRoot);
            }
            CreateCurbLine("ArturoPrat_Curb_West", solera, 73f, -20f, 45f, true, streetsRoot);
            CreateCurbLine("ArturoPrat_Curb_East", solera, 77f, -20f, 45f, true, streetsRoot);

            // 3. Calle Gabriela Mistral (Movida al norte: Y 41..45, X -14.5..90 incluyendo tramo oeste R25;
            // vereda norte acotada a Y 45..47 para no tapar tejados, patios, parronales ni cerros en Y 47..60.5)
            for (int x = -14; x <= 88; x += 2)
            {
                CreateUrbanTile("GabrielaMistral_Road", road, new Vector3(x + 1f, 43f, 0f), 2f, 4f, -12, streetsRoot, 90f);
                CreateUrbanTile("GabrielaMistral_Sidewalk_South", cement, new Vector3(x + 1f, 40.5f, 0f), 2f, 1f, -11, streetsRoot);
                CreateUrbanTile("GabrielaMistral_Sidewalk_North", cement, new Vector3(x + 1f, 46f, 0f), 2f, 2f, -11, streetsRoot);
            }
            CreateCurbLine("GabrielaMistral_Curb_South", solera, 41f, -14.5f, 90.5f, false, streetsRoot);
            CreateCurbLine("GabrielaMistral_Curb_North", solera, 45f, -14.5f, 90.5f, false, streetsRoot);

            // 4. Calle Chacabuco (Sur, sin mover: Y -5..-1, X 18..90; vereda sur acotada a Y -7..-5)
            for (int x = 18; x <= 88; x += 2)
            {
                CreateUrbanTile("Chacabuco_Road", road, new Vector3(x + 1f, -3f, 0f), 2f, 4f, -12, streetsRoot, 90f);
                CreateUrbanTile("Chacabuco_Sidewalk_North", cement, new Vector3(x + 1f, 0.5f, 0f), 2f, 3f, -11, streetsRoot);
                CreateUrbanTile("Chacabuco_Sidewalk_South", cement, new Vector3(x + 1f, -6f, 0f), 2f, 2f, -11, streetsRoot);
            }
            CreateCurbLine("Chacabuco_Curb_North", solera, -1f, 18f, 90.5f, false, streetsRoot);
            CreateCurbLine("Chacabuco_Curb_South", solera, -5f, 18f, 90.5f, false, streetsRoot);

            // 5. Calle Infante (Paralela sur, sin mover: Y -20..-16, X -14.5..90 per R25;
            // vereda sur en sortingOrder -35 para que el parronal sur (-30) quede visible encima)
            for (int x = -14; x <= 88; x += 2)
            {
                CreateUrbanTile("Infante_Road", road, new Vector3(x + 1f, -18f, 0f), 2f, 4f, -12, streetsRoot, 90f);
                CreateUrbanTile("Infante_Sidewalk_North", cement, new Vector3(x + 1f, -15f, 0f), 2f, 2f, -11, streetsRoot);
                CreateUrbanTile("Infante_Sidewalk_South", cement, new Vector3(x + 1f, -21f, 0f), 2f, 2f, -35, streetsRoot);
            }
            CreateCurbLine("Infante_Curb_North", solera, -16f, -14.5f, 90.5f, false, streetsRoot);
            CreateCurbLine("Infante_Curb_South", solera, -20f, -14.5f, 90.5f, false, streetsRoot);

            // 6. Pasos peatonales en intersecciones principales
            if (crosswalk != null)
            {
                Vector3[] crosswalkPositions =
                {
                    new Vector3(22f, 40f, 0f), new Vector3(22f, 46f, 0f),
                    new Vector3(75f, 40f, 0f), new Vector3(75f, 46f, 0f),
                    new Vector3(22f, 0.5f, 0f), new Vector3(22f, -6.5f, 0f),
                    new Vector3(75f, 0.5f, 0f), new Vector3(75f, -6.5f, 0f),
                    new Vector3(22f, -15f, 0f), new Vector3(22f, -21f, 0f),
                    new Vector3(75f, -15f, 0f), new Vector3(75f, -21f, 0f)
                };
                for (int i = 0; i < crosswalkPositions.Length; i++)
                {
                    GameObject cw = new GameObject("Crosswalk");
                    cw.transform.SetParent(streetsRoot, false);
                    cw.transform.position = crosswalkPositions[i];
                    SpriteRenderer sr = cw.AddComponent<SpriteRenderer>();
                    sr.sprite = crosswalk;
                    sr.sortingOrder = -11;
                }
            }

            // 7. Tilemap SRPBatch en [City_Vicuna_World] (invariante PolishedWorldMultiplayerMapTests)
            GameObject gridGo = new GameObject("UrbanBase_SRPBatch_Grid");
            gridGo.transform.SetParent(streetsRoot, false);
            Grid grid = gridGo.AddComponent<Grid>();
            grid.cellSize = new Vector3(2f, 2f, 0f);

            GameObject tilemapGo = new GameObject("UrbanBase_SRPBatch_Tilemap");
            tilemapGo.transform.SetParent(gridGo.transform, false);
            tilemapGo.AddComponent<Tilemap>();
            TilemapRenderer tilemapRenderer = tilemapGo.AddComponent<TilemapRenderer>();
            tilemapRenderer.mode = TilemapRenderer.Mode.SRPBatch;
            tilemapRenderer.sortingOrder = -61;
        }

        private static void RelocateLandmarksAndFacadesV2(List<Transform> all, Transform buildingsRoot)
        {
            foreach (KeyValuePair<string, Vector3> kv in PlazaV2LandmarkPositions)
            {
                GameObject go = FindByName(all, kv.Key);
                if (go == null)
                    continue;

                // Torre Bauer v4: patrimonio protegido, solo cambia su posición en escena
                go.transform.position = kv.Value;
                if (!go.activeSelf)
                    go.SetActive(true);

                SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null && !sr.enabled)
                    sr.enabled = true;

                // R21: colisionador 4x5 en locales y casonas (sin tocar el collider patrimonial de Torre Bauer)
                if (!string.Equals(kv.Key, "Landmark_Torre_Bauer", StringComparison.Ordinal) &&
                    (kv.Key.StartsWith("Store_", StringComparison.Ordinal) ||
                     kv.Key.StartsWith("Casona_Colonial_", StringComparison.Ordinal)))
                {
                    bool bottomPivot = sr != null && sr.sprite != null &&
                                       sr.sprite.pivot.y <= sr.sprite.rect.height * 0.1f;
                    EnsureFacadeColliderR21(go, bottomPivot);
                }

                EditorUtility.SetDirty(go);
            }

            // R22 + R21: poblar de forma idempotente fachadas reales de Vicuña en Gabriela Mistral,
            // Arturo Prat y Chacabuco reutilizando exclusivamente los PNG existentes de Art/Exterior/Facades.
            if (buildingsRoot != null)
            {
                for (int i = 0; i < PlazaV2AdditionalFacades.Length; i++)
                {
                    FacadeSpec spec = PlazaV2AdditionalFacades[i];
                    GameObject existing = FindByName(all, spec.Name);
                    if (existing == null)
                    {
                        Transform direct = buildingsRoot.Find(spec.Name);
                        if (direct != null)
                            existing = direct.gameObject;
                    }

                    GameObject go = existing;
                    if (go == null)
                    {
                        go = new GameObject(spec.Name);
                        go.transform.SetParent(buildingsRoot, false);
                        all.Add(go.transform);
                    }

                    go.transform.position = spec.Position;
                    go.transform.localRotation = Quaternion.identity;
                    go.transform.localScale = Vector3.one;
                    if (!go.activeSelf)
                        go.SetActive(true);

                    SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
                    if (sr == null)
                        sr = go.AddComponent<SpriteRenderer>();

                    Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spec.SpriteAssetPath);
                    sr.sortingOrder = spec.SortingOrder;
                    if (sprite != null)
                    {
                        sr.sprite = sprite;
                        sr.enabled = true;
                        WireTimeOfDayVariants(go, sprite, spec.SpriteAssetPath);
                    }
                    else
                    {
                        sr.sprite = null;
                        sr.enabled = false;
                        Debug.LogWarning("[PlazaCompositionBuilder] No se pudo cargar la fachada existente '" +
                                         spec.SpriteAssetPath + "' para '" + spec.Name + "' (R27).");
                    }

                    EnsureFacadeColliderR21(go, spec.BottomCenterPivot);
                    EditorUtility.SetDirty(go);
                }
            }

            // Asegurar que Tienda_Queseria_Sofia (Plantas Sofía) permanece alineada en (18, 21)
            // completamente despejada ahora que la Torre Bauer está en (17, 46) y Municipalidad en (10.5, 46.5).
            GameObject sofia = FindByName(all, "Tienda_Queseria_Sofia");
            if (sofia != null)
            {
                sofia.transform.position = new Vector3(18f, 21f, 0f);
                EditorUtility.SetDirty(sofia);
            }
        }

        private static void EnsureFacadeColliderR21(GameObject go, bool bottomCenterPivot)
        {
            if (go == null)
                return;

            BoxCollider2D col = go.GetComponent<BoxCollider2D>();
            if (col == null)
                col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            col.size = new Vector2(4f, 5f);
            col.offset = bottomCenterPivot ? new Vector2(0f, 2.5f) : Vector2.zero;
        }

        /// <summary>
        /// Repara cualquier <see cref="Renderer"/> de la escena cuyo material sea nulo o apunte a un
        /// shader faltante (<c>Hidden/InternalErrorShader</c>, renderizado en magenta), por ejemplo las
        /// parcelas <c>CropPlot_West_Row2_1..3</c> y sus hijos <c>PlantVisual</c>.
        /// </summary>
        public static int RepairBrokenRendererMaterials(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                return 0;

            Material canonicalSpriteMat = ResolveCanonicalSpriteMaterial(scene);
            if (canonicalSpriteMat == null)
            {
                Debug.LogWarning("[PlazaCompositionBuilder] No se pudo resolver un material URP Sprite válido para reparar materiales rotos.");
                return 0;
            }

            int repaired = 0;
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                if (roots[r] == null)
                    continue;

                Renderer[] renderers = roots[r].GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Renderer renderer = renderers[i];
                    if (renderer == null)
                        continue;

                    Material[] mats = renderer.sharedMaterials;
                    if (mats == null || mats.Length == 0)
                    {
                        if (renderer is SpriteRenderer || renderer is TilemapRenderer)
                        {
                            renderer.sharedMaterial = canonicalSpriteMat;
                            EditorUtility.SetDirty(renderer);
                            repaired++;
                        }
                        continue;
                    }

                    bool changed = false;
                    for (int m = 0; m < mats.Length; m++)
                    {
                        if (IsBrokenMaterial(mats[m]))
                        {
                            mats[m] = canonicalSpriteMat;
                            changed = true;
                        }
                    }

                    if (changed)
                    {
                        renderer.sharedMaterials = mats;
                        EditorUtility.SetDirty(renderer);
                        repaired++;
                    }
                }
            }

            if (repaired > 0)
                Debug.Log("[PlazaCompositionBuilder] Materiales rotos/magenta reparados en '" + scene.name + "': " + repaired + ".");

            return repaired;
        }

        public static bool IsBrokenMaterial(Material mat)
        {
            if (mat == null || mat.shader == null)
                return true;

            string shaderName = mat.shader.name;
            if (string.IsNullOrEmpty(shaderName))
                return true;

            return string.Equals(shaderName, "Hidden/InternalErrorShader", StringComparison.OrdinalIgnoreCase);
        }

        private static Material ResolveCanonicalSpriteMaterial(Scene scene)
        {
            // 1. Material canónico URP Sprite-Lit-Default por GUID
            string guidPath = AssetDatabase.GUIDToAssetPath(CanonicalUrpSpriteMaterialGuid);
            if (!string.IsNullOrEmpty(guidPath))
            {
                Material byGuid = AssetDatabase.LoadAssetAtPath<Material>(guidPath);
                if (!IsBrokenMaterial(byGuid))
                    return byGuid;
            }

            // 2. Copiar de cualquier SpriteRenderer sano de la escena (ej. CropPlot_8_17)
            GameObject[] roots = scene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                if (roots[r] == null)
                    continue;

                SpriteRenderer[] srs = roots[r].GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < srs.Length; i++)
                {
                    if (srs[i] != null && !IsBrokenMaterial(srs[i].sharedMaterial))
                        return srs[i].sharedMaterial;
                }
            }

            // 3. Fallback: material por defecto de un SpriteRenderer recién creado
            GameObject temp = new GameObject("__TempSpriteMatProbe");
            try
            {
                SpriteRenderer probe = temp.AddComponent<SpriteRenderer>();
                if (!IsBrokenMaterial(probe.sharedMaterial))
                    return probe.sharedMaterial;
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(temp);
            }

            Shader fallbackShader = Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default") ??
                                    Shader.Find("Sprites/Default");
            return fallbackShader != null ? new Material(fallbackShader) : null;
        }

        private static void RelocateNpcsWaypointsAndCameraV2(Scene scene, List<Transform> all, Transform pedestriansRoot)
        {
            // NPC_Chef_Matias estaba en (28, 7), colindando con Flores_2 (27.8, 7).
            // Se reubica en la entrada oeste peatonal de la plaza (27.2, 21.0), 100% despejado.
            GameObject matias = FindByName(all, "NPC_Chef_Matias");
            if (matias != null)
            {
                matias.transform.position = new Vector3(27.2f, 21.0f, 0f);
                // Usar la figura del juego y no la lámina de referencia con fondo gris.
                VillaDelChef.NPC.NPCController npcMatias = matias.GetComponent<VillaDelChef.NPC.NPCController>();
                if (npcMatias != null) npcMatias.UpdateVisuals();
                EditorUtility.SetDirty(matias);
            }

            // Actualizar waypoints de peatones para la plaza V2 grande (X 26..72, Y 2..40)
            VicunaPedestrianSpawner spawner = pedestriansRoot != null
                ? pedestriansRoot.GetComponent<VicunaPedestrianSpawner>()
                : null;
            if (spawner == null)
            {
                for (int i = 0; i < all.Count; i++)
                {
                    if (all[i] == null) continue;
                    spawner = all[i].GetComponent<VicunaPedestrianSpawner>();
                    if (spawner != null) break;
                }
            }

            if (spawner != null)
            {
                spawner.sidewalkWaypointsWest = new List<Vector3>
                {
                    new Vector3(25.0f, 38.0f, 0f),
                    new Vector3(25.0f, 21.0f, 0f),
                    new Vector3(25.0f, 10.0f, 0f),
                    new Vector3(25.0f, -2.0f, 0f)
                };
                spawner.sidewalkWaypointsNorth = new List<Vector3>
                {
                    new Vector3(26.0f, 40.5f, 0f),
                    new Vector3(40.0f, 40.5f, 0f),
                    new Vector3(58.0f, 40.5f, 0f),
                    new Vector3(72.0f, 40.5f, 0f)
                };
                spawner.plazaWaypoints = new List<Vector3>
                {
                    new Vector3(27.5f, 21.0f, 0f),
                    new Vector3(40.0f, 21.0f, 0f),
                    new Vector3(49.0f, 30.0f, 0f),
                    new Vector3(49.0f, 38.5f, 0f),
                    new Vector3(70.5f, 38.5f, 0f),
                    new Vector3(70.5f, 21.0f, 0f),
                    new Vector3(58.0f, 21.0f, 0f),
                    new Vector3(49.0f, 12.0f, 0f),
                    new Vector3(27.5f, 12.0f, 0f),
                    new Vector3(27.5f, 21.0f, 0f)
                };
                spawner.plazaToRestaurantPath = new List<Vector3>
                {
                    new Vector3(49.0f, 30.0f, 0f),
                    new Vector3(40.0f, 21.0f, 0f),
                    new Vector3(27.5f, 21.0f, 0f),
                    new Vector3(19.0f, 14.0f, 0f),
                    new Vector3(12.0f, 8.0f, 0f)
                };
                spawner.plazaBenchSpots = new List<Vector3>
                {
                    new Vector3(46.45f, 25.55f, 0f),
                    new Vector3(51.55f, 25.55f, 0f),
                    new Vector3(46.45f, 14.35f, 0f),
                    new Vector3(51.55f, 14.35f, 0f),
                    new Vector3(32.8f,  22.25f, 0f),
                    new Vector3(63.0f,  23.0f,  0f)
                };
                EditorUtility.SetDirty(spawner);
            }

            // Actualizar límites de cámara para cubrir el mundo expandido (X -14.5..90.5, Y -22.5..60.5)
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] == null) continue;
                CameraController2D camCtrl = all[i].GetComponent<CameraController2D>();
                if (camCtrl != null)
                {
                    camCtrl.minBounds = new Vector2(-28.0f, -23.0f);
                    camCtrl.maxBounds = new Vector2(91.0f, 61.0f);
                    EditorUtility.SetDirty(camCtrl);
                }
            }
        }

        private static Sprite LoadFloorSprite(string fileStem)
        {
            Sprite s = Resources.Load<Sprite>("Floor/" + fileStem);
            if (s != null) return s;

            s = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Resources/Floor/" + fileStem + ".png");
            if (s != null) return s;

            return AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Floor/" + fileStem + ".png");
        }

        private static void CreateUrbanTile(string name, Sprite sprite, Vector3 center, float width, float height, int sortingOrder, Transform parent, float rotationZ = 0f)
        {
            if (sprite == null)
                return;

            Vector2 naturalSize = sprite.bounds.size;
            if (naturalSize.x <= 0.001f || naturalSize.y <= 0.001f)
                return;

            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = center;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, rotationZ);
            bool rotated90 = Mathf.Abs(Mathf.DeltaAngle(rotationZ, 90f)) < 1f ||
                             Mathf.Abs(Mathf.DeltaAngle(rotationZ, 270f)) < 1f;
            float sx = (rotated90 ? height : width) / naturalSize.x;
            float sy = (rotated90 ? width : height) / naturalSize.y;
            go.transform.localScale = new Vector3(sx, sy, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            sr.color = Color.white;
        }

        private static void CreateCurbLine(string name, Sprite sprite, float fixedAxis, float from, float to, bool vertical, Transform parent)
        {
            if (sprite == null)
                return;

            float step = Mathf.Max(0.5f, sprite.bounds.size.x);
            for (float cursor = from; cursor < to; cursor += step)
            {
                float length = Mathf.Min(step, to - cursor);
                if (length <= 0.1f)
                    continue;

                Vector3 pos = vertical
                    ? new Vector3(fixedAxis, cursor + length * 0.5f, 0f)
                    : new Vector3(cursor + length * 0.5f, fixedAxis, 0f);

                GameObject go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.transform.position = pos;
                go.transform.localScale = new Vector3(length / step, 1f, 1f);
                if (vertical)
                    go.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = sprite;
                sr.sortingOrder = -10;
            }
        }

        #endregion

        #region Helpers

        private static Transform GetOrCreateChild(Transform parent, string name)
        {
            Transform t = parent.Find(name);
            if (t == null)
            {
                GameObject go = new GameObject(name);
                go.transform.SetParent(parent, false);
                t = go.transform;
            }
            return t;
        }

        private static List<Transform> CollectAllTransforms(Scene scene)
        {
            List<Transform> list = new List<Transform>();
            GameObject[] roots = scene.GetRootGameObjects();
            for (int i = 0; i < roots.Length; i++)
            {
                if (roots[i] != null)
                    list.AddRange(roots[i].GetComponentsInChildren<Transform>(true));
            }
            return list;
        }

        private static GameObject FindByName(List<Transform> all, string exactName)
        {
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && string.Equals(all[i].name, exactName, StringComparison.Ordinal))
                    return all[i].gameObject;
            }
            return null;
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
                box.isTrigger = false;

                string name = row.nombre_go == null ? string.Empty : row.nombre_go.Trim();
                if (string.Equals(name, "Decor_Escenario_Plaza_Mistral", StringComparison.OrdinalIgnoreCase))
                {
                    // Centrado en (49, 5.2) cuando el GO está en (49, 6)
                    box.offset = new Vector2(0f, -0.8f);
                }
                else if (string.Equals(name, "Pileta", StringComparison.OrdinalIgnoreCase))
                {
                    // Centrado en (35, 25.2) cuando el GO está en (35, 26.2)
                    box.offset = new Vector2(0f, -1.0f);
                }
                else
                {
                    // Las cajas parten de Y hacia arriba (PLANO_COMPOSICION_PLAZA_V2.md)
                    box.offset = new Vector2(0f, row.size_y * 0.5f);
                }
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

        #endregion
    }
}
#endif
