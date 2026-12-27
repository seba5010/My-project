#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VillaDelChef.Characters;
using VillaDelChef.URBAN.Interiores;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_PASOS_INTERIOR")]
    public sealed class PasosInteriorEditModeTests
    {
        private Scene _testScene;

        [SetUp]
        public void SetUp()
        {
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("PasosInteriorEditModeTests");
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
        public void SalidaCero_ConUnPaso_EsValida()
        {
            const string json = @"{
                ""id"": ""piso_2"",
                ""nombre"": ""Segundo Piso"",
                ""anchoPx"": 320,
                ""altoPx"": 256,
                ""entradaX"": 160,
                ""entradaY"": 64,
                ""salida"": { ""x"": 0, ""y"": 256, ""ancho"": 0, ""alto"": 0 },
                ""pasos"": [
                    { ""id"": ""bajar"", ""x"": 160, ""y"": 64, ""radio"": 26, ""destino"": ""piso_1"", ""destinoPaso"": """", ""texto"": ""Bajar"", ""llegadaX"": 160, ""llegadaY"": 64 }
                ]
            }";

            InteriorLocalDatos datos = InteriorLocalCatalogo.CargarDesdeJson(json, "piso_2");
            Assert.IsNotNull(datos);
            Assert.IsNotNull(datos.pasos);
            Assert.AreEqual(1, datos.pasos.Count);
        }

        [Test]
        public void SalidaCero_SinPasos_EsRechazada()
        {
            const string json = @"{
                ""id"": ""sin_salida_ni_pasos"",
                ""nombre"": ""Cerrado"",
                ""anchoPx"": 320,
                ""altoPx"": 256,
                ""entradaX"": 160,
                ""entradaY"": 64,
                ""salida"": { ""x"": 0, ""y"": 256, ""ancho"": 0, ""alto"": 0 }
            }";

            LogAssert.Expect(LogType.Warning, new Regex(".*"));
            InteriorLocalDatos datos = InteriorLocalCatalogo.CargarDesdeJson(json, "sin_salida_ni_pasos");
            Assert.IsNull(datos);
        }

        [Test]
        public void PasosInvalidos_IdsRepetidosRadioCeroDestinoVacioYLlegadaEnMuro_SonRechazados()
        {
            const string jsonIdsRepetidos = @"{
                ""id"": ""local_a"",
                ""anchoPx"": 320, ""altoPx"": 256,
                ""entradaX"": 160, ""entradaY"": 64,
                ""salida"": { ""x"": 140, ""y"": 0, ""ancho"": 40, ""alto"": 16 },
                ""pasos"": [
                    { ""id"": ""p1"", ""x"": 60, ""y"": 80, ""radio"": 24, ""destino"": ""local_b"", ""llegadaX"": 60, ""llegadaY"": 80 },
                    { ""id"": ""P1"", ""x"": 120, ""y"": 80, ""radio"": 24, ""destino"": ""local_c"", ""llegadaX"": 120, ""llegadaY"": 80 }
                ]
            }";
            LogAssert.Expect(LogType.Warning, new Regex(".*"));
            Assert.IsNull(InteriorLocalCatalogo.CargarDesdeJson(jsonIdsRepetidos, "ids_repetidos"));

            const string jsonRadioCero = @"{
                ""id"": ""local_a"",
                ""anchoPx"": 320, ""altoPx"": 256,
                ""entradaX"": 160, ""entradaY"": 64,
                ""salida"": { ""x"": 140, ""y"": 0, ""ancho"": 40, ""alto"": 16 },
                ""pasos"": [
                    { ""id"": ""p1"", ""x"": 60, ""y"": 80, ""radio"": 0, ""destino"": ""local_b"", ""llegadaX"": 60, ""llegadaY"": 80 }
                ]
            }";
            LogAssert.Expect(LogType.Warning, new Regex(".*"));
            Assert.IsNull(InteriorLocalCatalogo.CargarDesdeJson(jsonRadioCero, "radio_cero"));

            const string jsonDestinoVacio = @"{
                ""id"": ""local_a"",
                ""anchoPx"": 320, ""altoPx"": 256,
                ""entradaX"": 160, ""entradaY"": 64,
                ""salida"": { ""x"": 140, ""y"": 0, ""ancho"": 40, ""alto"": 16 },
                ""pasos"": [
                    { ""id"": ""p1"", ""x"": 60, ""y"": 80, ""radio"": 24, ""destino"": """", ""llegadaX"": 60, ""llegadaY"": 80 }
                ]
            }";
            LogAssert.Expect(LogType.Warning, new Regex(".*"));
            Assert.IsNull(InteriorLocalCatalogo.CargarDesdeJson(jsonDestinoVacio, "destino_vacio"));

            const string jsonLlegadaEnMuro = @"{
                ""id"": ""local_a"",
                ""anchoPx"": 320, ""altoPx"": 256,
                ""entradaX"": 160, ""entradaY"": 64,
                ""salida"": { ""x"": 140, ""y"": 0, ""ancho"": 40, ""alto"": 16 },
                ""muros"": [
                    { ""x"": 0, ""y"": 200, ""ancho"": 320, ""alto"": 56 }
                ],
                ""pasos"": [
                    { ""id"": ""p1"", ""x"": 60, ""y"": 80, ""radio"": 24, ""destino"": ""local_b"", ""llegadaX"": 80, ""llegadaY"": 220 }
                ]
            }";
            LogAssert.Expect(LogType.Warning, new Regex(".*"));
            Assert.IsNull(InteriorLocalCatalogo.CargarDesdeJson(jsonLlegadaEnMuro, "llegada_en_muro"));
        }

        [Test]
        public void JsonViejoSinPasos_SigueValidoYListaNoEsNula()
        {
            const string jsonViejo = @"{
                ""id"": ""local_viejo"",
                ""nombre"": ""Local Clásico"",
                ""anchoPx"": 320,
                ""altoPx"": 256,
                ""entradaX"": 160,
                ""entradaY"": 40,
                ""salida"": { ""x"": 140, ""y"": 0, ""ancho"": 40, ""alto"": 16 }
            }";

            InteriorLocalDatos datos = InteriorLocalCatalogo.CargarDesdeJson(jsonViejo, "local_viejo");
            Assert.IsNotNull(datos);
            Assert.IsNotNull(datos.pasos, "La lista pasos nunca debe quedar null.");
            Assert.AreEqual(0, datos.pasos.Count);
        }

        [Test]
        public void Recorrido_DestinoPasoExplicito_UsaLlegadaDelPasoDestino()
        {
            InteriorLocalDatos origen = InteriorLocalCatalogo.CargarDesdeJson(@"{
                ""id"": ""pasillo"",
                ""anchoPx"": 640, ""altoPx"": 320,
                ""entradaX"": 320, ""entradaY"": 40,
                ""salida"": { ""x"": 300, ""y"": 0, ""ancho"": 40, ""alto"": 16 },
                ""pasos"": [
                    { ""id"": ""ir_sala"", ""x"": 100, ""y"": 200, ""radio"": 26, ""destino"": ""sala"", ""destinoPaso"": ""puerta_sur"", ""texto"": ""Entrar"", ""llegadaX"": 100, ""llegadaY"": 180 }
                ]
            }");

            InteriorLocalDatos destino = InteriorLocalCatalogo.CargarDesdeJson(@"{
                ""id"": ""sala"",
                ""anchoPx"": 400, ""altoPx"": 320,
                ""entradaX"": 50, ""entradaY"": 50,
                ""salida"": { ""x"": 0, ""y"": 320, ""ancho"": 0, ""alto"": 0 },
                ""pasos"": [
                    { ""id"": ""puerta_sur"", ""x"": 200, ""y"": 20, ""radio"": 24, ""destino"": ""@volver"", ""texto"": ""Salir"", ""llegadaX"": 200, ""llegadaY"": 48 }
                ]
            }");

            var mapa = new Dictionary<string, InteriorLocalDatos>(StringComparer.OrdinalIgnoreCase)
            {
                { origen.id, origen },
                { destino.id, destino }
            };

            var recorrido = new RecorridoInterior();
            ResultadoPasoInterior res = recorrido.ResolverYAvanzar(origen, "ir_sala", id => mapa.TryGetValue(id, out var d) ? d : null);

            Assert.IsTrue(res.Valido);
            Assert.IsFalse(res.SalirALaCiudad);
            Assert.AreSame(destino, res.DatosDestino);
            Assert.AreEqual(200f, res.LlegadaPx.x, 0.01f);
            Assert.AreEqual(48f, res.LlegadaPx.y, 0.01f);
        }

        [Test]
        public void Recorrido_DestinoPasoVacio_EncuentraPasoDeVuelta()
        {
            InteriorLocalDatos patio = InteriorLocalCatalogo.CargarDesdeJson(@"{
                ""id"": ""patio"",
                ""anchoPx"": 640, ""altoPx"": 480,
                ""entradaX"": 320, ""entradaY"": 40,
                ""salida"": { ""x"": 300, ""y"": 0, ""ancho"": 40, ""alto"": 16 },
                ""pasos"": [
                    { ""id"": ""escala"", ""x"": 500, ""y"": 400, ""radio"": 30, ""destino"": ""piso2"", ""destinoPaso"": """", ""texto"": ""Subir"", ""llegadaX"": 500, ""llegadaY"": 380 }
                ]
            }");

            InteriorLocalDatos piso2 = InteriorLocalCatalogo.CargarDesdeJson(@"{
                ""id"": ""piso2"",
                ""anchoPx"": 640, ""altoPx"": 320,
                ""entradaX"": 100, ""entradaY"": 100,
                ""salida"": { ""x"": 0, ""y"": 320, ""ancho"": 0, ""alto"": 0 },
                ""pasos"": [
                    { ""id"": ""bajar"", ""x"": 580, ""y"": 200, ""radio"": 30, ""destino"": ""patio"", ""destinoPaso"": ""escala"", ""texto"": ""Bajar"", ""llegadaX"": 580, ""llegadaY"": 170 }
                ]
            }");

            var mapa = new Dictionary<string, InteriorLocalDatos>(StringComparer.OrdinalIgnoreCase)
            {
                { patio.id, patio },
                { piso2.id, piso2 }
            };

            var recorrido = new RecorridoInterior();
            ResultadoPasoInterior res = recorrido.ResolverYAvanzar(patio, "escala", id => mapa.TryGetValue(id, out var d) ? d : null);

            Assert.IsTrue(res.Valido);
            Assert.AreSame(piso2, res.DatosDestino);
            Assert.AreEqual(580f, res.LlegadaPx.x, 0.01f);
            Assert.AreEqual(170f, res.LlegadaPx.y, 0.01f);
        }

        [Test]
        public void Recorrido_Volver_RegresaAPuertaCorrecta_TerceraYQuintaPuerta()
        {
            InteriorLocalDatos pasillo = InteriorLocalCatalogo.CargarDesdeJson(@"{
                ""id"": ""pasillo"",
                ""anchoPx"": 1088, ""altoPx"": 432,
                ""entradaX"": 1000, ""entradaY"": 200,
                ""salida"": { ""x"": 0, ""y"": 432, ""ancho"": 0, ""alto"": 0 },
                ""pasos"": [
                    { ""id"": ""sala1"", ""x"": 91, ""y"": 268, ""radio"": 26, ""destino"": ""sala"", ""destinoPaso"": ""puerta"", ""texto"": ""Sala 1"", ""llegadaX"": 91, ""llegadaY"": 246 },
                    { ""id"": ""sala2"", ""x"": 257, ""y"": 268, ""radio"": 26, ""destino"": ""sala"", ""destinoPaso"": ""puerta"", ""texto"": ""Sala 2"", ""llegadaX"": 257, ""llegadaY"": 246 },
                    { ""id"": ""sala3"", ""x"": 423, ""y"": 268, ""radio"": 26, ""destino"": ""sala"", ""destinoPaso"": ""puerta"", ""texto"": ""Sala 3"", ""llegadaX"": 423, ""llegadaY"": 246 },
                    { ""id"": ""sala4"", ""x"": 589, ""y"": 268, ""radio"": 26, ""destino"": ""sala"", ""destinoPaso"": ""puerta"", ""texto"": ""Sala 4"", ""llegadaX"": 589, ""llegadaY"": 246 },
                    { ""id"": ""sala5"", ""x"": 755, ""y"": 268, ""radio"": 26, ""destino"": ""sala"", ""destinoPaso"": ""puerta"", ""texto"": ""Sala 5"", ""llegadaX"": 755, ""llegadaY"": 246 },
                    { ""id"": ""sala6"", ""x"": 921, ""y"": 268, ""radio"": 26, ""destino"": ""sala"", ""destinoPaso"": ""puerta"", ""texto"": ""Sala 6"", ""llegadaX"": 921, ""llegadaY"": 246 }
                ]
            }");

            InteriorLocalDatos sala = InteriorLocalCatalogo.CargarDesdeJson(@"{
                ""id"": ""sala"",
                ""anchoPx"": 704, ""altoPx"": 512,
                ""entradaX"": 96, ""entradaY"": 40,
                ""salida"": { ""x"": 0, ""y"": 512, ""ancho"": 0, ""alto"": 0 },
                ""pasos"": [
                    { ""id"": ""puerta"", ""x"": 96, ""y"": 16, ""radio"": 24, ""destino"": ""@volver"", ""destinoPaso"": """", ""texto"": ""Salir"", ""llegadaX"": 96, ""llegadaY"": 40 }
                ]
            }");

            var mapa = new Dictionary<string, InteriorLocalDatos>(StringComparer.OrdinalIgnoreCase)
            {
                { pasillo.id, pasillo },
                { sala.id, sala }
            };
            InteriorLocalDatos Cargar(string id) => mapa.TryGetValue(id, out var d) ? d : null;

            var recorrido = new RecorridoInterior();

            // Entrar por la tercera puerta (sala3) y volver
            ResultadoPasoInterior entrar3 = recorrido.ResolverYAvanzar(pasillo, "sala3", Cargar);
            Assert.IsTrue(entrar3.Valido);
            Assert.AreSame(sala, entrar3.DatosDestino);
            Assert.AreEqual(1, recorrido.Profundidad);

            ResultadoPasoInterior volver3 = recorrido.ResolverYAvanzar(sala, "puerta", Cargar);
            Assert.IsTrue(volver3.Valido);
            Assert.IsFalse(volver3.SalirALaCiudad);
            Assert.AreSame(pasillo, volver3.DatosDestino);
            Assert.AreEqual(423f, volver3.LlegadaPx.x, 0.01f);
            Assert.AreEqual(246f, volver3.LlegadaPx.y, 0.01f);
            Assert.AreEqual(0, recorrido.Profundidad);

            // Entrar por la quinta puerta (sala5) y volver
            ResultadoPasoInterior entrar5 = recorrido.ResolverYAvanzar(pasillo, "sala5", Cargar);
            Assert.IsTrue(entrar5.Valido);
            Assert.AreSame(sala, entrar5.DatosDestino);

            ResultadoPasoInterior volver5 = recorrido.ResolverYAvanzar(sala, "puerta", Cargar);
            Assert.IsTrue(volver5.Valido);
            Assert.AreSame(pasillo, volver5.DatosDestino);
            Assert.AreEqual(755f, volver5.LlegadaPx.x, 0.01f);
            Assert.AreEqual(246f, volver5.LlegadaPx.y, 0.01f);
        }

        [Test]
        public void Recorrido_VolverConPilaVacia_PideSalirALaCiudad()
        {
            InteriorLocalDatos sala = InteriorLocalCatalogo.CargarDesdeJson(@"{
                ""id"": ""sala_directa"",
                ""anchoPx"": 320, ""altoPx"": 256,
                ""entradaX"": 96, ""entradaY"": 40,
                ""salida"": { ""x"": 0, ""y"": 256, ""ancho"": 0, ""alto"": 0 },
                ""pasos"": [
                    { ""id"": ""puerta"", ""x"": 96, ""y"": 16, ""radio"": 24, ""destino"": ""@volver"", ""texto"": ""Salir"", ""llegadaX"": 96, ""llegadaY"": 40 }
                ]
            }");

            var recorrido = new RecorridoInterior();
            ResultadoPasoInterior res = recorrido.ResolverYAvanzar(sala, "puerta", _ => null);

            Assert.IsTrue(res.Valido);
            Assert.IsTrue(res.SalirALaCiudad);
            Assert.AreEqual(0, recorrido.Profundidad);
        }

        [Test]
        public void Constructor_CreaObjetoPorPasoConRadioCorrecto_YDisparaPasoPedido()
        {
            InteriorLocalDatos datos = InteriorLocalCatalogo.CargarDesdeJson(@"{
                ""id"": ""edificio_prueba"",
                ""anchoPx"": 512, ""altoPx"": 384,
                ""entradaX"": 256, ""entradaY"": 40,
                ""salida"": { ""x"": 230, ""y"": 0, ""ancho"": 52, ""alto"": 14 },
                ""pasos"": [
                    { ""id"": ""escala"", ""x"": 128, ""y"": 192, ""radio"": 32, ""destino"": ""piso_2"", ""texto"": ""Subir"", ""llegadaX"": 128, ""llegadaY"": 160 },
                    { ""id"": ""cancha"", ""x"": 384, ""y"": 192, ""radio"": 24, ""destino"": ""cancha_1"", ""texto"": ""Ir"", ""llegadaX"": 384, ""llegadaY"": 160 }
                ]
            }");

            var padre = new GameObject("ContenedorPrueba");
            SceneManager.MoveGameObjectToScene(padre, _testScene);

            GameObject root = InteriorLocalConstructor.Construir(datos, padre.transform);
            Assert.IsNotNull(root);

            Transform pasosT = root.transform.Find("Pasos");
            Assert.IsNotNull(pasosT);
            Assert.AreEqual(2, pasosT.childCount);

            Transform paso0 = pasosT.Find("Paso_escala");
            Assert.IsNotNull(paso0);
            CircleCollider2D col0 = paso0.GetComponent<CircleCollider2D>();
            Assert.IsNotNull(col0);
            Assert.IsTrue(col0.isTrigger);
            Assert.AreEqual(32f / InteriorLocalCatalogo.PxPorCasilla, col0.radius, 0.001f);

            Transform paso1 = pasosT.Find("Paso_cancha");
            Assert.IsNotNull(paso1);
            CircleCollider2D col1 = paso1.GetComponent<CircleCollider2D>();
            Assert.IsNotNull(col1);
            Assert.IsTrue(col1.isTrigger);
            Assert.AreEqual(24f / InteriorLocalCatalogo.PxPorCasilla, col1.radius, 0.001f);

            InteriorLocalInteraccion inter = paso0.GetComponent<InteriorLocalInteraccion>();
            Assert.IsNotNull(inter);

            string localRecibido = null;
            string pasoRecibido = null;
            void OnPasoPedido(string idLocal, string idPaso)
            {
                localRecibido = idLocal;
                pasoRecibido = idPaso;
            }

            InteriorLocalInteraccion.PasoPedido += OnPasoPedido;
            try
            {
                inter.Interact();
                Assert.AreEqual("edificio_prueba", localRecibido);
                Assert.AreEqual("escala", pasoRecibido);
            }
            finally
            {
                InteriorLocalInteraccion.PasoPedido -= OnPasoPedido;
            }
        }

        [Test]
        public void ResourcesInteriores_DestinosYDestinoPasoExisten()
        {
            TextAsset[] jsons = Resources.LoadAll<TextAsset>("Interiores");
            if (jsons == null || jsons.Length == 0)
            {
                Assert.Pass("No hay archivos JSON en Resources/Interiores.");
                return;
            }

            var porId = new Dictionary<string, InteriorLocalDatos>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < jsons.Length; i++)
            {
                TextAsset asset = jsons[i];
                if (asset == null || string.IsNullOrWhiteSpace(asset.text)) continue;
                InteriorLocalDatos datos = InteriorLocalCatalogo.CargarDesdeJson(asset.text, asset.name);
                Assert.IsNotNull(datos, $"El interior '{asset.name}' en Resources/Interiores debe validar.");
                porId[datos.id.Trim()] = datos;
            }

            foreach (var kvp in porId)
            {
                InteriorLocalDatos origen = kvp.Value;
                if (origen.pasos == null || origen.pasos.Count == 0) continue;

                for (int i = 0; i < origen.pasos.Count; i++)
                {
                    InteriorPasoDatos paso = origen.pasos[i];
                    if (paso == null || string.IsNullOrWhiteSpace(paso.destino)) continue;

                    string dest = paso.destino.Trim();
                    if (string.Equals(dest, RecorridoInterior.DestinoVolver, StringComparison.OrdinalIgnoreCase))
                        continue;

                    Assert.IsTrue(porId.TryGetValue(dest, out InteriorLocalDatos destino),
                        $"El paso '{paso.id}' de '{origen.id}' apunta a '{dest}', pero no existe en Resources/Interiores.");

                    if (!string.IsNullOrWhiteSpace(paso.destinoPaso))
                    {
                        string dp = paso.destinoPaso.Trim();
                        bool existePasoDestino = destino.pasos != null && destino.pasos.Exists(p =>
                            p != null && !string.IsNullOrWhiteSpace(p.id) &&
                            string.Equals(p.id.Trim(), dp, StringComparison.OrdinalIgnoreCase));

                        Assert.IsTrue(existePasoDestino,
                            $"El paso '{paso.id}' de '{origen.id}' pide destinoPaso '{dp}' en '{destino.id}', pero no existe.");
                    }
                }
            }
        }

        [Test]
        public void PlayerController_Start_RespetaLimitesPropios_YPisaLosPorDefectoCuandoNoHay()
        {
            MethodInfo startMethod = typeof(PlayerController).GetMethod(
                "Start",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(startMethod, "PlayerController.Start debe existir.");

            // Caso 1: con FijarLimitesCaminata, Start no debe sobrescribir los límites propios aunque walkBoundsMax.x < 70
            var goPropio = new GameObject("PlayerLimitesPropios");
            SceneManager.MoveGameObjectToScene(goPropio, _testScene);
            var pcPropio = goPropio.AddComponent<PlayerController>();
            var minPropio = new Vector2(-1f, -31f);
            var maxPropio = new Vector2(21f, 1f);
            pcPropio.FijarLimitesCaminata(minPropio, maxPropio);
            startMethod.Invoke(pcPropio, null);

            Assert.AreEqual(minPropio, pcPropio.walkBoundsMin,
                "Start() no debe pisar walkBoundsMin cuando FijarLimitesCaminata fue llamado.");
            Assert.AreEqual(maxPropio, pcPropio.walkBoundsMax,
                "Start() no debe pisar walkBoundsMax cuando FijarLimitesCaminata fue llamado.");

            // Destruir el primero para no interferir con el singleton Instance
            UnityEngine.Object.DestroyImmediate(goPropio);

            // Caso 2: sin FijarLimitesCaminata y walkBoundsMax.x < 70, Start restaura los límites por defecto
            var goDefecto = new GameObject("PlayerLimitesDefecto");
            SceneManager.MoveGameObjectToScene(goDefecto, _testScene);
            var pcDefecto = goDefecto.AddComponent<PlayerController>();
            pcDefecto.walkBoundsMin = new Vector2(-5f, -5f);
            pcDefecto.walkBoundsMax = new Vector2(10f, 10f);
            startMethod.Invoke(pcDefecto, null);

            Assert.AreEqual(new Vector2(-13.5f, -21.5f), pcDefecto.walkBoundsMin,
                "Start() debe restaurar walkBoundsMin por defecto cuando no hay límites propios.");
            Assert.AreEqual(new Vector2(73.5f, 41.5f), pcDefecto.walkBoundsMax,
                "Start() debe restaurar walkBoundsMax por defecto cuando no hay límites propios.");
        }
    }
}
#endif
