#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using VillaDelChef.EditorTools;
using VillaDelChef.Environment;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode CIUDAD_FACHADAS_243:
    /// - Cada una de las 20 fachadas aprobadas existe una sola vez con su sprite nuevo,
    ///   sus variantes horarias y su collider solido.
    /// - Orden real de poniente a oriente en Gabriela Mistral (B1 y B3), costado poniente de
    ///   San Martin (B2) y Arturo Prat (B4).
    /// - Ninguna fachada pisa calle, vereda, plaza ni otra fachada; puertas alcanzables caminando.
    /// - Se usan las 8 casas actuales nuevas y no queda ninguna colonial vieja en escena.
    /// - Ningun nombre real antiguo de los 13 locales queda en city_map.json ni vicuna_trama.json.
    /// </summary>
    [Category("VDC_FACHADAS_243")]
    public sealed class CiudadFachadas243EditModeTests
    {
        private Scene _testScene;

        private static readonly (string poiId, string expectedSprite)[] TwentyApprovedFacades =
        {
            ("VIC-002", "facade_municipalidad_vicuna_v2"),
            ("VIC-003", "facade_iglesia_vicuna_v2"),
            ("VIC-004", "facade_museo_arte_sacro_vicuna_v2"),
            ("VIC-005", "facade_pueblo_artesanos_vicuna_v2"),
            ("VIC-006", "facade_casa_cultura_vicuna_v2"),
            ("VIC-007", "facade_teatro_municipal_vicuna_v2"),
            ("VIC-009", "facade_museo_entomologico_vicuna"),
            ("VIC-010", "facade_heladeria_vicuna"),
            ("VIC-011", "facade_restaurante_esquina_vicuna"),
            ("VIC-012", "facade_cafe_vicuna"),
            ("VIC-013", "facade_club_social_vicuna"),
            ("VIC-014", "facade_panaderia_vicuna"),
            ("VIC-015", "facade_fuente_soda_vicuna"),
            ("VIC-016", "facade_restaurante_chancha_vicuna"),
            ("VIC-017", "facade_cafeteria_tacita_vicuna"),
            ("VIC-018", "facade_farmacia_alivio_vicuna"),
            ("VIC-019", "facade_farmacia_vicuna"),
            ("VIC-020", "facade_supermercado_vicuna"),
            ("VIC-022", "facade_zapateria_vicuna"),
            ("VIC-023", "facade_bodega_vicuna"),
            ("VIC-024", "facade_hotel_viento_vicuna"),
            ("VIC-025", "facade_hotel_siesta_vicuna"),
            ("VIC-026", "facade_hotel_damasco_vicuna"),
            ("VIC-027", "facade_hostal_cachurero_vicuna"),
            ("VIC-028", "facade_restoran_cuchara_vicuna"),
            ("VIC-029", "facade_hostal_sabana_vicuna"),
            ("VIC-030", "facade_correo_vicuna"),
            ("VIC-035", "facade_optica_vicuna"),
            ("VIC-036", "facade_restaurante_reloj_vicuna"),
            ("VIC-031", "facade_bomberos_vicuna"),
            ("VIC-033", "facade_registro_civil_vicuna"),
            ("VIC-037", "facade_hostal_cieloraso_vicuna"),
            ("VIC-038", "facade_bar_guatero_vicuna"),
            ("VIC-039", "facade_hostal_nana_vicuna"),
            ("VIC-040", "facade_liceo_vicuna"),
            ("VIC-041", "facade_colegio_aplicados_vicuna"),
            ("VIC-042", "facade_colegio_recreo_vicuna"),
            ("VIC-043", "facade_tienda_cachivache_vicuna"),
            ("VIC-044", "facade_escuela_trabalenguas_vicuna"),
            ("VIC-045", "facade_carniceria_huachalomo_vicuna")
        };

        private static readonly string[] EightNewGenericHouses =
        {
            "casa_hoy_verde",
            "casa_hoy_porton",
            "casa_hoy_balcon",
            "casa_hoy_ocre",
            "edificio_hoy_locales",
            "casa_hoy_celeste",
            "casa_hoy_terracota",
            "casa_hoy_blanca"
        };

        private static readonly string[] LegacyColonialHouseSprites =
        {
            "facade_casona_colonial_vicuna",
            "facade_casona_colonial_blanca",
            "relleno_fachada_colonial_balcon",
            "relleno_fachada_colonial_porton",
            "relleno_fachada_colonial_reja",
            "relleno_fachada_colonial_zaguan"
        };

        [SetUp]
        public void SetUp()
        {
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("CiudadFachadas243");
            _testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(_testScene);
        }

        [TearDown]
        public void TearDown()
        {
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

        private List<SpriteRenderer> FindAllBySpriteName(string spriteName)
        {
            var result = new List<SpriteRenderer>();
            foreach (GameObject root in _testScene.GetRootGameObjects())
            {
                if (root == null) continue;
                foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr != null && sr.enabled && sr.sprite != null &&
                        string.Equals(sr.sprite.name, spriteName, StringComparison.OrdinalIgnoreCase))
                    {
                        result.Add(sr);
                    }
                }
            }
            return result;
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

        [Test]
        public void VeinteFachadas_ExistenUnaSolaVez_ConSpriteNuevo_Variantes_Y_Collider()
        {
            SeedCity();

            foreach (var (poiId, spriteName) in TwentyApprovedFacades)
            {
                List<SpriteRenderer> matches = FindAllBySpriteName(spriteName);
                Assert.AreEqual(1, matches.Count,
                    $"{poiId} ({spriteName}) debe existir exactamente una vez en la ciudad.");

                GameObject go = matches[0].gameObject;
                Assert.AreEqual(5, matches[0].sortingOrder, $"{poiId} debe tener sortingOrder = 5.");

                // Variantes horarias cableadas (WindowLightController o NightVariantController)
                var wlc = go.GetComponent<WindowLightController>();
                var nvc = go.GetComponent<NightVariantController>();
                Assert.IsTrue(wlc != null || nvc != null,
                    $"{poiId} ({go.name}) debe tener WindowLightController o NightVariantController.");
                if (wlc != null)
                {
                    Assert.IsNotNull(wlc.dayFacade, $"{poiId}: falta dayFacade.");
                    Assert.IsNotNull(wlc.dawnFacade, $"{poiId}: falta dawnFacade.");
                    Assert.IsNotNull(wlc.sunsetFacade, $"{poiId}: falta sunsetFacade.");
                    Assert.IsNotNull(wlc.nightLitFacade, $"{poiId}: falta nightLitFacade.");
                    Assert.IsNotNull(wlc.nightUnlitFacade, $"{poiId}: falta nightUnlitFacade.");
                }
                else
                {
                    Assert.IsNotNull(nvc.daySprite, $"{poiId}: falta daySprite.");
                    Assert.IsNotNull(nvc.dawnSprite, $"{poiId}: falta dawnSprite.");
                    Assert.IsNotNull(nvc.sunsetSprite, $"{poiId}: falta sunsetSprite.");
                    Assert.IsNotNull(nvc.nightSprite, $"{poiId}: falta nightSprite.");
                }

                // Collider solido
                BoxCollider2D[] boxes = go.GetComponents<BoxCollider2D>();
                Assert.GreaterOrEqual(boxes.Length, 1, $"{poiId} debe tener BoxCollider2D.");
                foreach (BoxCollider2D b in boxes)
                {
                    Assert.IsTrue(b.enabled && !b.isTrigger, $"{poiId} debe tener collider solido.");
                }

                // Sin marcadores TODO_ARTE encima
                foreach (Transform child in go.GetComponentsInChildren<Transform>(true))
                {
                    Assert.IsFalse(child.name.StartsWith("TODO_ARTE_", StringComparison.OrdinalIgnoreCase),
                        $"{poiId} no debe conservar marcador {child.name}.");
                }
            }
        }

        [Test]
        public void OrdenReal_B1_B2_B3_B4_Y_EsquinaPrat()
        {
            SeedCity();

            float XOf(string spriteName)
            {
                var list = FindAllBySpriteName(spriteName);
                Assert.AreEqual(1, list.Count, $"Falta {spriteName}.");
                return list[0].transform.position.x;
            }
            float YOf(string spriteName)
            {
                var list = FindAllBySpriteName(spriteName);
                Assert.AreEqual(1, list.Count, $"Falta {spriteName}.");
                return list[0].transform.position.y;
            }

            // B1: Vereda norte de Gabriela Mistral frente a la plaza, poniente -> oriente
            float xIglesia = XOf("facade_iglesia_vicuna_v2");
            float xMuseo = XOf("facade_museo_arte_sacro_vicuna_v2");
            float xPueblo = XOf("facade_pueblo_artesanos_vicuna_v2");
            float xCafe = XOf("facade_cafe_vicuna");
            float xHeladeria = XOf("facade_heladeria_vicuna");
            GameObject esquina = FindInScene("POI_esquina_mistral_prat");
            Assert.IsNotNull(esquina, "Debe existir la casa de dos pisos edificio_hoy_locales en esquina Mistral/Prat.");

            Assert.GreaterOrEqual(xIglesia, 26f);
            Assert.Less(xIglesia, xMuseo);
            Assert.Less(xMuseo, xPueblo);
            Assert.Less(xPueblo, xCafe);
            Assert.Less(xCafe, xHeladeria);
            Assert.Less(xHeladeria, esquina.transform.position.x);
            Assert.LessOrEqual(esquina.transform.position.x, 87f);

            // B2: San Martin poniente: Municipalidad al norte cerca de Torre Bauer, Teatro mas al sur
            float yMuni = YOf("facade_municipalidad_vicuna_v2");
            float yTeatro = YOf("facade_teatro_municipal_vicuna_v2");
            Assert.Greater(yMuni, yTeatro, "Municipalidad debe quedar mas al norte que Teatro Municipal.");
            Assert.Less(XOf("facade_municipalidad_vicuna_v2"), 22f);
            Assert.Less(XOf("facade_teatro_municipal_vicuna_v2"), 22f);

            // B3: Gabriela Mistral al oriente de Prat
            float xRestEsq = XOf("facade_restaurante_esquina_vicuna");
            float xClub = XOf("facade_club_social_vicuna");
            float xPanad = XOf("facade_panaderia_vicuna");
            float xFuente = XOf("facade_fuente_soda_vicuna");
            float xChancha = XOf("facade_restaurante_chancha_vicuna");
            float xTacita = XOf("facade_cafeteria_tacita_vicuna");
            float xAlivio = XOf("facade_farmacia_alivio_vicuna");
            float yAlivio = YOf("facade_farmacia_alivio_vicuna");

            Assert.Greater(xRestEsq, 90f);
            Assert.Less(xRestEsq, xClub);
            Assert.Less(xClub, xPanad);
            Assert.Less(xPanad, 128f);

            Assert.Greater(xFuente, 130f);
            Assert.Less(xFuente, xChancha);
            Assert.Less(xChancha, xTacita);
            Assert.Less(xTacita, 168f);

            Assert.Greater(xAlivio, 130f);
            Assert.Less(xAlivio, 168f);
            Assert.Less(yAlivio, 54f, "Farmacia Don Alivio debe ir en la vereda sur de Gabriela Mistral.");

            // B4: Zapateria en Prat entre Chacabuco y O'Higgins; Bodega en Prat con Yungay
            float xZap = XOf("facade_zapateria_vicuna");
            float yZap = YOf("facade_zapateria_vicuna");
            Assert.That(xZap, Is.InRange(76f, 102f));
            Assert.Less(yZap, -1f);
            Assert.Greater(yZap, -43f);

            float xBod = XOf("facade_bodega_vicuna");
            float yBod = YOf("facade_bodega_vicuna");
            Assert.That(xBod, Is.InRange(74f, 102f));
            Assert.That(yBod, Is.InRange(90f, 110f));
        }

        [Test]
        public void Fachadas_NoPisanCalleVeredaPlazaNiOtraFachada_Y_PuertasAlcanzables()
        {
            SeedCity();
            Tilemap roads = FindInScene("Tilemap_Roads").GetComponent<Tilemap>();
            Tilemap walks = FindInScene("Tilemap_Sidewalks").GetComponent<Tilemap>();
            var plazaRect = new RectInt(26, 2, 61, 51);

            var occupied = new HashSet<Vector3Int>();
            var allBoxes = new List<BoxCollider2D>();
            foreach (GameObject root in _testScene.GetRootGameObjects())
            {
                if (root == null) continue;
                foreach (BoxCollider2D b in root.GetComponentsInChildren<BoxCollider2D>(true))
                {
                    if (b != null && b.enabled && !b.isTrigger)
                        allBoxes.Add(b);
                }
            }

            foreach (var (poiId, spriteName) in TwentyApprovedFacades)
            {
                GameObject go = FindAllBySpriteName(spriteName)[0].gameObject;
                foreach (BoxCollider2D box in go.GetComponents<BoxCollider2D>())
                {
                    if (!box.enabled || box.isTrigger) continue;
                    Vector2 center = (Vector2)box.transform.position + box.offset;
                    Vector2 min = center - box.size * 0.5f;
                    int w = Mathf.CeilToInt(box.size.x);
                    int h = Mathf.CeilToInt(box.size.y);
                    int minX = Mathf.FloorToInt(min.x);
                    int minY = Mathf.FloorToInt(min.y);

                    for (int x = 0; x < w; x++)
                    {
                        for (int y = 0; y < h; y++)
                        {
                            var cell = new Vector3Int(minX + x, minY + y, 0);
                            Assert.IsFalse(roads.HasTile(cell), $"{poiId} pisa calzada en {cell}.");
                            Assert.IsFalse(walks.HasTile(cell), $"{poiId} pisa vereda en {cell}.");
                            Assert.IsFalse(plazaRect.Contains((Vector2Int)cell), $"{poiId} pisa plaza en {cell}.");
                            Assert.IsTrue(occupied.Add(cell), $"{poiId} se solapa con otra fachada en {cell}.");
                        }
                    }
                }
            }

            // BFS caminable desde la puerta del restaurante (56, -5) hasta el frente de cada una de las 20 fachadas
            var blocked = new HashSet<Vector2Int>();
            foreach (var col in allBoxes)
            {
                Vector2 center = (Vector2)col.transform.position + Vector2.Scale(col.offset, col.transform.lossyScale);
                Vector2 half = Vector2.Scale(col.size, col.transform.lossyScale) * 0.5f;
                for (int x = Mathf.FloorToInt(center.x - half.x - 0.30f) + 1; x < center.x + half.x + 0.30f; x++)
                    for (int y = Mathf.FloorToInt(center.y - half.y - 0.30f) + 1; y < center.y + half.y + 0.30f; y++)
                        blocked.Add(new Vector2Int(x, y));
            }

            var visited = new HashSet<Vector2Int>();
            var q = new Queue<Vector2Int>();
            var start = new Vector2Int(56, -5);
            visited.Add(start);
            q.Enqueue(start);
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (q.Count > 0)
            {
                Vector2Int cur = q.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    Vector2Int next = cur + dirs[d];
                    if (next.x < -100 || next.x > 250 || next.y < -92 || next.y > 196) continue;
                    if (visited.Contains(next) || blocked.Contains(next)) continue;
                    visited.Add(next);
                    q.Enqueue(next);
                }
            }

            foreach (var (poiId, spriteName) in TwentyApprovedFacades)
            {
                GameObject go = FindAllBySpriteName(spriteName)[0].gameObject;
                BoxCollider2D box = go.GetComponent<BoxCollider2D>();
                Vector2 center = (Vector2)box.transform.position + box.offset;
                int cx = Mathf.RoundToInt(center.x);
                int cy = Mathf.RoundToInt(center.y);
                int rx = Mathf.CeilToInt(box.size.x * 0.5f) + 2;
                int ry = Mathf.CeilToInt(box.size.y * 0.5f) + 2;

                bool reachable = false;
                for (int dx = -rx; dx <= rx && !reachable; dx++)
                    for (int dy = -ry; dy <= ry && !reachable; dy++)
                        if (visited.Contains(new Vector2Int(cx + dx, cy + dy)))
                            reachable = true;

                Assert.IsTrue(reachable, $"La puerta de {poiId} ({spriteName}) no es alcanzable caminando.");
            }
        }

        [Test]
        public void CasasRelleno_UsanLas8Nuevas_Y_NingunaColonialViejaEnEscena()
        {
            SeedCity();
            Tilemap manzanas = FindInScene("Tilemap_Manzanas").GetComponent<Tilemap>();
            Assert.IsNotNull(manzanas);

            var usedSprites = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Vector3Int cell in manzanas.cellBounds.allPositionsWithin)
            {
                Sprite sp = manzanas.GetSprite(cell);
                if (sp != null)
                    usedSprites.Add(sp.name);
            }
            foreach (GameObject root in _testScene.GetRootGameObjects())
            {
                if (root == null) continue;
                foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (sr != null && sr.enabled && sr.sprite != null)
                        usedSprites.Add(sr.sprite.name);
                }
            }

            foreach (string house in EightNewGenericHouses)
            {
                Assert.IsTrue(usedSprites.Contains(house),
                    $"La casa nueva de relleno '{house}' no se uso en la ciudad.");
            }

            foreach (string legacy in LegacyColonialHouseSprites)
            {
                Assert.IsFalse(usedSprites.Contains(legacy),
                    $"No debe quedar ninguna casa colonial vieja '{legacy}' en la escena.");
            }
        }

        [Test]
        public void NombresAprobados_SinNombresRealesAntiguosEnDatos_Y_FamiliaConservada()
        {
            string[] oldNames =
            {
                "La Bilbaína",
                "Restaurante Halley",
                "Café Zamora",
                "Club Social de Elqui",
                "Hornos del Valle",
                "Fuente de Soda El Cobre",
                "Tupananchis",
                "Cafetería Antuan",
                "Dr. Simi",
                "Cruz Verde",
                "Unimarc",
                "Bata ",
                "SuperBodega aCuenta"
            };

            TextAsset cityMap = Resources.Load<TextAsset>("Urban/Vicuna2026/city_map");
            Assert.IsNotNull(cityMap);
            string tramaText = System.IO.File.ReadAllText(PlazaCompositionBuilder.VicunaTramaJsonPath);

            foreach (string oldName in oldNames)
            {
                Assert.IsFalse(cityMap.text.Contains(oldName, StringComparison.OrdinalIgnoreCase),
                    $"city_map.json aun contiene nombre antiguo: {oldName}");
                Assert.IsFalse(tramaText.Contains(oldName, StringComparison.OrdinalIgnoreCase),
                    $"vicuna_trama.json aun contiene nombre antiguo: {oldName}");
            }

            string[] expectedApproved =
            {
                "Heladería Doña Escarcha Gabriela Mistral 383",
                "Restaurante La Olla Pelá Gabriela Mistral 404",
                "Café La Once Gabriela Mistral, frente a la plaza",
                "Club Social Los Compadres Gabriela Mistral",
                "Panadería La Marraqueta Porfiada Gabriela Mistral",
                "Fuente de Soda El Chuchoca Gabriela Mistral 507",
                "Restaurante La Chancha Dorada Gabriela Mistral 529",
                "Cafetería Tacita de Greda Gabriela Mistral",
                "Farmacia Don Alivio Gabriela Mistral 514",
                "Farmacia La Cataplasma Chacabuco 302",
                "Supermercado El Carrito Cojo Chacabuco 302",
                "Zapatería El Callo Arturo Prat, junto a Chacabuco",
                "Bodega La Yapa Arturo Prat / Yungay",
                "Hostal Aspahay"
            };

            foreach (string approved in expectedApproved)
            {
                Assert.IsTrue(cityMap.text.Contains(approved, StringComparison.Ordinal),
                    $"Falta nombre aprobado en city_map.json: {approved}");
                if (approved == "Hostal Aspahay") continue; // no figura en el plano de calles, solo en el mapa
                Assert.IsTrue(tramaText.Contains(approved, StringComparison.Ordinal),
                    $"Falta nombre aprobado en vicuna_trama.json: {approved}");
            }
        }

        [Test]
        public void ManzanasUsanTechosActuales()
        {
            GameObject city = SeedCity();
            Tilemap patios = FindInScene("Tilemap_Patios").GetComponent<Tilemap>();
            Assert.IsNotNull(patios, "Debe existir Tilemap_Patios.");

            // Verificar que existen las capas horarias del Tilemap de patios/techos
            foreach (string suffix in new[] { "_dawn", "_sunset", "_night_lit", "_night_unlit" })
            {
                GameObject layerGo = FindInScene("Tilemap_Patios" + suffix);
                Assert.IsNotNull(layerGo, $"Debe existir la capa horaria Tilemap_Patios{suffix}.");
                Assert.IsNotNull(layerGo.GetComponent<Tilemap>(), $"Tilemap_Patios{suffix} debe tener Tilemap.");
            }

            int zinc = 0;
            int rojoClaro = 0;
            int losa = 0;
            int arcilla = 0;
            int ocre = 0;

            foreach (BoxCollider2D box in city.GetComponentsInChildren<BoxCollider2D>(true))
            {
                if (box == null || !box.enabled || box.isTrigger) continue;
                if (!box.name.StartsWith("Interior_tejado_manzana_", StringComparison.Ordinal)) continue;

                Assert.LessOrEqual(box.size.x, 12.01f, $"Techo excede 12 casillas de ancho en {box.name}: {box.size.x}");
                Assert.LessOrEqual(box.size.y, 12.01f, $"Techo excede 12 casillas de alto en {box.name}: {box.size.y}");

                Vector2 center = (Vector2)box.transform.position + box.offset;
                Sprite sp = patios.GetSprite(Vector3Int.FloorToInt(center));
                Assert.IsNotNull(sp, $"Techo sin sprite en Tilemap_Patios para {box.name}.");

                switch (sp.name)
                {
                    case "tejado_manzana_zinc": zinc++; break;
                    case "tejado_manzana_rojo_claro": rojoClaro++; break;
                    case "tejado_manzana_losa": losa++; break;
                    case "tejado_manzana_arcilla": arcilla++; break;
                    case "tejado_manzana_ocre": ocre++; break;
                }
            }

            int total = zinc + rojoClaro + losa + arcilla + ocre;
            Assert.Greater(total, 0, "Debe haber techos en la ciudad.");
            Assert.AreEqual(0, ocre, "No debe usarse tejado_manzana_ocre.");
            Assert.Greater(zinc, 0, "Debe usarse tejado_manzana_zinc.");
            Assert.Greater(rojoClaro, 0, "Debe usarse tejado_manzana_rojo_claro.");
            Assert.Greater(losa, 0, "Debe usarse tejado_manzana_losa.");
            Assert.LessOrEqual(arcilla * 100, total * 30,
                $"tejado_manzana_arcilla supera el 30%: {arcilla}/{total}");
        }

        [Test]
        public void CasasDeRellenoVariadas()
        {
            GameObject city = SeedCity();
            Tilemap manzanas = FindInScene("Tilemap_Manzanas").GetComponent<Tilemap>();
            Assert.IsNotNull(manzanas, "Debe existir Tilemap_Manzanas.");

            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (string h in EightNewGenericHouses)
                counts[h] = 0;

            var byRow = new Dictionary<int, List<(int minX, int maxX, string sprite)>>();
            int totalHouses = 0;

            foreach (BoxCollider2D box in city.GetComponentsInChildren<BoxCollider2D>(true))
            {
                if (box == null || !box.enabled || box.isTrigger) continue;
                if (!box.name.StartsWith("Manzana_", StringComparison.Ordinal)) continue;

                Vector2 center = (Vector2)box.transform.position + box.offset;
                Sprite sp = manzanas.GetSprite(Vector3Int.FloorToInt(center));
                if (sp == null || !counts.ContainsKey(sp.name)) continue;

                counts[sp.name]++;
                totalHouses++;

                int rowKey = Mathf.RoundToInt(box.transform.position.y);
                if (!byRow.TryGetValue(rowKey, out var list))
                {
                    list = new List<(int, int, string)>();
                    byRow[rowKey] = list;
                }
                int minX = Mathf.RoundToInt(center.x - box.size.x * 0.5f);
                int maxX = Mathf.RoundToInt(center.x + box.size.x * 0.5f);
                list.Add((minX, maxX, sp.name));
            }

            Assert.Greater(totalHouses, 50, "Debe haber casas de relleno en la ciudad.");
            foreach (string h in EightNewGenericHouses)
            {
                Assert.GreaterOrEqual(counts[h] * 100, totalHouses * 4,
                    $"El dibujo '{h}' tiene menos del 4% del total: {counts[h]}/{totalHouses}.");
            }

            int checkedPairs = 0;
            int repeatsWithin3 = 0;
            foreach (var kvp in byRow)
            {
                var list = kvp.Value;
                if (list.Count < 2) continue;
                list.Sort((a, b) => a.minX.CompareTo(b.minX));

                var run = new List<string>();
                for (int i = 0; i < list.Count; i++)
                {
                    if (i > 0 && list[i].minX - list[i - 1].maxX > 1)
                        run.Clear();

                    if (run.Count > 0)
                    {
                        checkedPairs++;
                        int start = Mathf.Max(0, run.Count - 3);
                        for (int k = start; k < run.Count; k++)
                        {
                            if (string.Equals(run[k], list[i].sprite, StringComparison.OrdinalIgnoreCase))
                            {
                                repeatsWithin3++;
                                break;
                            }
                        }
                    }
                    run.Add(list[i].sprite);
                }
            }

            Assert.Greater(checkedPairs, 0, "Debe haber secuencias de casas en veredas.");
            Assert.LessOrEqual(repeatsWithin3 * 100, checkedPairs * 5,
                $"Demasiadas repeticiones dentro de 3 casas seguidas: {repeatsWithin3}/{checkedPairs}.");
        }

        [Test]
        public void ArbolesConProporcion()
        {
            SeedCity();
            int treeCount = 0;
            foreach (string mapName in new[] { "Tilemap_Patios", "Tilemap_Afueras" })
            {
                GameObject go = FindInScene(mapName);
                if (go == null) continue;
                Tilemap tm = go.GetComponent<Tilemap>();
                if (tm == null) continue;

                foreach (Vector3Int cell in tm.cellBounds.allPositionsWithin)
                {
                    Sprite sp = tm.GetSprite(cell);
                    if (sp == null || !string.Equals(sp.name, "decor_arbol_pimiento", StringComparison.OrdinalIgnoreCase))
                        continue;

                    Matrix4x4 m = tm.GetTransformMatrix(cell);
                    Vector3 s = m.lossyScale;
                    Assert.Greater(Mathf.Abs(s.y), 0.001f, $"Escala Y nula en arbol {mapName} {cell}");
                    float ratio = Mathf.Abs(s.x) / Mathf.Abs(s.y);
                    Assert.That(ratio, Is.EqualTo(1f).Within(0.03f),
                        $"Arbol deformado en {mapName} {cell}: ratio escala X/Y = {ratio:F3}");
                    treeCount++;
                }
            }
            Assert.Greater(treeCount, 0, "Debe haber arboles evaluados en Tilemap_Patios / Tilemap_Afueras.");
        }

        [Test]
        public void ChacabucoSinHuecos()
        {
            GameObject city = SeedCity();
            var occupied = new HashSet<Vector3Int>();
            var allBoxes = new List<BoxCollider2D>();

            foreach (GameObject root in _testScene.GetRootGameObjects())
            {
                if (root == null) continue;
                foreach (BoxCollider2D b in root.GetComponentsInChildren<BoxCollider2D>(true))
                {
                    if (b == null || !b.enabled || b.isTrigger) continue;
                    allBoxes.Add(b);
                    Vector2 center = (Vector2)b.transform.position + b.offset;
                    Vector2 min = center - b.size * 0.5f;
                    int w = Mathf.CeilToInt(b.size.x);
                    int h = Mathf.CeilToInt(b.size.y);
                    int minX = Mathf.FloorToInt(min.x);
                    int minY = Mathf.FloorToInt(min.y);
                    for (int x = 0; x < w; x++)
                        for (int y = 0; y < h; y++)
                            occupied.Add(new Vector3Int(minX + x, minY + y, 0));
                }
            }

            void AssertNoWideGaps(int xStart, int xEnd)
            {
                int gap = 0;
                for (int x = xStart; x <= xEnd; x++)
                {
                    if (occupied.Contains(new Vector3Int(x, -10, 0)))
                        gap = 0;
                    else
                    {
                        gap++;
                        Assert.LessOrEqual(gap, 3, $"Hueco de mas de 3 casillas en Chacabuco cerca de X={x}.");
                    }
                }
            }

            AssertNoWideGaps(26, 86);
            AssertNoWideGaps(92, 112);

            // Verificar paso libre de puertas mediante BFS desde el frente del restaurante (56, -5)
            var blocked = new HashSet<Vector2Int>();
            foreach (var col in allBoxes)
            {
                Vector2 center = (Vector2)col.transform.position + Vector2.Scale(col.offset, col.transform.lossyScale);
                Vector2 half = Vector2.Scale(col.size, col.transform.lossyScale) * 0.5f;
                for (int x = Mathf.FloorToInt(center.x - half.x - 0.30f) + 1; x < center.x + half.x + 0.30f; x++)
                    for (int y = Mathf.FloorToInt(center.y - half.y - 0.30f) + 1; y < center.y + half.y + 0.30f; y++)
                        blocked.Add(new Vector2Int(x, y));
            }

            var visited = new HashSet<Vector2Int>();
            var q = new Queue<Vector2Int>();
            var start = new Vector2Int(56, -5);
            visited.Add(start);
            q.Enqueue(start);
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (q.Count > 0)
            {
                Vector2Int cur = q.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    Vector2Int next = cur + dirs[d];
                    if (next.x < 20 || next.x > 116 || next.y < -18 || next.y > 0) continue;
                    if (visited.Contains(next) || blocked.Contains(next)) continue;
                    visited.Add(next);
                    q.Enqueue(next);
                }
            }

            Vector2Int[] doorFronts =
            {
                new Vector2Int(56, -5),  // RestaurantDoor
                new Vector2Int(31, -13), // Unimarc / Carrito Cojo
                new Vector2Int(41, -13), // Farmacia / La Cataplasma
                new Vector2Int(48, -13), // Casa Cultura
                new Vector2Int(63, -13), // Museo Entomologico
                new Vector2Int(68, -13), // Elena
                new Vector2Int(75, -13), // Banco Patito
                new Vector2Int(81, -13), // Marina
                new Vector2Int(97, -13), // Tomas
                new Vector2Int(102, -13), // Bruno
                new Vector2Int(107, -13)  // Condimentos
            };
            foreach (Vector2Int door in doorFronts)
            {
                Assert.IsTrue(visited.Contains(door), $"Puerta sin paso libre en {door}.");
                Assert.IsTrue(visited.Contains(door + Vector2Int.down) || visited.Contains(door + Vector2Int.up),
                    $"Menos de 2-3 casillas libres delante de puerta en {door}.");
            }
        }

        [Test]
        public void FachadasSinEspejo()
        {
            GameObject city = SeedCity();
            foreach (SpriteRenderer sr in city.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (sr == null || !sr.enabled || sr.sprite == null) continue;
                string spName = sr.sprite.name;
                bool isTree = spName.IndexOf("arbol", StringComparison.OrdinalIgnoreCase) >= 0;
                if (isTree) continue;

                bool isFacade = spName.StartsWith("facade_", StringComparison.OrdinalIgnoreCase) ||
                                spName.StartsWith("casa_hoy_", StringComparison.OrdinalIgnoreCase) ||
                                spName.StartsWith("edificio_hoy_", StringComparison.OrdinalIgnoreCase) ||
                                spName.StartsWith("store_", StringComparison.OrdinalIgnoreCase);
                if (isFacade)
                {
                    Assert.IsFalse(sr.flipX, $"Fachada '{sr.gameObject.name}' ({spName}) no debe tener flipX=true.");
                }
            }

            GameObject manzanasGo = FindInScene("Tilemap_Manzanas");
            if (manzanasGo != null)
            {
                Tilemap manzanas = manzanasGo.GetComponent<Tilemap>();
                if (manzanas != null)
                {
                    foreach (Vector3Int cell in manzanas.cellBounds.allPositionsWithin)
                    {
                        Sprite sp = manzanas.GetSprite(cell);
                        if (sp == null) continue;
                        Matrix4x4 m = manzanas.GetTransformMatrix(cell);
                        Assert.GreaterOrEqual(m.lossyScale.x, 0f,
                            $"Tile de fachada '{sp.name}' en {cell} no debe pintarse espejado.");
                    }
                }
            }
        }

        [Test]
        public void LetrerosYMueblesSinEncimar_Y_TorreBauerIntacta()
        {
            SeedCity();

            GameObject torre = FindInScene("Landmark_Torre_Bauer");
            Assert.IsNotNull(torre, "Torre Bauer debe existir.");
            Assert.That(Vector2.Distance(torre.transform.position, PlazaCompositionBuilder.City2026TorreBauerPosition), Is.LessThan(0.5f),
                "Torre Bauer es patrimonio protegido y debe permanecer en su ubicacion canonica.");

            var signs = new List<Transform>();
            var furniture = new List<Transform>();
            foreach (GameObject root in _testScene.GetRootGameObjects())
            {
                if (root == null) continue;
                foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t == null || !t.gameObject.activeInHierarchy) continue;
                    string n = t.name;
                    if (n.StartsWith("Cartel_Calle_", StringComparison.OrdinalIgnoreCase))
                        signs.Add(t);
                    bool isFurn = n.StartsWith("Cartel_Calle_", StringComparison.OrdinalIgnoreCase) ||
                                  n.StartsWith("Paradero_", StringComparison.OrdinalIgnoreCase) ||
                                  n.StartsWith("VeredaComercial_Banca_", StringComparison.OrdinalIgnoreCase) ||
                                  n.StartsWith("VeredaComercial_Farol_", StringComparison.OrdinalIgnoreCase);
                    if (isFurn)
                        furniture.Add(t);
                }
            }

            Assert.Greater(signs.Count, 0, "Debe haber letreros de calle.");
            for (int i = 0; i < signs.Count; i++)
            {
                for (int j = i + 1; j < signs.Count; j++)
                {
                    float d = Vector2.Distance(signs[i].position, signs[j].position);
                    Assert.GreaterOrEqual(d, 2.0f,
                        $"Dos letreros de calle encimados: '{signs[i].name}' y '{signs[j].name}' (dist={d:F2}).");
                }
            }

            for (int i = 0; i < furniture.Count; i++)
            {
                float distTorre = Vector2.Distance(furniture[i].position, torre.transform.position);
                Assert.GreaterOrEqual(distTorre, 2.0f,
                    $"Mueble '{furniture[i].name}' tapa a Torre Bauer (dist={distTorre:F2}).");

                for (int j = i + 1; j < furniture.Count; j++)
                {
                    float d = Vector2.Distance(furniture[i].position, furniture[j].position);
                    Assert.GreaterOrEqual(d, 1.5f,
                        $"Muebles urbanos a menos de 1.5 casillas: '{furniture[i].name}' y '{furniture[j].name}' (dist={d:F2}).");
                }
            }
        }
    }
}
#endif
