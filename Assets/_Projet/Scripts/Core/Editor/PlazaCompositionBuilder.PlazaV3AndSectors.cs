#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Environment;
using VillaDelChef.Farming;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTools
{
    /// <summary>
    /// Extensión PV4 de <see cref="PlazaCompositionBuilder"/>:
    /// - Plaza Gabriela Mistral V3 según <c>DISENO_PLAZA_V2.md</c> sección 11 y
    ///   <c>boceto_dueno_redondelas.png</c>: dos diagonales esquina a esquina, centro con el
    ///   rostro protegido de Gabriela Mistral en círculo pequeño, anillo medio oval y anillo
    ///   exterior oval que cruzan las diagonales, prados con pimientos, sin ejes rectos en cruz,
    ///   sin pileta noroeste, escenario (49,6) y 8 puestos al sur intactos, faroles al borde de
    ///   los anillos sin solapes y marcadores vacíos <c>TODO_ARTE_&lt;pieza&gt;</c> sin sprite.
    /// - Integración de <c>PLANO_SECTORES_V1.csv</c> (259 filas) y sincronización de
    ///   <c>Candidatos/Sectores_V1</c> a <c>Art/Environment/SectoresV1</c> y
    ///   <c>Resources/Decorations/SectoresV1</c> (16 PPU, Point, sin compresión).
    /// - Punto de entrada único <see cref="BuildPlazaV3AndSectorsBatch"/> sin
    ///   <c>EditorApplication.Exit</c> (R30).
    /// </summary>
    public static partial class PlazaCompositionBuilder
    {
        /// <summary>Ruta del plano de sectores V1 (259 filas).</summary>
        public const string CsvPathSectoresV1 =
            "Assets/_Projet/Documentation/PlanLanzamiento/Arte/Plaza/PLANO_SECTORES_V1.csv";

        /// <summary>Raíz canónico de los sectores urbanos V1 en escena.</summary>
        public const string SectorsRootName = "Sectores_Vicuna_V1";

        /// <summary>Carpeta de destino en Art/Environment para sprites de Sectores V1.</summary>
        public const string ArtEnvironmentSectoresV1Folder = "Assets/_Projet/Art/Environment/SectoresV1";

        /// <summary>Carpeta de destino en Resources para sprites de Sectores V1.</summary>
        public const string ResourcesSectoresV1Folder = "Assets/_Projet/Resources/Decorations/SectoresV1";

        /// <summary>Prefijo obligatorio para marcadores vacíos de arte faltante para Codex.</summary>
        public const string TodoArtePrefix = "TODO_ARTE_";

        /// <summary>Límites canónicos de la Plaza Gabriela Mistral V3 ampliada (60×50 tiles, R2).</summary>
        public const float PlazaV3MinX = 26f;
        public const float PlazaV3MaxX = 86f;
        public const float PlazaV3MinY = 2f;
        public const float PlazaV3MaxY = 52f;

        /// <summary>Centro de la Plaza Gabriela Mistral V3 ampliada (X 26..86, Y 2..52).</summary>
        public static readonly Vector2 PlazaV3Center = new Vector2(56f, 27f);

        /// <summary>Posición canónica del memorial v5 al centro de Plaza V3 ampliada.</summary>
        public static readonly Vector3 PlazaV3MemorialPosition = new Vector3(56f, 27f, 0f);

        /// <summary>Posición canónica del escenario cultural en el borde sur de Plaza V3 ampliada.</summary>
        public static readonly Vector3 PlazaV3EscenarioPosition = new Vector3(56f, 6f, 0f);

        /// <summary>Extremos de las dos diagonales esquina a esquina de Plaza V3 (60×50).</summary>
        public static readonly Vector2 PlazaV3Diag0Start = new Vector2(27f, 3f);
        public static readonly Vector2 PlazaV3Diag0End = new Vector2(85f, 51f);
        public static readonly Vector2 PlazaV3Diag1Start = new Vector2(27f, 51f);
        public static readonly Vector2 PlazaV3Diag1End = new Vector2(85f, 3f);

        /// <summary>Semiejes del anillo medio oval escalado proporcionalmente a 60×50 (sección 11).</summary>
        public const float MiddleRingRx = 15.0f;
        public const float MiddleRingRy = 12.0f;

        /// <summary>Semiejes del anillo exterior oval escalado proporcionalmente a 60×50 (sección 11).</summary>
        public const float OuterRingRx = 24.5f;
        public const float OuterRingRy = 18.5f;

        /// <summary>Radio aproximado del círculo pequeño central alrededor del rostro.</summary>
        public const float CenterCircleRadius = 5.2f;

        private static readonly string[] PlazaV3AdditionalTiles =
        {
            "Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Plaza_V2/adoquin.png",
            "Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Plaza_V2/maicillo.png",
            "Assets/_Projet/Documentation/PlanLanzamiento/Arte/Candidatos/Plaza_V2/cesped_centro.png"
        };

        // Mapeo de filas de PLANO_SECTORES_V1.csv a GameObjects ya existentes en 02_Restaurant.unity
        // para reubicarlos por identidad sin crear duplicados (PLANO_SECTORES_V1.md "Contrato de montaje").
        private static readonly Dictionary<string, string> SectorRowToExistingSceneObject =
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                // 7 tiendas del bulevar norte (reubicar preservando VendorBuilding, ShopDoor, NPCs y R21)
                { "SV1_store_pescaderia_lucas_015",    "Tienda_Pescaderia_Marina" },
                { "SV1_store_carniceria_bruno_016",    "Tienda_Carniceria_Bruno" },
                { "SV1_store_verduleria_elena_017",    "Tienda_Verduleria_Elena" },
                { "SV1_store_panaderia_tomas_018",     "Tienda_Panaderia_Tomas" },
                { "SV1_store_especias_condimentos_019","Tienda_Especias_Condimentos" },
                { "SV1_store_bazar_amelia_020",        "Tienda_Bazar_Amelia" },
                { "SV1_store_queseria_sofia_021",      "Tienda_Queseria_Sofia" },

                // Frente cívico norte (Gabriela Mistral)
                { "SV1_facade_casona_colonial_vicuna_024",         "Store_Cafe_Zamora" },
                { "SV1_facade_casona_colonial_blanca_025",         "Casona_Colonial_1" },
                { "SV1_cand_facade_teatro_municipal_vicuna_026",   "Landmark_Teatro_Municipal" },
                { "SV1_facade_municipalidad_vicuna_027",           "Landmark_Municipalidad_Vicuna" },
                { "SV1_facade_iglesia_inmaculada_vicuna_031",      "Landmark_Iglesia_Inmaculada_Concepcion" },
                { "SV1_cand_facade_museo_arte_sacro_vicuna_032",   "Landmark_Museo_Arte_Sacro" },
                { "SV1_facade_pueblito_artesanos_vicuna_033",      "Landmark_Pueblito_de_los_Artesanos" },

                // Calle Arturo Prat (este)
                { "SV1_La_Casona_234_054",  "Store_La_Casona_234" },
                { "SV1_La_Bilbaina_055",    "Store_Heladeria_La_Bilbaina" },
                { "SV1_Hotel_Terral_056",   "Hotel_Terral_and_Spa" },
                { "SV1_BancoPatito_057",    "Store_BancoPatito_Vicuna" },
                { "SV1_Cruz_Verde_058",     "Store_Farmacia_Cruz_Verde" },
                { "SV1_Chivato_Negro_059",  "Store_Chivato_Negro" },
                { "SV1_El_Cobre_060",       "Store_Fuente_El_Cobre" },
                { "SV1_Cafe_Zamora_061",    "Casona_Colonial_2" },
                { "SV1_Unimarc_062",        "Store_Supermercado_Unimarc" },

                // Manzana sur (Calle Chacabuco)
                { "SV1_Casona_1_063",       "Casona_Colonial_6" },
                { "SV1_Casona_2_064",       "Casona_Colonial_5" },
                { "SV1_Cafe_Elqui_065",     "Store_Cafe_Elqui_Chacabuco" },
                { "SV1_Cultura_066",        "Landmark_Casa_de_la_Cultura" },
                { "SV1_Casona_3_067",       "Casona_Colonial_3" },
                { "SV1_Emporio_068",        "Store_Emporio_Chacabuco" },
                { "SV1_Casona_4_069",       "Casona_Colonial_4" }
            };

        private static readonly string[] ObsoleteLegacyFacadeNames =
        {
            "Casona_Colonial_7"
        };

        /// <summary>
        /// Punto de entrada único por lotes PV4: sincroniza sprites de Plaza V2 y Sectores V1,
        /// aplica expansión urbana/límites/calles sin tocar la huella del restaurante (R18),
        /// construye Plaza V3 según sección 11 (diagonales, círculo pequeño central, anillo medio oval,
        /// anillo exterior oval, sin cruz ni pileta NO, con marcadores TODO_ARTE_*), integra las 259
        /// filas de <c>PLANO_SECTORES_V1.csv</c>, repara materiales rotos y guarda
        /// <c>02_Restaurant.unity</c>. Nunca invoca <c>EditorApplication.Exit</c> (R30).
        /// </summary>
        public static void BuildPlazaV3AndSectorsBatch()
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

            List<Row> plazaRows = ReadPlan(CsvPathV2);
            List<Row> sectorRows = ReadPlan(CsvPathSectoresV1);
            if (sectorRows.Count == 0)
            {
                Debug.LogError("[PlazaCompositionBuilder] El plano de sectores V1 no contiene filas: " + CsvPathSectoresV1);
                return;
            }

            SyncPlazaV2SpritesToProject(plazaRows);
            SyncSectoresV1SpritesToProject(sectorRows);

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            ApplyPlazaV2UrbanExpansion(scene);
            GameObject plazaRoot = BuildPlazaV3InScene(scene);
            GameObject sectorsRoot = BuildSectorsV1InScene(scene, sectorRows);
            BuildRestaurantFacadeInCityScene(scene);
            EnsureRestaurantLotPavementInCityScene(scene);
            UpdatePedestrianWaypointsForPlazaV3(scene);
            RepairBrokenRendererMaterials(scene);

            EditorSceneManager.MarkSceneDirty(scene);
            bool saved = EditorSceneManager.SaveScene(scene);

            int plazaRenderers = plazaRoot == null ? 0 : plazaRoot.GetComponentsInChildren<SpriteRenderer>(true).Length;
            int sectorRenderers = sectorsRoot == null ? 0 : sectorsRoot.GetComponentsInChildren<SpriteRenderer>(true).Length;

            Debug.Log("[PlazaCompositionBuilder] Plaza V3 + Sectores V1 guardados en " + ScenePath +
                      " (saved=" + saved + "). Plaza SpriteRenderers: " + plazaRenderers +
                      ", Sectores SpriteRenderers: " + sectorRenderers +
                      ", filas Sectores V1: " + sectorRows.Count + ".");
        }

        [MenuItem("Tools/Villa del Chef/Urbanismo/Construir Plaza V3 y Sectores V1 (Batch)", false, 213)]
        public static void BuildPlazaV3AndSectorsMenu()
        {
            BuildPlazaV3AndSectorsBatch();
        }

        #region Sprite Sync (Sectores V1 + Plaza V3 Tiles)

        /// <summary>
        /// Copia los sprites candidatos de <c>Candidatos/Sectores_V1</c> (y sus variantes R33) a
        /// <c>Assets/_Projet/Art/Environment/SectoresV1</c> y
        /// <c>Assets/_Projet/Resources/Decorations/SectoresV1</c>, además de asegurar los mosaicos
        /// <c>adoquin</c>, <c>maicillo</c> y <c>cesped_centro</c> en PlazaV2, configurando todos
        /// con PPU 16, Point y sin compresión.
        /// </summary>
        public static int SyncSectoresV1SpritesToProject(List<Row> sectorRows)
        {
            EnsureDirectoryExists(ArtEnvironmentSectoresV1Folder);
            EnsureDirectoryExists(ResourcesSectoresV1Folder);
            EnsureDirectoryExists(ArtEnvironmentPlazaV2Folder);
            EnsureDirectoryExists(ResourcesPlazaV2Folder);

            HashSet<string> processed = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> importedSectorPaths = new List<string>();
            List<string> importedPlazaPaths = new List<string>();
            int copied = 0;

            // 1. Mosaicos de Plaza_V2 requeridos por los anillos V3 y Sectores V1
            for (int i = 0; i < PlazaV3AdditionalTiles.Length; i++)
            {
                copied += CopySingleSpriteAndVariantsToFolders(
                    PlazaV3AdditionalTiles[i],
                    ArtEnvironmentPlazaV2Folder,
                    ResourcesPlazaV2Folder,
                    importedPlazaPaths);
            }

            // 2. Piezas de Candidatos/Sectores_V1 desde el CSV o el directorio completo
            if (sectorRows != null)
            {
                for (int i = 0; i < sectorRows.Count; i++)
                {
                    Row row = sectorRows[i];
                    if (row == null || string.IsNullOrEmpty(row.sprite_candidato))
                        continue;

                    string rel = row.sprite_candidato.Trim().Replace('\\', '/');
                    if (!IsCandidateSectoresV1SpritePath(rel))
                        continue;
                    if (!processed.Add(rel))
                        continue;

                    string fileName = Path.GetFileName(rel);
                    if (string.IsNullOrEmpty(fileName) || ProtectedAssetFileNames.Contains(fileName))
                        continue;

                    copied += CopySingleSpriteAndVariantsToFolders(
                        AssetRoot + rel,
                        ArtEnvironmentSectoresV1Folder,
                        ResourcesSectoresV1Folder,
                        importedSectorPaths);
                }
            }

            if (importedPlazaPaths.Count > 0 || importedSectorPaths.Count > 0)
            {
                AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

                for (int i = 0; i < importedPlazaPaths.Count; i++)
                {
                    ConfigurePixelArtSpriteImporterEx(importedPlazaPaths[i], true, true);
                }

                for (int i = 0; i < importedSectorPaths.Count; i++)
                {
                    string assetPath = importedSectorPaths[i];
                    bool isTiledCenter = IsSectorTiledCenterFileName(Path.GetFileNameWithoutExtension(assetPath));
                    ConfigurePixelArtSpriteImporterEx(assetPath, isTiledCenter, isTiledCenter);
                }
            }

            Debug.Log("[PlazaCompositionBuilder] Sincronización Sectores V1 completada. Archivos copiados: " + copied + ".");
            return copied;
        }

        private static bool IsCandidateSectoresV1SpritePath(string relativePath)
        {
            return !string.IsNullOrEmpty(relativePath) &&
                   relativePath.StartsWith("Documentation/PlanLanzamiento/Arte/Candidatos/Sectores_V1/",
                       StringComparison.OrdinalIgnoreCase);
        }

        private static bool IsSectorTiledCenterFileName(string fileStem)
        {
            if (string.IsNullOrEmpty(fileStem))
                return false;

            string lower = StripTimeOfDaySuffix(fileStem.ToLowerInvariant());
            return lower.StartsWith("telon_cerros_elqui", StringComparison.Ordinal) ||
                   lower.StartsWith("parronal_borde", StringComparison.Ordinal) ||
                   lower.StartsWith("patio_parron", StringComparison.Ordinal) ||
                   lower.StartsWith("tejado_manzana_", StringComparison.Ordinal);
        }

        private static string StripTimeOfDaySuffix(string lowerStem)
        {
            for (int i = 0; i < TimeOfDaySuffixes.Length; i++)
            {
                if (lowerStem.EndsWith(TimeOfDaySuffixes[i], StringComparison.Ordinal))
                    return lowerStem.Substring(0, lowerStem.Length - TimeOfDaySuffixes[i].Length);
            }
            return lowerStem;
        }

        private static int CopySingleSpriteAndVariantsToFolders(
            string sourceBaseAssetPath,
            string artFolder,
            string resFolder,
            List<string> importedPaths)
        {
            int copied = 0;
            if (!File.Exists(sourceBaseAssetPath))
                return 0;

            string dir = Path.GetDirectoryName(sourceBaseAssetPath);
            string stem = Path.GetFileNameWithoutExtension(sourceBaseAssetPath);
            string ext = Path.GetExtension(sourceBaseAssetPath);

            List<string> files = new List<string> { sourceBaseAssetPath };
            for (int i = 0; i < TimeOfDaySuffixes.Length; i++)
            {
                string variant = Path.Combine(dir ?? string.Empty, stem + TimeOfDaySuffixes[i] + ext).Replace('\\', '/');
                if (File.Exists(variant))
                    files.Add(variant);
            }

            for (int i = 0; i < files.Count; i++)
            {
                string src = files[i];
                string fileName = Path.GetFileName(src);
                if (ProtectedAssetFileNames.Contains(fileName))
                    continue;

                string artDest = artFolder + "/" + fileName;
                string resDest = resFolder + "/" + fileName;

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

        private static void ConfigurePixelArtSpriteImporterEx(string assetPath, bool useCenterPivot, bool repeatWrap)
        {
            ConfigurePixelArtSpriteImporter(assetPath, useCenterPivot);
            if (!repeatWrap)
                return;

            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
                return;

            if (importer.wrapMode != TextureWrapMode.Repeat)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.SaveAndReimport();
            }
        }

        #endregion

        #region Plaza V3 (Sección 11 — Diagonales + Anillos Ovales)

        /// <summary>
        /// Construye (de forma idempotente) la Plaza Gabriela Mistral V3 según la sección 11 de
        /// <c>DISENO_PLAZA_V2.md</c> y <c>boceto_dueno_redondelas.png</c>:
        /// - Dos diagonales esquina a esquina, sin ejes rectos en cruz.
        /// - Centro (49,21) con círculo pequeño para el rostro protegido de Gabriela Mistral
        ///   (sin pileta noroeste).
        /// - Anillo medio oval (rx=11.5, ry=9.2) y anillo exterior oval (rx=19.0, ry=14.0)
        ///   construidos con adoquín peatonal existente, 100% caminables.
        /// - Prados entre anillos con pimientos (sin invadir anillos ni diagonales).
        /// - Escenario cultural (49,6) sortingOrder 8 con BoxCollider2D y GUID protegido + 8 puestos al sur.
        /// - Faroles al borde de los anillos sin solapes y marcadores vacíos <c>TODO_ARTE_*</c> sin sprite.
        /// </summary>
        public static GameObject BuildPlazaV3InScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                throw new ArgumentException("La escena indicada no es válida o no está cargada.", "scene");

            // Idempotencia: reemplazar solo nuestro raíz Plaza_Mistral_Composicion
            GameObject[] previousRoots = scene.GetRootGameObjects();
            for (int i = 0; i < previousRoots.Length; i++)
            {
                GameObject prev = previousRoots[i];
                if (prev != null && string.Equals(prev.name, RootName, StringComparison.Ordinal))
                    UnityEngine.Object.DestroyImmediate(prev);
            }

            GameObject root = new GameObject(RootName);
            if (root.scene != scene)
                SceneManager.MoveGameObjectToScene(root, scene);

            Transform sueloGroup = CreateGroup(root.transform, "Suelo");
            Transform bordeGroup = CreateGroup(root.transform, "Borde");
            Transform vegGroup = CreateGroup(root.transform, "Vegetacion");
            Transform mobGroup = CreateGroup(root.transform, "Mobiliario");
            Transform hitoGroup = CreateGroup(root.transform, "Hito");
            Transform luzGroup = CreateGroup(root.transform, "Luz");
            Transform todoGroup = CreateGroup(root.transform, "MarcadoresArte");

            // 1. Suelo base 60×50 (X 26..86, Y 2..52, centro 56, 27): vereda perimetral + césped continuo único
            // (SIN 4 cuadrantes jardin_grande que dibujaban bordes grises en cruz) + 2 diagonales esquina a esquina.
            const float plazaScaleX = (PlazaV3MaxX - PlazaV3MinX) / 46f;
            const float plazaScaleY = (PlazaV3MaxY - PlazaV3MinY) / 38f;

            GameObject vereda = CreatePlazaV3Sprite(sueloGroup, "PlazaTile_vereda0", PlazaV2Path("vereda_grande.png"),
                PlazaV3Center.x, PlazaV3Center.y, -10);
            if (vereda != null)
                vereda.transform.localScale = new Vector3(plazaScaleX, plazaScaleY, 1f);

            string cespedPath = ResolveExistingSpritePath(
                ArtEnvironmentPlazaV2Folder + "/cesped_centro.png",
                AssetRoot + "Documentation/PlanLanzamiento/Arte/Candidatos/Plaza_V2/cesped_centro.png");
            CreatePlazaV3TiledSprite(sueloGroup, "PlazaV3_CespedUnico", cespedPath,
                PlazaV3Center.x, PlazaV3Center.y, 58f, 48f, -9);

            GameObject diagonales = CreatePlazaV3Sprite(sueloGroup, "PlazaTile_diagonales5", PlazaV2Path("diagonales_grande.png"),
                PlazaV3Center.x, PlazaV3Center.y, -8);
            if (diagonales != null)
                diagonales.transform.localScale = new Vector3(plazaScaleX, plazaScaleY, 1f);

            // Explanada del escenario en el sur conectada con el anillo exterior
            CreatePlazaV3Sprite(sueloGroup, "PlazaTile_explanada7", PlazaV2Path("explanada_grande.png"),
                PlazaV3Center.x, 5.5f, -6);

            // 2. Anillo medio oval y anillo exterior oval escalados a 60×50 (cruzando las diagonales, 100% caminables sin collider)
            string adoquinPath = ResolveExistingSpritePath(
                ArtEnvironmentPlazaV2Folder + "/adoquin.png",
                AssetRoot + "Documentation/PlanLanzamiento/Arte/Candidatos/Plaza_V2/adoquin.png");

            BuildOvalRing(sueloGroup, "PlazaV3_AnilloMedio", adoquinPath,
                PlazaV3Center, MiddleRingRx, MiddleRingRy, 60, 1.95f, -6);
            BuildOvalRing(sueloGroup, "PlazaV3_AnilloExterior", adoquinPath,
                PlazaV3Center, OuterRingRx, OuterRingRy, 96, 2.15f, -6);

            // 3. Círculo pequeño central para el rostro de Gabriela Mistral (ronda_mistral escalada proporcionalmente)
            GameObject centerCircle = CreatePlazaV3Sprite(
                sueloGroup, "PlazaV3_CirculoCentral", PlazaV2Path("ronda_mistral.png"),
                PlazaV3Center.x, PlazaV3Center.y, -5);
            if (centerCircle != null)
                centerCircle.transform.localScale = new Vector3(0.74f, 0.74f, 1f);

            bool usePlazaNueva = HasPlazaNuevaAssets(out PlazaNuevaData plazaNuevaData);

            // 4. Hitos: Escenario (56,6) GUID protegido R24 + Pedestal central (solo si no hay PlazaNueva)
            BuildPlazaV3Escenario(hitoGroup);
            if (!usePlazaNueva)
            {
                GameObject pedestal = CreatePlazaV3Sprite(
                    hitoGroup, "Pedestal_Mistral", PlazaV2Path("pedestal.png"),
                    PlazaV3Center.x, PlazaV3Center.y - 1.2f, 8);
                if (pedestal != null)
                    AddSolidBox(pedestal, 5.6f, 1.3f, new Vector2(0f, 0.65f));
            }

            // Asegurar que el memorial protegido quede en el centro (56, 27) si existe en la escena
            RelocateProtectedMemorialToCenter(scene);

            // 5. 8 puestos de artesanía al sur (Y = 3.6, simétricos respecto al escenario en X=56 y
            // dejando 100% despejadas las entradas SO y SE de las diagonales desde la vereda).
            (string name, string file, float x)[] stalls =
            {
                ("feria_telar",      "plaza_feria_telar.png", 35.0f),
                ("feria_greda",      "plaza_feria_greda.png", 39.2f),
                ("feria_papaya",     "feria_papaya.png",      43.4f),
                ("feria_pisco",      "feria_pisco.png",       47.6f),
                ("feria_dulces",     "feria_dulces.png",      64.4f),
                ("feria_telar_este", "plaza_feria_telar.png", 68.6f),
                ("feria_cobre",      "feria_cobre.png",       72.8f),
                ("feria_greda_este", "feria_greda.png",       77.0f)
            };
            for (int i = 0; i < stalls.Length; i++)
            {
                string stallFile = stalls[i].file == "feria_greda.png" ? "plaza_feria_greda.png" : stalls[i].file;
                GameObject stall = CreatePlazaV3Sprite(mobGroup, stalls[i].name, PlazaV2Path(stallFile), stalls[i].x, 3.6f, 7);
                if (stall != null)
                    AddSolidBox(stall, 2.8f, 1.2f, new Vector2(0f, 0.6f));
            }

            // Registro de obstáculos colocados para garantizar cero solapes de faroles/árboles/bancas
            List<Vector2> occupiedPoints = new List<Vector2>();
            List<Vector2> lampPositions = new List<Vector2>();

            if (usePlazaNueva)
            {
                BuildPlazaNuevaInScene(scene, plazaNuevaData, sueloGroup, vegGroup, mobGroup, hitoGroup, luzGroup, lampPositions);
            }
            else
            {
                // 6. Prados entre anillos con pimientos (sin invadir anillos, diagonales ni escenario)
                BuildPlazaV3MeadowTrees(sueloGroup, vegGroup, occupiedPoints);

                // 7. Buganvilias en el césped junto a las 4 esquinas exteriores (fuera de las entradas diagonales)
                Vector2[] cornerPlanters =
                {
                    new Vector2(33.2f, 49.0f),
                    new Vector2(78.8f, 49.0f),
                    new Vector2(29.0f,  9.2f),
                    new Vector2(83.0f,  9.2f)
                };
                string planterPath = AssetRoot + "Resources/Decorations/decor_planter_bougainvillea.png";
                for (int i = 0; i < cornerPlanters.Length; i++)
                {
                    GameObject fl = CreatePlazaV3Sprite(vegGroup, "Flores_" + i, planterPath, cornerPlanters[i].x, cornerPlanters[i].y, 10);
                    if (fl != null)
                        AddSolidBox(fl, 0.8f, 0.6f, new Vector2(0f, 0.3f));
                    occupiedPoints.Add(cornerPlanters[i]);
                }

                // 8. Bancas orientadas alrededor del círculo central y al borde del anillo exterior
                BuildPlazaV3BenchesAndUtilities(mobGroup, occupiedPoints);

                // 9. Faroles al borde de los anillos sin solapes
                lampPositions = BuildPlazaV3RingLamps(luzGroup, occupiedPoints);
            }

            // 10. Marcadores vacíos TODO_ARTE_<pieza> sin SpriteRenderer ni Collider para Codex
            BuildPlazaV3TodoArtMarkers(todoGroup, lampPositions);

            // Evitar warning por grupo vacío si bordeGroup no tiene hijos
            if (bordeGroup.childCount == 0)
                bordeGroup.name = "Borde";

            Debug.Log("[PlazaCompositionBuilder] Plaza V3 (sección 11) construida en '" + scene.name + "'.");
            return root;
        }

        /// <summary>Semiancho caminable del anillo medio oval.</summary>
        public const float MiddleRingHalfWidth = 1.0f;

        /// <summary>Semiancho caminable del anillo exterior oval.</summary>
        public const float OuterRingHalfWidth = 1.1f;

        /// <summary>Semiancho caminable de las diagonales esquina a esquina.</summary>
        public const float DiagonalHalfWidth = 1.25f;

        /// <summary>
        /// Devuelve <c>true</c> si el punto <paramref name="p"/> cae sobre alguno de los paseos
        /// caminables de la Plaza V3 (dos diagonales, anillo medio oval, anillo exterior oval,
        /// círculo pequeño central o acceso al escenario) considerando su ancho real más
        /// <paramref name="margin"/>.
        /// </summary>
        public static bool IsPointOnPlazaV3Walkway(Vector2 p, float margin = 0.25f)
        {
            // 1. Círculo pequeño central
            if (Vector2.Distance(p, PlazaV3Center) <= CenterCircleRadius + margin)
                return true;

            // 2. Anillo medio oval (distancia euclidiana real a la elipse)
            if (DistanceToEllipse(p, PlazaV3Center, MiddleRingRx, MiddleRingRy) <= MiddleRingHalfWidth + margin)
                return true;

            // 3. Anillo exterior oval (distancia euclidiana real a la elipse)
            if (DistanceToEllipse(p, PlazaV3Center, OuterRingRx, OuterRingRy) <= OuterRingHalfWidth + margin)
                return true;

            // 4. Dos diagonales esquina a esquina: (27,3)-(85,51) y (27,51)-(85,3)
            if (DistancePointToSegment(p, PlazaV3Diag0Start, PlazaV3Diag0End) <= DiagonalHalfWidth + margin)
                return true;
            if (DistancePointToSegment(p, PlazaV3Diag1Start, PlazaV3Diag1End) <= DiagonalHalfWidth + margin)
                return true;

            // 5. Explanada frente al escenario (56, 6)
            if (p.x >= PlazaV3Center.x - 5.0f - margin && p.x <= PlazaV3Center.x + 5.0f + margin && p.y >= 4.0f && p.y <= 8.5f + margin)
                return true;

            return false;
        }

        /// <summary>
        /// Verifica que un objeto decorativo con pivote <c>BottomCenter</c> en <paramref name="basePos"/>
        /// (y huella visual <paramref name="halfWidth"/> × <paramref name="visualCheckHeight"/>) quede
        /// completamente fuera de los anillos ovales, diagonales, círculo central y escenario.
        /// </summary>
        public static bool IsDecorativeFootprintOnPlazaV3Walkway(
            Vector2 basePos,
            float halfWidth,
            float visualCheckHeight,
            float margin = 0.25f)
        {
            if (IsPointOnPlazaV3Walkway(basePos, margin))
                return true;
            if (halfWidth > 0.01f)
            {
                if (IsPointOnPlazaV3Walkway(basePos + new Vector2(-halfWidth, 0f), margin) ||
                    IsPointOnPlazaV3Walkway(basePos + new Vector2(halfWidth, 0f), margin))
                    return true;
            }
            if (visualCheckHeight > 0.01f)
            {
                Vector2 mid = basePos + new Vector2(0f, visualCheckHeight * 0.5f);
                if (IsPointOnPlazaV3Walkway(mid, margin))
                    return true;
                if (halfWidth > 0.01f)
                {
                    if (IsPointOnPlazaV3Walkway(mid + new Vector2(-halfWidth, 0f), margin) ||
                        IsPointOnPlazaV3Walkway(mid + new Vector2(halfWidth, 0f), margin))
                        return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Distancia euclidiana aproximada de primer orden desde <paramref name="p"/> hasta la curva
        /// de una elipse centrada en <paramref name="center"/> con semiejes (<paramref name="rx"/>, <paramref name="ry"/>).
        /// </summary>
        public static float DistanceToEllipse(Vector2 p, Vector2 center, float rx, float ry)
        {
            float dx = p.x - center.x;
            float dy = p.y - center.y;
            float nx = dx / rx;
            float ny = dy / ry;
            float f = nx * nx + ny * ny;
            float gx = (2f * dx) / (rx * rx);
            float gy = (2f * dy) / (ry * ry);
            float gradLen = Mathf.Sqrt(gx * gx + gy * gy);
            if (gradLen < 0.0001f)
                return Mathf.Min(rx, ry);
            return Mathf.Abs(f - 1f) / gradLen;
        }

        private static void BuildOvalRing(
            Transform parent,
            string prefix,
            string spritePath,
            Vector2 center,
            float rx,
            float ry,
            int segments,
            float tileSize,
            int sortingOrder)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
            for (int i = 0; i < segments; i++)
            {
                float angle = (i / (float)segments) * Mathf.PI * 2f;
                float x = center.x + Mathf.Cos(angle) * rx;
                float y = center.y + Mathf.Sin(angle) * ry;

                // Tangente de la elipse para orientar el adoquín a lo largo de la curva
                float dx = -Mathf.Sin(angle) * rx;
                float dy = Mathf.Cos(angle) * ry;
                float rotZ = Mathf.Atan2(dy, dx) * Mathf.Rad2Deg;

                GameObject go = new GameObject(prefix + "_" + i.ToString("D2"));
                go.transform.SetParent(parent, false);
                go.transform.localPosition = new Vector3(x, y, 0f);
                go.transform.localRotation = Quaternion.Euler(0f, 0f, rotZ);

                SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
                sr.sortingOrder = sortingOrder;
                if (sprite != null)
                {
                    sr.sprite = sprite;
                    Vector2 nat = sprite.bounds.size;
                    if (nat.x > 0.001f && nat.y > 0.001f)
                        go.transform.localScale = new Vector3(tileSize / nat.x, tileSize / nat.y, 1f);
                    WireTimeOfDayVariants(go, sprite, spritePath);
                }
                else
                {
                    sr.enabled = false;
                }
            }
        }

        private static void BuildPlazaV3Escenario(Transform hitoGroup)
        {
            GameObject go = new GameObject("Decor_Escenario_Plaza_Mistral");
            go.transform.SetParent(hitoGroup, false);
            go.transform.localPosition = PlazaV3EscenarioPosition;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 8;

            string guidPath = AssetDatabase.GUIDToAssetPath(EscenarioGuid);
            Sprite sprite = string.IsNullOrEmpty(guidPath) ? null : AssetDatabase.LoadAssetAtPath<Sprite>(guidPath);
            if (sprite != null)
            {
                sr.sprite = sprite;
                WireTimeOfDayVariants(go, sprite, guidPath);
            }
            else
            {
                sr.enabled = false;
                Debug.LogWarning("[PlazaCompositionBuilder] No se pudo cargar el escenario por GUID " + EscenarioGuid);
            }

            AddSolidBox(go, 5.4f, 2.0f, new Vector2(0f, -0.8f));
        }

        private static void RelocateProtectedMemorialToCenter(Scene scene)
        {
            List<Transform> all = CollectAllTransforms(scene);
            GameObject memorial = FindByName(all, "Memorial_Plaza_Reviewed_Override");
            if (memorial == null)
                return;

            memorial.transform.position = PlazaV3MemorialPosition;
            memorial.transform.localScale = CanonicalMemorialScale;
            SpriteRenderer sr = memorial.GetComponent<SpriteRenderer>();
            if (sr != null)
                sr.sortingOrder = 9;
            EditorUtility.SetDirty(memorial);
        }

        private static void BuildPlazaV3MeadowTrees(
            Transform sueloGroup,
            Transform vegGroup,
            List<Vector2> occupiedPoints)
        {
            string oriente = PlazaV2Path("pimiento_oriente.png");
            string poniente = PlazaV2Path("pimiento_poniente.png");
            string canonPimiento = AssetRoot + "Resources/Decorations/decor_arbol_pimiento.png";
            string sombraPath = PlazaV2Path("plaza_sombra_copa.png");

            // Pimientos distribuidos EXCLUSIVAMENTE en los prados entre anillos y exteriores (plaza 60×50),
            // verificando tanto la base como la copa contra los anillos ovales, diagonales, círculo central
            // y escenario (cero árboles pisando senderos).
            (float x, float y, bool young, int variant)[] candidates =
            {
                // Prado interior (bolsas Oeste/Este entre círculo central y anillo medio)
                (46.0f, 25.8f, true,  2),
                (66.0f, 25.8f, true,  0),
                (56.0f, 35.2f, true,  1),
                (56.0f, 18.2f, true,  2),

                // Prado medio (bolsas anchas Oeste/Este entre anillo medio y exterior)
                (36.2f, 25.6f, true,  0),
                (75.8f, 25.6f, true,  1),
                (37.2f, 31.2f, true,  2),
                (74.8f, 31.2f, true,  0),
                (37.2f, 20.2f, true,  1),
                (74.8f, 20.2f, true,  2),

                // Prados exteriores Norte (base y copa hacia arriba, lejos del anillo exterior norte)
                (42.5f, 47.6f, false, 0),
                (50.0f, 48.2f, true,  1),
                (62.0f, 48.2f, true,  2),
                (69.5f, 47.6f, false, 0),

                // Prados exteriores Oeste/Este (entre anillo exterior y vereda, lejos de las diagonales)
                (29.8f, 35.5f, false, 1),
                (29.8f, 15.8f, true,  0),
                (82.2f, 35.5f, false, 1),
                (82.2f, 15.8f, true,  0)
            };

            int idx = 0;
            for (int i = 0; i < candidates.Length; i++)
            {
                Vector2 p = new Vector2(candidates[i].x, candidates[i].y);
                float checkHalfW = candidates[i].young ? 0.65f : 0.85f;
                float checkH = candidates[i].young ? 2.4f : 3.2f;
                if (IsDecorativeFootprintOnPlazaV3Walkway(p, checkHalfW, checkH, 0.25f))
                    continue;

                string spritePath = candidates[i].variant == 0 ? oriente :
                                    (candidates[i].variant == 1 ? poniente : canonPimiento);
                string suffix = candidates[i].young ? "_Joven" : string.Empty;
                string treeName = "Pimiento_V3_" + idx + suffix;

                GameObject treeGo = new GameObject(treeName);
                treeGo.transform.SetParent(vegGroup, false);
                treeGo.transform.localPosition = new Vector3(p.x, p.y, 0f);
                treeGo.transform.localRotation = Quaternion.identity;
                treeGo.transform.localScale = Vector3.one;

                GameObject visualTarget = treeGo;
                if (candidates[i].young)
                {
                    visualTarget = new GameObject("Visual");
                    visualTarget.transform.SetParent(treeGo.transform, false);
                    visualTarget.transform.localPosition = Vector3.zero;
                    visualTarget.transform.localRotation = Quaternion.identity;
                    visualTarget.transform.localScale = new Vector3(YoungTreeVisualScale, YoungTreeVisualScale, 1f);
                }

                SpriteRenderer sr = visualTarget.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 4;
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(spritePath);
                if (s != null)
                {
                    sr.sprite = s;
                    WireTimeOfDayVariants(visualTarget, s, spritePath);
                }
                else
                {
                    sr.enabled = false;
                }

                AddSolidBox(treeGo, 0.6f, 0.55f, new Vector2(0f, 0.275f));

                // Sombra de copa
                GameObject shadow = CreatePlazaV3Sprite(sueloGroup, "Sombra_V3_" + idx + suffix, sombraPath, p.x + 0.3f, p.y, -2);
                if (shadow != null && candidates[i].young)
                    shadow.transform.localScale = new Vector3(YoungTreeVisualScale, YoungTreeVisualScale, 1f);

                occupiedPoints.Add(p);
                idx++;
            }
        }

        private static void BuildPlazaV3BenchesAndUtilities(Transform mobGroup, List<Vector2> occupiedPoints)
        {
            string bancaNO = PlazaV2Path("banca_mistral_NO.png");
            string bancaNE = PlazaV2Path("banca_mistral_NE.png");
            string bancaSO = PlazaV2Path("banca_mistral_SO.png");
            string bancaSE = PlazaV2Path("banca_mistral_SE.png");
            string bancaStd = AssetRoot + "Resources/Decorations/decor_banca_vicuna.png";

            (string name, string path, float x, float y, float w, float h)[] benches =
            {
                // 4 bancas en el césped interior mirando al memorial (despejadas de diagonales y anillo medio)
                ("Banca_V3_0", bancaNO, 53.5f, 34.4f, 2.0f, 0.85f),
                ("Banca_V3_1", bancaNE, 58.5f, 34.4f, 2.0f, 0.85f),
                ("Banca_V3_2", bancaSO, 53.5f, 19.0f, 2.0f, 0.85f),
                ("Banca_V3_3", bancaSE, 58.5f, 19.0f, 2.0f, 0.85f),
                // 4 bancas en el césped junto al borde exterior del anillo (mirando al sendero, sin pisarlo)
                ("Banca_V3_4", bancaStd, 56.0f, 48.2f, 2.2f, 0.7f),
                ("Banca_V3_5", bancaStd, 43.5f,  6.2f, 2.2f, 0.7f),
                ("Banca_V3_6", bancaStd, 68.5f,  6.2f, 2.2f, 0.7f),
                ("Banca_V3_7", bancaStd, 56.0f,  2.8f, 2.2f, 0.7f)
            };

            for (int i = 0; i < benches.Length; i++)
            {
                Vector2 p = new Vector2(benches[i].x, benches[i].y);
                if (IsDecorativeFootprintOnPlazaV3Walkway(p, benches[i].w * 0.45f, benches[i].h, 0.2f))
                    continue;

                GameObject go = CreatePlazaV3Sprite(mobGroup, benches[i].name, benches[i].path, p.x, p.y, 6);
                if (go != null)
                    AddSolidBox(go, benches[i].w, benches[i].h, new Vector2(0f, benches[i].h * 0.5f));
                occupiedPoints.Add(p);
            }

            // 4 basureros + 4 bebederos (1 por cuadrante, en el césped junto al borde de los anillos)
            string binPath = AssetRoot + "Resources/Decorations/city_trash_bin.png";
            string drinkPath = PlazaV2Path("bebedero.png");

            Vector2[] bins =
            {
                new Vector2(37.5f, 34.0f),
                new Vector2(74.5f, 34.0f),
                new Vector2(37.5f, 18.0f),
                new Vector2(74.5f, 18.0f)
            };
            for (int i = 0; i < bins.Length; i++)
            {
                if (IsDecorativeFootprintOnPlazaV3Walkway(bins[i], 0.35f, 0.9f, 0.25f))
                    continue;
                GameObject go = CreatePlazaV3Sprite(mobGroup, "Basurero_V3_" + i, binPath, bins[i].x, bins[i].y, 8);
                if (go != null)
                    AddSolidBox(go, 0.65f, 0.55f, new Vector2(0f, 0.275f));
                occupiedPoints.Add(bins[i]);
            }

            Vector2[] drinkers =
            {
                new Vector2(52.5f, 41.8f),
                new Vector2(59.5f, 41.8f),
                new Vector2(48.5f, 12.6f),
                new Vector2(63.5f, 12.6f)
            };
            for (int i = 0; i < drinkers.Length; i++)
            {
                if (IsDecorativeFootprintOnPlazaV3Walkway(drinkers[i], 0.35f, 0.9f, 0.25f))
                    continue;
                GameObject go = CreatePlazaV3Sprite(mobGroup, "Bebedero_V3_" + i, drinkPath, drinkers[i].x, drinkers[i].y, 8);
                if (go != null)
                    AddSolidBox(go, 0.6f, 0.5f, new Vector2(0f, 0.25f));
                occupiedPoints.Add(drinkers[i]);
            }
        }

        private static List<Vector2> BuildPlazaV3RingLamps(Transform luzGroup, List<Vector2> occupiedPoints)
        {
            string lampPath = AssetRoot + "Resources/Decorations/street_lamp_vicuna.png";
            List<Vector2> placed = new List<Vector2>();

            // Posiciones exactas de faroles en el césped junto al borde de ambos anillos (plaza 60×50, sin pisar
            // anillos, diagonales ni el escenario en (56,6)).
            Vector2[] lampCandidates =
            {
                // Borde exterior del anillo exterior
                new Vector2(46.0f, 47.4f),
                new Vector2(66.0f, 47.4f),
                new Vector2(28.8f, 31.5f),
                new Vector2(28.8f, 22.5f),
                new Vector2(83.2f, 31.5f),
                new Vector2(83.2f, 22.5f),
                new Vector2(48.0f,  6.5f),
                new Vector2(64.0f,  6.5f),
                // Prado medio (entre anillo medio y anillo exterior)
                new Vector2(49.0f, 41.2f),
                new Vector2(63.0f, 41.2f),
                new Vector2(39.0f, 35.6f),
                new Vector2(73.0f, 35.6f)
            };

            int lampIdx = 0;
            for (int i = 0; i < lampCandidates.Length; i++)
            {
                if (TryPlaceRingLamp(luzGroup, lampPath, lampCandidates[i], occupiedPoints, ref lampIdx))
                    placed.Add(lampCandidates[i]);
            }

            return placed;
        }

        private static bool TryPlaceRingLamp(
            Transform luzGroup,
            string lampPath,
            Vector2 p,
            List<Vector2> occupiedPoints,
            ref int lampIdx)
        {
            if (p.x < PlazaV3MinX + 1f || p.x > PlazaV3MaxX - 1f || p.y < PlazaV3MinY + 2f || p.y > PlazaV3MaxY - 1f)
                return false;
            if (IsDecorativeFootprintOnPlazaV3Walkway(p, 0.3f, 1.4f, 0.25f))
                return false;
            if (IsTooCloseToAny(p, occupiedPoints, 1.5f))
                return false;

            GameObject go = CreatePlazaV3Sprite(luzGroup, "Farol_V3_" + lampIdx, lampPath, p.x, p.y, 10);
            if (go != null)
                AddSolidBox(go, 0.38f, 0.4f, new Vector2(0f, 0.2f));
            occupiedPoints.Add(p);
            lampIdx++;
            return true;
        }

        private static void BuildPlazaV3TodoArtMarkers(Transform todoGroup, List<Vector2> lampPositions)
        {
            // 1. Pileta cóncava central del rostro de Gabriela Mistral
            CreateTodoArtMarker(todoGroup, "pileta_concava_mistral", PlazaV3Center);

            // 2. Circuito de 8 esculturas de cerámica a lo largo del borde interior del anillo medio oval
            float[] sculptureAnglesDeg = { 15f, 65f, 115f, 165f, 195f, 245f, 295f, 345f };
            for (int i = 0; i < sculptureAnglesDeg.Length; i++)
            {
                float rad = sculptureAnglesDeg[i] * Mathf.Deg2Rad;
                Vector2 p = new Vector2(
                    PlazaV3Center.x + Mathf.Cos(rad) * (MiddleRingRx - 1.75f),
                    PlazaV3Center.y + Mathf.Sin(rad) * (MiddleRingRy - 1.55f));
                CreateTodoArtMarker(todoGroup, "escultura_ceramica_" + (i + 1), p);
            }

            // 3. 4 jardineras monumentales de piedra labrada junto a los cruces diagonales/anillo medio
            Vector2[] monumentalPlanters =
            {
                new Vector2(43.0f, 35.2f),
                new Vector2(69.0f, 35.2f),
                new Vector2(43.0f, 18.8f),
                new Vector2(69.0f, 18.8f)
            };
            for (int i = 0; i < monumentalPlanters.Length; i++)
                CreateTodoArtMarker(todoGroup, "jardinera_monumental_" + (i + 1), monumentalPlanters[i]);

            // 4. 12 cipreses columnares marcando el perímetro del anillo exterior oval
            float[] cypressAnglesDeg = { 0f, 26f, 52f, 78f, 102f, 128f, 154f, 180f, 206f, 232f, 308f, 334f };
            for (int i = 0; i < cypressAnglesDeg.Length; i++)
            {
                float rad = cypressAnglesDeg[i] * Mathf.Deg2Rad;
                Vector2 p = new Vector2(
                    PlazaV3Center.x + Mathf.Cos(rad) * (OuterRingRx + 1.85f),
                    PlazaV3Center.y + Mathf.Sin(rad) * (OuterRingRy + 1.75f));
                CreateTodoArtMarker(todoGroup, "cipres_" + (i + 1), p);
            }

            // 5. Marcadores de reemplazo para faroles bajos
            for (int i = 0; i < lampPositions.Count; i++)
                CreateTodoArtMarker(todoGroup, "farol_bajo_" + (i + 1), lampPositions[i]);

            // 6. Marcadores de reemplazo para bebederos de piedra
            Vector2[] stoneDrinkers =
            {
                new Vector2(52.5f, 41.8f),
                new Vector2(59.5f, 41.8f),
                new Vector2(48.5f, 12.6f),
                new Vector2(63.5f, 12.6f)
            };
            for (int i = 0; i < stoneDrinkers.Length; i++)
                CreateTodoArtMarker(todoGroup, "bebedero_piedra_" + (i + 1), stoneDrinkers[i]);
        }

        private static GameObject CreatePlazaV3TiledSprite(
            Transform parent,
            string name,
            string spriteAssetPath,
            float x,
            float y,
            float width,
            float height,
            int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = sortingOrder;

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spriteAssetPath);
            if (sprite != null)
            {
                sr.sprite = sprite;
                sr.drawMode = SpriteDrawMode.Tiled;
                sr.tileMode = SpriteTileMode.Continuous;
                sr.size = new Vector2(Mathf.Max(0.1f, width), Mathf.Max(0.1f, height));
                WireTimeOfDayVariants(go, sprite, spriteAssetPath);
            }
            else
            {
                sr.sprite = null;
                sr.enabled = false;
                Debug.LogWarning("[PlazaCompositionBuilder] Sprite mosaico no encontrado para Plaza V3 '" + name + "': " + spriteAssetPath);
            }

            return go;
        }

        private static void CreateTodoArtMarker(Transform parent, string pieceName, Vector2 pos)
        {
            GameObject marker = new GameObject(TodoArtePrefix + pieceName);
            marker.transform.SetParent(parent, false);
            marker.transform.localPosition = new Vector3(pos.x, pos.y, 0f);
            marker.transform.localRotation = Quaternion.identity;
            marker.transform.localScale = Vector3.one;
            // Sin SpriteRenderer ni Collider2D (marcador vacío R27 para Codex)
        }

        private static GameObject CreatePlazaV3Sprite(
            Transform parent,
            string name,
            string spriteAssetPath,
            float x,
            float y,
            int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(x, y, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sortingOrder = sortingOrder;

            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(spriteAssetPath);
            if (sprite != null)
            {
                sr.sprite = sprite;
                WireTimeOfDayVariants(go, sprite, spriteAssetPath);
            }
            else
            {
                sr.sprite = null;
                sr.enabled = false;
                Debug.LogWarning("[PlazaCompositionBuilder] Sprite no encontrado para Plaza V3 '" + name + "': " + spriteAssetPath);
            }

            return go;
        }

        private static string PlazaV2Path(string fileName)
        {
            return ResolveExistingSpritePath(
                ArtEnvironmentPlazaV2Folder + "/" + fileName,
                AssetRoot + "Documentation/PlanLanzamiento/Arte/Candidatos/Plaza_V2/" + fileName,
                AssetRoot + "Documentation/PlanLanzamiento/Arte/Candidatos/Plaza/" + fileName);
        }

        private static string ResolveExistingSpritePath(params string[] candidates)
        {
            for (int i = 0; i < candidates.Length; i++)
            {
                if (!string.IsNullOrEmpty(candidates[i]) && File.Exists(candidates[i]))
                    return candidates[i];
            }
            return candidates.Length > 0 ? candidates[0] : string.Empty;
        }

        #endregion

        #region Sectores V1 Integration (PLANO_SECTORES_V1.csv)

        /// <summary>
        /// Integra de forma idempotente las 259 filas de <c>PLANO_SECTORES_V1.csv</c> en
        /// <paramref name="scene"/> bajo <see cref="SectorsRootName"/>:
        /// - Reubica por identidad las 7 tiendas <c>Tienda_*</c>, los hitos/fachadas existentes y
        ///   las 6 parcelas <c>CropPlot</c> del huerto oeste para evitar duplicados.
        /// - Elimina cercas/fachadas obsoletas que quedarían solapadas.
        /// - Respeta estrictamente la huella inviolable del restaurante (R18) y el contrato de
        ///   pivotes, mosaico y colisiones de <c>PLANO_SECTORES_V1.md</c>.
        /// </summary>
        public static GameObject BuildSectorsV1InScene(Scene scene, List<Row> sectorRows)
        {
            if (!scene.IsValid() || !scene.isLoaded)
                throw new ArgumentException("La escena indicada no es válida o no está cargada.", "scene");

            // Idempotencia: eliminar solo nuestro raíz anterior Sectores_Vicuna_V1
            GameObject[] previousRoots = scene.GetRootGameObjects();
            for (int i = 0; i < previousRoots.Length; i++)
            {
                GameObject prev = previousRoots[i];
                if (prev != null && string.Equals(prev.name, SectorsRootName, StringComparison.Ordinal))
                    UnityEngine.Object.DestroyImmediate(prev);
            }

            List<Transform> all = CollectAllTransforms(scene);

            // Limpiar fachadas legadas que no pertenecen al plano continuo V1 y cercas viejas del huerto
            // (el CSV provee el cercado rústico completo SV1_fence_rustic_211..242).
            CleanObsoleteObjectsBeforeSectorsV1(all);
            all = CollectAllTransforms(scene);

            // Mapear CropPlots existentes por plotIndex (0..5) para reubicarlos en lugar de duplicarlos
            Dictionary<int, CropPlot> existingPlots = CollectExistingCropPlots(all);

            GameObject root = new GameObject(SectorsRootName);
            if (root.scene != scene)
                SceneManager.MoveGameObjectToScene(root, scene);

            Dictionary<string, Transform> groups = new Dictionary<string, Transform>(StringComparer.OrdinalIgnoreCase);
            int created = 0;
            int relocated = 0;

            if (sectorRows != null)
            {
                for (int i = 0; i < sectorRows.Count; i++)
                {
                    Row row = sectorRows[i];
                    if (row == null || string.IsNullOrEmpty(row.nombre_go))
                        continue;

                    string rowName = row.nombre_go.Trim();
                    string capa = (row.capa ?? string.Empty).Trim().ToLowerInvariant();

                    // Protección R18: nunca invadir el interior del restaurante (-8.5..8.5, -11.5..5.0)
                    if (IsInsideRestaurantFootprint(row.x, row.y))
                        continue;

                    // 1. Reubicación de CropPlot existente (SV1_Parcela0_205 .. SV1_Parcela5_210)
                    if (TryGetParcelIndex(rowName, out int parcelIdx) &&
                        existingPlots.TryGetValue(parcelIdx, out CropPlot existingPlot) &&
                        existingPlot != null)
                    {
                        existingPlot.transform.position = new Vector3(row.x, row.y + row.size_y * 0.5f, 0f);
                        EditorUtility.SetDirty(existingPlot.gameObject);
                        relocated++;
                        continue;
                    }

                    // 2. Reubicación de tiendas y fachadas/hitos ya existentes en 02_Restaurant.unity
                    if (SectorRowToExistingSceneObject.TryGetValue(rowName, out string existingName))
                    {
                        GameObject existingGo = FindByName(all, existingName);
                        if (existingGo != null)
                        {
                            RelocateExistingSectorObject(existingGo, row, capa);
                            relocated++;
                            continue;
                        }
                    }

                    // 3. Instanciación nueva bajo Sectores_Vicuna_V1/<Capa>
                    Transform group = GetOrCreateGroup(groups, root.transform, SectorLayerGroupName(capa));
                    CreateSectorObject(group, row, capa);
                    created++;
                }
            }

            BuildSectorVoidFillsV5(root.transform);

            Debug.Log("[PlazaCompositionBuilder] Sectores V1 integrados en '" + scene.name +
                      "'. Creados: " + created + ", reubicados por identidad: " + relocated + ".");
            return root;
        }

        /// <summary>
        /// Rellena los vacíos grises exteriores detectados en <c>08_mapa_general.png</c> (PV5):
        /// franja oeste completa (X -33.5..-14.5 y micro-bordes en X -14.5..-12), huecos norte
        /// sobre San Martín / Arturo Prat (Y 47..54.5) y extensión oeste de los cerros de Elqui,
        /// usando exclusivamente arte existente y sin bloquear ningún camino transitable ni invadir
        /// el restaurante (R18) ni abrir WorldBounds (R23).
        /// </summary>
        private static void BuildSectorVoidFillsV5(Transform sectorsRoot)
        {
            Transform fillGroup = CreateGroup(sectorsRoot, "RellenoVisualV5");

            string cespedPath = ResolveExistingSpritePath(
                ArtEnvironmentPlazaV2Folder + "/cesped_centro.png",
                AssetRoot + "Documentation/PlanLanzamiento/Arte/Candidatos/Plaza_V2/cesped_centro.png");
            string cerrosPath = ResolveExistingSpritePath(
                ArtEnvironmentSectoresV1Folder + "/telon_cerros_elqui.png",
                AssetRoot + "Documentation/PlanLanzamiento/Arte/Candidatos/Sectores_V1/telon_cerros_elqui.png");
            string parronalPath = ResolveExistingSpritePath(
                ArtEnvironmentSectoresV1Folder + "/parronal_borde.png",
                AssetRoot + "Documentation/PlanLanzamiento/Arte/Candidatos/Sectores_V1/parronal_borde.png");
            string patioPath = ResolveExistingSpritePath(
                ArtEnvironmentSectoresV1Folder + "/patio_parron.png",
                AssetRoot + "Documentation/PlanLanzamiento/Arte/Candidatos/Sectores_V1/patio_parron.png");
            string tejadoPath = ResolveExistingSpritePath(
                ArtEnvironmentSectoresV1Folder + "/tejado_manzana_ocre.png",
                AssetRoot + "Documentation/PlanLanzamiento/Arte/Candidatos/Sectores_V1/tejado_manzana_ocre.png");
            string pircaVertPath = ResolveExistingSpritePath(
                ArtEnvironmentSectoresV1Folder + "/pirca_baja_vertical.png",
                AssetRoot + "Documentation/PlanLanzamiento/Arte/Candidatos/Sectores_V1/pirca_baja_vertical.png");
            string oriente = PlazaV2Path("pimiento_oriente.png");
            string poniente = PlazaV2Path("pimiento_poniente.png");
            string canonPimiento = AssetRoot + "Resources/Decorations/decor_arbol_pimiento.png";
            string bancaPath = AssetRoot + "Resources/Decorations/decor_banca_vicuna.png";
            string lampPath = AssetRoot + "Resources/Decorations/street_lamp_vicuna.png";
            string planterPath = AssetRoot + "Resources/Decorations/decor_planter_bougainvillea.png";

            // 1. Extensión oeste del telón de cerros de Elqui (X -34..-14.5, Y 54.5..60.5)
            CreatePlazaV3TiledSprite(fillGroup, "PV5_CerrosElqui_Oeste", cerrosPath, -24.25f, 57.5f, 19.5f, 6.0f, -58);

            // 2. Franja oeste completa fuera de WorldBounds_West (X -33.5..-14.5, Y -22.5..54.5):
            //    pradera continua + parronales de borde + bloque norte + arboleda de pimientos/pircas.
            CreatePlazaV3TiledSprite(fillGroup, "PV5_Oeste_CespedBase", cespedPath, -24.0f, 17.0f, 19.0f, 75.0f, -25);
            CreatePlazaV3TiledSprite(fillGroup, "PV5_Oeste_ParronalBorde", parronalPath, -30.0f, 16.0f, 7.0f, 77.0f, -20);
            CreatePlazaV3TiledSprite(fillGroup, "PV5_Oeste_ParronalSur", parronalPath, -20.5f, -21.5f, 12.0f, 2.0f, -20);
            CreatePlazaV3TiledSprite(fillGroup, "PV5_Oeste_PatioNorte", patioPath, -23.0f, 51.0f, 7.0f, 7.0f, -20);
            CreatePlazaV3TiledSprite(fillGroup, "PV5_Oeste_TejadoNorte", tejadoPath, -17.0f, 51.0f, 5.0f, 7.0f, -20);

            // Pirca baja elquina en el límite oeste X = -15.4 (con claro frente al cartel HUERTO en Y -5..1)
            int pircaIdx = 0;
            for (float y = -18.0f; y <= 40.0f; y += 2.0f)
            {
                if (y >= -5.5f && y <= 1.5f)
                    continue;
                CreatePlazaV3Sprite(fillGroup, "PV5_Oeste_Pirca_" + pircaIdx++, pircaVertPath, -15.4f, y, 4);
            }

            // Doble arboleda escénica de pimientos, bancas, jardineras y faroles en X -24..-17
            int treeIdx = 0;
            int decorIdx = 0;
            for (float y = -17.0f; y <= 44.0f; y += 6.5f)
            {
                bool nearHuertoSign = y >= -5.5f && y <= 2.0f;
                string treeA = (treeIdx % 3 == 0) ? oriente : ((treeIdx % 3 == 1) ? poniente : canonPimiento);
                string treeB = ((treeIdx + 1) % 3 == 0) ? oriente : (((treeIdx + 1) % 3 == 1) ? poniente : canonPimiento);

                if (!nearHuertoSign)
                {
                    GameObject t1 = CreatePlazaV3Sprite(fillGroup, "PV5_Oeste_PimientoA_" + treeIdx, treeA, -18.2f, y, 4);
                    if (t1 != null && (treeIdx % 2 == 1))
                        t1.transform.localScale = new Vector3(YoungTreeVisualScale, YoungTreeVisualScale, 1f);
                }

                GameObject t2 = CreatePlazaV3Sprite(fillGroup, "PV5_Oeste_PimientoB_" + treeIdx, treeB, -24.2f, y + 2.5f, 4);
                if (t2 != null && (treeIdx % 2 == 0))
                    t2.transform.localScale = new Vector3(YoungTreeVisualScale, YoungTreeVisualScale, 1f);

                if (!nearHuertoSign)
                {
                    if (decorIdx % 3 == 0)
                        CreatePlazaV3Sprite(fillGroup, "PV5_Oeste_Banca_" + decorIdx, bancaPath, -21.2f, y + 1.0f, 5);
                    else if (decorIdx % 3 == 1)
                        CreatePlazaV3Sprite(fillGroup, "PV5_Oeste_Jardinera_" + decorIdx, planterPath, -16.8f, y + 2.2f, 5);
                    else
                        CreatePlazaV3Sprite(fillGroup, "PV5_Oeste_Farol_" + decorIdx, lampPath, -20.8f, y + 1.8f, 6);
                }

                treeIdx++;
                decorIdx++;
            }

            // 3. Micro-franjas verdes en el borde oeste interno (X -14.5..-12, sin collider para mantener paso libre)
            CreatePlazaV3TiledSprite(fillGroup, "PV5_BordeFeria_Cesped", cespedPath, -13.25f, 15.0f, 2.5f, 5.5f, -8);
            CreatePlazaV3Sprite(fillGroup, "PV5_BordeFeria_Jardinera", planterPath, -13.5f, 14.8f, 9);
            CreatePlazaV3TiledSprite(fillGroup, "PV5_SurHuerto_Cesped", cespedPath, -12.0f, -10.0f, 4.5f, 4.5f, -8);

            // 4. Relleno verde en los remates norte sobre San Martín (X 14..26) y Arturo Prat (X 73..77.5) en Y 47..54.5
            CreatePlazaV3TiledSprite(fillGroup, "PV5_Norte_Parronal_SanMartin", parronalPath, 20.0f, 53.25f, 12.0f, 2.5f, -20);
            CreatePlazaV3TiledSprite(fillGroup, "PV5_Norte_Cesped_SanMartin", cespedPath, 20.5f, 49.5f, 11.0f, 4.5f, -20);
            CreatePlazaV3Sprite(fillGroup, "PV5_Norte_Pimiento_SM1", oriente, 20.8f, 48.2f, 6);
            CreatePlazaV3Sprite(fillGroup, "PV5_Norte_Pimiento_SM2", poniente, 24.5f, 48.2f, 6);

            CreatePlazaV3TiledSprite(fillGroup, "PV5_Norte_Parronal_Prat", parronalPath, 75.75f, 53.25f, 4.5f, 2.5f, -20);
            CreatePlazaV3TiledSprite(fillGroup, "PV5_Norte_Cesped_Prat", cespedPath, 75.75f, 49.5f, 4.5f, 4.5f, -20);
            CreatePlazaV3Sprite(fillGroup, "PV5_Norte_Pimiento_Prat", canonPimiento, 75.5f, 48.2f, 6);
        }

        private static void CleanObsoleteObjectsBeforeSectorsV1(List<Transform> all)
        {
            for (int i = 0; i < ObsoleteLegacyFacadeNames.Length; i++)
            {
                GameObject go = FindByName(all, ObsoleteLegacyFacadeNames[i]);
                if (go != null)
                    UnityEngine.Object.DestroyImmediate(go);
            }

            // Reemplazar cercas viejas Fence_Rustic_Garden_* por el cerco completo del CSV
            for (int i = all.Count - 1; i >= 0; i--)
            {
                Transform t = all[i];
                if (t == null)
                    continue;
                if (t.name.StartsWith("Fence_Rustic_Garden_", StringComparison.Ordinal))
                    UnityEngine.Object.DestroyImmediate(t.gameObject);
            }
        }

        private static Dictionary<int, CropPlot> CollectExistingCropPlots(List<Transform> all)
        {
            Dictionary<int, CropPlot> map = new Dictionary<int, CropPlot>();
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] == null)
                    continue;
                CropPlot plot = all[i].GetComponent<CropPlot>();
                if (plot != null && !map.ContainsKey(plot.plotIndex))
                    map[plot.plotIndex] = plot;
            }
            return map;
        }

        private static bool TryGetParcelIndex(string rowName, out int index)
        {
            index = -1;
            if (string.IsNullOrEmpty(rowName) || !rowName.StartsWith("SV1_Parcela", StringComparison.Ordinal))
                return false;

            int start = "SV1_Parcela".Length;
            int end = rowName.IndexOf('_', start);
            if (end <= start)
                return false;

            return int.TryParse(rowName.Substring(start, end - start), out index);
        }

        private static void RelocateExistingSectorObject(GameObject existingGo, Row row, string capa)
        {
            SpriteRenderer sr = existingGo.GetComponent<SpriteRenderer>();
            bool isBottomPivot = true;
            if (sr != null && sr.sprite != null)
                isBottomPivot = sr.sprite.pivot.y <= sr.sprite.rect.height * 0.15f;

            // En PLANO_SECTORES_V1.csv, tienda y frente usan pivote centro-inferior (row.y es la base).
            // Para las 7 tiendas (capa == "tienda"), el contrato canónico (PolishedWorldMultiplayerMapTests y
            // StorefrontScheduleAndColliderEditModeTests) exige estrictamente Y = row.y (21.0f) sin offset.
            float targetY = (capa == "tienda" || isBottomPivot) ? row.y : row.y + row.size_y * 0.5f;
            existingGo.transform.position = new Vector3(row.x, targetY, 0f);
            if (!existingGo.activeSelf && !string.Equals(existingGo.name, "Tienda_Bazar_Amelia", StringComparison.Ordinal))
                existingGo.SetActive(true);

            if (sr != null && sr.sprite != null && !sr.enabled)
                sr.enabled = true;

            // R21: conservar/asegurar BoxCollider2D sólido completo
            BoxCollider2D col = existingGo.GetComponent<BoxCollider2D>();
            if (col == null)
                col = existingGo.AddComponent<BoxCollider2D>();
            col.isTrigger = false;
            if (capa == "tienda")
            {
                col.size = new Vector2(4f, 5f);
                col.offset = new Vector2(0f, 2.5f);
            }
            else
            {
                col.size = new Vector2(row.size_x, row.size_y);
                col.offset = isBottomPivot ? new Vector2(0f, row.size_y * 0.5f) : Vector2.zero;
            }

            EditorUtility.SetDirty(existingGo);
        }

        private static void CreateSectorObject(Transform group, Row row, string capa)
        {
            string rowName = row.nombre_go.Trim();
            GameObject go = new GameObject(rowName);
            go.transform.SetParent(group, false);
            go.transform.localPosition = new Vector3(row.x, row.y, 0f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one;

            Sprite sprite = ResolveSectorRowSprite(row, out string resolvedPath);
            bool isCenteredTiledLayer = capa == "fondo" || capa == "suelo" || capa == "interior";
            bool isPaseo = capa == "paseo";
            bool hasBox = string.Equals((row.collider ?? string.Empty).Trim(), "box", StringComparison.OrdinalIgnoreCase);

            GameObject visualTarget = go;
            if (!isCenteredTiledLayer && hasBox)
            {
                // Separar escala gráfica del BoxCollider2D (PLANO_SECTORES_V1.md: cajas sólidas independientes)
                visualTarget = new GameObject("Visual");
                visualTarget.transform.SetParent(go.transform, false);
                visualTarget.transform.localPosition = Vector3.zero;
                visualTarget.transform.localRotation = Quaternion.identity;
                visualTarget.transform.localScale = Vector3.one;
            }

            SpriteRenderer sr = visualTarget.AddComponent<SpriteRenderer>();
            sr.sortingOrder = row.sortingOrder;

            if (sprite != null)
            {
                sr.sprite = sprite;
                if (isCenteredTiledLayer)
                {
                    sr.drawMode = SpriteDrawMode.Tiled;
                    sr.tileMode = SpriteTileMode.Continuous;
                    sr.size = new Vector2(Mathf.Max(0.1f, row.size_x), Mathf.Max(0.1f, row.size_y));
                }
                else
                {
                    Vector2 targetVisualSize = isPaseo
                        ? GetPaseoGraphicSize(row)
                        : new Vector2(row.size_x, row.size_y);
                    Vector2 nat = sprite.bounds.size;
                    if (nat.x > 0.001f && nat.y > 0.001f && targetVisualSize.x > 0.01f && targetVisualSize.y > 0.01f)
                    {
                        visualTarget.transform.localScale = new Vector3(
                            targetVisualSize.x / nat.x,
                            targetVisualSize.y / nat.y,
                            1f);
                    }
                }

                WireTimeOfDayVariants(visualTarget, sprite, resolvedPath);
            }
            else
            {
                // R27: nunca cuadros blancos
                sr.sprite = null;
                sr.enabled = false;
                Debug.LogWarning("[PlazaCompositionBuilder] Sprite Sectores V1 no encontrado para '" +
                                 rowName + "': " + resolvedPath);
            }

            if (hasBox)
            {
                Vector2 offset = isCenteredTiledLayer
                    ? Vector2.zero
                    : new Vector2(0f, row.size_y * 0.5f);
                AddSolidBox(go, row.size_x, row.size_y, offset);
            }
        }

        private static Vector2 GetPaseoGraphicSize(Row row)
        {
            string name = (row.nombre_go ?? string.Empty).ToLowerInvariant();
            if (name.Contains("pimiento"))
            {
                if (Mathf.Abs(row.y - (-6.95f)) < 0.25f)
                    return new Vector2(1.5f, 1.875f);
                if (Mathf.Abs(row.x - 78.125f) < 0.25f)
                    return new Vector2(1.625f, 2.25f);
                return new Vector2(3.0f, 3.75f);
            }
            if (name.Contains("banca"))
                return new Vector2(2.25f, 1.5f);
            if (name.Contains("lamp") || name.Contains("farol"))
                return new Vector2(1.25f, 2.5f);
            if (name.Contains("planter") || name.Contains("jardinera"))
                return new Vector2(1.5f, 1.5f);

            return new Vector2(row.size_x, row.size_y);
        }

        private static Sprite ResolveSectorRowSprite(Row row, out string resolvedAssetPath)
        {
            string rel = (row.sprite_candidato ?? string.Empty).Trim().Replace('\\', '/');
            if (string.IsNullOrEmpty(rel))
            {
                resolvedAssetPath = string.Empty;
                return null;
            }

            string fileName = Path.GetFileName(rel);

            // 1. Si proviene de Candidatos/Sectores_V1 -> resolver desde Art/Environment/SectoresV1 primero
            if (IsCandidateSectoresV1SpritePath(rel))
            {
                string synced = ArtEnvironmentSectoresV1Folder + "/" + fileName;
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(synced);
                if (s != null)
                {
                    resolvedAssetPath = synced;
                    return s;
                }
            }

            // 2. Si proviene de Candidatos/Plaza_V2 -> resolver desde Art/Environment/PlazaV2 primero
            if (IsCandidatePlazaSpritePath(rel))
            {
                string synced = ArtEnvironmentPlazaV2Folder + "/" + fileName;
                Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(synced);
                if (s != null)
                {
                    resolvedAssetPath = synced;
                    return s;
                }
            }

            // 3. Si proviene de Candidatos/Fachadas_V2 -> intentar Art/Exterior/Facades o Resources/Exterior
            if (rel.StartsWith("Documentation/PlanLanzamiento/Arte/Candidatos/Fachadas_V2/", StringComparison.OrdinalIgnoreCase))
            {
                string[] facadeFallbacks =
                {
                    AssetRoot + "Art/Exterior/Facades/" + fileName,
                    AssetRoot + "Resources/Exterior/" + fileName,
                    AssetRoot + "Art/Exterior/Stores/" + fileName,
                    AssetRoot + rel
                };
                for (int i = 0; i < facadeFallbacks.Length; i++)
                {
                    Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(facadeFallbacks[i]);
                    if (s != null)
                    {
                        resolvedAssetPath = facadeFallbacks[i];
                        return s;
                    }
                }
            }

            resolvedAssetPath = AssetRoot + rel;
            return AssetDatabase.LoadAssetAtPath<Sprite>(resolvedAssetPath);
        }

        private static string SectorLayerGroupName(string capa)
        {
            switch (capa)
            {
                case "fondo":    return "Fondo";
                case "suelo":    return "Suelo";
                case "interior": return "Interior";
                case "tienda":   return "Tienda";
                case "frente":   return "Frente";
                case "feria":    return "Feria";
                case "cerco":    return "Cerco";
                case "huerto":   return "Huerto";
                case "paseo":    return "Paseo";
                default:         return FallbackLayerGroup;
            }
        }

        private static void UpdatePedestrianWaypointsForPlazaV3(Scene scene)
        {
            List<Transform> all = CollectAllTransforms(scene);
            VicunaPedestrianSpawner spawner = null;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] == null) continue;
                spawner = all[i].GetComponent<VicunaPedestrianSpawner>();
                if (spawner != null) break;
            }
            if (spawner == null)
                return;

            // Waypoints siguiendo los anillos ovales y diagonales de Plaza V3 ampliada 60×50 (centro 56, 27)
            spawner.plazaWaypoints = new List<Vector3>
            {
                new Vector3(31.5f, 27.0f, 0f), // Anillo exterior Oeste
                new Vector3(38.6f, 40.0f, 0f), // Cruce diagonal NO / anillo exterior
                new Vector3(56.0f, 45.5f, 0f), // Anillo exterior Norte
                new Vector3(73.4f, 40.0f, 0f), // Cruce diagonal NE / anillo exterior
                new Vector3(80.5f, 27.0f, 0f), // Anillo exterior Este
                new Vector3(73.4f, 14.0f, 0f), // Cruce diagonal SE / anillo exterior
                new Vector3(56.0f,  8.5f, 0f), // Anillo exterior Sur (frente al escenario)
                new Vector3(38.6f, 14.0f, 0f), // Cruce diagonal SO / anillo exterior
                new Vector3(45.4f, 35.5f, 0f), // Anillo medio NO
                new Vector3(66.6f, 35.5f, 0f), // Anillo medio NE
                new Vector3(66.6f, 18.5f, 0f), // Anillo medio SE
                new Vector3(45.4f, 18.5f, 0f)  // Anillo medio SO
            };
            EditorUtility.SetDirty(spawner);
        }

        #endregion

        #region Geometry Helpers

        private static void AddSolidBox(GameObject go, float width, float height, Vector2 offset)
        {
            BoxCollider2D box = go.GetComponent<BoxCollider2D>();
            if (box == null)
                box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = false;
            box.size = new Vector2(Mathf.Max(0.05f, width), Mathf.Max(0.05f, height));
            box.offset = offset;
        }

        private static bool IsInsideRestaurantFootprint(float x, float y)
        {
            return x > -8.5f && x < 8.5f && y > -11.5f && y < 5.0f;
        }

        private static bool IsTooCloseToAny(Vector2 point, List<Vector2> others, float minDistance)
        {
            float minSq = minDistance * minDistance;
            for (int i = 0; i < others.Count; i++)
            {
                if ((point - others[i]).sqrMagnitude < minSq)
                    return true;
            }
            return false;
        }

        private static float DistancePointToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f)
                return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            Vector2 proj = a + t * ab;
            return Vector2.Distance(p, proj);
        }

        #endregion
    }
}
#endif
