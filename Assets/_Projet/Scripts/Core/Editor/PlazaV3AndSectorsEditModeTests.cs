#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.EditorTools;
using VillaDelChef.Environment;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode PV4 para Plaza V3 (sección 11: diagonales, anillo medio oval, anillo
    /// exterior oval, centro con memorial, sin ejes rectos ni pileta NO, escenario y 8 puestos al sur,
    /// marcadores vacíos TODO_ARTE_*) e integración de Sectores V1 (<c>PLANO_SECTORES_V1.csv</c>):
    /// interiores de manzana con colisión, cobertura de suelo sin vacíos, sin magenta, R18/R23 y
    /// conectividad caminable entre restaurante, tiendas, feria, huerto y plaza.
    /// </summary>
    [Category("VDC_PV4_PLAZA_V3_SECTORS")]
    public sealed class PlazaV3AndSectorsEditModeTests
    {
        private const float PosTol = 0.05f;
        private Scene testScene;

        [SetUp]
        public void SetUp()
        {
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("PlazaV3AndSectors");
            testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneManager.SetActiveScene(testScene);
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        [Test]
        public void PlazaV3_HasDiagonalsAndOvalRingsWalkable_NoCrossAxes_NoNorthwestPileta_AndTodoMarkersWithoutSprites()
        {
            GameObject memorial = CreateNamedInScene("Memorial_Plaza_Reviewed_Override", new Vector3(42f, 14f, 0f));
            memorial.AddComponent<SpriteRenderer>();

            GameObject root = PlazaCompositionBuilder.BuildPlazaV3InScene(testScene);
            Assert.IsNotNull(root);

            Transform[] all = root.GetComponentsInChildren<Transform>(true);

            int middleRingTiles = 0;
            int outerRingTiles = 0;
            int southStalls = 0;
            int todoMarkers = 0;
            bool hasDiagonales = false;
            bool hasCenterCircle = false;
            bool hasPiletaConcavaTodo = false;
            int ceramicTodos = 0;
            int cypressTodos = 0;

            List<BoxCollider2D> plazaColliders = new List<BoxCollider2D>();

            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                string n = t.name;

                // Prohibido ejes rectos en cruz y pileta del noroeste
                Assert.IsFalse(n.IndexOf("cruz", StringComparison.OrdinalIgnoreCase) >= 0,
                    "No debe existir eje recto en cruz en Plaza V3: " + n);
                Assert.IsFalse(n.IndexOf("EjeNS", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               n.IndexOf("EjeEO", StringComparison.OrdinalIgnoreCase) >= 0,
                    "No debe existir eje recto en Plaza V3: " + n);
                Assert.IsFalse(string.Equals(n, "Pileta", StringComparison.OrdinalIgnoreCase) ||
                               n.IndexOf("anillo_pileta", StringComparison.OrdinalIgnoreCase) >= 0,
                    "La pileta del jardín noroeste debe eliminarse en sección 11: " + n);

                if (n == "PlazaTile_diagonales5") hasDiagonales = true;
                if (n == "PlazaV3_CirculoCentral") hasCenterCircle = true;
                if (n.StartsWith("PlazaV3_AnilloMedio_", StringComparison.Ordinal))
                {
                    middleRingTiles++;
                    Assert.IsNull(t.GetComponent<Collider2D>(), "El anillo medio oval debe ser caminable (sin collider): " + n);
                }
                if (n.StartsWith("PlazaV3_AnilloExterior_", StringComparison.Ordinal))
                {
                    outerRingTiles++;
                    Assert.IsNull(t.GetComponent<Collider2D>(), "El anillo exterior oval debe ser caminable (sin collider): " + n);
                }
                if (n.StartsWith("feria_", StringComparison.Ordinal))
                    southStalls++;

                if (n.StartsWith(PlazaCompositionBuilder.TodoArtePrefix, StringComparison.Ordinal))
                {
                    todoMarkers++;
                    Assert.IsNull(t.GetComponent<SpriteRenderer>(),
                        "Marcador TODO_ARTE_* no debe tener SpriteRenderer (sin placeholders blancos): " + n);
                    Assert.IsNull(t.GetComponent<Collider2D>(),
                        "Marcador TODO_ARTE_* no debe bloquear el paso: " + n);

                    if (n == "TODO_ARTE_pileta_concava_mistral") hasPiletaConcavaTodo = true;
                    if (n.StartsWith("TODO_ARTE_escultura_ceramica_", StringComparison.Ordinal)) ceramicTodos++;
                    if (n.StartsWith("TODO_ARTE_cipres_", StringComparison.Ordinal)) cypressTodos++;
                }

                BoxCollider2D box = t.GetComponent<BoxCollider2D>();
                if (box != null && !box.isTrigger)
                    plazaColliders.Add(box);
            }

            Assert.IsTrue(hasDiagonales, "Debe existir PlazaTile_diagonales5 (dos diagonales esquina a esquina).");
            Assert.IsTrue(hasCenterCircle, "Debe existir PlazaV3_CirculoCentral.");
            Assert.GreaterOrEqual(middleRingTiles, 32, "El anillo medio oval debe estar formado por segmentos continuos.");
            Assert.GreaterOrEqual(outerRingTiles, 48, "El anillo exterior oval debe estar formado por segmentos continuos.");
            Assert.AreEqual(8, southStalls, "Deben mantenerse los 8 puestos de artesanía al sur.");
            Assert.IsTrue(hasPiletaConcavaTodo, "Debe existir marcador TODO_ARTE_pileta_concava_mistral.");
            Assert.GreaterOrEqual(ceramicTodos, 6, "Deben existir al menos 6 marcadores de esculturas de cerámica.");
            Assert.GreaterOrEqual(cypressTodos, 8, "Deben existir marcadores de cipreses en el anillo exterior.");
            Assert.Greater(todoMarkers, 20);

            // Memorial al centro (56, 27) — Plaza V3 ampliada 60×50 (R2)
            Assert.That(memorial.transform.position.x, Is.EqualTo(PlazaCompositionBuilder.PlazaV3MemorialPosition.x).Within(PosTol));
            Assert.That(memorial.transform.position.y, Is.EqualTo(PlazaCompositionBuilder.PlazaV3MemorialPosition.y).Within(PosTol));
            Assert.That(memorial.transform.localScale.x, Is.EqualTo(1.25f).Within(PosTol));

            // Escenario intacto en (56, 6), sortingOrder 8, BoxCollider2D y GUID protegido
            Transform escenario = FindDeep(root.transform, "Decor_Escenario_Plaza_Mistral");
            Assert.IsNotNull(escenario, "Decor_Escenario_Plaza_Mistral debe existir (R24).");
            Assert.That(escenario.position.x, Is.EqualTo(PlazaCompositionBuilder.PlazaV3EscenarioPosition.x).Within(PosTol));
            Assert.That(escenario.position.y, Is.EqualTo(PlazaCompositionBuilder.PlazaV3EscenarioPosition.y).Within(PosTol));
            SpriteRenderer escSr = escenario.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(escSr);
            Assert.AreEqual(8, escSr.sortingOrder);
            BoxCollider2D escBox = escenario.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(escBox);
            if (escSr.sprite != null)
            {
                string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(escSr.sprite));
                Assert.AreEqual(PlazaCompositionBuilder.EscenarioGuid, guid);
            }

            // Verificar caminabilidad de ambos anillos ovales (cero colliders sobre la traza)
            for (int i = 0; i < 36; i++)
            {
                float rad = (i / 36f) * Mathf.PI * 2f;
                Vector2 midPt = new Vector2(
                    PlazaCompositionBuilder.PlazaV3Center.x + Mathf.Cos(rad) * PlazaCompositionBuilder.MiddleRingRx,
                    PlazaCompositionBuilder.PlazaV3Center.y + Mathf.Sin(rad) * PlazaCompositionBuilder.MiddleRingRy);
                Assert.IsFalse(IsBlockedByAnyBox(midPt, 0.25f, plazaColliders),
                    "El anillo medio oval está bloqueado por un collider en " + midPt);

                Vector2 outPt = new Vector2(
                    PlazaCompositionBuilder.PlazaV3Center.x + Mathf.Cos(rad) * PlazaCompositionBuilder.OuterRingRx,
                    PlazaCompositionBuilder.PlazaV3Center.y + Mathf.Sin(rad) * PlazaCompositionBuilder.OuterRingRy);
                Assert.IsFalse(IsBlockedByAnyBox(outPt, 0.25f, plazaColliders),
                    "El anillo exterior oval está bloqueado por un collider en " + outPt);
            }

            // Verificar caminabilidad de ambas diagonales fuera del pedestal central
            Vector2[] diagStarts = { PlazaCompositionBuilder.PlazaV3Diag0Start, PlazaCompositionBuilder.PlazaV3Diag1Start };
            Vector2[] diagEnds = { PlazaCompositionBuilder.PlazaV3Diag0End, PlazaCompositionBuilder.PlazaV3Diag1End };
            for (int d = 0; d < 2; d++)
            {
                for (int s = 1; s < 40; s++)
                {
                    Vector2 p = Vector2.Lerp(diagStarts[d], diagEnds[d], s / 40f);
                    if (Vector2.Distance(p, PlazaCompositionBuilder.PlazaV3Center) < 4.5f)
                        continue; // zona del memorial central
                    Assert.IsFalse(IsBlockedByAnyBox(p, 0.2f, plazaColliders),
                        "Diagonal " + d + " bloqueada por un collider en " + p);
                }
            }
        }

        [Test]
        public void SectorsV1_AndPlazaV3_HaveInteriorCollisions_GroundCoverage_NoMagenta_AndWalkableRoutes()
        {
            // Preparar escena mínima con tiendas existentes y expansión urbana + Plaza V3 + Sectores V1
            string[] storeNames =
            {
                "Tienda_Pescaderia_Marina",
                "Tienda_Carniceria_Bruno",
                "Tienda_Verduleria_Elena",
                "Tienda_Panaderia_Tomas",
                "Tienda_Especias_Condimentos",
                "Tienda_Bazar_Amelia",
                "Tienda_Queseria_Sofia"
            };
            for (int i = 0; i < storeNames.Length; i++)
                CreateNamedInScene(storeNames[i], new Vector3(-18f + i * 6f, 21f, 0f));

            GameObject memorial = CreateNamedInScene("Memorial_Plaza_Reviewed_Override", new Vector3(42f, 14f, 0f));
            memorial.AddComponent<SpriteRenderer>();

            PlazaCompositionBuilder.ApplyPlazaV2UrbanExpansion(testScene);
            GameObject plazaRoot = PlazaCompositionBuilder.BuildPlazaV3InScene(testScene);

            List<PlazaCompositionBuilder.Row> sectorRows = PlazaCompositionBuilder.ReadPlan(PlazaCompositionBuilder.CsvPathSectoresV1);
            Assert.GreaterOrEqual(sectorRows.Count, 250, "PLANO_SECTORES_V1.csv debe contener ~259 filas.");

            GameObject sectorsRoot = PlazaCompositionBuilder.BuildSectorsV1InScene(testScene, sectorRows);
            PlazaCompositionBuilder.RepairBrokenRendererMaterials(testScene);

            Assert.IsNotNull(plazaRoot);
            Assert.IsNotNull(sectorsRoot);

            // 1. Interiores de manzana con BoxCollider2D sólido
            Transform interiorGroup = sectorsRoot.transform.Find("Interior");
            Assert.IsNotNull(interiorGroup, "Debe existir el grupo Interior bajo Sectores_Vicuna_V1.");
            Assert.GreaterOrEqual(interiorGroup.childCount, 20, "Debe haber interiores de manzana (tejados, patios, parronales).");
            for (int i = 0; i < interiorGroup.childCount; i++)
            {
                Transform child = interiorGroup.GetChild(i);
                BoxCollider2D col = child.GetComponent<BoxCollider2D>();
                Assert.IsNotNull(col, "El interior de manzana " + child.name + " debe tener BoxCollider2D.");
                Assert.IsFalse(col.isTrigger, "El interior de manzana " + child.name + " debe ser sólido (isTrigger=false).");
            }

            // 2. Telón de cerros sin colisión
            Transform fondoGroup = sectorsRoot.transform.Find("Fondo");
            Assert.IsNotNull(fondoGroup);
            for (int i = 0; i < fondoGroup.childCount; i++)
                Assert.IsNull(fondoGroup.GetChild(i).GetComponent<Collider2D>(), "El telón de fondo no debe tener colisión.");

            // 3. Ningún Renderer con material roto / magenta y cobertura continua de suelo dentro de WorldBounds
            List<SpriteRenderer> groundRenderers = new List<SpriteRenderer>();
            List<BoxCollider2D> allSolidColliders = new List<BoxCollider2D>();
            GameObject[] roots = testScene.GetRootGameObjects();
            for (int r = 0; r < roots.Length; r++)
            {
                Renderer[] renderers = roots[r].GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    Material[] mats = renderers[i].sharedMaterials;
                    if (mats != null)
                    {
                        for (int m = 0; m < mats.Length; m++)
                            Assert.IsFalse(PlazaCompositionBuilder.IsBrokenMaterial(mats[m]),
                                "Material roto/magenta en " + renderers[i].gameObject.name);
                    }

                    SpriteRenderer sr = renderers[i] as SpriteRenderer;
                    if (sr != null && sr.enabled && sr.sprite != null && sr.sortingOrder < 0)
                        groundRenderers.Add(sr);
                }

                BoxCollider2D[] boxes = roots[r].GetComponentsInChildren<BoxCollider2D>(true);
                for (int i = 0; i < boxes.Length; i++)
                {
                    if (boxes[i] != null && !boxes[i].isTrigger && boxes[i].gameObject.activeInHierarchy)
                        allSolidColliders.Add(boxes[i]);
                }
            }

            // Cobertura de suelo en grilla cada 4u dentro de WorldBounds (excluyendo huella restaurante R18)
            for (float x = PlazaCompositionBuilder.WorldMinX; x <= PlazaCompositionBuilder.WorldMaxX; x += 4f)
            {
                for (float y = PlazaCompositionBuilder.WorldMinY; y <= PlazaCompositionBuilder.WorldMaxY; y += 4f)
                {
                    if (x >= -8.5f && x <= 8.5f && y >= -11.5f && y <= 5.0f)
                        continue;

                    bool covered = false;
                    for (int g = 0; g < groundRenderers.Count; g++)
                    {
                        Bounds b = groundRenderers[g].bounds;
                        if (x >= b.min.x - 0.1f && x <= b.max.x + 0.1f &&
                            y >= b.min.y - 0.1f && y <= b.max.y + 0.1f)
                        {
                            covered = true;
                            break;
                        }
                    }
                    Assert.IsTrue(covered, "Hueco sin suelo debajo en (" + x + ", " + y + ").");
                }
            }

            // 4. Conectividad caminable (BFS en grilla de 0.5u) desde la salida del restaurante (0, 6.5)
            //    hacia las 7 tiendas, la feria libre, el huerto y la plaza (anillo exterior y medio).
            //    Además verificar que todas las tiendas (incluida Tienda_Pescaderia_Marina) queden en Y=21.
            for (int i = 0; i < storeNames.Length; i++)
            {
                GameObject tiendaGo = GameObject.Find(storeNames[i]);
                Assert.IsNotNull(tiendaGo, "Debe existir " + storeNames[i]);
                Assert.That(tiendaGo.transform.position.y, Is.EqualTo(21f).Within(PosTol),
                    storeNames[i] + " debe quedar alineada en Y=21.");
            }
            Assert.IsNotNull(sectorsRoot.transform.Find("RellenoVisualV5"),
                "Debe existir el grupo RellenoVisualV5 que cubre los vacíos grises exteriores.");

            HashSet<Vector2Int> reachable = ComputeReachableGrid(new Vector2(0f, 6.5f), allSolidColliders);

            (string label, Vector2 target)[] destinations =
            {
                ("Tienda Pescaderia Marina",    new Vector2(-12f, 19.5f)),
                ("Tienda Carniceria Bruno",     new Vector2(-8f,  19.5f)),
                ("Tienda Verduleria Elena",     new Vector2(-4f,  19.5f)),
                ("Tienda Panaderia Tomas",      new Vector2(2f,   19.5f)),
                ("Tienda Especias Condimentos", new Vector2(6f,   19.5f)),
                ("Tienda Bazar Amelia",         new Vector2(10f,  19.5f)),
                ("Tienda Queseria Sofia",       new Vector2(16f,  19.5f)),
                ("Feria Libre Paseo",           new Vector2(0f,   11.0f)),
                ("Acceso Huerto Norte",         new Vector2(-10.25f, 5.5f)),
                ("Plaza Entrada Oeste",         new Vector2(27.0f, 27.0f)),
                ("Plaza Anillo Exterior Norte", new Vector2(56.0f, 45.5f)),
                ("Plaza Anillo Exterior Sur",   new Vector2(56.0f,  8.5f)),
                ("Plaza Anillo Medio Norte",    new Vector2(56.0f, 39.0f))
            };

            for (int i = 0; i < destinations.Length; i++)
            {
                Vector2Int cell = WorldToCell(destinations[i].target);
                Assert.IsTrue(reachable.Contains(cell),
                    "Destino no alcanzable caminando desde el restaurante (0, 6.5): " +
                    destinations[i].label + " " + destinations[i].target);
            }
        }

        [Test]
        public void PlazaV3_NoDecorativeSpriteRenderer_InsideOvalRingsOrDiagonalsWidth()
        {
            GameObject memorial = CreateNamedInScene("Memorial_Plaza_Reviewed_Override", new Vector3(42f, 14f, 0f));
            memorial.AddComponent<SpriteRenderer>();

            GameObject root = PlazaCompositionBuilder.BuildPlazaV3InScene(testScene);
            Assert.IsNotNull(root);

            string[] decorativeGroups = { "Vegetacion", "Mobiliario", "Luz" };
            int checkedDecorative = 0;

            for (int g = 0; g < decorativeGroups.Length; g++)
            {
                Transform group = root.transform.Find(decorativeGroups[g]);
                Assert.IsNotNull(group, "Debe existir el grupo " + decorativeGroups[g]);

                SpriteRenderer[] renderers = group.GetComponentsInChildren<SpriteRenderer>(true);
                for (int i = 0; i < renderers.Length; i++)
                {
                    SpriteRenderer sr = renderers[i];
                    if (sr == null)
                        continue;

                    // Excluir puestos de artesanía del borde sur (Y=3.6, en su propia franja)
                    // y halos/charcos secundarios de faroles o bandadas de palomas sin colisión.
                    if (sr.gameObject.name == "NightGlow" || sr.gameObject.name == "GroundPuddle")
                        continue;

                    Transform pieceRoot = sr.transform.parent == group ? sr.transform : sr.transform.parent;
                    string objName = pieceRoot.name;
                    if (objName.StartsWith("feria_", StringComparison.OrdinalIgnoreCase) ||
                        objName.StartsWith("Plaza_palomas_", StringComparison.OrdinalIgnoreCase))
                        continue;

                    checkedDecorative++;
                    Vector2 pos = new Vector2(pieceRoot.position.x, pieceRoot.position.y);

                    float distMidRing = PlazaCompositionBuilder.DistanceToEllipse(
                        pos, PlazaCompositionBuilder.PlazaV3Center,
                        PlazaCompositionBuilder.MiddleRingRx, PlazaCompositionBuilder.MiddleRingRy);
                    Assert.Greater(distMidRing, PlazaCompositionBuilder.MiddleRingHalfWidth,
                        "Objeto decorativo '" + objName + "' en " + pos + " invade el ancho del anillo medio oval (dist=" + distMidRing + ").");

                    float distOuterRing = PlazaCompositionBuilder.DistanceToEllipse(
                        pos, PlazaCompositionBuilder.PlazaV3Center,
                        PlazaCompositionBuilder.OuterRingRx, PlazaCompositionBuilder.OuterRingRy);
                    Assert.Greater(distOuterRing, PlazaCompositionBuilder.OuterRingHalfWidth,
                        "Objeto decorativo '" + objName + "' en " + pos + " invade el ancho del anillo exterior oval (dist=" + distOuterRing + ").");

                    float distDiag0 = DistancePointToSegment(pos, PlazaCompositionBuilder.PlazaV3Diag0Start, PlazaCompositionBuilder.PlazaV3Diag0End);
                    Assert.Greater(distDiag0, PlazaCompositionBuilder.DiagonalHalfWidth,
                        "Objeto decorativo '" + objName + "' en " + pos + " invade el ancho de la diagonal SO-NE (dist=" + distDiag0 + ").");

                    float distDiag1 = DistancePointToSegment(pos, PlazaCompositionBuilder.PlazaV3Diag1Start, PlazaCompositionBuilder.PlazaV3Diag1End);
                    Assert.Greater(distDiag1, PlazaCompositionBuilder.DiagonalHalfWidth,
                        "Objeto decorativo '" + objName + "' en " + pos + " invade el ancho de la diagonal NO-SE (dist=" + distDiag1 + ").");
                }
            }

            Assert.GreaterOrEqual(checkedDecorative, 25,
                "Deben existir objetos decorativos (árboles, bancas, faroles, basureros, bebederos) verificados fuera de los senderos.");
        }

        [Test]
        public void PlazaV3_HasNoCrossAxisLinesOrQuadrantBorderRenderers()
        {
            GameObject root = PlazaCompositionBuilder.BuildPlazaV3InScene(testScene);
            Assert.IsNotNull(root);

            Transform cespedUnico = FindDeep(root.transform, "PlazaV3_CespedUnico");
            Assert.IsNotNull(cespedUnico, "La plaza debe usar un césped único continuo (PlazaV3_CespedUnico) sin bordes internos en cruz.");

            SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                SpriteRenderer sr = renderers[i];
                if (sr == null)
                    continue;

                string n = sr.gameObject.name;
                Assert.IsFalse(n.IndexOf("cruz", StringComparison.OrdinalIgnoreCase) >= 0,
                    "No debe existir ningún renderer de eje en cruz: " + n);
                Assert.IsFalse(n.IndexOf("EjeNS", StringComparison.OrdinalIgnoreCase) >= 0 ||
                               n.IndexOf("EjeEO", StringComparison.OrdinalIgnoreCase) >= 0,
                    "No debe existir ningún renderer de eje N-S / E-O: " + n);
                Assert.IsFalse(n.StartsWith("PlazaTile_jardin", StringComparison.OrdinalIgnoreCase),
                    "No deben existir cuadrantes PlazaTile_jardin* que dibujan líneas grises en cruz: " + n);

                if (sr.sprite != null)
                {
                    string spriteName = sr.sprite.name;
                    Assert.IsFalse(spriteName.IndexOf("jardin_grande", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                   spriteName.IndexOf("cruz_grande", StringComparison.OrdinalIgnoreCase) >= 0,
                        "No debe usarse sprite con líneas/bordes en cruz en Plaza V3: " + spriteName + " en " + n);
                }
            }
        }

        [Test]
        public void PlazaNueva_TodasLasPiezasDelJson_SinColisionEnSenderos_MemorialYVariantes()
        {
            Assert.IsTrue(PlazaCompositionBuilder.HasPlazaNuevaAssets(out PlazaCompositionBuilder.PlazaNuevaData data),
                "Deben existir plaza_piezas_nuevas.json y los sprites en Art/Environment/PlazaNueva.");

            GameObject memorial = CreateNamedInScene("Memorial_Plaza_Reviewed_Override", new Vector3(42f, 14f, 0f));
            memorial.AddComponent<SpriteRenderer>();

            GameObject root = PlazaCompositionBuilder.BuildPlazaV3InScene(testScene);
            Assert.IsNotNull(root);

            // 1. Memorial sigue en (56, 27)
            Assert.That(memorial.transform.position.x, Is.EqualTo(56f).Within(PosTol));
            Assert.That(memorial.transform.position.y, Is.EqualTo(27f).Within(PosTol));

            // 2. Nombres únicos y existencia de todas las piezas del json + pileta
            HashSet<string> nombresUnicos = new HashSet<string>(StringComparer.Ordinal);
            Dictionary<string, Transform> piezasPorNombre = new Dictionary<string, Transform>(StringComparer.Ordinal);
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t == null || t == root.transform) continue;
                if (t.name.StartsWith("Plaza_", StringComparison.Ordinal) &&
                    !t.name.StartsWith("PlazaTile_", StringComparison.Ordinal) &&
                    !t.name.StartsWith("PlazaV3_", StringComparison.Ordinal))
                {
                    Assert.IsTrue(nombresUnicos.Add(t.name), "Nombre duplicado de pieza nueva: " + t.name);
                    piezasPorNombre[t.name] = t;
                }
            }

            Assert.IsTrue(piezasPorNombre.ContainsKey("Plaza_pileta"), "Falta Plaza_pileta.");

            Dictionary<string, int> countsByPiece = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < data.piezas.Length; i++)
            {
                var p = data.piezas[i];
                string key = p.pieza.Trim();
                countsByPiece.TryGetValue(key, out int idx);
                countsByPiece[key] = idx + 1;
                string expectedName = "Plaza_" + key + "_" + idx.ToString("D2");
                Assert.IsTrue(piezasPorNombre.TryGetValue(expectedName, out Transform pieceT),
                    "Falta pieza del json en escena: " + expectedName);

                // 3. Cada pieza tiene sprite y variante de noche
                Transform visualT = pieceT.Find("Visual");
                Assert.IsNotNull(visualT, "Falta hijo Visual en " + expectedName);
                SpriteRenderer sr = visualT.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(sr, "Falta SpriteRenderer en " + expectedName);
                Assert.IsNotNull(sr.sprite, "Sprite nulo en " + expectedName);
                Assert.IsTrue(sr.enabled, "SpriteRenderer deshabilitado en " + expectedName);

                NightVariantController nvc = visualT.GetComponent<NightVariantController>();
                VillaDelChef.URBAN.WindowLightController wlc = visualT.GetComponent<VillaDelChef.URBAN.WindowLightController>();
                bool hasNight = (nvc != null && nvc.nightSprite != null) ||
                                (wlc != null && (wlc.nightLitFacade != null || wlc.nightUnlitFacade != null));
                Assert.IsTrue(hasNight, "Falta variante de noche en " + expectedName);

                // 4. Ningún colisionador de pieza nueva cae sobre un sendero (esquinas de abajo con margen 0, salvo círculo central)
                BoxCollider2D box = pieceT.GetComponent<BoxCollider2D>();
                if (box != null && !box.isTrigger)
                {
                    Vector2 center = (Vector2)box.transform.position + Vector2.Scale(box.offset, box.transform.lossyScale);
                    Vector2 half = Vector2.Scale(box.size, box.transform.lossyScale) * 0.5f;
                    Vector2[] bottomCorners =
                    {
                        new Vector2(center.x - half.x, center.y - half.y),
                        new Vector2(center.x + half.x, center.y - half.y)
                    };
                    for (int c = 0; c < bottomCorners.Length; c++)
                    {
                        if (Vector2.Distance(bottomCorners[c], PlazaCompositionBuilder.PlazaV3Center) <= PlazaCompositionBuilder.CenterCircleRadius)
                            continue;
                        Assert.IsFalse(PlazaCompositionBuilder.IsPointOnPlazaV3Walkway(bottomCorners[c], 0f),
                            $"Colisionador de {expectedName} cae sobre sendero en esquina {bottomCorners[c]}.");
                    }
                }
            }

            // Pileta también tiene sprite y variante de noche
            Transform piletaVisual = piezasPorNombre["Plaza_pileta"].Find("Visual");
            Assert.IsNotNull(piletaVisual);
            SpriteRenderer piletaSr = piletaVisual.GetComponent<SpriteRenderer>();
            Assert.IsNotNull(piletaSr);
            Assert.IsNotNull(piletaSr.sprite);
            var piletaNvc = piletaVisual.GetComponent<NightVariantController>();
            Assert.IsNotNull(piletaNvc);
            Assert.IsNotNull(piletaNvc.nightSprite, "Plaza_pileta debe tener variante de noche.");
        }

        private static float DistancePointToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.0001f)
                return Vector2.Distance(p, a);
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / lenSq);
            return Vector2.Distance(p, a + t * ab);
        }

        private GameObject CreateNamedInScene(string name, Vector3 pos)
        {
            GameObject go = new GameObject(name);
            SceneManager.MoveGameObjectToScene(go, testScene);
            go.transform.position = pos;
            return go;
        }

        private static bool IsBlockedByAnyBox(Vector2 point, float halfExtent, List<BoxCollider2D> boxes)
        {
            for (int i = 0; i < boxes.Count; i++)
            {
                BoxCollider2D b = boxes[i];
                if (b == null) continue;
                Vector2 c = (Vector2)b.transform.position + Vector2.Scale(b.offset, b.transform.lossyScale);
                Vector2 s = new Vector2(
                    Mathf.Abs(b.size.x * b.transform.lossyScale.x) * 0.5f,
                    Mathf.Abs(b.size.y * b.transform.lossyScale.y) * 0.5f);

                if (point.x + halfExtent > c.x - s.x && point.x - halfExtent < c.x + s.x &&
                    point.y + halfExtent > c.y - s.y && point.y - halfExtent < c.y + s.y)
                    return true;
            }
            return false;
        }

        private static Vector2Int WorldToCell(Vector2 w)
        {
            return new Vector2Int(Mathf.RoundToInt(w.x * 2f), Mathf.RoundToInt(w.y * 2f));
        }

        private static Vector2 CellToWorld(Vector2Int c)
        {
            return new Vector2(c.x * 0.5f, c.y * 0.5f);
        }

        private static HashSet<Vector2Int> ComputeReachableGrid(Vector2 startWorld, List<BoxCollider2D> colliders)
        {
            const float playerHalf = 0.28f;
            HashSet<Vector2Int> visited = new HashSet<Vector2Int>();
            Queue<Vector2Int> queue = new Queue<Vector2Int>();

            Vector2Int start = WorldToCell(startWorld);
            visited.Add(start);
            queue.Enqueue(start);

            int minCx = Mathf.CeilToInt((PlazaCompositionBuilder.WorldMinX + 0.5f) * 2f);
            int maxCx = Mathf.FloorToInt((PlazaCompositionBuilder.WorldMaxX - 0.5f) * 2f);
            int minCy = Mathf.CeilToInt((PlazaCompositionBuilder.WorldMinY + 0.5f) * 2f);
            int maxCy = Mathf.FloorToInt((PlazaCompositionBuilder.WorldMaxY - 0.5f) * 2f);

            Vector2Int[] dirs =
            {
                new Vector2Int(1, 0),
                new Vector2Int(-1, 0),
                new Vector2Int(0, 1),
                new Vector2Int(0, -1)
            };

            while (queue.Count > 0)
            {
                Vector2Int cur = queue.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    Vector2Int next = cur + dirs[d];
                    if (next.x < minCx || next.x > maxCx || next.y < minCy || next.y > maxCy)
                        continue;
                    if (visited.Contains(next))
                        continue;

                    Vector2 w = CellToWorld(next);
                    // Bloquear interior del restaurante (R18)
                    if (w.x > -8.5f && w.x < 8.5f && w.y > -11.5f && w.y < 5.0f)
                        continue;
                    if (IsBlockedByAnyBox(w, playerHalf, colliders))
                        continue;

                    visited.Add(next);
                    queue.Enqueue(next);
                }
            }

            return visited;
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            if (parent == null)
                return null;
            for (int i = 0; i < parent.childCount; i++)
            {
                Transform c = parent.GetChild(i);
                if (c.name == name)
                    return c;
                Transform f = FindDeep(c, name);
                if (f != null)
                    return f;
            }
            return null;
        }
    }
}
#endif
