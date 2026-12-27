#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Casino;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Network.Modes;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI.Casino;
using VillaDelChef.URBAN.Interiores;
using Celda = VillaDelChef.Network.Modes.Junta3Logica.Celda;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_CASINO")]
    public sealed class CasinoEditModeTests
    {
        private Scene _testScene;
        private string _tempDir;
        private SaveManager _saveMgr;
        private EconomyManager _ecoMgr;

        [SetUp]
        public void SetUp()
        {
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("CasinoEditModeTests");
            _testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(_testScene);

            _tempDir = Path.Combine(Path.GetTempPath(), "vdc_casino_tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            CasinoLimites.UsarParaPruebas(new CasinoLimites(Path.Combine(_tempDir, "casino.json")));

            var saveGo = new GameObject("SaveManager_Test");
            SceneManager.MoveGameObjectToScene(saveGo, _testScene);
            _saveMgr = saveGo.AddComponent<SaveManager>();
            _saveMgr.CurrentSave = new SaveData { currentDay = 1, coins = 100000 };
            // SaveManager.Instance usa FindAnyObjectByType cuando _instance es null en EditMode.

            var ecoGo = new GameObject("EconomyManager_Test");
            SceneManager.MoveGameObjectToScene(ecoGo, _testScene);
            _ecoMgr = ecoGo.AddComponent<EconomyManager>();
            _ecoMgr.RestoreCoinsSnapshot(100000);
            _ecoMgr.ResetAccounting();
            DayStatsTracker.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            if (TragamonedasUI.Activa != null) TragamonedasUI.Activa.Cerrar();
            if (JuntaYGanaUI.Activa != null) JuntaYGanaUI.Activa.Cerrar();
            CasinoLimites.UsarParaPruebas(null);

            if (_testScene.IsValid() && _testScene.isLoaded)
                EditorSceneManager.CloseScene(_testScene, true);

            try
            {
                if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
                    Directory.Delete(_tempDir, true);
            }
            catch (Exception) { }
        }

        [Test]
        public void Tragamonedas_SimbolosExistenEnResourcesRecipes()
        {
            for (int i = 0; i < TragamonedasLogica.Simbolos.Length; i++)
            {
                string id = TragamonedasLogica.Simbolos[i].RecetaId;
                var rec = Resources.Load<RecipeSO>("Recipes/" + id);
                Assert.IsNotNull(rec, $"Falta la receta '{id}' en Resources/Recipes.");
            }
        }

        [Test]
        public void Tragamonedas_RetornoTeorico_Entre093Y096()
        {
            double retorno = TragamonedasLogica.RetornoTeorico();
            Assert.GreaterOrEqual(retorno, 0.93, "Retorno teórico menor que 0.93.");
            Assert.LessOrEqual(retorno, 0.96, "Retorno teórico mayor que 0.96.");
        }

        [Test]
        public void Tragamonedas_Simulacion200000Giros_CercaDelTeorico()
        {
            var logica = new TragamonedasLogica(new System.Random(12345));
            const int giros = 200000;
            const int apuesta = 1000;
            long apostadoTotal = (long)giros * apuesta;
            long ganadoTotal = 0;

            for (int i = 0; i < giros; i++)
            {
                var res = logica.Girar(apuesta);
                ganadoTotal += res.PremioLineas;
                if (res.ActivaBonoOllas)
                    ganadoTotal += res.ElegirOlla(0);
            }

            double retornoReal = ganadoTotal / (double)apostadoTotal;
            double teorico = TragamonedasLogica.RetornoTeorico();
            Assert.LessOrEqual(Math.Abs(retornoReal - teorico), 0.04,
                $"Retorno simulado {retornoReal:0.0000} alejado del teórico {teorico:0.0000}.");
        }

        [Test]
        public void Tragamonedas_LineasYDiagonales_BienPagadas()
        {
            var logica = new TragamonedasLogica(new System.Random(42));
            // Fila superior con símbolo 0 (x2) y diagonal \ con símbolo 1 (x4)
            // Ponemos:
            // (0,0)=0 (1,0)=0 (2,0)=0  -> fila 0 gana x2 (1000)
            // (0,1)=2 (1,1)=3 (2,1)=4
            // (0,2)=5 (1,2)=2 (2,2)=3
            var g1 = new int[3, 3]
            {
                { 0, 2, 5 },
                { 0, 3, 2 },
                { 0, 4, 3 }
            };
            var r1 = logica.EvaluarGrilla(500, g1);
            Assert.AreEqual(1, r1.LineasGanadoras.Count);
            Assert.AreEqual(0, r1.LineasGanadoras[0].IndiceLinea);
            Assert.AreEqual(1000, r1.PremioLineas);

            // Diagonal / : (0,2)=4, (1,1)=4, (2,0)=4 -> x20 = 20000 con apuesta 1000
            var g2 = new int[3, 3]
            {
                { 0, 1, 4 },
                { 2, 4, 3 },
                { 4, 5, 0 }
            };
            var r2 = logica.EvaluarGrilla(1000, g2);
            Assert.AreEqual(1, r2.LineasGanadoras.Count);
            Assert.AreEqual(4, r2.LineasGanadoras[0].IndiceLinea);
            Assert.AreEqual(20000, r2.PremioLineas);
        }

        [Test]
        public void Tragamonedas_BonoOllas_Con3_4_Y_5Completos()
        {
            var logica = new TragamonedasLogica(new System.Random(77));
            int c = TragamonedasLogica.SimboloCompleto;

            // 2 completos -> no abre bono
            var g2 = new int[3, 3] { { c, 0, 1 }, { 2, c, 3 }, { 4, 5, 0 } };
            Assert.IsFalse(logica.EvaluarGrilla(500, g2).ActivaBonoOllas);

            // 3, 4 y 5 completos -> sí abre bono con multiplicadores {1,2,3,5,9}
            var g3 = new int[3, 3] { { c, 0, 1 }, { 2, c, 3 }, { 4, 5, c } };
            var r3 = logica.EvaluarGrilla(500, g3);
            Assert.IsTrue(r3.ActivaBonoOllas);
            Assert.AreEqual(5, r3.OllasMultiplicadores.Length);
            int premio3 = r3.ElegirOlla(2);
            Assert.AreEqual(500 * r3.OllasMultiplicadores[2], premio3);

            var g4 = new int[3, 3] { { c, c, 1 }, { 2, c, 3 }, { 4, 5, c } };
            Assert.IsTrue(logica.EvaluarGrilla(500, g4).ActivaBonoOllas);

            var g5 = new int[3, 3] { { c, c, c }, { 2, c, 3 }, { 4, 5, c } };
            Assert.IsTrue(logica.EvaluarGrilla(500, g5).ActivaBonoOllas);
        }

        [Test]
        public void Tragamonedas_PremioAcreditadoUnaSolaVez_SiCierraAMitadDeGiro()
        {
            var ui = TragamonedasUI.Abrir();
            int antes = _ecoMgr.Coins;

            // Simulamos un premio pendiente manualmente mediante reflexión o giro real
            var fieldPendiente = typeof(TragamonedasUI).GetField("_premioPendiente",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            var fieldAcred = typeof(TragamonedasUI).GetField("_premioAcreditado",
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            fieldPendiente.SetValue(ui, 3500);
            fieldAcred.SetValue(ui, false);

            ui.Cerrar();
            Assert.AreEqual(antes + 3500, _ecoMgr.Coins, "Debe acreditar el premio al cerrar.");

            // Llamadas adicionales no deben duplicar
            ui.AcreditarPremioPendiente();
            Assert.AreEqual(antes + 3500, _ecoMgr.Coins, "No debe duplicar el premio.");
        }

        [Test]
        public void CasinoLimites_Limite20000_Y_CambioDeDia()
        {
            var lim = CasinoLimites.Actual;
            Assert.IsTrue(lim.PuedeApostar(5000, 100000, out _, diaOverride: 1));
            lim.RegistrarApuesta(18000, diaOverride: 1);

            Assert.IsFalse(lim.PuedeApostar(5000, 82000, out string motivo, diaOverride: 1));
            Assert.AreEqual(CasinoLimites.MensajeTopeDiario, motivo);

            // Al cambiar al día 2, los contadores del día vuelven a cero
            Assert.IsTrue(lim.PuedeApostar(5000, 82000, out _, diaOverride: 2));
            Assert.AreEqual(0, lim.GastadoHoy);
        }

        [Test]
        public void CasinoLimites_CajaMinimaIntocable()
        {
            var lim = CasinoLimites.Actual;
            // CajaIntocable = 10000 -> con 12000 en caja, no puede apostar 5000 (quedaría en 7000 < 10000)
            Assert.IsFalse(lim.PuedeApostar(5000, TarjetaCtm.CajaIntocable + 2000, out _));
            Assert.IsTrue(lim.PuedeApostar(2000, TarjetaCtm.CajaIntocable + 2000, out _));
        }

        [Test]
        public void CasinoLimites_ArchivoRoto_EmpiezaDeCeroSinCaerse()
        {
            string ruta = Path.Combine(_tempDir, "roto.json");
            File.WriteAllText(ruta, "{ esto no es json valido !!!");
            var lim = new CasinoLimites(ruta);
            Assert.AreEqual(0, lim.GastadoHoy);
            Assert.AreEqual(0, lim.GanadoHoy);
            Assert.AreEqual(0, lim.MejorPremio);
        }

        [Test]
        public void PremioCasino_NoCuentaComoVentaNiAvanzaMisiones()
        {
            int earnCoinsEvents = 0;
            void OnQuest(QuestType qt, string target, int amount)
            {
                if (qt == QuestType.EarnCoins) earnCoinsEvents++;
            }
            GameEvents.OnQuestProgressMade += OnQuest;
            try
            {
                CasinoUICommon.PagarPremioSinDuplicar(5000);
                Assert.AreEqual(105000, _ecoMgr.Coins);
                Assert.AreEqual(0L, _ecoMgr.TotalDishSales);
                Assert.AreEqual(0, DayStatsTracker.Income);
                Assert.AreEqual(0, earnCoinsEvents);
            }
            finally
            {
                GameEvents.OnQuestProgressMade -= OnQuest;
            }
        }

        [Test]
        public void JuntaYGana_JugadaInvalidaNoGasta_Y_TablaDeMetas()
        {
            var j = new JuntaYGanaLogica(99, esPractica: false);
            int jugadasAntes = j.JugadasRestantes;

            // Dos celdas iguales o no vecinas nunca juntan nada
            bool ok = j.IntentarIntercambio(new Celda(0, 0), new Celda(6, 6));
            Assert.IsFalse(ok);
            Assert.AreEqual(jugadasAntes, j.JugadasRestantes);

            Assert.AreEqual(0, JuntaYGanaMetas.PremioPorPuntaje(899));
            Assert.AreEqual(1000, JuntaYGanaMetas.PremioPorPuntaje(JuntaYGanaMetas.MetasPuntos[0]));
            Assert.AreEqual(2000, JuntaYGanaMetas.PremioPorPuntaje(JuntaYGanaMetas.MetasPuntos[1]));
            Assert.AreEqual(4000, JuntaYGanaMetas.PremioPorPuntaje(JuntaYGanaMetas.MetasPuntos[2]));
            Assert.AreEqual(8000, JuntaYGanaMetas.PremioPorPuntaje(JuntaYGanaMetas.MetasPuntos[3]));
        }

        [Test]
        public void AccionesInterior_AbrenLaPantallaCorrecta()
        {
            InteriorLocalInteraccion.EjecutarAccion("tragamonedas", "casino_peso_perdido");
            Assert.IsTrue(TragamonedasUI.Abierta, "La acción tragamonedas debe abrir TragamonedasUI.");
            TragamonedasUI.Activa.Cerrar();

            InteriorLocalInteraccion.EjecutarAccion("junta_gana", "casino_peso_perdido");
            Assert.IsTrue(JuntaYGanaUI.Abierta, "La acción junta_gana debe abrir JuntaYGanaUI.");
            JuntaYGanaUI.Activa.Cerrar();
        }

        [Test]
        public void JuntaYGana_Simulacion400Partidas_AzarYGoloso_Percentiles()
        {
            const int partidas = 400;
            var ptsAzar = new int[partidas];
            var ptsGoloso = new int[partidas];

            for (int p = 0; p < partidas; p++)
            {
                // Jugador al azar
                var rng = new System.Random(10000 + p);
                var jAzar = new JuntaYGanaLogica(50000 + p, esPractica: true);
                while (!jAzar.Terminada)
                {
                    var jugadas = jAzar.Tablero.Jugadas();
                    var elegida = jugadas[rng.Next(jugadas.Count)];
                    jAzar.IntentarIntercambio(elegida.Key, elegida.Value);
                    jAzar.ResolverCascadasInstantaneo();
                }
                ptsAzar[p] = jAzar.Puntaje;

                // Jugador goloso (elige la que más puntos da en su primer paso)
                var jGoloso = new JuntaYGanaLogica(50000 + p, esPractica: true);
                while (!jGoloso.Terminada)
                {
                    var jugadas = jGoloso.Tablero.Jugadas();
                    var mejor = jugadas[0];
                    int mejorPts = -1;
                    for (int k = 0; k < jugadas.Count; k++)
                    {
                        int pts = JuntaYGanaLogica.EvaluarPrimerPaso(jGoloso.Tablero, jugadas[k].Key, jugadas[k].Value);
                        if (pts > mejorPts)
                        {
                            mejorPts = pts;
                            mejor = jugadas[k];
                        }
                    }
                    jGoloso.IntentarIntercambio(mejor.Key, mejor.Value);
                    jGoloso.ResolverCascadasInstantaneo();
                }
                ptsGoloso[p] = jGoloso.Puntaje;
            }

            Array.Sort(ptsAzar);
            Array.Sort(ptsGoloso);

            int P(int[] arr, int pct) => arr[Mathf.Clamp((int)Math.Floor((arr.Length - 1) * (pct / 100.0)), 0, arr.Length - 1)];

            Debug.Log($"[JuntaYGana Simulación 400] AZAR   -> P10={P(ptsAzar, 10)}, P25={P(ptsAzar, 25)}, P50={P(ptsAzar, 50)}, P75={P(ptsAzar, 75)}, P90={P(ptsAzar, 90)}, P97={P(ptsAzar, 97)}");
            Debug.Log($"[JuntaYGana Simulación 400] GOLOSO -> P10={P(ptsGoloso, 10)}, P25={P(ptsGoloso, 25)}, P50={P(ptsGoloso, 50)}, P75={P(ptsGoloso, 75)}, P90={P(ptsGoloso, 90)}, P97={P(ptsGoloso, 97)}");

            Assert.Greater(P(ptsGoloso, 50), 0);
            Assert.GreaterOrEqual(P(ptsGoloso, 50), P(ptsAzar, 50));
        }
    }
}
#endif
