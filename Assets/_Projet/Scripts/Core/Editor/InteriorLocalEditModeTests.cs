#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.URBAN.Interiores;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_INTERIORES")]
    public sealed class InteriorLocalEditModeTests
    {
        private Scene _testScene;

        [SetUp]
        public void SetUp()
        {
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("InteriorLocalEditModeTests");
            _testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(_testScene);
        }

        [TearDown]
        public void TearDown()
        {
            if (_testScene.IsValid() && _testScene.isLoaded)
            {
                EditorSceneManager.CloseScene(_testScene, true);
            }
        }

        [Test]
        public void BancoPatito_JsonSeLeeYValida()
        {
            InteriorLocalDatos datos = InteriorLocalCatalogo.Cargar("banco_patito");

            Assert.IsNotNull(datos, "El JSON de banco_patito debe cargarse y validarse sin errores.");
            Assert.AreEqual("banco_patito", datos.id);
            Assert.AreEqual(512f, datos.anchoPx, 0.01f);
            Assert.AreEqual(384f, datos.altoPx, 0.01f);
            Assert.AreEqual(5, datos.personas.Count);
            Assert.AreEqual(6, datos.puntos.Count);
            Assert.AreEqual(6, datos.muros.Count);
            Assert.AreEqual(16, datos.muebles.Count);
        }

        [Test]
        public void BancoPatito_EntradaQuedaLibre()
        {
            InteriorLocalDatos datos = InteriorLocalCatalogo.Cargar("banco_patito");
            Assert.IsNotNull(datos);

            Assert.GreaterOrEqual(datos.entradaX, 0f);
            Assert.LessOrEqual(datos.entradaX, datos.anchoPx);
            Assert.GreaterOrEqual(datos.entradaY, 0f);
            Assert.LessOrEqual(datos.entradaY, datos.altoPx);

            Assert.IsTrue(PuntoLibreDeObstaculos(datos, datos.entradaX, datos.entradaY, 7f),
                "La entrada del banco debe quedar libre de muros y muebles con cuerpo de 14 px.");
        }

        [Test]
        public void BancoPatito_Grilla8PxYCuerpo14PxLlegaATodosLosPuntos()
        {
            InteriorLocalDatos datos = InteriorLocalCatalogo.Cargar("banco_patito");
            Assert.IsNotNull(datos);

            const float paso = 8f;
            const float medioCuerpo = 7f; // 14 px de ancho
            int cols = Mathf.FloorToInt(datos.anchoPx / paso);
            int rows = Mathf.FloorToInt(datos.altoPx / paso);

            bool[,] caminable = new bool[cols, rows];
            for (int gx = 0; gx < cols; gx++)
            {
                for (int gy = 0; gy < rows; gy++)
                {
                    float cx = gx * paso + paso * 0.5f;
                    float cy = gy * paso + paso * 0.5f;
                    caminable[gx, gy] = PuntoLibreDeObstaculos(datos, cx, cy, medioCuerpo);
                }
            }

            int startX = Mathf.Clamp(Mathf.FloorToInt(datos.entradaX / paso), 0, cols - 1);
            int startY = Mathf.Clamp(Mathf.FloorToInt(datos.entradaY / paso), 0, rows - 1);
            Assert.IsTrue(caminable[startX, startY], "La celda inicial de la entrada debe ser caminable.");

            bool[,] visitado = new bool[cols, rows];
            var cola = new Queue<Vector2Int>();
            cola.Enqueue(new Vector2Int(startX, startY));
            visitado[startX, startY] = true;

            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };

            while (cola.Count > 0)
            {
                Vector2Int actual = cola.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    int nx = actual.x + dx[d];
                    int ny = actual.y + dy[d];
                    if (nx < 0 || nx >= cols || ny < 0 || ny >= rows) continue;
                    if (visitado[nx, ny] || !caminable[nx, ny]) continue;
                    visitado[nx, ny] = true;
                    cola.Enqueue(new Vector2Int(nx, ny));
                }
            }

            for (int i = 0; i < datos.puntos.Count; i++)
            {
                InteriorPuntoDatos pt = datos.puntos[i];
                bool alcanzado = false;

                for (int gx = 0; gx < cols && !alcanzado; gx++)
                {
                    for (int gy = 0; gy < rows; gy++)
                    {
                        if (!visitado[gx, gy]) continue;
                        float cx = gx * paso + paso * 0.5f;
                        float cy = gy * paso + paso * 0.5f;
                        if (Vector2.Distance(new Vector2(cx, cy), new Vector2(pt.x, pt.y)) <= pt.radio)
                        {
                            alcanzado = true;
                            break;
                        }
                    }
                }

                Assert.IsTrue(alcanzado, $"No se pudo llegar caminando al punto '{pt.id}' ({pt.x}, {pt.y}) desde la entrada.");
            }
        }

        [Test]
        public void Catalogo_JsonAusenteOMaloDevuelveNullSinExcepcion()
        {
            LogAssert.Expect(LogType.Warning, new Regex(".*"));
            InteriorLocalDatos ausente = InteriorLocalCatalogo.Cargar("interior_inexistente_999");
            Assert.IsNull(ausente);

            LogAssert.Expect(LogType.Warning, new Regex(".*"));
            InteriorLocalDatos roto = InteriorLocalCatalogo.CargarDesdeJson("{ json_malformado", "roto");
            Assert.IsNull(roto);

            LogAssert.Expect(LogType.Warning, new Regex(".*"));
            InteriorLocalDatos medidasInvalidas = InteriorLocalCatalogo.CargarDesdeJson(
                "{\"id\":\"malo\",\"anchoPx\":0,\"altoPx\":100,\"entradaX\":10,\"entradaY\":10,\"salida\":{\"x\":0,\"y\":0,\"ancho\":10,\"alto\":10}}",
                "malo");
            Assert.IsNull(medidasInvalidas);
        }

        [Test]
        public void Constructor_CreaMurosSalidaYMuebles_YSinSpriteRendererHabilitadoVacio()
        {
            InteriorLocalDatos datos = InteriorLocalCatalogo.Cargar("banco_patito");
            Assert.IsNotNull(datos);

            var padre = new GameObject("ContenedorPrueba");
            SceneManager.MoveGameObjectToScene(padre, _testScene);

            GameObject root = InteriorLocalConstructor.Construir(datos, padre.transform);
            Assert.IsNotNull(root);

            Transform muros = root.transform.Find("Muros");
            Assert.IsNotNull(muros);
            BoxCollider2D[] muroCols = muros.GetComponentsInChildren<BoxCollider2D>(true);
            Assert.AreEqual(datos.muros.Count, muroCols.Length);
            for (int i = 0; i < muroCols.Length; i++)
            {
                Assert.IsFalse(muroCols[i].isTrigger);
            }

            Transform salida = root.transform.Find("Salida");
            Assert.IsNotNull(salida);
            BoxCollider2D salidaCol = salida.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(salidaCol);
            Assert.IsTrue(salidaCol.isTrigger);

            Transform muebles = root.transform.Find("Muebles");
            Assert.IsNotNull(muebles);
            Assert.AreEqual(datos.muebles.Count, muebles.childCount);

            SpriteRenderer[] renderers = root.GetComponentsInChildren<SpriteRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i].enabled)
                {
                    Assert.IsNotNull(renderers[i].sprite,
                        $"SpriteRenderer '{renderers[i].gameObject.name}' quedo habilitado sin sprite.");
                }
            }
        }

        [Test]
        public void OrdenPorPie_PersonaDetrasDelMesonMenor_JugadorDelanteMayor()
        {
            int ordenPersonaDetras = InteriorLocalConstructor.OrdenPorPie((256f - 384f) / InteriorLocalCatalogo.PxPorCasilla);
            int ordenMeson = InteriorLocalConstructor.OrdenPorPie((233f - 384f) / InteriorLocalCatalogo.PxPorCasilla);
            int ordenJugadorDelante = InteriorLocalConstructor.OrdenPorPie((218f - 384f) / InteriorLocalCatalogo.PxPorCasilla);

            Assert.Less(ordenPersonaDetras, ordenMeson,
                "Una persona detras del meson (pieY=256) debe tener menor sortingOrder que el meson (pieY=233).");
            Assert.Greater(ordenJugadorDelante, ordenMeson,
                "Un jugador delante del meson (pieY=218) debe tener mayor sortingOrder que el meson (pieY=233).");
        }

        [Test]
        public void NingunJsonDeInteriores_UsaPersonajeDelCatalogoJugable()
        {
            TextAsset[] jsons = Resources.LoadAll<TextAsset>("Interiores");
            Assert.IsNotNull(jsons);
            Assert.Greater(jsons.Length, 0, "Debe haber al menos un JSON en Resources/Interiores.");

            for (int i = 0; i < jsons.Length; i++)
            {
                TextAsset asset = jsons[i];
                if (asset == null) continue;
                InteriorLocalDatos datos = InteriorLocalCatalogo.CargarDesdeJson(asset.text, asset.name);
                Assert.IsNotNull(datos, $"El JSON '{asset.name}' debe ser valido.");
                if (datos.personas == null) continue;

                for (int p = 0; p < datos.personas.Count; p++)
                {
                    string id = datos.personas[p]?.personaje;
                    if (string.IsNullOrWhiteSpace(id)) continue;
                    Assert.IsFalse(CharacterCatalog.TryGetEntry(id.Trim(), out _),
                        $"El interior '{asset.name}' usa al personaje jugable '{id}'. Debe usar personal propio.");
                }
            }
        }

        [Test]
        public void InteriorPersonal_CuadroParaDevuelveLos4CuadrosEnSusTiempos()
        {
            // Normal cuando no hay saludo, pestaneo ni trabajo activos
            Assert.AreEqual(InteriorPersonal.CuadroNormal,
                InteriorPersonal.CuadroPara(1.0f, 0.5f, 3.5f, 3.62f, 9.0f, 11.0f));

            // Pestaneo dentro de [proximoPestaneo, finPestaneo)
            Assert.AreEqual(InteriorPersonal.CuadroPestaneo,
                InteriorPersonal.CuadroPara(3.55f, 0.5f, 3.5f, 3.62f, 9.0f, 11.0f));

            // Trabajando dentro de [proximoTrabajo, finTrabajo)
            Assert.AreEqual(InteriorPersonal.CuadroTrabajando,
                InteriorPersonal.CuadroPara(9.5f, 0.5f, 12.0f, 12.12f, 9.0f, 11.0f));

            // Saludo tiene prioridad mientras tiempo < finSaludo
            Assert.AreEqual(InteriorPersonal.CuadroSaludo,
                InteriorPersonal.CuadroPara(3.55f, 4.0f, 3.5f, 3.62f, 3.0f, 5.0f));
        }

        [Test]
        public void InteriorLocalConstructor_SiFaltaHojaYEsJugable_NoDibujaNadie()
        {
            var datos = new InteriorLocalDatos
            {
                id = "prueba_sin_jugable",
                nombre = "Prueba",
                anchoPx = 256f,
                altoPx = 256f,
                entradaX = 128f,
                entradaY = 40f,
                salida = new InteriorRectanguloDatos { x = 100f, y = 0f, ancho = 56f, alto = 16f },
                personas = new List<InteriorPersonaDatos>
                {
                    new InteriorPersonaDatos { personaje = "andrea", x = 128f, pieY = 128f, mirada = "abajo" }
                }
            };

            var padre = new GameObject("ContenedorPrueba");
            SceneManager.MoveGameObjectToScene(padre, _testScene);

            GameObject root = InteriorLocalConstructor.Construir(datos, padre.transform);
            Assert.IsNotNull(root);

            Transform personas = root.transform.Find("Personas");
            Assert.IsNotNull(personas);
            Assert.AreEqual(0, personas.childCount,
                "Si falta la hoja y el ID pertenece al catalogo jugable, no se debe dibujar a nadie.");
        }

        [Test]
        public void InteriorLocalInteraccion_AccionDecir_MuestraTextoYSeCierra()
        {
            InteriorLocalInteraccion.OcultarGlobo();
            var puntoGo = new GameObject("PuntoDecir");
            SceneManager.MoveGameObjectToScene(puntoGo, _testScene);
            var interaccion = puntoGo.AddComponent<InteriorLocalInteraccion>();
            interaccion.Configurar("prueba_local", "vecino", "Hablar", "decir", 1.0f, "Bienvenidos al club social.");

            try
            {
                interaccion.Interact();
                Assert.IsTrue(InteriorLocalInteraccion.GloboAbierto, "Al accionar 'decir' debe abrir el globo.");
                Assert.AreEqual("Bienvenidos al club social.", InteriorLocalInteraccion.TextoGloboActual);

                GameObject canvasGo = GameObject.Find("InteriorInteraccion_Canvas");
                Assert.IsNotNull(canvasGo);
                Transform globoT = canvasGo.transform.Find("GloboDialogo");
                Assert.IsNotNull(globoT);
                RectTransform globoRt = globoT.GetComponent<RectTransform>();
                Assert.LessOrEqual(globoRt.sizeDelta.x, 520f);

                foreach (Graphic g in globoT.GetComponentsInChildren<Graphic>(true))
                {
                    Assert.IsFalse(g.raycastTarget, $"El elemento '{g.name}' del globo no debe bloquear raycasts.");
                }
                Text texto = globoT.GetComponentInChildren<Text>(true);
                Assert.IsNotNull(texto);
                Assert.GreaterOrEqual(texto.fontSize, 18);

                // Al accionar de nuevo se cierra
                interaccion.Interact();
                Assert.IsFalse(InteriorLocalInteraccion.GloboAbierto, "Al accionar de nuevo debe cerrarse el globo.");

                // Al abrir y pasar 4 segundos se cierra solo
                interaccion.Interact();
                Assert.IsTrue(InteriorLocalInteraccion.GloboAbierto);
                InteriorLocalInteraccion.ActualizarGloboPorTiempo(Time.unscaledTime + 4.1f);
                Assert.IsFalse(InteriorLocalInteraccion.GloboAbierto, "El globo debe cerrarse tras 4 segundos.");
            }
            finally
            {
                InteriorLocalInteraccion.OcultarGlobo();
            }
        }

        [Test]
        public void Muebles_DesdePieSpriteYColisionadorAnchoCero_Funcionan()
        {
            var datos = new InteriorLocalDatos
            {
                id = "prueba_mueble_sin_choque",
                nombre = "Prueba Mueble",
                anchoPx = 256f,
                altoPx = 256f,
                entradaX = 128f,
                entradaY = 40f,
                salida = new InteriorRectanguloDatos { x = 100f, y = 0f, ancho = 56f, alto = 16f },
                muebles = new List<InteriorMuebleDatos>
                {
                    new InteriorMuebleDatos
                    {
                        sprite = "Interiores/mueble_inexistente_test",
                        x = 64f,
                        pieY = 120f,
                        desdePieSprite = 14f,
                        colisionador = new InteriorRectanguloDatos { x = 0f, y = 0f, ancho = 0f, alto = 20f }
                    }
                }
            };

            Assert.IsTrue(InteriorLocalCatalogo.Validar(datos, out string error), error);

            var padre = new GameObject("ContenedorPrueba");
            SceneManager.MoveGameObjectToScene(padre, _testScene);
            GameObject root = InteriorLocalConstructor.Construir(datos, padre.transform);
            Assert.IsNotNull(root);

            Transform muebles = root.transform.Find("Muebles");
            Assert.IsNotNull(muebles);
            Assert.AreEqual(1, muebles.childCount);
            Assert.AreEqual(0, muebles.GetChild(0).GetComponentsInChildren<BoxCollider2D>(true).Length,
                "Un mueble con colisionador ancho 0 no debe generar BoxCollider2D.");
        }

        private static bool PuntoLibreDeObstaculos(InteriorLocalDatos datos, float cx, float cy, float margen)
        {
            if (cx - margen < 0f || cx + margen > datos.anchoPx ||
                cy - margen < 0f || cy + margen > datos.altoPx)
            {
                return false;
            }

            if (datos.muros != null)
            {
                for (int i = 0; i < datos.muros.Count; i++)
                {
                    InteriorRectanguloDatos r = datos.muros[i];
                    if (r != null && CajaSolapaRect(cx, cy, margen, r.x, r.y, r.ancho, r.alto))
                        return false;
                }
            }

            if (datos.muebles != null)
            {
                for (int i = 0; i < datos.muebles.Count; i++)
                {
                    InteriorMuebleDatos m = datos.muebles[i];
                    if (m != null && m.colisionador != null && m.colisionador.ancho > 0f && m.colisionador.alto > 0f)
                    {
                        float rx = m.x + m.colisionador.x;
                        float ry = m.pieY + m.colisionador.y;
                        if (CajaSolapaRect(cx, cy, margen, rx, ry, m.colisionador.ancho, m.colisionador.alto))
                            return false;
                    }
                }
            }

            return true;
        }

        private static bool CajaSolapaRect(float cx, float cy, float margen, float rx, float ry, float rw, float rh)
        {
            return (cx + margen) > rx &&
                   (cx - margen) < (rx + rw) &&
                   (cy + margen) > ry &&
                   (cy - margen) < (ry + rh);
        }
    }
}
#endif
