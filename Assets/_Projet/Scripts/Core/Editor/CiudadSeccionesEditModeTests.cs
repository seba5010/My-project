#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.Tilemaps;
using VillaDelChef.EditorTools;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// PARTE E: Pruebas EditMode para el sistema de 16 secciones de Vicuna Centro.
    /// No genera escenas reales en Assets/; usa carpetas temporales en Temp/ y limpia todo en TearDown.
    /// </summary>
    [Category("VDC_CIUDAD_SECCIONES")]
    public sealed class CiudadSeccionesEditModeTests
    {
        private Scene _miniCityScene;
        private string _tempOutDir;

        [TearDown]
        public void TearDown()
        {
            if (_miniCityScene.IsValid())
            {
                if (EditorSceneManager.IsPreviewScene(_miniCityScene))
                    EditorSceneManager.ClosePreviewScene(_miniCityScene);
                else if (_miniCityScene.isLoaded)
                    EditorSceneManager.CloseScene(_miniCityScene, true);
            }

            if (!string.IsNullOrEmpty(_tempOutDir) && Directory.Exists(_tempOutDir))
            {
                try { Directory.Delete(_tempOutDir, true); }
                catch { /* mejor esfuerzo en Temp */ }
            }
            _tempOutDir = null;
        }

        [Test]
        public void Secciones_SinSolapesNiHuecosDentroDelCentro()
        {
            Assert.AreEqual(16, CiudadSecciones.Todas.Count, "Deben existir exactamente 16 secciones.");

            RectInt centro = CiudadSecciones.LimitesCentro;
            int areaAcumulada = 0;

            for (int i = 0; i < CiudadSecciones.Todas.Count; i++)
            {
                CiudadSecciones.SeccionInfo a = CiudadSecciones.Todas[i];
                Assert.Greater(a.Rect.width, 0, $"{a.Id} debe tener ancho positivo.");
                Assert.Greater(a.Rect.height, 0, $"{a.Id} debe tener alto positivo.");
                Assert.IsTrue(a.Rect.xMin >= centro.xMin && a.Rect.xMax <= centro.xMax &&
                              a.Rect.yMin >= centro.yMin && a.Rect.yMax <= centro.yMax,
                    $"{a.Id} sale de LimitesCentro.");

                areaAcumulada += a.Rect.width * a.Rect.height;

                for (int j = i + 1; j < CiudadSecciones.Todas.Count; j++)
                {
                    CiudadSecciones.SeccionInfo b = CiudadSecciones.Todas[j];
                    Assert.IsFalse(a.Rect.Overlaps(b.Rect), $"{a.Id} y {b.Id} se solapan.");
                }
            }

            Assert.AreEqual(centro.width * centro.height, areaAcumulada,
                "La suma de areas de las 16 secciones debe cubrir exactamente todo LimitesCentro sin huecos.");
        }

        [Test]
        public void PoisVicYExt01_CaenEnUnaSeccionActiva()
        {
            PlazaCompositionBuilder.VicunaTramaData trama = PlazaCompositionBuilder.LoadVicunaTrama();
            Assert.IsNotNull(trama);
            Assert.IsNotNull(trama.pois);

            int vicCount = 0;
            bool foundExt01 = false;

            for (int i = 0; i < trama.pois.Length; i++)
            {
                var poi = trama.pois[i];
                if (poi == null || string.IsNullOrEmpty(poi.id)) continue;

                bool isVic = poi.id.StartsWith("VIC-", StringComparison.OrdinalIgnoreCase);
                bool isExt01 = string.Equals(poi.id, "EXT-01", StringComparison.OrdinalIgnoreCase);
                if (!isVic && !isExt01) continue;

                if (isVic) vicCount++;
                if (isExt01) foundExt01 = true;

                CiudadSecciones.SeccionInfo sec = CiudadSecciones.SeccionEn(new Vector2(poi.x, poi.y));
                Assert.IsNotNull(sec, $"El punto {poi.id} ({poi.name}) en ({poi.x:F2}, {poi.y:F2}) no cae en ninguna seccion activa.");
            }

            Assert.AreEqual(45, vicCount, "Deben validarse los 45 puntos VIC.");
            Assert.IsTrue(foundExt01, "Debe existir EXT-01 en vicuna_trama.json.");
        }

        [Test]
        public void Vecinas_SonSimetricasYCompartenBorde()
        {
            for (int i = 0; i < CiudadSecciones.Todas.Count; i++)
            {
                CiudadSecciones.SeccionInfo a = CiudadSecciones.Todas[i];
                Assert.GreaterOrEqual(a.Vecinas.Length, 2, $"{a.Id} debe tener al menos 2 vecinas.");

                for (int k = 0; k < a.Vecinas.Length; k++)
                {
                    CiudadSecciones.SeccionInfo b = CiudadSecciones.ObtenerPorId(a.Vecinas[k]);
                    Assert.IsNotNull(b, $"Vecina desconocida {a.Vecinas[k]} en {a.Id}.");
                    Assert.IsTrue(Array.IndexOf(b.Vecinas, a.Id) >= 0,
                        $"Relacion de vecindad asimetrica entre {a.Id} y {b.Id}.");
                }
            }
        }

        [Test]
        public void DebenEstarCargadas_HisteresisCarga22YDescarga34()
        {
            // S14 (B4) termina en y=-2; S10 (B3) empieza en y=-2.
            // A 19 casillas del borde (y = -21) S10 debe cargarse.
            var actuales = new HashSet<string> { "S14" };
            HashSet<string> a21 = CiudadSecciones.DebenEstarCargadas(new Vector2(56f, -21f), actuales);
            Assert.IsTrue(a21.Contains("S10"), "A <= 22 casillas del borde debe cargar S10.");

            // A 26 casillas del borde (y = -28): si S10 NO estaba cargada, no se carga aun.
            HashSet<string> a28SinCargar = CiudadSecciones.DebenEstarCargadas(new Vector2(56f, -28f), new HashSet<string> { "S14" });
            Assert.IsFalse(a28SinCargar.Contains("S10"), "A > 22 casillas no debe iniciar carga de S10.");

            // A 26 casillas del borde: si S10 YA estaba cargada, permanece cargada (descarga recien > 34).
            HashSet<string> a28Cargada = CiudadSecciones.DebenEstarCargadas(new Vector2(56f, -28f), new HashSet<string> { "S14", "S10" });
            Assert.IsTrue(a28Cargada.Contains("S10"), "A <= 34 casillas S10 ya cargada debe mantenerse por holgura.");

            // A 35 casillas del borde (y = -37, > 34): S10 se descarga.
            HashSet<string> a35 = CiudadSecciones.DebenEstarCargadas(new Vector2(56f, -37f), new HashSet<string> { "S14", "S10" });
            Assert.IsFalse(a35.Contains("S10"), "A 35 casillas (> 34) S10 debe descargarse.");
        }

        [Test]
        public void SeccionDelJugador_NuncaSeDescarga()
        {
            var vacio = new HashSet<string>();
            Vector2 pos = new Vector2(56f, -5f); // S14
            HashSet<string> resultado = CiudadSecciones.DebenEstarCargadas(pos, vacio);
            Assert.IsTrue(resultado.Contains("S14"), "La seccion donde esta el jugador nunca debe descargarse.");
        }

        [Test]
        public void GeneradorEnMiniCiudad_ReparteObjetosAUnaSolaSeccion_Y_NoPierdeNiRepiteCasillasDeBorde()
        {
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("MiniCiudadSecciones");
            _miniCityScene = EditorSceneManager.NewPreviewScene();

            _tempOutDir = Path.Combine("Temp", "CiudadSeccionesTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempOutDir);

            // Tilemap que cruza exactamente el borde y=0 entre S14 (y<0) y S10 (y>=0)
            var gridGo = new GameObject("MiniGrid");
            SceneManager.MoveGameObjectToScene(gridGo, _miniCityScene);
            gridGo.AddComponent<Grid>().cellSize = Vector3.one;

            var tmGo = new GameObject("Tilemap_Test");
            tmGo.transform.SetParent(gridGo.transform, false);
            var tm = tmGo.AddComponent<Tilemap>();
            tmGo.AddComponent<TilemapRenderer>().sortingOrder = -40;

            Tile testTile = ScriptableObject.CreateInstance<Tile>();
            int expectedTiles = 0;
            for (int x = 50; x <= 55; x++)
            {
                for (int y = -3; y <= 2; y++)
                {
                    tm.SetTile(new Vector3Int(x, y, 0), testTile);
                    expectedTiles++;
                }
            }

            // Tres objetos: uno en S14, uno en S10, y uno con collider que cruza el borde y=0 (punto de apoyo en S14)
            var objS14 = new GameObject("Edificio_S14");
            SceneManager.MoveGameObjectToScene(objS14, _miniCityScene);
            objS14.transform.position = new Vector3(40f, -10f, 0f);
            objS14.AddComponent<BoxCollider2D>().size = new Vector2(2f, 2f);

            var objS10 = new GameObject("Edificio_S10");
            SceneManager.MoveGameObjectToScene(objS10, _miniCityScene);
            objS10.transform.position = new Vector3(40f, 10f, 0f);
            objS10.AddComponent<BoxCollider2D>().size = new Vector2(2f, 2f);

            var objBorde = new GameObject("Edificio_Cortado_Borde");
            SceneManager.MoveGameObjectToScene(objBorde, _miniCityScene);
            objBorde.transform.position = new Vector3(60f, -2f, 0f); // el corte entre S10 y S14 va por y = -2
            var colBorde = objBorde.AddComponent<BoxCollider2D>();
            colBorde.size = new Vector2(4f, 4f); // y: -4..0, punto de apoyo en y = -4 (S14)

            CiudadSeccionesBuilder.ResultadoGeneracion res = CiudadSeccionesBuilder.GenerarDesdeEscena(
                _miniCityScene,
                _tempOutDir,
                crearBase: false,
                actualizarBuildSettings: false,
                escribirResumen: false);

            Assert.IsTrue(res.Exito);
            Assert.AreEqual(16, res.Secciones.Count);
            Assert.GreaterOrEqual(res.EdificiosCortadosPorLimite, 1);

            int totalTilesCopiados = 0;
            int totalEdificios = 0;
            var vistos = new HashSet<string>();

            for (int i = 0; i < res.Secciones.Count; i++)
            {
                var s = res.Secciones[i];
                totalTilesCopiados += s.Casillas;

                string p = Path.Combine(_tempOutDir, s.NombreEscena + ".unity").Replace('\\', '/');
                Assert.IsTrue(File.Exists(p), $"Falta escena temporal {p}");

                Scene loaded = EditorSceneManager.OpenPreviewScene(p);
                try
                {
                    foreach (GameObject root in loaded.GetRootGameObjects())
                    {
                        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                        {
                            if (t.name.StartsWith("Edificio_", StringComparison.Ordinal))
                            {
                                Assert.IsTrue(vistos.Add(t.name), $"{t.name} aparece duplicado en mas de una seccion.");
                                totalEdificios++;
                            }
                        }
                    }
                }
                finally
                {
                    if (loaded.IsValid())
                        EditorSceneManager.ClosePreviewScene(loaded);
                }
            }

            Assert.AreEqual(expectedTiles, totalTilesCopiados,
                "Las casillas del borde no deben perderse ni repetirse entre secciones.");
            Assert.AreEqual(3, totalEdificios,
                "Los 3 edificios deben repartirse a una sola seccion cada uno.");

            UnityEngine.Object.DestroyImmediate(testTile);
        }

        [Test]
        public void GeneradorEnMiniCiudad_RaizConVicunaChunkCullerYTilemap_DesciendeYNoRepiteTilemaps()
        {
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("MiniCiudadCuller");
            _miniCityScene = EditorSceneManager.NewPreviewScene();

            _tempOutDir = Path.Combine("Temp", "CiudadSeccionesCullerTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempOutDir);

            // Raiz con VicunaChunkCuller (simula Vicuna_City_2026) + Grid/Tilemap + 3 edificios en secciones distintas
            var cityRoot = new GameObject("Vicuna_City_2026");
            SceneManager.MoveGameObjectToScene(cityRoot, _miniCityScene);
            cityRoot.AddComponent<VicunaChunkCuller>();

            var gridGo = new GameObject("Vicuna_Tilemap_Grid");
            gridGo.transform.SetParent(cityRoot.transform, false);
            gridGo.AddComponent<Grid>().cellSize = Vector3.one;

            var tmGo = new GameObject("Tilemap_GroundBase");
            tmGo.transform.SetParent(gridGo.transform, false);
            var tm = tmGo.AddComponent<Tilemap>();
            tmGo.AddComponent<TilemapRenderer>().sortingOrder = -60;

            Tile testTile = ScriptableObject.CreateInstance<Tile>();
            tm.SetTile(new Vector3Int(40, -10, 0), testTile); // S14
            tm.SetTile(new Vector3Int(40, 10, 0), testTile);  // S10
            tm.SetTile(new Vector3Int(100, -10, 0), testTile); // S15

            void AddBuilding(string name, Vector2 pos)
            {
                var b = new GameObject(name);
                b.transform.SetParent(cityRoot.transform, false);
                b.transform.position = new Vector3(pos.x, pos.y, 0f);
                b.AddComponent<BoxCollider2D>().size = new Vector2(4f, 4f);
                var door = new GameObject("Door");
                door.transform.SetParent(b.transform, false);
            }

            AddBuilding("Edificio_S14", new Vector2(40f, -10f));
            AddBuilding("Edificio_S10", new Vector2(40f, 10f));
            AddBuilding("Edificio_S15", new Vector2(100f, -10f));

            CiudadSeccionesBuilder.ResultadoGeneracion res = CiudadSeccionesBuilder.GenerarDesdeEscena(
                _miniCityScene,
                _tempOutDir,
                crearBase: false,
                actualizarBuildSettings: false,
                escribirResumen: false);

            Assert.IsTrue(res.Exito, "La generacion con raiz VicunaChunkCuller debe tener Exito=true.");
            Assert.AreEqual(3, res.EntidadesSuma16Secciones);

            var edificiosPorSeccion = new Dictionary<string, List<string>>();
            for (int i = 0; i < res.Secciones.Count; i++)
            {
                var s = res.Secciones[i];
                string p = Path.Combine(_tempOutDir, s.NombreEscena + ".unity").Replace('\\', '/');
                Assert.IsTrue(File.Exists(p), $"Falta escena temporal {p}");

                Scene loaded = EditorSceneManager.OpenPreviewScene(p);
                try
                {
                    foreach (GameObject root in loaded.GetRootGameObjects())
                    {
                        Assert.AreEqual(0, root.GetComponentsInChildren<VicunaChunkCuller>(true).Length,
                            $"Ninguna seccion debe copiar VicunaChunkCuller ({s.Id}).");

                        // Solo debe existir a lo sumo 1 Tilemap_GroundBase (de las casillas de esa seccion), nunca repetido ni de otra seccion
                        Tilemap[] tms = root.GetComponentsInChildren<Tilemap>(true);
                        Assert.LessOrEqual(tms.Length, 1, $"Tilemaps repetidos en {s.Id}.");

                        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                        {
                            if (t.name.StartsWith("Edificio_", StringComparison.Ordinal))
                            {
                                if (!edificiosPorSeccion.TryGetValue(s.Id, out var list))
                                {
                                    list = new List<string>();
                                    edificiosPorSeccion[s.Id] = list;
                                }
                                list.Add(t.name);
                            }
                        }
                    }
                }
                finally
                {
                    if (loaded.IsValid())
                        EditorSceneManager.ClosePreviewScene(loaded);
                }
            }

            Assert.IsTrue(edificiosPorSeccion.ContainsKey("S14") && edificiosPorSeccion["S14"].Contains("Edificio_S14"));
            Assert.IsTrue(edificiosPorSeccion.ContainsKey("S10") && edificiosPorSeccion["S10"].Contains("Edificio_S10"));
            Assert.IsTrue(edificiosPorSeccion.ContainsKey("S15") && edificiosPorSeccion["S15"].Contains("Edificio_S15"));

            UnityEngine.Object.DestroyImmediate(testTile);
        }

        [Test]
        public void GeneradorEnMiniCiudad_WorldBoundsEnBase_PlazaTileVereda0EnS10_YGiganteDesconocidoDaError()
        {
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("MiniCiudadExcepciones");
            _miniCityScene = EditorSceneManager.NewPreviewScene();

            _tempOutDir = Path.Combine("Temp", "CiudadSeccionesExcepcionesTest_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempOutDir);

            // 1. WorldBounds_Vicuna2026 con los 4 limites > 60 casillas -> deben ir a Ciudad_Base sin error
            var wbRoot = new GameObject("WorldBounds_Vicuna2026");
            SceneManager.MoveGameObjectToScene(wbRoot, _miniCityScene);
            foreach (string boundName in new[] { "WorldBounds_North", "WorldBounds_South", "WorldBounds_East", "WorldBounds_West" })
            {
                var wall = new GameObject(boundName);
                wall.transform.SetParent(wbRoot.transform, false);
                wall.AddComponent<BoxCollider2D>().size = new Vector2(120f, 4f);
            }

            // 2. PlazaTile_vereda0 > 60 casillas en la plaza (56, 27) -> excepcion documentada, va entero a S10
            var plazaVereda = new GameObject("PlazaTile_vereda0");
            SceneManager.MoveGameObjectToScene(plazaVereda, _miniCityScene);
            plazaVereda.transform.position = new Vector3(56f, 27f, 0f);
            plazaVereda.AddComponent<BoxCollider2D>().size = new Vector2(64f, 52f);

            CiudadSeccionesBuilder.ResultadoGeneracion resOk = CiudadSeccionesBuilder.GenerarDesdeEscena(
                _miniCityScene,
                _tempOutDir,
                crearBase: true,
                actualizarBuildSettings: false,
                escribirResumen: false);

            Assert.IsTrue(resOk.Exito, "WorldBounds y PlazaTile_vereda0 no deben producir errores de seguridad.");
            Assert.AreEqual(0, resOk.ErroresSeguridad);

            string basePath = Path.Combine(_tempOutDir, CiudadSecciones.EscenaBase + ".unity").Replace('\\', '/');
            Assert.IsTrue(File.Exists(basePath), $"Falta Ciudad_Base temporal {basePath}");
            Scene baseLoaded = EditorSceneManager.OpenPreviewScene(basePath);
            try
            {
                var foundBounds = new HashSet<string>(StringComparer.Ordinal);
                foreach (GameObject root in baseLoaded.GetRootGameObjects())
                {
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name.StartsWith("WorldBounds_", StringComparison.Ordinal))
                            foundBounds.Add(t.name);
                    }
                }
                Assert.IsTrue(foundBounds.Contains("WorldBounds_North"), "Ciudad_Base debe contener WorldBounds_North.");
                Assert.IsTrue(foundBounds.Contains("WorldBounds_South"), "Ciudad_Base debe contener WorldBounds_South.");
                Assert.IsTrue(foundBounds.Contains("WorldBounds_East"), "Ciudad_Base debe contener WorldBounds_East.");
                Assert.IsTrue(foundBounds.Contains("WorldBounds_West"), "Ciudad_Base debe contener WorldBounds_West.");
            }
            finally
            {
                if (baseLoaded.IsValid())
                    EditorSceneManager.ClosePreviewScene(baseLoaded);
            }

            CiudadSecciones.SeccionInfo s10 = CiudadSecciones.ObtenerPorId("S10");
            string s10Path = Path.Combine(_tempOutDir, s10.NombreEscena + ".unity").Replace('\\', '/');
            Assert.IsTrue(File.Exists(s10Path), $"Falta escena temporal {s10Path}");
            Scene s10Loaded = EditorSceneManager.OpenPreviewScene(s10Path);
            try
            {
                bool hasPlazaVereda = false;
                foreach (GameObject root in s10Loaded.GetRootGameObjects())
                {
                    foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                    {
                        if (t.name == "PlazaTile_vereda0")
                            hasPlazaVereda = true;
                    }
                }
                Assert.IsTrue(hasPlazaVereda, "PlazaTile_vereda0 debe guardarse entero en S10.");
            }
            finally
            {
                if (s10Loaded.IsValid())
                    EditorSceneManager.ClosePreviewScene(s10Loaded);
            }

            // 3. Un objeto gigante desconocido (> 60 casillas) SI debe producir ERROR DE SEGURIDAD
            var unknownGiant = new GameObject("Gigante_Desconocido");
            SceneManager.MoveGameObjectToScene(unknownGiant, _miniCityScene);
            unknownGiant.transform.position = new Vector3(40f, -10f, 0f);
            unknownGiant.AddComponent<BoxCollider2D>().size = new Vector2(80f, 80f);

            LogAssert.Expect(LogType.Error, new Regex("ERROR DE SEGURIDAD"));
            CiudadSeccionesBuilder.ResultadoGeneracion resFail = CiudadSeccionesBuilder.GenerarDesdeEscena(
                _miniCityScene,
                _tempOutDir,
                crearBase: false,
                actualizarBuildSettings: false,
                escribirResumen: false);

            Assert.IsFalse(resFail.Exito, "Un objeto gigante desconocido debe hacer fallar Exito.");
            Assert.GreaterOrEqual(resFail.ErroresSeguridad, 1, "Un objeto gigante desconocido debe sumar ErroresSeguridad.");
        }
    }
}
#endif
