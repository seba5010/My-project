#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Network.Modes;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.Core.Editor
{
    [TestFixture]
    public class CieloCerroEditModeTests
    {
        private readonly List<GameObject> _creados = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            for (int i = _creados.Count - 1; i >= 0; i--)
            {
                if (_creados[i] != null) UnityEngine.Object.DestroyImmediate(_creados[i]);
            }
            _creados.Clear();
        }

        private RectTransform CrearMundo()
        {
            var go = new GameObject("MundoTest", typeof(RectTransform));
            _creados.Add(go);
            return go.GetComponent<RectTransform>();
        }

        private static Sprite CargarPieza(string nombre) => Resources.Load<Sprite>("UI/VS/" + nombre);

        private static int ContarCuadrosTira(string nombre, int anchoCuadro)
        {
            Texture2D tex = Resources.Load<Texture2D>("UI/VS/" + nombre);
            Assert.IsNotNull(tex, $"Falta UI/VS/{nombre}");
            return tex.width / anchoCuadro;
        }

        [Test]
        public void ExistenLos11DibujosConSusCuadros()
        {
            string[] sueltos1600 =
            {
                "cerro_noche_cielo",
                "cerro_dia_cielo",
                "cerro_noche_frente",
                "cerro_dia_frente"
            };
            foreach (string nombre in sueltos1600)
            {
                Sprite s = CargarPieza(nombre);
                Assert.IsNotNull(s, $"Falta UI/VS/{nombre}");
                Assert.AreEqual(1600, s.texture.width, $"Ancho inesperado en {nombre}");
            }

            Assert.AreEqual(400, CargarPieza("cerro_noche_cielo").texture.height);
            Assert.AreEqual(400, CargarPieza("cerro_dia_cielo").texture.height);
            Assert.AreEqual(760, CargarPieza("cerro_noche_frente").texture.height);
            Assert.AreEqual(760, CargarPieza("cerro_dia_frente").texture.height);

            Assert.AreEqual(4, ContarCuadrosTira("fx_lunas", 102), "fx_lunas debe tener 4 cuadros");
            Assert.AreEqual(2, ContarCuadrosTira("fx_sol", 138), "fx_sol debe tener 2 cuadros");
            Assert.AreEqual(3, ContarCuadrosTira("fx_nubes_dia", 330), "fx_nubes_dia debe tener 3 cuadros");
            Assert.AreEqual(3, ContarCuadrosTira("fx_nubes_noche", 330), "fx_nubes_noche debe tener 3 cuadros");
            Assert.AreEqual(4, ContarCuadrosTira("fx_estrella", 27), "fx_estrella debe tener 4 cuadros");
            Assert.AreEqual(6, ContarCuadrosTira("fx_fugaz", 192), "fx_fugaz debe tener 6 cuadros");
            Assert.AreEqual(4, ContarCuadrosTira("fx_condor", 108), "fx_condor debe tener 4 cuadros");
        }

        [Test]
        public void IndiceLuna_PorRondaYFueraDeRango()
        {
            Assert.AreEqual(0, CieloCerro.IndiceLuna(1));
            Assert.AreEqual(1, CieloCerro.IndiceLuna(2));
            Assert.AreEqual(2, CieloCerro.IndiceLuna(3));
            Assert.AreEqual(3, CieloCerro.IndiceLuna(4));

            Assert.AreEqual(0, CieloCerro.IndiceLuna(0));
            Assert.AreEqual(0, CieloCerro.IndiceLuna(-10));
            Assert.AreEqual(3, CieloCerro.IndiceLuna(5));
            Assert.AreEqual(3, CieloCerro.IndiceLuna(99));
        }

        [Test]
        public void PosicionesLunaYSol_CoincidenConContratoV3()
        {
            Assert.AreEqual(new Vector2(830f, 212f), CieloCerro.PosicionLunaPx(1));
            Assert.AreEqual(new Vector2(915f, 206f), CieloCerro.PosicionLunaPx(2));
            Assert.AreEqual(new Vector2(1060f, 212f), CieloCerro.PosicionLunaPx(3));
            Assert.AreEqual(new Vector2(915f, 206f), CieloCerro.PosicionLunaPx(4));

            Assert.AreEqual(new Vector2(330f, 212f), CieloCerro.PosicionSolPx(1));
            Assert.AreEqual(new Vector2(900f, 186f), CieloCerro.PosicionSolPx(2));
            Assert.AreEqual(new Vector2(1290f, 212f), CieloCerro.PosicionSolPx(3));
            Assert.AreEqual(new Vector2(1290f, 225f), CieloCerro.PosicionSolPx(4));
        }

        [Test]
        public void Lunas_ConCamaraDePelea_QuedanDentroDePantallaYDebajoDeBarras()
        {
            const float zoomCamara = 1.10f;
            const float desplazamientoArriba = 23f;
            const float altoPantalla = 1080f;
            const float anchoPantalla = 1920f;
            const float altoBarrasArriba = 170f;
            float mitadAlto = altoPantalla * 0.5f;
            float mitadAncho = anchoPantalla * 0.5f;

            for (int ronda = 1; ronda <= 4; ronda++)
            {
                Vector2 posPx = CieloCerro.PosicionLunaPx(ronda);
                Vector2 posUi = CieloCerro.PxAInterfaz(posPx.x, posPx.y);
                float xPantalla = posUi.x * zoomCamara;
                float yPantalla = posUi.y * zoomCamara + desplazamientoArriba;
                float distanciaDesdeArriba = mitadAlto - yPantalla;

                Assert.GreaterOrEqual(xPantalla, -mitadAncho, $"Luna ronda {ronda} fuera por izquierda");
                Assert.LessOrEqual(xPantalla, mitadAncho, $"Luna ronda {ronda} fuera por derecha");
                Assert.GreaterOrEqual(yPantalla, -mitadAlto, $"Luna ronda {ronda} fuera por abajo");
                Assert.LessOrEqual(yPantalla, mitadAlto, $"Luna ronda {ronda} fuera por arriba");
                Assert.Greater(distanciaDesdeArriba, altoBarrasArriba,
                    $"Luna ronda {ronda} queda tapada por las barras superiores (distancia={distanciaDesdeArriba:0.0} px)");
            }
        }

        [Test]
        public void CieloYTinte_UsanCentroYTamanoRealDelSprite()
        {
            foreach (bool esDeDia in new[] { false, true })
            {
                RectTransform mundo = CrearMundo();
                CieloCerro cielo = CieloCerro.IntentarCrear(mundo, 12345, esDeDia, 4);
                Assert.IsNotNull(cielo);

                Sprite spriteCielo = CargarPieza(esDeDia ? "cerro_dia_cielo" : "cerro_noche_cielo");
                Vector2 centroEsperado = CieloCerro.PxAInterfaz(spriteCielo.rect.width * 0.5f, spriteCielo.rect.height * 0.5f);
                Vector2 tamEsperado = spriteCielo.rect.size * 2f;

                var rtCielo = (RectTransform)cielo.transform.Find("Cielo");
                var rtTinte = (RectTransform)cielo.transform.Find("TinteCielo");
                Assert.IsNotNull(rtCielo);
                Assert.IsNotNull(rtTinte);
                Assert.AreEqual(centroEsperado, rtCielo.anchoredPosition);
                Assert.AreEqual(tamEsperado, rtCielo.sizeDelta);
                Assert.AreEqual(centroEsperado, rtTinte.anchoredPosition);
                Assert.AreEqual(tamEsperado, rtTinte.sizeDelta);
            }
        }

        [Test]
        public void EstrellasYAntenas_CumplenRangoYExclusionDeLunas()
        {
            RectTransform mundo = CrearMundo();
            CieloCerro cielo = CieloCerro.IntentarCrear(mundo, 12345, false, 1);
            Assert.IsNotNull(cielo);

            int estrellas = 0;
            for (int i = 0; i < 70; i++)
            {
                Transform t = cielo.transform.Find("Estrella_" + i);
                Assert.IsNotNull(t, $"Falta Estrella_{i}");
                estrellas++;

                Vector2 ui = ((RectTransform)t).anchoredPosition;
                float px = (ui.x + 1600f) * 0.5f;
                float py = (720f - ui.y) * 0.5f;
                Assert.GreaterOrEqual(py, 8f, $"Estrella_{i} bajo py 8");
                Assert.LessOrEqual(py, 238f, $"Estrella_{i} sobre py 238");

                for (int ronda = 1; ronda <= 4; ronda++)
                {
                    Vector2 luna = CieloCerro.PosicionLunaPx(ronda);
                    float dist = Vector2.Distance(new Vector2(px, py), luna);
                    Assert.GreaterOrEqual(dist, 66f - 0.01f, $"Estrella_{i} demasiado cerca de luna ronda {ronda}: {dist:0.0} px");
                }
            }
            Assert.AreEqual(70, estrellas);
            Assert.IsNull(cielo.transform.Find("Estrella_70"));

            var antena0 = (RectTransform)cielo.transform.Find("Antena_0");
            var antena1 = (RectTransform)cielo.transform.Find("Antena_1");
            Assert.AreEqual(CieloCerro.PxAInterfaz(1127f, 244f), antena0.anchoredPosition);
            Assert.AreEqual(CieloCerro.PxAInterfaz(1169f, 268f), antena1.anchoredPosition);

            var vela0 = (RectTransform)cielo.transform.Find("Vela_0");
            Assert.AreEqual(CieloCerro.PxAInterfaz(548f, 462f), vela0.anchoredPosition);
        }

        [Test]
        public void EsDeDia_EsDeterminista_YRepartidoEnSemillasDeCerro()
        {
            int[] fijas = { 0, 1, 42, -1, -98765, int.MinValue, int.MaxValue };
            foreach (int s in fijas)
            {
                Assert.AreEqual(EscenarioPelea.EsDeDia(s), EscenarioPelea.EsDeDia(s), $"EsDeDia debe ser determinista para {s}");
            }

            int cerros = 0;
            int dias = 0;
            for (int i = 0; i < 8000; i++)
            {
                if (EscenarioPelea.Elegir(i) != EscenarioVs.Cerro) continue;
                cerros++;
                if (EscenarioPelea.EsDeDia(i)) dias++;
            }

            Assert.Greater(cerros, 500);
            float porcentaje = dias * 100f / cerros;
            Assert.GreaterOrEqual(porcentaje, 35f, $"Porcentaje de día muy bajo: {porcentaje:0.00}%");
            Assert.LessOrEqual(porcentaje, 65f, $"Porcentaje de día muy alto: {porcentaje:0.00}%");
        }

        [Test]
        public void Elegir_NoCambioParaListaDeSemillas()
        {
            Assert.AreEqual(EscenarioVs.Cocina, EscenarioPelea.Elegir(0));
            Assert.AreEqual(EscenarioVs.Terminal, EscenarioPelea.Elegir(1));

            int[] semillas = { 0, 1, 2, 3, 7, 42, 999, -1, -42, 123456 };
            foreach (int s in semillas)
            {
                EscenarioVs esperado = EscenarioPelea.Elegir(s);
                Assert.AreEqual(esperado, EscenarioPelea.Elegir(s));
            }
        }

        [Test]
        public void AlCrearCielo_UnSoloJuegoDeObjetos_YAvanzarTiempoNoCreaMasHijos()
        {
            foreach (bool esDeDia in new[] { false, true })
            {
                RectTransform mundo = CrearMundo();
                CieloCerro cielo = CieloCerro.IntentarCrear(mundo, 12345, esDeDia, 1);
                Assert.IsNotNull(cielo, $"Debe crearse CieloCerro (esDeDia={esDeDia})");
                Assert.AreEqual(1, mundo.childCount);

                int hijosIniciales = cielo.transform.childCount;
                Assert.Greater(hijosIniciales, 0);

                for (int i = 0; i < 600; i++)
                    cielo.Avanzar(0.05f);

                cielo.CambiarRonda(4);
                for (int i = 0; i < 20; i++)
                    cielo.Avanzar(0.05f);

                Assert.AreEqual(1, mundo.childCount);
                Assert.AreEqual(hijosIniciales, cielo.transform.childCount, $"No deben crearse hijos nuevos al animar (esDeDia={esDeDia})");
            }
        }

        [Test]
        public void OtrosEscenarios_NoCreanCielo()
        {
            Type arenaType = typeof(CieloCerro).Assembly.GetType("VillaDelChef.UI.Multiplayer.ArenaPelea");
            Assert.IsNotNull(arenaType, "No se encontró el tipo internal ArenaPelea");
            ConstructorInfo arenaCtor = arenaType.GetConstructors()[0];
            MethodInfo escenarioMethod = arenaType.GetMethod("Escenario", BindingFlags.Instance | BindingFlags.Public);
            Assert.IsNotNull(escenarioMethod, "No se encontró el método Escenario en ArenaPelea");

            var hostGo = new GameObject("HostTest");
            _creados.Add(hostGo);
            var host = hostGo.AddComponent<CieloCerroHostStub>();

            foreach (EscenarioVs escenario in new[] { EscenarioVs.Cocina, EscenarioVs.Comedor, EscenarioVs.Plaza, EscenarioVs.Casino, EscenarioVs.Rio, EscenarioVs.Terminal })
            {
                RectTransform mundo = CrearMundo();
                object arena = arenaCtor.Invoke(new object[] { host, 12345, "camilo", "camilo", escenario, false, null, true });
                escenarioMethod.Invoke(arena, new object[] { mundo, 1 });
                Assert.IsNull(mundo.Find("CieloCerro"), $"{escenario} no debe crear CieloCerro");
                Assert.IsNull(mundo.GetComponentInChildren<CieloCerro>(true), $"{escenario} no debe tener componente CieloCerro");
            }
        }

        private sealed class CieloCerroHostStub : MonoBehaviour { }
    }
}
#endif
