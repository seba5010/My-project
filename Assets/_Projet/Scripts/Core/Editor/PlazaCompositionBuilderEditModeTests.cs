#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using VillaDelChef.EditorTools;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode de <see cref="PlazaCompositionBuilder"/> (Plaza V2 grande, secciones 8 y 9).
    ///
    /// No abren ninguna escena real del juego: cada prueba usa una escena aditiva vacía
    /// creada con <see cref="EditorSceneManager.NewScene"/> y la cierra en <see cref="TearDown"/>.
    /// </summary>
    public sealed class PlazaCompositionBuilderEditModeTests
    {
        private const float PositionTolerance = 0.001f;
        private const float PlazaMinX = 26f;
        private const float PlazaMaxX = 72f;
        private const float PlazaMinY = 2f;
        private const float PlazaMaxY = 40f;

        private const float AlamedaMinX = -14.5f;
        private const float AlamedaMaxX = 18f;
        private const float AlamedaMinY = 27f;
        private const float AlamedaMaxY = 40f;

        private Scene testScene;
        private List<PlazaCompositionBuilder.Row> rows;

        [SetUp]
        public void SetUp()
        {
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("PlazaCompositionBuilder");
            testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SceneManager.SetActiveScene(testScene);
            rows = PlazaCompositionBuilder.ReadPlan(PlazaCompositionBuilder.CsvPath);
        }

        [TearDown]
        public void TearDown()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        }

        // a) El plano V2 grande tiene 161 filas válidas (159 instanciables + 2 REF_).
        [Test]
        public void ReadPlan_ReadsPlazaV2Rows()
        {
            Assert.IsNotNull(rows, "ReadPlan no debe devolver null.");
            Assert.GreaterOrEqual(rows.Count, 150,
                "El plano " + PlazaCompositionBuilder.CsvPath + " debe contener al menos 150 filas y tiene " + rows.Count + ".");

            Assert.IsFalse(string.IsNullOrEmpty(rows[0].nombre_go), "La primera fila debe tener nombre_go.");
            Assert.IsFalse(string.IsNullOrEmpty(rows[0].sprite_candidato), "La primera fila debe tener sprite_candidato.");
            Assert.IsFalse(string.IsNullOrEmpty(rows[0].capa), "La primera fila debe tener capa.");
        }

        // b) BuildInScene no instancia ninguna fila REF_.
        [Test]
        public void BuildInScene_DoesNotInstantiateProtectedRefRows()
        {
            GameObject root = PlazaCompositionBuilder.BuildInScene(testScene, rows);
            Assert.IsNotNull(root);

            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Assert.IsFalse(all[i].name.StartsWith(PlazaCompositionBuilder.ProtectedPrefix),
                    "Se instanció una fila protegida: " + all[i].name);
            }

            Assert.IsNull(FindDeep(root.transform, "REF_Landmark_Torre_Bauer"),
                "La Torre Bauer v4 es patrimonio blindado y no debe instanciarse.");
            Assert.IsNull(FindDeep(root.transform, "REF_Memorial_Plaza_Reviewed_Override"),
                "El memorial de Gabriela Mistral v5 es patrimonio blindado y no debe instanciarse.");
        }

        // c) El escenario cultural queda en (49,6) con sortingOrder 8 y BoxCollider2D (R24, ampliación 2026-12-16).
        [Test]
        public void BuildInScene_PlacesEscenarioAtCanonicalPositionWithSortingOrder8()
        {
            GameObject root = PlazaCompositionBuilder.BuildInScene(testScene, rows);
            Assert.IsNotNull(root);

            Transform escenario = FindDeep(root.transform, "Decor_Escenario_Plaza_Mistral");
            Assert.IsNotNull(escenario, "Debe existir Decor_Escenario_Plaza_Mistral (R24).");

            Vector3 position = escenario.position;
            Assert.That(position.x, Is.EqualTo(49f).Within(PositionTolerance), "El escenario debe estar en X = 49.");
            Assert.That(position.y, Is.EqualTo(6f).Within(PositionTolerance), "El escenario debe estar en Y = 6.");
            Assert.That(position.z, Is.EqualTo(0f).Within(PositionTolerance), "El escenario debe estar en Z = 0.");

            SpriteRenderer renderer = escenario.GetComponentInChildren<SpriteRenderer>(true);
            Assert.IsNotNull(renderer, "El escenario debe tener SpriteRenderer.");
            Assert.AreEqual(8, renderer.sortingOrder, "El escenario debe usar sortingOrder 8 (R24).");

            BoxCollider2D collider = escenario.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(collider, "El escenario debe tener BoxCollider2D (R24).");
            Assert.That(collider.size.x, Is.EqualTo(5.4f).Within(0.05f));
            Assert.That(collider.size.y, Is.EqualTo(2.0f).Within(0.05f));

            if (renderer.sprite != null)
            {
                string spritePath = AssetDatabase.GetAssetPath(renderer.sprite);
                string guid = AssetDatabase.AssetPathToGUID(spritePath);
                Assert.AreEqual(PlazaCompositionBuilder.EscenarioGuid, guid,
                    "El escenario debe conservar el GUID canónico cb3d8148638a480da9a7a1abceb1c836.");
            }
        }

        // d) Llamarlo dos veces no duplica el raíz.
        [Test]
        public void BuildInScene_CalledTwice_DoesNotDuplicateRoot()
        {
            PlazaCompositionBuilder.BuildInScene(testScene, rows);
            PlazaCompositionBuilder.BuildInScene(testScene, rows);

            int rootCount = 0;
            GameObject root = null;
            GameObject[] sceneRoots = testScene.GetRootGameObjects();
            for (int i = 0; i < sceneRoots.Length; i++)
            {
                if (sceneRoots[i] != null && sceneRoots[i].name == PlazaCompositionBuilder.RootName)
                {
                    rootCount++;
                    root = sceneRoots[i];
                }
            }

            Assert.AreEqual(1, rootCount,
                "Debe existir exactamente un raíz " + PlazaCompositionBuilder.RootName + " tras dos construcciones.");
            Assert.IsNotNull(root);

            int expected = CountInstantiableRows();
            SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            Assert.AreEqual(expected, renderers.Length,
                "El número de objetos debe ser el de filas no REF_ (" + expected + ") y no duplicarse.");
        }

        // e) Ningún hijo cae fuera de X 26..72 e Y 2..40 (o Alameda oeste X -14.5..18, Y 27..40), salvo la capa suelo.
        [Test]
        public void BuildInScene_NonSueloChildrenStayInsidePlazaOrAlamedaFootprint()
        {
            GameObject root = PlazaCompositionBuilder.BuildInScene(testScene, rows);
            Assert.IsNotNull(root);

            SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            Assert.Greater(renderers.Length, 0, "La composición debe crear objetos con SpriteRenderer.");

            for (int i = 0; i < renderers.Length; i++)
            {
                Transform current = renderers[i].transform;
                if (IsInsideSueloGroup(current, root.transform))
                    continue;

                Vector3 position = current.position;
                bool inPlaza = position.x >= PlazaMinX && position.x <= PlazaMaxX &&
                               position.y >= PlazaMinY && position.y <= PlazaMaxY;
                bool inAlameda = position.x >= AlamedaMinX && position.x <= AlamedaMaxX &&
                                 position.y >= AlamedaMinY && position.y <= AlamedaMaxY;

                Assert.IsTrue(inPlaza || inAlameda,
                    "Objeto fuera de Plaza (X 26..72, Y 2..40) y Alameda (X -14.5..18, Y 27..40): " +
                    current.name + " (" + position.x + ", " + position.y + ").");
            }
        }

        // f) Los árboles con sufijo _Joven aplican escala visual 0.75 al hijo gráfico sin escalar el BoxCollider2D.
        [Test]
        public void BuildInScene_Applies075VisualScaleToYoungTreesWithoutScalingCollider()
        {
            GameObject root = PlazaCompositionBuilder.BuildInScene(testScene, rows);
            Assert.IsNotNull(root);

            int checkedYoungTrees = 0;
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                Transform t = all[i];
                if (!t.name.EndsWith("_Joven", StringComparison.OrdinalIgnoreCase))
                    continue;

                BoxCollider2D box = t.GetComponent<BoxCollider2D>();
                if (box == null)
                    continue; // Sombra_*_Joven

                Assert.That(t.localScale.x, Is.EqualTo(1f).Within(PositionTolerance),
                    "El contenedor de caja de " + t.name + " debe permanecer en escala 1.");
                Assert.That(t.localScale.y, Is.EqualTo(1f).Within(PositionTolerance),
                    "El contenedor de caja de " + t.name + " debe permanecer en escala 1.");

                Transform visual = t.Find("Visual");
                Assert.IsNotNull(visual, "El árbol joven " + t.name + " debe tener hijo Visual.");
                Assert.That(visual.localScale.x, Is.EqualTo(PlazaCompositionBuilder.YoungTreeVisualScale).Within(PositionTolerance));
                Assert.That(visual.localScale.y, Is.EqualTo(PlazaCompositionBuilder.YoungTreeVisualScale).Within(PositionTolerance));
                checkedYoungTrees++;
            }

            Assert.GreaterOrEqual(checkedYoungTrees, 21,
                "Deben verificarse al menos 21 árboles jóvenes con escala visual 0.75.");
        }

        // g) Sección 9: ronda y jardinera al centro (49,21)/(49,20) y pileta en el jardín noroeste (35, 26.2).
        [Test]
        public void BuildInScene_MatchesSection9_CenterMemorialCircle_AndNorthwestPileta()
        {
            GameObject root = PlazaCompositionBuilder.BuildInScene(testScene, rows);
            Assert.IsNotNull(root);

            Transform ronda = FindDeep(root.transform, "ronda_mistral");
            Transform jardinera = FindDeep(root.transform, "jardinera_mistral");
            Transform pedestal = FindDeep(root.transform, "Pedestal_Mistral");
            Transform pileta = FindDeep(root.transform, "Pileta");

            Assert.IsNotNull(ronda, "Debe existir ronda_mistral.");
            Assert.IsNotNull(jardinera, "Debe existir jardinera_mistral.");
            Assert.IsNotNull(pedestal, "Debe existir Pedestal_Mistral.");
            Assert.IsNotNull(pileta, "Debe existir Pileta.");

            Assert.That(ronda.position.x, Is.EqualTo(49f).Within(PositionTolerance));
            Assert.That(ronda.position.y, Is.EqualTo(21f).Within(PositionTolerance));
            Assert.That(jardinera.position.x, Is.EqualTo(49f).Within(PositionTolerance));
            Assert.That(jardinera.position.y, Is.EqualTo(20f).Within(PositionTolerance));
            Assert.That(pileta.position.x, Is.EqualTo(35f).Within(PositionTolerance));
            Assert.That(pileta.position.y, Is.EqualTo(26.2f).Within(PositionTolerance));
        }

        // h) Expansión urbana: WorldBounds X -14.5..90.5 Y -22.5..60.5, sin asfalto en plaza (R24),
        //    sin pavimento en restaurante (R18), Memorial al centro (49,21), Torre/Municipalidad >= 4.5u.
        [Test]
        public void ApplyPlazaV2UrbanExpansion_UpdatesWorldBounds_NoAsphaltInPlaza_AndRelocatesLandmarks()
        {
            GameObject city = new GameObject("[City_Vicuna_World]");
            SceneManager.MoveGameObjectToScene(city, testScene);

            GameObject plazaFolder = new GameObject("02_Plaza_Gabriela_Mistral");
            plazaFolder.transform.SetParent(city.transform, false);
            GameObject memorial = new GameObject("Memorial_Plaza_Reviewed_Override");
            memorial.transform.SetParent(plazaFolder.transform, false);
            memorial.transform.position = new Vector3(42f, 14f, 0f);
            memorial.AddComponent<SpriteRenderer>();

            GameObject buildingsFolder = new GameObject("03_Landmarks_Facades_Stores");
            buildingsFolder.transform.SetParent(city.transform, false);
            GameObject torre = new GameObject("Landmark_Torre_Bauer");
            torre.transform.SetParent(buildingsFolder.transform, false);
            torre.transform.position = new Vector3(19.22f, 24.83f, 0f);

            GameObject muni = new GameObject("Landmark_Municipalidad_Vicuna");
            muni.transform.SetParent(buildingsFolder.transform, false);
            muni.transform.position = new Vector3(18.17f, 21.76f, 0f);

            GameObject teatro = new GameObject("Landmark_Teatro_Municipal");
            teatro.transform.SetParent(buildingsFolder.transform, false);
            teatro.transform.position = new Vector3(18.42f, 13.23f, 0f);

            GameObject hotel = new GameObject("Hotel_Terral_and_Spa");
            hotel.transform.SetParent(buildingsFolder.transform, false);
            hotel.transform.position = new Vector3(18.39f, 8.16f, 0f);

            // Niebla perimetral antigua que tapaba el norte (Y=43+) y el este (X=74+)
            GameObject fogRoot = new GameObject("00_Outer_Dense_Perimeter_Fog");
            SceneManager.MoveGameObjectToScene(fogRoot, testScene);
            GameObject fogNorth = new GameObject("Fog_Bank_North_Solid");
            fogNorth.transform.SetParent(fogRoot.transform, false);
            fogNorth.transform.position = new Vector3(30f, 59f, 0f);
            SpriteRenderer fogNorthSr = fogNorth.AddComponent<SpriteRenderer>();
            fogNorthSr.drawMode = SpriteDrawMode.Tiled;
            fogNorthSr.size = new Vector2(130f, 32f);
            fogNorthSr.sortingOrder = 35;

            GameObject fogEast = new GameObject("Fog_Bank_East_Solid");
            fogEast.transform.SetParent(fogRoot.transform, false);
            fogEast.transform.position = new Vector3(94f, 10f, 0f);
            SpriteRenderer fogEastSr = fogEast.AddComponent<SpriteRenderer>();
            fogEastSr.drawMode = SpriteDrawMode.Tiled;
            fogEastSr.size = new Vector2(40f, 130f);
            fogEastSr.sortingOrder = 35;

            // Renderer con material roto/nulo (simulando parcelas magenta)
            GameObject brokenPlot = new GameObject("CropPlot_West_Row2_1");
            SceneManager.MoveGameObjectToScene(brokenPlot, testScene);
            SpriteRenderer brokenSr = brokenPlot.AddComponent<SpriteRenderer>();
            brokenSr.sharedMaterial = null;

            GameObject sofia = new GameObject("Tienda_Queseria_Sofia");
            SceneManager.MoveGameObjectToScene(sofia, testScene);
            sofia.transform.position = new Vector3(18f, 21f, 0f);

            PlazaCompositionBuilder.ApplyPlazaV2UrbanExpansion(testScene);

            // 1. WorldBounds
            Transform boundsRoot = city.transform.Find("00_World_Boundaries");
            Assert.IsNotNull(boundsRoot);
            Assert.That(boundsRoot.Find("WorldBounds_North").position.y, Is.EqualTo(60.5f).Within(PositionTolerance));
            Assert.That(boundsRoot.Find("WorldBounds_South").position.y, Is.EqualTo(-22.5f).Within(PositionTolerance));
            Assert.That(boundsRoot.Find("WorldBounds_East").position.x, Is.EqualTo(90.5f).Within(PositionTolerance));
            Assert.That(boundsRoot.Find("WorldBounds_West").position.x, Is.EqualTo(-14.5f).Within(PositionTolerance));

            // 2. Memorial al centro (49, 21) escala 1.25 (Sección 9)
            Assert.That(memorial.transform.position.x, Is.EqualTo(49f).Within(PositionTolerance));
            Assert.That(memorial.transform.position.y, Is.EqualTo(21f).Within(PositionTolerance));
            Assert.That(memorial.transform.localScale.x, Is.EqualTo(1.25f).Within(PositionTolerance));

            // 3. Torre Bauer, Municipalidad (>= 4.5u) y Sofía despejada
            Assert.That(torre.transform.position.x, Is.EqualTo(17f).Within(PositionTolerance));
            Assert.That(torre.transform.position.y, Is.EqualTo(46f).Within(PositionTolerance));
            Assert.GreaterOrEqual(Vector2.Distance(torre.transform.position, muni.transform.position), 4.5f,
                "La Municipalidad debe quedar a distancia >= 4.5 de la Torre Bauer.");
            Assert.GreaterOrEqual(Vector2.Distance(torre.transform.position, sofia.transform.position), 10f,
                "Plantas Sofía no debe quedar bajo la Torre Bauer.");
            Assert.GreaterOrEqual(teatro.transform.position.y, 46f,
                "El Teatro Municipal debe quedar al norte de Gabriela Mistral (Y 46..58).");

            // 4. R24: Sin asfalto dentro de la plaza (X 26..72, Y 2..40) y R18: sin pavimento en restaurante
            Transform streetsRoot = city.transform.Find("01_Streets_Calzadas_Veredas");
            Assert.IsNotNull(streetsRoot);
            SpriteRenderer[] streetRenderers = streetsRoot.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < streetRenderers.Length; i++)
            {
                SpriteRenderer sr = streetRenderers[i];
                Vector3 p = sr.transform.position;
                if (sr.gameObject.name.EndsWith("_Road", StringComparison.Ordinal))
                {
                    bool insidePlaza = p.x > PlazaMinX && p.x < PlazaMaxX && p.y > PlazaMinY && p.y < PlazaMaxY;
                    Assert.IsFalse(insidePlaza, "R24 violada: asfalto dentro de la plaza en " + sr.gameObject.name + " " + p);
                }

                bool insideRestaurant = p.x > -8.5f && p.x < 8.5f && p.y > -11.5f && p.y < 5.0f;
                Assert.IsFalse(insideRestaurant, "R18 violada: pavimento dentro del restaurante en " + sr.gameObject.name + " " + p);
            }

            // 5. Tilemap SRPBatch presente
            TilemapRenderer[] tilemaps = city.GetComponentsInChildren<TilemapRenderer>(true);
            Assert.Greater(tilemaps.Length, 0);
            Assert.AreEqual(TilemapRenderer.Mode.SRPBatch, tilemaps[0].mode);

            // 6. Niebla perimetral desplazada fuera de WorldBounds
            Assert.Greater(fogNorth.transform.position.y - fogNorthSr.size.y * 0.5f, PlazaCompositionBuilder.WorldMaxY,
                "Fog_Bank_North_Solid debe quedar estrictamente al norte de WorldMaxY.");
            Assert.Greater(fogEast.transform.position.x - fogEastSr.size.x * 0.5f, PlazaCompositionBuilder.WorldMaxX,
                "Fog_Bank_East_Solid debe quedar estrictamente al este de WorldMaxX.");

            // 7. Hotel Terral reubicado fuera de Calle San Martín (X 18..26)
            Assert.IsFalse(hotel.transform.position.x >= 18f && hotel.transform.position.x <= 26f,
                "Hotel_Terral_and_Spa no debe invadir Calle San Martín ni su vereda.");

            // 8. Material roto reparado
            Assert.IsFalse(PlazaCompositionBuilder.IsBrokenMaterial(brokenSr.sharedMaterial),
                "El material roto de CropPlot_West_Row2_1 debe repararse a un material válido.");
        }

        // i) PV3: Regresión directa sobre 02_Restaurant.unity:
        //    - Torre Bauer, Municipalidad y Teatro activos con SpriteRenderer habilitado, sprite y sin niebla encima.
        //    - Cobertura de suelo continua en grilla cada 4u dentro de WorldBounds (fuera del restaurante).
        //    - Ningún Renderer con material roto / shader faltante (magenta).
        [Test]
        public void RestaurantScene_PV3_LandmarksVisible_ContinuousGroundCoverage_AndNoMagentaMaterials()
        {
            Scene existing = SceneManager.GetSceneByPath(PlazaCompositionBuilder.ScenePath);
            bool openedAdditively = false;
            Scene scene;
            if (existing.isLoaded)
            {
                scene = existing;
            }
            else if (SceneManager.sceneCount == 0 || (SceneManager.sceneCount == 1 && !SceneManager.GetActiveScene().IsValid()))
            {
                scene = EditorSceneManager.OpenScene(PlazaCompositionBuilder.ScenePath, OpenSceneMode.Single);
            }
            else
            {
                scene = EditorSceneManager.OpenScene(PlazaCompositionBuilder.ScenePath, OpenSceneMode.Additive);
                openedAdditively = true;
            }

            try
            {
                GameObject[] roots = scene.GetRootGameObjects();
                List<Transform> allTransforms = new List<Transform>();
                List<SpriteRenderer> groundRenderers = new List<SpriteRenderer>();
                List<SpriteRenderer> fogRenderers = new List<SpriteRenderer>();
                List<string> brokenRenderers = new List<string>();

                for (int r = 0; r < roots.Length; r++)
                {
                    if (roots[r] == null)
                        continue;

                    allTransforms.AddRange(roots[r].GetComponentsInChildren<Transform>(true));

                    bool isFogRoot = string.Equals(roots[r].name, "00_Outer_Dense_Perimeter_Fog", StringComparison.Ordinal);
                    Renderer[] renderers = roots[r].GetComponentsInChildren<Renderer>(true);
                    for (int i = 0; i < renderers.Length; i++)
                    {
                        Renderer rend = renderers[i];
                        if (rend == null)
                            continue;

                        // Verificar materiales rotos / magenta
                        Material[] mats = rend.sharedMaterials;
                        if (mats == null || mats.Length == 0)
                        {
                            if (rend is SpriteRenderer || rend is TilemapRenderer)
                                brokenRenderers.Add(rend.gameObject.name + " (sin material)");
                        }
                        else
                        {
                            for (int m = 0; m < mats.Length; m++)
                            {
                                if (PlazaCompositionBuilder.IsBrokenMaterial(mats[m]))
                                {
                                    string shaderInfo = mats[m] == null
                                        ? "material=null"
                                        : (mats[m].shader == null ? "shader=null" : "shader=" + mats[m].shader.name);
                                    brokenRenderers.Add(rend.gameObject.name + " (" + shaderInfo + ")");
                                    break;
                                }
                            }
                        }

                        SpriteRenderer sr = rend as SpriteRenderer;
                        if (sr == null || !sr.enabled || !sr.gameObject.activeInHierarchy || sr.sprite == null)
                            continue;

                        if (isFogRoot)
                        {
                            fogRenderers.Add(sr);
                        }
                        else if (sr.sortingOrder < 0)
                        {
                            groundRenderers.Add(sr);
                        }
                    }
                }

                // 1. Ningún renderer con shader faltante (magenta)
                Assert.AreEqual(0, brokenRenderers.Count,
                    "Renderers con material roto o shader faltante (magenta): " +
                    string.Join(", ", brokenRenderers.GetRange(0, Math.Min(10, brokenRenderers.Count))));

                // 2. Torre Bauer, Municipalidad y Teatro activos, con SpriteRenderer habilitado, sprite y sin oclusión de niebla
                string[] requiredLandmarks =
                {
                    "Landmark_Torre_Bauer",
                    "Landmark_Municipalidad_Vicuna",
                    "Landmark_Teatro_Municipal"
                };

                for (int i = 0; i < requiredLandmarks.Length; i++)
                {
                    string landmarkName = requiredLandmarks[i];
                    GameObject landmark = FindByNameInList(allTransforms, landmarkName);
                    Assert.IsNotNull(landmark, "Falta el hito obligatorio en 05_Vicuna.unity: " + landmarkName);
                    Assert.IsTrue(landmark.activeInHierarchy, landmarkName + " debe estar activo en la jerarquía.");

                    SpriteRenderer sr = landmark.GetComponent<SpriteRenderer>();
                    Assert.IsNotNull(sr, landmarkName + " debe tener SpriteRenderer.");
                    Assert.IsTrue(sr.enabled, landmarkName + " debe tener SpriteRenderer habilitado.");
                    Assert.IsNotNull(sr.sprite, landmarkName + " debe tener sprite asignado.");

                    Vector3 pos = landmark.transform.position;
                    for (int f = 0; f < fogRenderers.Count; f++)
                    {
                        SpriteRenderer fog = fogRenderers[f];
                        if (fog.sortingOrder < sr.sortingOrder)
                            continue;

                        Bounds fb = fog.bounds;
                        bool occluded = pos.x >= fb.min.x && pos.x <= fb.max.x &&
                                        pos.y >= fb.min.y && pos.y <= fb.max.y;
                        Assert.IsFalse(occluded,
                            landmarkName + " en " + pos + " está tapado por " + fog.gameObject.name +
                            " (bounds=" + fb + ", sortingOrder=" + fog.sortingOrder + ").");
                    }
                }

                // 3. Hotel Terral fuera de Calle San Martín
                GameObject hotel = FindByNameInList(allTransforms, "Hotel_Terral_and_Spa");
                if (hotel != null)
                {
                    // CALLES2 (2026-12-17): eje de San Martín en X = 23.5 (vereda + calzada ~ X 22..25).
                    // Se comprueban los bordes reales del sprite, no solo el pivote: una fachada
                    // pegada a la línea de vereda (borde = 22) es válida.
                    SpriteRenderer hotelSr = hotel.GetComponent<SpriteRenderer>();
                    float minX = hotelSr != null ? hotelSr.bounds.min.x : hotel.transform.position.x;
                    float maxX = hotelSr != null ? hotelSr.bounds.max.x : hotel.transform.position.x;
                    const float sanMartinWest = 22f, sanMartinEast = 25f, tol = 0.05f;
                    bool invades = maxX > sanMartinWest + tol && minX < sanMartinEast - tol;
                    Assert.IsFalse(invades,
                        "Hotel_Terral_and_Spa en " + hotel.transform.position + " (X " + minX + ".." + maxX +
                        ") invade Calle San Martín (X 22..25).");
                }

                // 4. Grilla de muestreo cada 4u dentro de WorldBounds (fuera del restaurante R18)
                List<string> uncoveredPoints = new List<string>();
                for (float x = PlazaCompositionBuilder.WorldMinX; x <= PlazaCompositionBuilder.WorldMaxX; x += 4f)
                {
                    for (float y = PlazaCompositionBuilder.WorldMinY; y <= PlazaCompositionBuilder.WorldMaxY; y += 4f)
                    {
                        // Excluir huella inviolable del restaurante (R18)
                        if (x >= -8.5f && x <= 8.5f && y >= -11.5f && y <= 5.0f)
                            continue;

                        bool covered = false;
                        for (int g = 0; g < groundRenderers.Count; g++)
                        {
                            Bounds b = groundRenderers[g].bounds;
                            if (x >= b.min.x - 0.05f && x <= b.max.x + 0.05f &&
                                y >= b.min.y - 0.05f && y <= b.max.y + 0.05f)
                            {
                                covered = true;
                                break;
                            }
                        }

                        if (!covered)
                            uncoveredPoints.Add("(" + x.ToString("F1") + "," + y.ToString("F1") + ")");
                    }
                }

                Assert.AreEqual(0, uncoveredPoints.Count,
                    "Puntos dentro de WorldBounds sin SpriteRenderer de suelo debajo (" + uncoveredPoints.Count + "): " +
                    string.Join(", ", uncoveredPoints.GetRange(0, Math.Min(12, uncoveredPoints.Count))));
            }
            finally
            {
                if (openedAdditively && scene.isLoaded)
                    EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static GameObject FindByNameInList(List<Transform> all, string exactName)
        {
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i] != null && string.Equals(all[i].name, exactName, StringComparison.Ordinal))
                    return all[i].gameObject;
            }
            return null;
        }

        private int CountInstantiableRows()
        {
            int count = 0;
            if (rows == null)
                return count;

            for (int i = 0; i < rows.Count; i++)
            {
                PlazaCompositionBuilder.Row row = rows[i];
                if (row == null || string.IsNullOrEmpty(row.nombre_go))
                    continue;
                if (row.nombre_go.StartsWith(PlazaCompositionBuilder.ProtectedPrefix))
                    continue;
                count++;
            }

            return count;
        }

        private static bool IsInsideSueloGroup(Transform child, Transform root)
        {
            Transform current = child;
            while (current != null && current != root)
            {
                if (current.name == "Suelo")
                    return true;
                current = current.parent;
            }

            return false;
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            if (parent == null)
                return null;

            for (int i = 0; i < parent.childCount; i++)
            {
                Transform child = parent.GetChild(i);
                if (child.name == name)
                    return child;

                Transform found = FindDeep(child, name);
                if (found != null)
                    return found;
            }

            return null;
        }
    }
}
#endif
