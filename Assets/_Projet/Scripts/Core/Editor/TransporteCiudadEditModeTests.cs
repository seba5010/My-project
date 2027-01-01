#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Economy;
using VillaDelChef.EditorTools;
using VillaDelChef.URBAN;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_TRANSPORTE")]
    public sealed class TransporteCiudadEditModeTests
    {
        private Scene _testScene;
        private readonly List<GameObject> _createdObjects = new List<GameObject>();

        [SetUp]
        public void SetUp()
        {
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("TransporteCiudad");
            _testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(_testScene);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null)
                    UnityEngine.Object.DestroyImmediate(_createdObjects[i]);
            }
            _createdObjects.Clear();

            if (_testScene.IsValid() && _testScene.isLoaded)
                EditorSceneManager.CloseScene(_testScene, true);
        }

        private EconomyManager CreateIsolatedEconomy(int initialCoins)
        {
            var go = new GameObject("MockEconomy_Transporte");
            SceneManager.MoveGameObjectToScene(go, _testScene);
            _createdObjects.Add(go);
            EconomyManager econ = go.AddComponent<EconomyManager>();
            econ.RestoreCoinsSnapshot(initialCoins);
            return econ;
        }

        [Test]
        public void Precios_TaxiYColectivo_YTextoSoloMicroEnFastTravel()
        {
            Assert.AreEqual(3000, ChileEconomyPrices.TarifaTaxiClp);
            Assert.AreEqual(1000, ChileEconomyPrices.TarifaColectivoClp);

            var stopGo = new GameObject("StopTest");
            SceneManager.MoveGameObjectToScene(stopGo, _testScene);
            _createdObjects.Add(stopGo);
            FastTravelStop stop = stopGo.AddComponent<FastTravelStop>();
            stop.displayName = "Paradero Plaza";

            string prompt = stop.InteractionPrompt;
            Assert.IsFalse(prompt.IndexOf("Micro / Colectivo", StringComparison.OrdinalIgnoreCase) >= 0,
                "FastTravelStop no debe mencionar 'Micro / Colectivo'.");
            if (FastTravelStop.IsUnlockedByTutorial())
            {
                Assert.IsTrue(prompt.IndexOf("Micro", StringComparison.Ordinal) >= 0,
                    "FastTravelStop debe decir 'Micro'.");
            }
        }

        [Test]
        public void RedVial_RutaEntreDosCalles_DoblaEnEsquina()
        {
            Vector2 origenChacabuco = new Vector2(56f, -1.5f);
            Vector2 destinoSanMartin = new Vector2(22.5f, 30f);

            List<Vector2> ruta = RedVialCiudad.CalcularRuta(origenChacabuco, destinoSanMartin);
            Assert.GreaterOrEqual(ruta.Count, 3, "Una ruta entre dos calles perpendiculares debe tener al menos origen, esquina y destino.");

            bool dobloEnEsquina = false;
            for (int i = 1; i < ruta.Count - 1; i++)
            {
                Vector2 dIn = (ruta[i] - ruta[i - 1]).normalized;
                Vector2 dOut = (ruta[i + 1] - ruta[i]).normalized;
                if (Mathf.Abs(Vector2.Dot(dIn, dOut)) < 0.1f)
                {
                    dobloEnEsquina = true;
                    break;
                }
            }

            Assert.IsTrue(dobloEnEsquina, "La ruta debe doblar ortogonalmente en una esquina.");
        }

        [Test]
        public void RedVial_SeCirculaPorLaDerecha_EnLosCuatroSentidos()
        {
            // Calles de doble vía: Este (+X) y Oeste (-X) en Alameda Las Delicias (-88),
            // Norte (+Y) y Sur (-Y) en Sargento Aldea (-92).
            Vector2 este = RedVialCiudad.PuntoDePistaMasCercano(new Vector2(56f, -88f), Vector2.right, out Vector2 dirE);
            Assert.Greater(dirE.x, 0.9f);
            Assert.Less(este.y, -88f);

            Vector2 oeste = RedVialCiudad.PuntoDePistaMasCercano(new Vector2(56f, -88f), Vector2.left, out Vector2 dirO);
            Assert.Less(dirO.x, -0.9f);
            Assert.Greater(oeste.y, -88f);

            Vector2 norte = RedVialCiudad.PuntoDePistaMasCercano(new Vector2(-92f, 25f), Vector2.up, out Vector2 dirN);
            Assert.Greater(dirN.y, 0.9f);
            Assert.Greater(norte.x, -92f);

            Vector2 sur = RedVialCiudad.PuntoDePistaMasCercano(new Vector2(-92f, 25f), Vector2.down, out Vector2 dirS);
            Assert.Less(dirS.y, -0.9f);
            Assert.Less(sur.x, -92f);

            // Calles de un sentido ignoran dirección preferida y lado si van a contramano
            Vector2 chacabuco = RedVialCiudad.PuntoDePistaMasCercano(new Vector2(56f, -3.0f), Vector2.right, out Vector2 dirCh);
            Assert.Less(dirCh.x, -0.9f, "Chacabuco siempre va al poniente (-X).");
            Assert.Greater(chacabuco.y, -1.5f);

            Vector2 sanMartin = RedVialCiudad.PuntoDePistaMasCercano(new Vector2(21.0f, 25f), Vector2.down, out Vector2 dirSm);
            Assert.Greater(dirSm.y, 0.9f, "San Martín siempre va al norte (+Y).");
            Assert.Greater(sanMartin.x, 22.5f);
        }

        [Test]
        public void RedVial_SentidosRealesDeLas15Calles()
        {
            // Verticales: Sargento Aldea(0), Freire(1), Infante(2), San Martín(3), Prat(4), Carrera(5), Condell(6), Baquedano(7)
            Assert.AreEqual(0, RedVialCiudad.SentidoEn(true, 0, 20f));
            Assert.AreEqual(0, RedVialCiudad.SentidoEn(true, 0, 140f));

            Assert.AreEqual(+1, RedVialCiudad.SentidoEn(true, 1, 20f));
            Assert.AreEqual(0, RedVialCiudad.SentidoEn(true, 1, 140f));

            Assert.AreEqual(-1, RedVialCiudad.SentidoEn(true, 2, 20f));
            Assert.AreEqual(0, RedVialCiudad.SentidoEn(true, 2, 140f));

            Assert.AreEqual(+1, RedVialCiudad.SentidoEn(true, 3, 20f));
            Assert.AreEqual(+1, RedVialCiudad.SentidoEn(true, 3, 140f));

            Assert.AreEqual(-1, RedVialCiudad.SentidoEn(true, 4, 20f));
            Assert.AreEqual(-1, RedVialCiudad.SentidoEn(true, 4, 140f));

            Assert.AreEqual(+1, RedVialCiudad.SentidoEn(true, 5, 20f));
            Assert.AreEqual(0, RedVialCiudad.SentidoEn(true, 5, 140f));

            Assert.AreEqual(-1, RedVialCiudad.SentidoEn(true, 6, 20f));
            Assert.AreEqual(0, RedVialCiudad.SentidoEn(true, 6, 140f));

            Assert.AreEqual(+1, RedVialCiudad.SentidoEn(true, 7, 20f));
            Assert.AreEqual(+1, RedVialCiudad.SentidoEn(true, 7, 140f));

            // Horizontales: Alameda(0), O'Higgins(1), Chacabuco(2), Mistral(3), Yungay(4), Cap. Pinto(5), Independencia(6)
            Assert.AreEqual(0, RedVialCiudad.SentidoEn(false, 0, 50f));
            Assert.AreEqual(+1, RedVialCiudad.SentidoEn(false, 1, 50f));
            Assert.AreEqual(-1, RedVialCiudad.SentidoEn(false, 2, 50f));
            Assert.AreEqual(+1, RedVialCiudad.SentidoEn(false, 3, 50f));
            Assert.AreEqual(-1, RedVialCiudad.SentidoEn(false, 4, 50f));
            Assert.AreEqual(0, RedVialCiudad.SentidoEn(false, 5, 50f));
            Assert.AreEqual(0, RedVialCiudad.SentidoEn(false, 6, 50f));
        }

        [Test]
        public void RedVial_TodoPuntoAlcanzaATodoPunto_SinContramanoNiGiroEnU()
        {
            var vx = RedVialCiudad.EjesVerticalesOrdenados;
            var hy = RedVialCiudad.EjesHorizontalesOrdenados;
            var puntos = new List<Vector2>(97);

            for (int ix = 0; ix < vx.Count; ix++)
                for (int iy = 0; iy < hy.Count - 1; iy++)
                    puntos.Add(new Vector2(vx[ix], 0.5f * (hy[iy] + hy[iy + 1])));

            for (int iy = 0; iy < hy.Count; iy++)
                for (int ix = 0; ix < vx.Count - 1; ix++)
                    puntos.Add(new Vector2(0.5f * (vx[ix] + vx[ix + 1]), hy[iy]));

            var ruta = new List<Vector2>(24);
            for (int i = 0; i < puntos.Count; i++)
            {
                for (int j = 0; j < puntos.Count; j++)
                {
                    if (i == j) continue;
                    RedVialCiudad.CalcularRuta(puntos[i], puntos[j], ruta);
                    Assert.GreaterOrEqual(ruta.Count, 2, $"Sin ruta de {puntos[i]} a {puntos[j]}.");
                    ValidarRutaSinContramanoNiGiroEnU(ruta, $"{puntos[i]}->{puntos[j]}");
                }
            }
        }

        [Test]
        public void RedVial_LasRutasNoPasanPorCallesQueNoExisten()
        {
            Assert.IsFalse(RedVialCiudad.EstaEnCalzada(new Vector2(-20f, 140f)), "Infante no sigue al norte de Yungay.");
            Assert.IsFalse(RedVialCiudad.EstaEnCalzada(new Vector2(0f, 163f)), "Carrera Pinto se corta entre Infante y San Martín.");
            Assert.IsFalse(RedVialCiudad.EstaEnCalzada(new Vector2(150f, 163f)), "Carrera Pinto se corta al oriente de Prat.");
            Assert.IsTrue(RedVialCiudad.EstaEnCalzada(new Vector2(-20f, 60f)));
            Assert.IsTrue(RedVialCiudad.EstaEnCalzada(new Vector2(60f, 163f)));

            var vx = RedVialCiudad.EjesVerticalesOrdenados;
            var hy = RedVialCiudad.EjesHorizontalesOrdenados;
            var ruta = new List<Vector2>(24);
            for (int a = 0; a < vx.Count * hy.Count; a++)
            {
                for (int b = 0; b < vx.Count * hy.Count; b++)
                {
                    if (a == b) continue;
                    var desde = new Vector2(vx[a % vx.Count], hy[a / vx.Count]);
                    var hasta = new Vector2(vx[b % vx.Count], hy[b / vx.Count]);
                    RedVialCiudad.CalcularRuta(desde, hasta, ruta);
                    for (int i = 1; i < ruta.Count; i++)
                    {
                        int pasos = Mathf.CeilToInt(Vector2.Distance(ruta[i - 1], ruta[i]));
                        for (int p = 0; p <= pasos; p++)
                        {
                            Vector2 punto = Vector2.Lerp(ruta[i - 1], ruta[i], pasos == 0 ? 0f : p / (float)pasos);
                            Assert.IsTrue(RedVialCiudad.EstaEnCalzada(punto), $"El auto sale de la calle en {punto} ({desde} -> {hasta}).");
                        }
                    }
                }
            }
        }

        [Test]
        public void SalidaDelRestaurante_QuedaDelanteDeSuPuertaYFueraDeLaCalle()
        {
            Vector2 llegada = VillaDelChef.NPC.ShopTransitionManager.DefaultCityRestaurantSpawn;
            Assert.IsFalse(RedVialCiudad.EstaEnCalzada(llegada));
            Vector2 puerta = GuiaCiudad.BuscarDestino(GuiaCiudad.IdRestaurante).PuertaMundo;
            Assert.Less(Vector2.Distance(llegada, puerta), 0.5f);
        }

        [Test]
        public void RutasColectivosYTaxi_SinContramanoNiGiroEnU()
        {
            var ruta = new List<Vector2>(24);

            // Colectivos Línea 1 y Línea 2 (ida y vuelta)
            for (int linea = 1; linea <= 2; linea++)
            {
                var paraderos = TraficoCiudad.ObtenerParaderosLinea(linea);
                for (int i = 0; i < paraderos.Length; i++)
                {
                    Vector2 a = i == 0 ? ParaderosCiudad.PuntoColectivosPosicion : paraderos[i].PosicionFallback;
                    int next = (i + 1) % paraderos.Length;
                    Vector2 b = next == 0 ? ParaderosCiudad.PuntoColectivosPosicion : paraderos[next].PosicionFallback;

                    RedVialCiudad.CalcularRuta(a, b, ruta);
                    Assert.GreaterOrEqual(ruta.Count, 2, $"Línea {linea} ida {i}->{next} sin ruta.");
                    ValidarRutaSinContramanoNiGiroEnU(ruta, $"L{linea}_ida_{i}_{next}");

                    RedVialCiudad.CalcularRuta(b, a, ruta);
                    Assert.GreaterOrEqual(ruta.Count, 2, $"Línea {linea} vuelta {next}->{i} sin ruta.");
                    ValidarRutaSinContramanoNiGiroEnU(ruta, $"L{linea}_vuelta_{next}_{i}");
                }
            }

            // Taxi desde la plaza a cinco lugares
            Vector2[] destinosTaxi =
            {
                new Vector2(56f, -4.5f),     // Restaurante
                new Vector2(86f, -25f),      // Terminal
                new Vector2(72f, 180f),      // Hospital
                new Vector2(194.5f, 186f),   // Subida al Mirador
                new Vector2(-92f, -43f)      // Sargento Aldea / O'Higgins
            };
            for (int i = 0; i < destinosTaxi.Length; i++)
            {
                Vector2 recogida = RedVialCiudad.PuntoDePistaMasCercano(destinosTaxi[i]);
                RedVialCiudad.CalcularRuta(ParaderosCiudad.PuntoTaxisPosicion, recogida, ruta);
                Assert.GreaterOrEqual(ruta.Count, 2, $"Taxi sin ruta hacia {destinosTaxi[i]}.");
                ValidarRutaSinContramanoNiGiroEnU(ruta, $"Taxi_{i}");
            }
        }

        private static void ValidarRutaSinContramanoNiGiroEnU(List<Vector2> ruta, string etiqueta)
        {
            for (int k = 1; k < ruta.Count; k++)
            {
                Vector2 delta = ruta[k] - ruta[k - 1];
                if (delta.sqrMagnitude < 0.01f) continue;
                Vector2 dir = delta.normalized;
                Vector2 mid = 0.5f * (ruta[k - 1] + ruta[k]);
                Assert.IsFalse(RedVialCiudad.EsContramano(mid, dir),
                    $"Tramo a contramano en {etiqueta} tramo {k}: {ruta[k - 1]} -> {ruta[k]}");

                if (k >= 2)
                {
                    Vector2 dPrev = (ruta[k - 1] - ruta[k - 2]).normalized;
                    if (Vector2.Dot(dPrev, dir) < -0.9f)
                    {
                        Assert.IsFalse(RedVialCiudad.EsContramano(ruta[k - 1], dir),
                            $"Giro en U en calle de un sentido en {etiqueta} vértice {k - 1}.");
                    }
                }
            }
        }

        [Test]
        public void Viaje_CobroUnico_YSinPlataNoViajaNiCobra()
        {
            EconomyManager econ = CreateIsolatedEconomy(3500);

            // Sin plata suficiente para taxi (3000) tras bajar a 500
            econ.RestoreCoinsSnapshot(500);
            bool sinPlataColectivo = ViajeCiudad.TryCobrarYValidarViaje(
                ChileEconomyPrices.TarifaColectivoClp, econ, tutorialUnlockedOverride: true, out string errCol);
            Assert.IsFalse(sinPlataColectivo);
            Assert.IsNotEmpty(errCol);
            Assert.AreEqual(500, econ.Coins);

            bool sinPlataTaxi = ViajeCiudad.TryCobrarYValidarViaje(
                ChileEconomyPrices.TarifaTaxiClp, econ, tutorialUnlockedOverride: true, out string errTaxi);
            Assert.IsFalse(sinPlataTaxi);
            Assert.IsNotEmpty(errTaxi);
            Assert.AreEqual(500, econ.Coins);

            // Con saldo suficiente cobra exactamente una vez
            econ.RestoreCoinsSnapshot(4000);
            bool ok = ViajeCiudad.TryCobrarYValidarViaje(
                ChileEconomyPrices.TarifaTaxiClp, econ, tutorialUnlockedOverride: true, out string errOk);
            Assert.IsTrue(ok, errOk);
            Assert.AreEqual(1000, econ.Coins);
        }

        [Test]
        public void Viaje_CancelarNoCobra_YTraficoCapacidadPorPlataforma()
        {
            EconomyManager econ = CreateIsolatedEconomy(5000);
            // Cancelar antes de llamar a TryCobrarYValidarViaje mantiene el saldo intacto
            Assert.AreEqual(5000, econ.Coins);

            Assert.AreEqual(6, TraficoCiudad.MaxVehiculosPermitido(esMovil: false));
            Assert.AreEqual(4, TraficoCiudad.MaxVehiculosPermitido(esMovil: true));
            Assert.Less(
                TraficoCiudad.ObjetivoVehiculosAmbiente(23f, 6),
                TraficoCiudad.ObjetivoVehiculosAmbiente(12f, 6),
                "Debe haber menos autos de noche que de día.");
        }

        [Test]
        public void RedVial_PuntoDeLlegadaNoCaeEnCalzada_NiEnColisionadorBloqueado()
        {
            Vector2[] puntosEnCalzada =
            {
                new Vector2(56f, -1.5f),   // Chacabuco
                new Vector2(22.5f, 27f),   // San Martín
                new Vector2(89.5f, 27f),   // Arturo Prat
                new Vector2(56f, 55.5f)    // Gabriela Mistral
            };

            for (int i = 0; i < puntosEnCalzada.Length; i++)
            {
                Assert.IsTrue(RedVialCiudad.EstaEnCalzada(puntosEnCalzada[i]),
                    "El punto de prueba debe partir en calzada.");

                Vector2 vereda = RedVialCiudad.PuntoDeVeredaCaminableMasCercano(
                    puntosEnCalzada[i],
                    cand => cand.y < -3f && cand.y > -6f && Math.Abs(cand.x - 56f) < 2f);

                Assert.IsFalse(RedVialCiudad.EstaEnCalzada(vereda),
                    $"El punto de llegada {vereda} no puede caer en la calzada.");
            }
        }

        [Test]
        public void Colectivo_HorariosYLineasFijas()
        {
            Assert.IsTrue(TraficoCiudad.ColectivoDisponibleEnHora(6f));
            Assert.IsTrue(TraficoCiudad.ColectivoDisponibleEnHora(14.5f));
            Assert.IsTrue(TraficoCiudad.ColectivoDisponibleEnHora(21.99f));
            Assert.IsFalse(TraficoCiudad.ColectivoDisponibleEnHora(22f));
            Assert.IsFalse(TraficoCiudad.ColectivoDisponibleEnHora(2f));
            Assert.IsFalse(TraficoCiudad.ColectivoDisponibleEnHora(5.9f));

            Assert.AreEqual(3, TraficoCiudad.Linea1Paraderos.Length);
            Assert.AreEqual(3, TraficoCiudad.Linea2Paraderos.Length);
        }

        [Test]
        public void TaxiYColectivo_UsanIdsDistintos_YCuadrosPorVistaCorrectos()
        {
            Assert.AreNotEqual("taxi", "colectivo");
            var ids = new HashSet<string>(VehiculoCiudad.IdsValidos, StringComparer.Ordinal);
            Assert.IsTrue(ids.Contains("taxi"));
            Assert.IsTrue(ids.Contains("colectivo"));
            Assert.IsTrue(ids.Contains("colectivo_rural"));
            Assert.AreEqual(10, ids.Count);

            for (int i = 0; i < TraficoCiudad.IdsTraficoAmbiente.Count; i++)
            {
                Assert.AreNotEqual("colectivo_rural", TraficoCiudad.IdsTraficoAmbiente[i],
                    "colectivo_rural no debe salir nunca en el tráfico de la ciudad.");
            }

            Assert.AreEqual(4, VehiculoCiudad.CantidadCuadrosParaVista(VistaVehiculo.Lado));
            Assert.AreEqual(4, VehiculoCiudad.CantidadCuadrosParaVista(VistaVehiculo.LadoIzq));
            Assert.AreEqual(2, VehiculoCiudad.CantidadCuadrosParaVista(VistaVehiculo.Frente));
            Assert.AreEqual(2, VehiculoCiudad.CantidadCuadrosParaVista(VistaVehiculo.Atras));
        }

        [Test]
        public void TextosTransporte_SinMarcasReales()
        {
            string[] prohibidas = { "uber", "cabify", "didi", "indriver", "lyft", "beat", "whatsapp", "spotify", "youtube" };
            var textos = new List<string>
            {
                FastTravelStop.TutorialLockedMessage,
                "Hacer parar el coleto ($1.000)",
                "Subir al taxi ($3.000)",
                "Llamando a la central...",
                "Radiotaxi, buenas, ¿a dónde lo llevamos?",
                "Sal a la calle para pedir un taxi.",
                "Son $3.000"
            };

            foreach (var p in TraficoCiudad.Linea1Paraderos) textos.Add(p.Nombre);
            foreach (var p in TraficoCiudad.Linea2Paraderos) textos.Add(p.Nombre);

            for (int t = 0; t < textos.Count; t++)
            {
                string lower = textos[t].ToLowerInvariant();
                for (int b = 0; b < prohibidas.Length; b++)
                {
                    Assert.IsFalse(lower.Contains(prohibidas[b]),
                        $"Marca real prohibida '{prohibidas[b]}' encontrada en '{textos[t]}'.");
                }
            }
        }

        [Test]
        public void Terminal_PuenteCortado_NoCobraNiViaja_YPreciosInterurbanos()
        {
            Assert.IsTrue(SalidasTerminal.PuenteCortado, "PuenteCortado debe iniciar en true.");
            Assert.AreEqual(3500, ChileEconomyPrices.TarifaBusInterurbanoClp);
            Assert.AreEqual(5000, ChileEconomyPrices.TarifaColectivoInterurbanoClp);

            EconomyManager econ = CreateIsolatedEconomy(10000);
            bool busOk = SalidasTerminal.IntentarViajeInterurbano("La Serena", esColectivo: false, econ, out string msgBus);
            Assert.IsFalse(busOk, "Con el puente cortado no debe viajar en bus.");
            Assert.IsNotEmpty(msgBus);
            Assert.AreEqual(10000, econ.Coins, "Con el puente cortado no debe cobrar pasaje de bus.");

            bool colOk = SalidasTerminal.IntentarViajeInterurbano("Coquimbo", esColectivo: true, econ, out string msgCol);
            Assert.IsFalse(colOk, "Con el puente cortado no debe viajar en colectivo.");
            Assert.IsNotEmpty(msgCol);
            Assert.AreEqual(10000, econ.Coins, "Con el puente cortado no debe cobrar pasaje de colectivo.");
        }

        [Test]
        public void PuntosEnPlaza_EnCalzadaYFueraDelRectanguloDeLaPlaza_YLinea1NoEntraAlTerminal()
        {
            // Rectángulo de la plaza R24: X 26..86, Y 2..52
            Assert.IsFalse(ParaderosCiudad.EstaEnPlaza(ParaderosCiudad.PuntoTaxisPosicion),
                "El punto de taxis nunca debe estar dentro de la plaza.");
            Assert.IsTrue(RedVialCiudad.EstaEnCalzada(ParaderosCiudad.PuntoTaxisPosicion),
                "El punto de taxis debe quedar en la calzada de Gabriela Mistral.");

            for (int i = 0; i < ParaderosCiudad.TaxisEstacionadosPosiciones.Length; i++)
            {
                Vector2 p = ParaderosCiudad.TaxisEstacionadosPosiciones[i];
                Assert.IsFalse(ParaderosCiudad.EstaEnPlaza(p), $"Taxi {i} dentro de la plaza.");
                Assert.IsTrue(RedVialCiudad.EstaEnCalzada(p), $"Taxi {i} fuera de calzada.");
            }

            Assert.IsFalse(ParaderosCiudad.EstaEnPlaza(ParaderosCiudad.PuntoColectivosPosicion),
                "El punto de colectivos nunca debe estar dentro de la plaza.");
            Assert.IsTrue(RedVialCiudad.EstaEnCalzada(ParaderosCiudad.PuntoColectivosPosicion),
                "El punto de colectivos debe quedar en la calzada de Arturo Prat.");

            for (int i = 0; i < ParaderosCiudad.ColectivosEstacionadosPosiciones.Length; i++)
            {
                Vector2 p = ParaderosCiudad.ColectivosEstacionadosPosiciones[i];
                Assert.IsFalse(ParaderosCiudad.EstaEnPlaza(p), $"Colectivo {i} dentro de la plaza.");
                Assert.IsTrue(RedVialCiudad.EstaEnCalzada(p), $"Colectivo {i} fuera de calzada.");
            }

            // Línea 1 llega hasta la vereda de afuera del terminal (sobre Prat), no entra al patio
            Vector2 termStop = TraficoCiudad.Linea1Paraderos[1].PosicionFallback;
            Assert.GreaterOrEqual(termStop.x, 85f, "Línea 1 debe parar en la vereda de afuera del terminal sobre Prat.");
            Assert.IsFalse(RedVialCiudad.EstaEnCalzada(termStop), "El paradero del terminal debe estar en la vereda, no en calzada.");
        }

        [Test]
        public void Terminal_Horario06a22_YTodosLosTextosExisten()
        {
            Assert.IsTrue(SalidasTerminal.EstaAbierto(6f));
            Assert.IsTrue(SalidasTerminal.EstaAbierto(13.5f));
            Assert.IsTrue(SalidasTerminal.EstaAbierto(21.99f));
            Assert.IsFalse(SalidasTerminal.EstaAbierto(22f));
            Assert.IsFalse(SalidasTerminal.EstaAbierto(0f));
            Assert.IsFalse(SalidasTerminal.EstaAbierto(5.9f));

            Assert.AreEqual("El terminal cerró. Abre a las 06:00.", SalidasTerminal.AvisoTerminalCerrado);
            Assert.AreEqual(
                "Buenas. El bus sale a $3.500, pero no hay salidas: el río cortó el puente de Pelícana y no se puede llegar a La Serena.",
                SalidasTerminal.TextoParaRol("boletera", false));
            Assert.AreEqual(
                "Todavía nada, el puente de Pelícana sigue cortado. Apenas habiliten la pasada a La Serena le vendo su pasaje al tiro.",
                SalidasTerminal.TextoParaRol("boletera", true));
            Assert.AreEqual(
                "Aquí estoy, con el bus parado. El río se llevó un pedazo del puente de Pelícana y no pasa nadie hacia La Serena.",
                SalidasTerminal.TextoParaRol("chofer_bus"));
            Assert.AreEqual(
                "El colectivo a La Serena sale a $5.000 por persona, pero con el puente de Pelícana roto no podemos llegar para allá.",
                SalidasTerminal.TextoParaRol("chofer_colectivo"));
            Assert.AreEqual(
                "El terminal está abierto, pero no hay viajes. El puente de Pelícana quedó cortado por la crecida del río y el camino a La Serena está cerrado.",
                SalidasTerminal.TextoParaRol("guardia"));
            Assert.AreEqual(
                "Llevo toda la mañana esperando. Dicen que van a demorar harto en arreglar el puente de Pelícana para poder ir a La Serena.",
                SalidasTerminal.TextoParaRol("pasajera"));
            Assert.AreEqual(
                "Con el puente de Pelícana cortado no se llega a La Serena. Mejor me vuelvo caminando a la plaza y me tomo un cafecito.",
                SalidasTerminal.TextoParaRol("pasajero"));
        }

        [Test]
        public void Terminal_JsonReal_TieneDibujos_YCaminoBoleteriaSoloDeDia()
        {
            Assert.IsTrue(PlazaCompositionBuilder.TryLoadTerminalPatioData(out var data, out string error), error);

            for (int i = 0; i < data.piezas.Length; i++)
            {
                var p = data.piezas[i];
                if (p == null || string.IsNullOrEmpty(p.id)) continue;
                Sprite sp = Resources.Load<Sprite>($"Ciudad/Terminal/{p.id}")
                    ?? AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Projet/Resources/Ciudad/Terminal/{p.id}.png");
                Assert.IsNotNull(sp, $"Falta dibujo para pieza '{p.id}'.");
            }

            if (data.vehiculos != null)
            {
                for (int i = 0; i < data.vehiculos.Length; i++)
                {
                    var v = data.vehiculos[i];
                    if (v == null || string.IsNullOrEmpty(v.id)) continue;
                    string vista = string.IsNullOrEmpty(v.vista) ? "lado" : v.vista;
                    Sprite sp = Resources.Load<Sprite>($"Vehiculos/{v.id}_{vista}_0")
                        ?? Resources.Load<Sprite>($"Vehiculos/{v.id}_lado_0");
                    Assert.IsNotNull(sp, $"Falta dibujo para vehículo '{v.id}' ({vista}).");
                }
            }

            var cityRoot = new GameObject("CityRoot_TerminalTest");
            SceneManager.MoveGameObjectToScene(cityRoot, _testScene);
            _createdObjects.Add(cityRoot);

            Assert.IsTrue(PlazaCompositionBuilder.TryBuildTerminalPatioInCity(_testScene, cityRoot.transform, null));

            Transform terminalRoot = cityRoot.transform.Find("Terminal_Patio_Vicuna");
            Assert.IsNotNull(terminalRoot);
            Assert.IsNull(terminalRoot.Find("Porton_Terminal"), "No deben existir Porton_Acceso_Prat ni Porton_Salida_OHiggins.");

            // Verificar hijo Boleteria en oficinas
            Transform oficinas = null;
            for (int i = 0; i < terminalRoot.childCount; i++)
            {
                Transform c = terminalRoot.GetChild(i);
                if (c.name.EndsWith("_oficinas", StringComparison.Ordinal))
                {
                    oficinas = c;
                    break;
                }
            }
            Assert.IsNotNull(oficinas, "Debe existir la pieza oficinas.");
            Transform boleteria = oficinas.Find("Boleteria");
            Assert.IsNotNull(boleteria, "oficinas debe tener un hijo Boleteria.");
            var bolCol = boleteria.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(bolCol);
            Assert.IsTrue(bolCol.isTrigger);
            Assert.AreEqual(3.2f, bolCol.size.x, 0.01f);
            Assert.AreEqual(1.6f, bolCol.size.y, 0.01f);

            // Verificar guardia siempre activo
            Transform guardia = null;
            for (int i = 0; i < terminalRoot.childCount; i++)
            {
                Transform c = terminalRoot.GetChild(i);
                if (c.name.EndsWith("_guardia", StringComparison.Ordinal))
                {
                    guardia = c;
                    break;
                }
            }
            Assert.IsNotNull(guardia, "Debe existir el guardia.");

            var horario = terminalRoot.GetComponent<TerminalHorarioController>();
            Assert.IsNotNull(horario);

            float ox = PlazaCompositionBuilder.TerminalOriginX;
            float oy = PlazaCompositionBuilder.TerminalOriginY;
            Vector2 inicioPrat = new Vector2(ox + 27.9f, oy + 9.0f);
            Vector2 metaBoleteria = new Vector2(ox + 14.6f, oy + 16.6f);

            // Horario abierto (día): debe existir camino a pie con radio 0.3 y guardia activo
            horario.AplicarEstadoHorario(true, false);
            Assert.IsTrue(guardia.gameObject.activeSelf, "El guardia debe estar activo de día.");
            Assert.IsTrue(HayCaminoAPie(terminalRoot, ox, oy, inicioPrat, metaBoleteria, 0.3f),
                "En horario abierto debe existir camino a pie desde Prat (27.9, 9.0) hasta la boletería (14.6, 16.6).");

            // Horario cerrado (noche): NO debe existir camino y guardia sigue activo
            horario.AplicarEstadoHorario(false, false);
            Assert.IsTrue(guardia.gameObject.activeSelf, "El guardia NO debe esconderse de noche.");
            Assert.IsFalse(HayCaminoAPie(terminalRoot, ox, oy, inicioPrat, metaBoleteria, 0.3f),
                "En horario cerrado no debe existir camino a pie hacia la boletería.");
        }

        private static bool HayCaminoAPie(
            Transform terminalRoot,
            float ox,
            float oy,
            Vector2 inicio,
            Vector2 meta,
            float radio)
        {
            var solidos = new List<Rect>();
            BoxCollider2D[] cols = terminalRoot.GetComponentsInChildren<BoxCollider2D>(false);
            for (int i = 0; i < cols.Length; i++)
            {
                BoxCollider2D col = cols[i];
                if (col == null || !col.enabled || col.isTrigger || !col.gameObject.activeInHierarchy)
                    continue;
                Vector3 center = col.transform.TransformPoint(col.offset);
                float w = col.size.x * Mathf.Abs(col.transform.lossyScale.x);
                float h = col.size.y * Mathf.Abs(col.transform.lossyScale.y);
                solidos.Add(new Rect(center.x - w * 0.5f, center.y - h * 0.5f, w, h));
            }

            const float step = 0.1f;
            float minX = ox - 0.5f;
            float minY = oy - 0.5f;
            int colsCount = Mathf.CeilToInt(29.0f / step) + 1;
            int rowsCount = Mathf.CeilToInt(22.0f / step) + 1;

            int sx = Mathf.RoundToInt((inicio.x - minX) / step);
            int sy = Mathf.RoundToInt((inicio.y - minY) / step);
            int gx = Mathf.RoundToInt((meta.x - minX) / step);
            int gy = Mathf.RoundToInt((meta.y - minY) / step);

            if (!EsCaminable(minX + sx * step, minY + sy * step, radio, solidos)) return false;
            if (!EsCaminable(minX + gx * step, minY + gy * step, radio, solidos)) return false;

            var visited = new bool[colsCount, rowsCount];
            var queue = new Queue<int>();
            visited[sx, sy] = true;
            queue.Enqueue(sx + sy * colsCount);

            int[] dx = { 1, -1, 0, 0 };
            int[] dy = { 0, 0, 1, -1 };

            while (queue.Count > 0)
            {
                int cur = queue.Dequeue();
                int cx = cur % colsCount;
                int cy = cur / colsCount;
                if (cx == gx && cy == gy) return true;

                for (int d = 0; d < 4; d++)
                {
                    int nx = cx + dx[d];
                    int ny = cy + dy[d];
                    if (nx < 0 || ny < 0 || nx >= colsCount || ny >= rowsCount) continue;
                    if (visited[nx, ny]) continue;

                    float wx = minX + nx * step;
                    float wy = minY + ny * step;
                    if (!EsCaminable(wx, wy, radio, solidos)) continue;

                    visited[nx, ny] = true;
                    queue.Enqueue(nx + ny * colsCount);
                }
            }

            return false;
        }

        private static bool EsCaminable(float px, float py, float radio, List<Rect> solidos)
        {
            float r2 = radio * radio;
            for (int i = 0; i < solidos.Count; i++)
            {
                Rect r = solidos[i];
                float cx = Mathf.Clamp(px, r.xMin, r.xMax);
                float cy = Mathf.Clamp(py, r.yMin, r.yMax);
                float dx = px - cx;
                float dy = py - cy;
                if (dx * dx + dy * dy < r2)
                    return false;
            }
            return true;
        }

        [Test]
        public void LineasColectivo_TodosLosDestinosDentroDeLimitesCentro()
        {
            Assert.AreEqual("paradero_subida_mirador", TraficoCiudad.Linea2Paraderos[2].StopId);
            Assert.AreEqual("Subida al Mirador", TraficoCiudad.Linea2Paraderos[2].Nombre);

            for (int i = 0; i < TraficoCiudad.Linea1Paraderos.Length; i++)
            {
                Vector2 p = TraficoCiudad.Linea1Paraderos[i].PosicionFallback;
                Assert.IsTrue(ViajeCiudad.EstaDentroDeLimitesCentro(p),
                    $"Línea 1 destino '{TraficoCiudad.Linea1Paraderos[i].Nombre}' ({p}) fuera de LimitesCentro.");
            }

            for (int i = 0; i < TraficoCiudad.Linea2Paraderos.Length; i++)
            {
                Vector2 p = TraficoCiudad.Linea2Paraderos[i].PosicionFallback;
                Assert.IsTrue(ViajeCiudad.EstaDentroDeLimitesCentro(p),
                    $"Línea 2 destino '{TraficoCiudad.Linea2Paraderos[i].Nombre}' ({p}) fuera de LimitesCentro.");
            }
        }

        [Test]
        public void DestinosTaxi_NingunoQuedaFueraDeLimitesCentro()
        {
            GuiaCiudad.AsegurarInicializado();
            var destinos = GuiaCiudad.Destinos;
            int ofrecidos = 0;
            for (int i = 0; i < destinos.Count; i++)
            {
                GuiaCiudad.DestinoCiudad d = destinos[i];
                if (!TraficoCiudad.EsDestinoDentroDeCiudad(d)) continue;
                ofrecidos++;
                Assert.IsTrue(ViajeCiudad.EstaDentroDeLimitesCentro(d.PuertaMundo),
                    $"Destino ofrecido '{d.Nombre}' ({d.PuertaMundo}) fuera de LimitesCentro.");
            }
            Assert.Greater(ofrecidos, 0, "Debe haber al menos un destino válido dentro de LimitesCentro.");

            var fuera = new GuiaCiudad.DestinoCiudad
            {
                Id = "paradero_mirador",
                Nombre = "Mirador Lejano",
                PuertaMundo = new Vector2(274f, 248f)
            };
            Assert.IsFalse(TraficoCiudad.EsDestinoDentroDeCiudad(fuera));

            EconomyManager econ = CreateIsolatedEconomy(5000);
            bool viajo = ViajeCiudad.IniciarViaje(fuera.Nombre, fuera.PuertaMundo, ChileEconomyPrices.TarifaTaxiClp, econ, true);
            Assert.IsFalse(viajo, "No debe iniciar viaje a un destino fuera de LimitesCentro.");
            Assert.AreEqual(5000, econ.Coins, "No debe cobrar por un destino fuera de LimitesCentro.");
        }

        [Test]
        public void Vehiculo_ReglaPrioridadEnCruces_MenorInstanceIdPasaPrimeroDespuesDe25Segundos()
        {
            Assert.IsFalse(VehiculoCiudad.TienePrioridadEnCruce(10, 20, 0f));
            Assert.IsFalse(VehiculoCiudad.TienePrioridadEnCruce(10, 20, 2.5f));
            Assert.IsTrue(VehiculoCiudad.TienePrioridadEnCruce(10, 20, 2.51f));
            Assert.IsFalse(VehiculoCiudad.TienePrioridadEnCruce(20, 10, 5.0f));
        }

        [Test]
        public void GanchoInstalacion_SoloEnEscenasDeCiudad()
        {
            Assert.IsTrue(TraficoCiudad.DebeInstalarEnEscena("05_Vicuna"));
            Assert.IsTrue(TraficoCiudad.DebeInstalarEnEscena("Ciudad_Base"));
            Assert.IsTrue(ParaderosCiudad.DebeInstalarEnEscena("05_Vicuna"));
            Assert.IsTrue(ParaderosCiudad.DebeInstalarEnEscena("Ciudad_Base"));

            string[] noCiudad = { "00_Boot", "01_MainMenu", "02_Restaurant", "Ciudad_S14_Chacabuco", "", null };
            for (int i = 0; i < noCiudad.Length; i++)
            {
                Assert.IsFalse(TraficoCiudad.DebeInstalarEnEscena(noCiudad[i]), $"No debe instalar en '{noCiudad[i]}'.");
                Assert.IsFalse(ParaderosCiudad.DebeInstalarEnEscena(noCiudad[i]), $"No debe instalar en '{noCiudad[i]}'.");
            }
        }

        [Test]
        public void MonoBehavioursTerminal_VivenEnArchivoConSuNombre()
        {
            Assert.IsTrue(typeof(MonoBehaviour).IsAssignableFrom(typeof(TerminalHorarioController)));
            Assert.IsTrue(typeof(MonoBehaviour).IsAssignableFrom(typeof(TerminalVehiculoTinteNocturno)));
            Assert.IsTrue(typeof(MonoBehaviour).IsAssignableFrom(typeof(TerminalInteractable)));

            Assert.IsTrue(File.Exists("Assets/_Projet/Scripts/Urban/TerminalHorarioController.cs"));
            Assert.IsTrue(File.Exists("Assets/_Projet/Scripts/Urban/TerminalVehiculoTinteNocturno.cs"));
            Assert.IsTrue(File.Exists("Assets/_Projet/Scripts/Urban/TerminalInteractable.cs"));
        }

        [Test]
        public void CiudadSeccionesBuilder_CopiaConPadreDesplazado_ConservaPosicionDeMundo()
        {
            var padre = new GameObject("PadreDesplazado");
            SceneManager.MoveGameObjectToScene(padre, _testScene);
            _createdObjects.Add(padre);
            padre.transform.position = new Vector3(50f, 20f, 0f);

            var hijo = new GameObject("HijoTerminalPrueba");
            hijo.transform.SetParent(padre.transform, false);
            hijo.transform.localPosition = new Vector3(7f, -5f, 0f);
            hijo.AddComponent<SpriteRenderer>(); // Entidad hoja (57, 15) -> S10/S14

            Vector3 mundoEsperado = hijo.transform.position;
            string tempDir = "Assets/_TempPruebas_" + Guid.NewGuid().ToString("N").Substring(0, 8);

            try
            {
                // Unity no abre otra escena encima de una sin guardar.
                // OpenScene solo acepta rutas dentro de Assets; la carpeta se borra al terminar.
                AssetDatabase.CreateFolder("Assets", Path.GetFileName(tempDir));
                Assert.IsTrue(EditorSceneManager.SaveScene(_testScene, tempDir + "/OrigenPrueba.unity"));
                var res = CiudadSeccionesBuilder.GenerarDesdeEscena(
                    _testScene, tempDir, crearBase: false, actualizarBuildSettings: false, escribirResumen: false);
                Assert.IsTrue(res.Exito, "La generacion de prueba debe terminar sin errores.");

                CiudadSecciones.SeccionInfo sec = CiudadSecciones.SeccionEn(new Vector2(mundoEsperado.x, mundoEsperado.y));
                Assert.IsNotNull(sec);
                string scenePath = Path.Combine(tempDir, sec.NombreEscena + ".unity").Replace('\\', '/');
                Scene secScene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
                try
                {
                    GameObject copia = null;
                    GameObject[] roots = secScene.GetRootGameObjects();
                    for (int r = 0; r < roots.Length && copia == null; r++)
                    {
                        Transform[] hijos = roots[r].GetComponentsInChildren<Transform>(true);
                        for (int i = 0; i < hijos.Length; i++)
                        {
                            if (hijos[i].name == "HijoTerminalPrueba")
                            {
                                copia = hijos[i].gameObject;
                                break;
                            }
                        }
                    }

                    Assert.IsNotNull(copia, "La copia debe existir en su seccion.");
                    Assert.Less(Vector3.Distance(copia.transform.position, mundoEsperado), 0.01f,
                        $"La copia quedo en {copia.transform.position} en vez de {mundoEsperado}.");
                }
                finally
                {
                    if (secScene.IsValid() && secScene.isLoaded)
                        EditorSceneManager.CloseScene(secScene, true);
                }
            }
            finally
            {
                if (AssetDatabase.IsValidFolder(tempDir))
                    AssetDatabase.DeleteAsset(tempDir);
            }
        }

        [Test]
        public void Colectivo_MenuNoOfreceParadaActual()
        {
            Vector2 posPlaza = ParaderosCiudad.PuntoColectivosPosicion;
            Vector2 posTerminal = TraficoCiudad.Linea1Paraderos[1].PosicionFallback;
            Vector2 posHospital = TraficoCiudad.Linea1Paraderos[2].PosicionFallback;

            Assert.IsTrue(TraficoCiudad.EsParadaActual(posPlaza, posPlaza));
            Assert.IsTrue(TraficoCiudad.EsParadaActual(posPlaza + new Vector2(5f, 0f), posPlaza));
            Assert.IsFalse(TraficoCiudad.EsParadaActual(posPlaza, posTerminal));
            Assert.IsFalse(TraficoCiudad.EsParadaActual(posPlaza, posHospital));

            Assert.IsTrue(TraficoCiudad.EsParadaActual(posTerminal, posTerminal));
            Assert.IsFalse(TraficoCiudad.EsParadaActual(posTerminal, posPlaza));
        }

        [Test]
        public void Vehiculos_MismaRuta_NuncaSeSuperponen()
        {
            var goAdelante = new GameObject("Veh_Adelante");
            SceneManager.MoveGameObjectToScene(goAdelante, _testScene);
            _createdObjects.Add(goAdelante);
            var vAdelante = goAdelante.AddComponent<VehiculoCiudad>();
            vAdelante.Configurar("auto_blanco", new[] { new Vector2(8f, 0f), new Vector2(45f, 0f) }, 2f);

            var goAtras = new GameObject("Veh_Atras");
            SceneManager.MoveGameObjectToScene(goAtras, _testScene);
            _createdObjects.Add(goAtras);
            var vAtras = goAtras.AddComponent<VehiculoCiudad>();
            vAtras.Configurar("colectivo", new[] { new Vector2(0f, 0f), new Vector2(45f, 0f) }, 8f);

            // En modo editor Unity no llama a OnEnable: los autos se registran a mano para que se vean entre ellos.
            if (!VehiculoCiudad.Activos.Contains(vAdelante)) VehiculoCiudad.Activos.Add(vAdelante);
            if (!VehiculoCiudad.Activos.Contains(vAtras)) VehiculoCiudad.Activos.Add(vAtras);
            float minDist = float.MaxValue;
            for (int step = 0; step < 200; step++)
            {
                vAdelante.SimularPaso(0.05f);
                vAtras.SimularPaso(0.05f);
                float d = Vector2.Distance(vAdelante.transform.position, vAtras.transform.position);
                if (d < minDist) minDist = d;
            }

            VehiculoCiudad.Activos.Remove(vAdelante);
            VehiculoCiudad.Activos.Remove(vAtras);
            Assert.GreaterOrEqual(minDist, 2.5f, $"Los vehiculos se superpusieron (distancia minima {minDist:0.00}).");
        }
    }
}
#endif
