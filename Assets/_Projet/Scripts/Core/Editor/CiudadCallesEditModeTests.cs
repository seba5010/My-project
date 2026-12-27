#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using VillaDelChef.EditorTools;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode para VIAS_248:
    /// - Calles del centro de 5 casillas (2 pistas de 2 + linea central) y de fuera del centro de 3.
    /// - Ejes de la plaza (Chacabuco -4..0/-2, Gabriela Mistral 53..57/55, San Martin 20..24/22, Arturo Prat 87..91/89).
    /// - Linea amarilla central presente en tramos rectos y ausente en cruces (+2 casillas previas).
    /// - Pasos de cebra en las 4 bocacalles de los cruces del centro y frente al restaurante.
    /// - Cero asfalto y cero cebras dentro de la plaza (X 26..86, Y 2..52).
    /// - Cero colisionadores solidos sobre la calzada; todos los edificios y 45 VIC siguen existiendo.
    /// - Caminata BFS desde la puerta del restaurante hasta las 16 secciones.
    /// - GuiaCiudad: VIC-042 a VIC-044 corto por cruces reales; paraderos y carteles en vereda.
    /// </summary>
    [Category("VDC_VIAS_248")]
    public sealed class CiudadCallesEditModeTests
    {
        private Scene _testScene;

        [SetUp]
        public void SetUp()
        {
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("CiudadCalles248");
            _testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(_testScene);
            GuiaCiudad.ReiniciarParaPruebas();
            GuiaCiudad.AsegurarInicializado();
        }

        [TearDown]
        public void TearDown()
        {
            GuiaCiudad.CancelarGuia();
            GuiaCiudad.ReiniciarParaPruebas();
            if (_testScene.IsValid() && _testScene.isLoaded)
                EditorSceneManager.CloseScene(_testScene, true);
        }

        private GameObject SeedCity()
        {
            GameObject memorial = new GameObject("Memorial_Plaza_Reviewed_Override");
            SceneManager.MoveGameObjectToScene(memorial, _testScene);
            memorial.AddComponent<SpriteRenderer>();

            GameObject torre = new GameObject("Landmark_Torre_Bauer");
            SceneManager.MoveGameObjectToScene(torre, _testScene);
            torre.AddComponent<SpriteRenderer>();

            foreach (string name in PlazaCompositionBuilder.City2026StorefrontPositions.Keys)
            {
                GameObject tienda = new GameObject(name);
                SceneManager.MoveGameObjectToScene(tienda, _testScene);
                tienda.AddComponent<SpriteRenderer>();
            }

            return PlazaCompositionBuilder.BuildVicunaCity2026InScene(_testScene);
        }

        private GameObject FindInScene(string exactName)
        {
            foreach (GameObject root in _testScene.GetRootGameObjects())
            {
                if (root == null) continue;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t != null && t.name == exactName)
                        return t.gameObject;
                }
            }
            return null;
        }

        private static int CountVerticalRoadWidth(Tilemap roads, int centerX, int y)
        {
            int count = 0;
            for (int dx = -4; dx <= 4; dx++)
            {
                if (roads.HasTile(new Vector3Int(centerX + dx, y, 0)))
                    count++;
            }
            return count;
        }

        private static int CountHorizontalRoadWidth(Tilemap roads, int x, int centerY)
        {
            int count = 0;
            for (int dy = -4; dy <= 4; dy++)
            {
                if (roads.HasTile(new Vector3Int(x, centerY + dy, 0)))
                    count++;
            }
            return count;
        }

        [Test]
        public void AnchoDe5YLineaCentral_EnCallesPlaza_Carrera_Condell_OHiggins_YYungay()
        {
            SeedCity();
            Tilemap roads = FindInScene("Tilemap_Roads")?.GetComponent<Tilemap>();
            Assert.IsNotNull(roads, "Debe existir Tilemap_Roads.");

            // 4 calles de la plaza en varios puntos (fuera de cruces): todas de un sentido -> línea blanca
            int[] sanMartinYs = { 10, 27, 40 };
            foreach (int y in sanMartinYs)
            {
                Assert.AreEqual(5, CountVerticalRoadWidth(roads, 22, y), $"San Martin debe medir 5 en Y={y}.");
                Assert.AreEqual("road_asphalt_linea_blanca", roads.GetSprite(new Vector3Int(22, y, 0))?.name,
                    $"San Martin debe tener linea blanca en X=22, Y={y}.");
            }

            int[] pratYs = { 10, 27, 40 };
            foreach (int y in pratYs)
            {
                Assert.AreEqual(5, CountVerticalRoadWidth(roads, 89, y), $"Arturo Prat debe medir 5 en Y={y}.");
                Assert.AreEqual("road_asphalt_linea_blanca", roads.GetSprite(new Vector3Int(89, y, 0))?.name,
                    $"Arturo Prat debe tener linea blanca en X=89, Y={y}.");
            }

            int[] mistralXs = { 35, 56, 75 };
            foreach (int x in mistralXs)
            {
                Assert.AreEqual(5, CountHorizontalRoadWidth(roads, x, 55), $"Gabriela Mistral debe medir 5 en X={x}.");
                Assert.AreEqual("road_asphalt_linea_blanca", roads.GetSprite(new Vector3Int(x, 55, 0))?.name,
                    $"Gabriela Mistral debe tener linea blanca en X={x}, Y=55.");
            }

            int[] chacabucoXs = { 35, 56, 75 };
            foreach (int x in chacabucoXs)
            {
                Assert.AreEqual(5, CountHorizontalRoadWidth(roads, x, -2), $"Chacabuco debe medir 5 en X={x}.");
                Assert.AreEqual("road_asphalt_linea_blanca", roads.GetSprite(new Vector3Int(x, -2, 0))?.name,
                    $"Chacabuco debe tener linea blanca en X={x}, Y=-2.");
            }

            // Carrera (X=129), Condell (X=169) al sur de Yungay (un sentido -> blanca) y al norte de Yungay (doble vía -> amarilla)
            foreach (int y in new[] { 15, 35, 75 })
            {
                Assert.AreEqual(5, CountVerticalRoadWidth(roads, 129, y), $"Carrera debe medir 5 en Y={y}.");
                Assert.AreEqual("road_asphalt_linea_blanca", roads.GetSprite(new Vector3Int(129, y, 0))?.name,
                    $"Carrera debe tener linea blanca en X=129, Y={y}.");

                Assert.AreEqual(5, CountVerticalRoadWidth(roads, 169, y), $"Condell debe medir 5 en Y={y}.");
                Assert.AreEqual("road_asphalt_linea_blanca", roads.GetSprite(new Vector3Int(169, y, 0))?.name,
                    $"Condell debe tener linea blanca en X=169, Y={y}.");
            }
            Assert.AreEqual("road_asphalt_vicuna", roads.GetSprite(new Vector3Int(129, 130, 0))?.name,
                "Carrera al norte de Yungay es doble via y debe tener linea amarilla.");
            Assert.AreEqual("road_asphalt_vicuna", roads.GetSprite(new Vector3Int(169, 130, 0))?.name,
                "Condell al norte de Yungay es doble via y debe tener linea amarilla.");

            // O'Higgins (Y=-43) y Yungay (Y=97): un sentido -> blanca
            foreach (int x in new[] { 40, 105, 145 })
            {
                Assert.AreEqual(5, CountHorizontalRoadWidth(roads, x, -43), $"O'Higgins debe medir 5 en X={x}.");
                Assert.AreEqual("road_asphalt_linea_blanca", roads.GetSprite(new Vector3Int(x, -43, 0))?.name,
                    $"O'Higgins debe tener linea blanca en X={x}, Y=-43.");

                Assert.AreEqual(5, CountHorizontalRoadWidth(roads, x, 97), $"Yungay debe medir 5 en X={x}.");
                Assert.AreEqual("road_asphalt_linea_blanca", roads.GetSprite(new Vector3Int(x, 97, 0))?.name,
                    $"Yungay debe tener linea blanca en X={x}, Y=97.");
            }

            // Doble vía -> amarilla: Sargento Aldea (-92), Alameda (-88), Cap. Pinto (163), Independencia (192)
            Assert.AreEqual("road_asphalt_vicuna", roads.GetSprite(new Vector3Int(-92, 25, 0))?.name,
                "Sargento Aldea es doble via y debe tener linea amarilla.");
            Assert.AreEqual("road_asphalt_vicuna", roads.GetSprite(new Vector3Int(40, -88, 0))?.name,
                "Alameda Las Delicias es doble via y debe tener linea amarilla.");
            Assert.AreEqual("road_asphalt_vicuna", roads.GetSprite(new Vector3Int(40, 163, 0))?.name,
                "Cap. Ignacio Carrera Pinto es doble via y debe tener linea amarilla.");
            Assert.AreEqual("road_asphalt_vicuna", roads.GetSprite(new Vector3Int(40, 192, 0))?.name,
                "Independencia es doble via y debe tener linea amarilla.");

            // Sin linea amarilla ni blanca dentro de cruces ni en las 2 casillas previas
            for (int x = 18; x <= 26; x++)
            {
                for (int y = -6; y <= 2; y++)
                {
                    if (!roads.HasTile(new Vector3Int(x, y, 0))) continue;
                    string spName = roads.GetSprite(new Vector3Int(x, y, 0))?.name;
                    Assert.AreNotEqual("road_asphalt_vicuna", spName,
                        $"No debe haber linea amarilla dentro o a <= 2 casillas del cruce San Martin/Chacabuco en ({x},{y}).");
                    Assert.AreNotEqual("road_asphalt_linea_blanca", spName,
                        $"No debe haber linea blanca dentro o a <= 2 casillas del cruce San Martin/Chacabuco en ({x},{y}).");
                }
            }

            for (int x = 85; x <= 93; x++)
            {
                for (int y = 51; y <= 59; y++)
                {
                    if (!roads.HasTile(new Vector3Int(x, y, 0))) continue;
                    string spName = roads.GetSprite(new Vector3Int(x, y, 0))?.name;
                    Assert.AreNotEqual("road_asphalt_vicuna", spName,
                        $"No debe haber linea amarilla dentro o a <= 2 casillas del cruce Prat/Mistral en ({x},{y}).");
                    Assert.AreNotEqual("road_asphalt_linea_blanca", spName,
                        $"No debe haber linea blanca dentro o a <= 2 casillas del cruce Prat/Mistral en ({x},{y}).");
                }
            }
        }

        [Test]
        public void FlechasCalzada_EnUnSentidoConGiroCorrectoYEnCalzada()
        {
            GameObject city = SeedCity();
            Tilemap roads = FindInScene("Tilemap_Roads")?.GetComponent<Tilemap>();
            Assert.IsNotNull(roads);

            Transform arrowsRoot = city.transform.Find("City2026_FlechasCalzada");
            Assert.IsNotNull(arrowsRoot, "Debe existir City2026_FlechasCalzada.");
            Assert.Greater(arrowsRoot.childCount, 0, "Debe haber flechas en las cuadras de un sentido.");

            var crosswalks = new List<Vector2>();
            foreach (SpriteRenderer sr in city.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr != null && sr.name.StartsWith("PasoCebra_", StringComparison.Ordinal))
                    crosswalks.Add(sr.transform.position);
            }

            for (int i = 0; i < arrowsRoot.childCount; i++)
            {
                Transform t = arrowsRoot.GetChild(i);
                SpriteRenderer sr = t.GetComponent<SpriteRenderer>();
                Assert.IsNotNull(sr, $"Flecha '{t.name}' debe tener SpriteRenderer.");
                Assert.IsNull(t.GetComponent<Collider2D>(), $"Flecha '{t.name}' no debe tener Collider2D.");
                Assert.AreEqual(-34, sr.sortingOrder, $"Flecha '{t.name}' debe ir justo encima de la calzada (-35).");

                Vector3Int cell = new Vector3Int(Mathf.FloorToInt(t.position.x), Mathf.FloorToInt(t.position.y), 0);
                Assert.IsTrue(roads.HasTile(cell), $"Flecha '{t.name}' fuera de calzada en {t.position}.");

                for (int c = 0; c < crosswalks.Count; c++)
                {
                    Assert.IsFalse(
                        Mathf.Abs(t.position.x - crosswalks[c].x) < 2.0f &&
                        Mathf.Abs(t.position.y - crosswalks[c].y) < 2.0f,
                        $"Flecha '{t.name}' pisa paso de cebra en {t.position}.");
                }

                float ang = Mathf.Repeat(t.localEulerAngles.z, 360f);
                Vector2 dir = new Vector2(-Mathf.Sin(ang * Mathf.Deg2Rad), Mathf.Cos(ang * Mathf.Deg2Rad));
                Assert.IsFalse(RedVialCiudad.EsContramano(t.position, dir),
                    $"Flecha '{t.name}' apunta a contramano (rotZ={ang}) en {t.position}.");
            }
        }

        [Test]
        public void CebrasCompletasEnCrucesPlaza_Y_CeroAsfaltoOCebraEnPlaza()
        {
            GameObject city = SeedCity();
            Tilemap roads = FindInScene("Tilemap_Roads")?.GetComponent<Tilemap>();
            Assert.IsNotNull(roads);

            var crosswalks = new List<SpriteRenderer>();
            foreach (SpriteRenderer sr in city.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr != null && sr.enabled && sr.name.StartsWith("PasoCebra_", StringComparison.Ordinal))
                    crosswalks.Add(sr);
            }

            bool HasCrosswalkNear(Vector2 target, float expectedSpanY, float expectedSpanX)
            {
                foreach (SpriteRenderer sr in crosswalks)
                {
                    if (Vector2.Distance(sr.transform.position, target) <= 0.75f &&
                        sr.bounds.size.x >= expectedSpanX - 0.5f &&
                        sr.bounds.size.y >= expectedSpanY - 0.5f)
                    {
                        return true;
                    }
                }
                return false;
            }

            // 4 bocacalles de San Martin (20..24) x Chacabuco (-4..0)
            Assert.IsTrue(HasCrosswalkNear(new Vector2(19.5f, -1.5f), 4.8f, 0.8f), "Falta cebra Oeste en San Martin x Chacabuco.");
            Assert.IsTrue(HasCrosswalkNear(new Vector2(25.5f, -1.5f), 4.8f, 0.8f), "Falta cebra Este en San Martin x Chacabuco.");
            Assert.IsTrue(HasCrosswalkNear(new Vector2(22.5f, -4.5f), 0.8f, 4.8f), "Falta cebra Sur en San Martin x Chacabuco.");
            Assert.IsTrue(HasCrosswalkNear(new Vector2(22.5f, 1.5f), 0.8f, 4.8f), "Falta cebra Norte en San Martin x Chacabuco.");

            // 4 bocacalles de Arturo Prat (87..91) x Gabriela Mistral (53..57)
            Assert.IsTrue(HasCrosswalkNear(new Vector2(86.5f, 55.5f), 4.8f, 0.8f), "Falta cebra Oeste en Prat x Gabriela Mistral.");
            Assert.IsTrue(HasCrosswalkNear(new Vector2(92.5f, 55.5f), 4.8f, 0.8f), "Falta cebra Este en Prat x Gabriela Mistral.");
            Assert.IsTrue(HasCrosswalkNear(new Vector2(89.5f, 52.5f), 0.8f, 4.8f), "Falta cebra Sur en Prat x Gabriela Mistral.");
            Assert.IsTrue(HasCrosswalkNear(new Vector2(89.5f, 58.5f), 0.8f, 4.8f), "Falta cebra Norte en Prat x Gabriela Mistral.");

            // Paso de cebra frente al restaurante adaptado a 5 casillas
            Assert.IsTrue(HasCrosswalkNear(new Vector2(56f, -1.5f), 4.8f, 0.8f), "Falta PasoCebra_Restaurante_Plaza de ancho 5.");

            // Cero asfalto y cero cebras dentro de la plaza (X 26..86, Y 2..52)
            for (int x = (int)PlazaCompositionBuilder.PlazaV3MinX; x <= (int)PlazaCompositionBuilder.PlazaV3MaxX; x++)
            {
                for (int y = (int)PlazaCompositionBuilder.PlazaV3MinY; y <= (int)PlazaCompositionBuilder.PlazaV3MaxY; y++)
                {
                    Assert.IsNull(roads.GetTile(new Vector3Int(x, y, 0)), $"Hay asfalto dentro de la plaza en ({x},{y}).");
                }
            }

            Rect plazaRect = new Rect(
                PlazaCompositionBuilder.PlazaV3MinX,
                PlazaCompositionBuilder.PlazaV3MinY,
                PlazaCompositionBuilder.PlazaV3MaxX - PlazaCompositionBuilder.PlazaV3MinX + 1f,
                PlazaCompositionBuilder.PlazaV3MaxY - PlazaCompositionBuilder.PlazaV3MinY + 1f);
            foreach (SpriteRenderer sr in crosswalks)
            {
                Assert.IsFalse(plazaRect.Contains(sr.transform.position),
                    $"Cebra '{sr.name}' quedo dentro de la plaza en {sr.transform.position}.");
            }
        }

        [Test]
        public void NingunColisionadorSolidoSobreCalzada_Y_EdificiosYPuntosVicExisten()
        {
            GameObject city = SeedCity();
            Tilemap roads = FindInScene("Tilemap_Roads")?.GetComponent<Tilemap>();
            Assert.IsNotNull(roads);

            foreach (GameObject root in _testScene.GetRootGameObjects())
            {
                if (root == null) continue;
                foreach (BoxCollider2D box in root.GetComponentsInChildren<BoxCollider2D>(true))
                {
                    if (box == null || !box.enabled || box.isTrigger) continue;
                    if (box.name.StartsWith("WorldBounds_", StringComparison.Ordinal)) continue;

                    Vector2 center = (Vector2)box.transform.position + Vector2.Scale(box.offset, box.transform.lossyScale);
                    Vector2 half = Vector2.Scale(box.size, box.transform.lossyScale) * 0.5f;
                    int minX = Mathf.FloorToInt(center.x - half.x + 0.05f);
                    int maxX = Mathf.FloorToInt(center.x + half.x - 0.05f);
                    int minY = Mathf.FloorToInt(center.y - half.y + 0.05f);
                    int maxY = Mathf.FloorToInt(center.y + half.y - 0.05f);
                    for (int x = minX; x <= maxX; x++)
                    {
                        for (int y = minY; y <= maxY; y++)
                        {
                            Assert.IsFalse(roads.HasTile(new Vector3Int(x, y, 0)),
                                $"Colisionador solido '{box.name}' pisa calzada en ({x},{y}).");
                        }
                    }
                }
            }

            foreach (string storeName in PlazaCompositionBuilder.City2026StorefrontPositions.Keys)
            {
                Assert.IsNotNull(FindInScene(storeName), $"Falta tienda con nombre {storeName}.");
            }
            Assert.IsNotNull(FindInScene("RestaurantFacade"));
            Assert.IsNotNull(FindInScene("Landmark_Torre_Bauer"));

            int vicCount = 0;
            foreach (GuiaCiudad.DestinoCiudad d in GuiaCiudad.Destinos)
            {
                if (d != null && d.Id.StartsWith("VIC-", StringComparison.OrdinalIgnoreCase))
                    vicCount++;
            }
            Assert.AreEqual(45, vicCount, "Deben existir los 45 puntos VIC en GuiaCiudad.");
        }

        [Test]
        public void CaminarDesdePuertaRestaurante_AlcanzaLas16Secciones()
        {
            SeedCity();
            var solids = new List<BoxCollider2D>();
            foreach (GameObject root in _testScene.GetRootGameObjects())
            {
                if (root == null) continue;
                foreach (BoxCollider2D box in root.GetComponentsInChildren<BoxCollider2D>(true))
                {
                    if (box != null && box.enabled && !box.isTrigger)
                        solids.Add(box);
                }
            }

            var blocked = new HashSet<Vector2Int>();
            foreach (var col in solids)
            {
                Vector2 center = (Vector2)col.transform.position + Vector2.Scale(col.offset, col.transform.lossyScale);
                Vector2 half = Vector2.Scale(col.size, col.transform.lossyScale) * 0.5f;
                for (int x = Mathf.FloorToInt(center.x - half.x - 0.35f) + 1; x < center.x + half.x + 0.35f; x++)
                    for (int y = Mathf.FloorToInt(center.y - half.y - 0.35f) + 1; y < center.y + half.y + 0.35f; y++)
                        blocked.Add(new Vector2Int(x, y));
            }

            RectInt lim = CiudadSecciones.LimitesCentro;
            int minX = Mathf.CeilToInt(lim.xMin / 2f) * 2;
            int maxX = Mathf.FloorToInt(lim.xMax / 2f) * 2;
            int minY = Mathf.CeilToInt(lim.yMin / 2f) * 2;
            int maxY = Mathf.FloorToInt(lim.yMax / 2f) * 2;

            var visited = new HashSet<Vector2Int>();
            var q = new Queue<Vector2Int>();
            var start = new Vector2Int(56, -5);
            visited.Add(start);
            q.Enqueue(start);
            Vector2Int[] dirs = { new Vector2Int(0, 2), new Vector2Int(0, -2), new Vector2Int(-2, 0), new Vector2Int(2, 0) };

            while (q.Count > 0)
            {
                Vector2Int cur = q.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    Vector2Int next = cur + dirs[d];
                    if (next.x < minX || next.x > maxX || next.y < minY || next.y > maxY) continue;
                    if (visited.Contains(next) || blocked.Contains(next)) continue;
                    visited.Add(next);
                    q.Enqueue(next);
                }
            }

            var reachedSections = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Vector2Int cell in visited)
            {
                var sec = CiudadSecciones.SeccionEn(new Vector2(cell.x, cell.y));
                if (sec != null)
                    reachedSections.Add(sec.Id);
            }

            foreach (CiudadSecciones.SeccionInfo sec in CiudadSecciones.Todas)
            {
                Assert.IsTrue(reachedSections.Contains(sec.Id),
                    $"No se puede caminar desde la puerta del restaurante hasta la seccion {sec.Id} ({sec.NombreVisible}).");
            }
        }

        [Test]
        public void GuiaCiudad_CrucesRealesVic042AVic044_Y_ParaderosYCartelesEnVereda()
        {
            GuiaCiudad.DestinoCiudad d42 = GuiaCiudad.BuscarDestino("VIC-042");
            GuiaCiudad.DestinoCiudad d44 = GuiaCiudad.BuscarDestino("VIC-044");
            Assert.IsNotNull(d42, "Falta VIC-042.");
            Assert.IsNotNull(d44, "Falta VIC-044.");

            List<Vector2> ruta = GuiaCiudad.CalcularRuta(d42.PuertaMundo, d44.PuertaMundo);
            float largo = GuiaCiudad.CalcularDistanciaRuta(ruta);
            Assert.Less(largo, 75f,
                $"La ruta VIC-042 -> VIC-044 debe usar los cruces reales y no dar vuelta larga (largo={largo:F1}).");

            SeedCity();
            Tilemap walks = FindInScene("Tilemap_Sidewalks")?.GetComponent<Tilemap>();
            Tilemap roads = FindInScene("Tilemap_Roads")?.GetComponent<Tilemap>();
            Assert.IsNotNull(walks);
            Assert.IsNotNull(roads);

            foreach (GameObject root in _testScene.GetRootGameObjects())
            {
                if (root == null) continue;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t == null || !t.gameObject.activeInHierarchy) continue;
                    if (!t.name.StartsWith("Paradero_", StringComparison.OrdinalIgnoreCase) &&
                        !t.name.StartsWith("Cartel_Calle_", StringComparison.OrdinalIgnoreCase))
                        continue;

                    Vector3Int cell = new Vector3Int(Mathf.FloorToInt(t.position.x), Mathf.FloorToInt(t.position.y), 0);
                    Assert.IsFalse(roads.HasTile(cell), $"{t.name} quedo sobre la calzada en {cell}.");
                    Assert.IsTrue(walks.HasTile(cell), $"{t.name} debe quedar sobre la vereda (no dentro de manzana) en {cell}.");
                }
            }
        }
    }
}
#endif
