using System;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Network.Modes;
using VillaDelChef.Save;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.Core.Editor
{
    /// <summary>Pruebas EditMode de la Escuela de Pelea: 10 lecciones a 60 Hz, combos, errores, pregunta única y botones.</summary>
    public class EscuelaPeleaEditModeTests
    {
        private const float Dt = 1f / 60f;
        private GameObject _saveGo;
        private SaveManager _saveMgr;

        [SetUp]
        public void Preparar()
        {
            LimpiarObjetos();
            _saveGo = new GameObject("SaveManager_EscuelaTests");
            _saveMgr = _saveGo.AddComponent<SaveManager>();
            _saveMgr.CurrentSave = new SaveData { hasStartedGame = true, escuelaPeleaPreguntada = false };
        }

        [TearDown]
        public void Limpiar()
        {
            LimpiarObjetos();
            if (_saveGo != null) UnityEngine.Object.DestroyImmediate(_saveGo);
        }

        private static void LimpiarObjetos()
        {
            foreach (string nombre in new[] { "EscuelaPregunta_Canvas", "EscuelaPelea_Canvas", "ElegirModoVs_Canvas" })
            {
                var go = GameObject.Find(nombre);
                if (go != null) UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static bool Simular(
            EscuelaPeleaLogica logica,
            Peleador yo,
            Peleador rival,
            int pasos,
            Func<int, ControlPelea> controlYo,
            Func<int, ControlPelea> controlRival = null)
        {
            for (int i = 0; i < pasos; i++)
            {
                var antes = InstantaneaPeleador.Tomar(yo);
                ControlPelea cy = controlYo != null ? controlYo(i) : default;
                ControlPelea cr = controlRival != null ? controlRival(i) : default;

                yo.Avanzar(Dt, cy, rival.X);
                rival.Avanzar(Dt, cr, yo.X);

                bool conectoMio = false;
                if (yo.Conecta(rival, out var mio))
                {
                    conectoMio = true;
                    rival.Recibir(mio, yo.Mira);
                }

                ResultadoGolpe resMio = ResultadoGolpe.Nada;
                if (rival.Conecta(yo, out var suyo))
                {
                    resMio = yo.Recibir(suyo, rival.Mira);
                }

                yo.Vida = Peleador.VidaMaxima;
                rival.Vida = Peleador.VidaMaxima;

                var ahora = InstantaneaPeleador.Tomar(yo);
                float dist = Mathf.Abs(yo.X - rival.X);
                if (logica.Observar(antes, ahora, conectoMio, rival.EnElAire, cy, dist, resMio))
                    return true;
            }
            return false;
        }

        [Test]
        public void OrdenYCantidadDeLecciones_SonDiezEnElOrdenEsperado()
        {
            var logica = new EscuelaPeleaLogica();
            Assert.AreEqual(10, EscuelaPeleaLogica.TotalLecciones);
            LeccionEscuela[] esperado =
            {
                LeccionEscuela.Moverse,
                LeccionEscuela.Saltar,
                LeccionEscuela.Puno,
                LeccionEscuela.Patada,
                LeccionEscuela.ComboPunos,
                LeccionEscuela.Remate,
                LeccionEscuela.Gancho,
                LeccionEscuela.Barrida,
                LeccionEscuela.ComboAereo,
                LeccionEscuela.Defensa
            };
            for (int i = 0; i < esperado.Length; i++)
            {
                Assert.IsFalse(logica.Completada);
                Assert.AreEqual(i, logica.Indice);
                Assert.AreEqual(esperado[i], logica.LeccionActual);
                logica.AvanzarLeccion();
            }
            Assert.IsTrue(logica.Completada);
        }

        [Test]
        public void TodasLasLecciones_SeCumplenConLaSecuenciaCorrecta_A60PasosPorSegundo()
        {
            var logica = new EscuelaPeleaLogica();

            // 1. Moverse
            var yo = new Peleador { X = 0f, Mira = 1 };
            var rival = new Peleador { X = 5.2f, Mira = -1 };
            Assert.IsTrue(Simular(logica, yo, rival, 180, _ => new ControlPelea { Mover = !logica.MarcaIzquierda ? -1f : 1f }), "Moverse");
            logica.AvanzarLeccion();

            // 2. Saltar
            yo = new Peleador { X = -1.1f, Mira = 1 };
            rival = new Peleador { X = 1.1f, Mira = -1 };
            Assert.IsTrue(Simular(logica, yo, rival, 180, _ => yo.Estado == EstadoPelea.Guardia ? new ControlPelea { Saltar = true } : default), "Saltar");
            logica.AvanzarLeccion();

            // 3. Puño (2 veces)
            yo = new Peleador { X = -0.9f, Mira = 1 };
            rival = new Peleador { X = 0.9f, Mira = -1 };
            Assert.IsTrue(Simular(logica, yo, rival, 180, _ => yo.Estado == EstadoPelea.Guardia ? new ControlPelea { Puno = true } : default), "Puno");
            logica.AvanzarLeccion();

            // 4. Patada (2 veces)
            yo = new Peleador { X = -1.0f, Mira = 1 };
            rival = new Peleador { X = 1.1f, Mira = -1 };
            Assert.IsTrue(Simular(logica, yo, rival, 180, _ => yo.Estado == EstadoPelea.Guardia ? new ControlPelea { Patada = true } : default), "Patada");
            logica.AvanzarLeccion();

            // 5. Combo de puños (P-P-P)
            yo = new Peleador { X = -0.9f, Mira = 1 };
            rival = new Peleador { X = 0.9f, Mira = -1 };
            Assert.IsTrue(Simular(logica, yo, rival, 120, _ =>
            {
                if (yo.Estado == EstadoPelea.Guardia || (yo.Estado == EstadoPelea.Puno && yo.YaPego && yo.Cadena < 3))
                    return new ControlPelea { Puno = true };
                return default;
            }), "ComboPunos");
            logica.AvanzarLeccion();

            // 6. Remate (P-P-K)
            yo = new Peleador { X = -0.9f, Mira = 1 };
            rival = new Peleador { X = 0.9f, Mira = -1 };
            Assert.IsTrue(Simular(logica, yo, rival, 120, _ =>
            {
                if (yo.Estado == EstadoPelea.Guardia || (yo.Estado == EstadoPelea.Puno && yo.YaPego && yo.Cadena == 1))
                    return new ControlPelea { Puno = true };
                if (yo.Estado == EstadoPelea.Puno && yo.YaPego && yo.Cadena == 2)
                    return new ControlPelea { Patada = true };
                return default;
            }), "Remate");
            logica.AvanzarLeccion();

            // 7. Gancho (Abajo + Puño)
            yo = new Peleador { X = -0.9f, Mira = 1 };
            rival = new Peleador { X = 0.9f, Mira = -1 };
            Assert.IsTrue(Simular(logica, yo, rival, 90, i => i == 0 ? new ControlPelea { Abajo = true, Puno = true } : default), "Gancho");
            logica.AvanzarLeccion();

            // 8. Barrida (Abajo + Patada)
            yo = new Peleador { X = -0.9f, Mira = 1 };
            rival = new Peleador { X = 0.9f, Mira = -1 };
            Assert.IsTrue(Simular(logica, yo, rival, 90, i => i == 0 ? new ControlPelea { Abajo = true, Patada = true } : default), "Barrida");
            logica.AvanzarLeccion();

            // 9. Combo aéreo (Gancho -> Salto -> Patada aérea con rival en el aire)
            yo = new Peleador { X = -0.9f, Mira = 1 };
            rival = new Peleador { X = 0.9f, Mira = -1 };
            Assert.IsTrue(Simular(logica, yo, rival, 150, _ =>
            {
                if (yo.Estado == EstadoPelea.Guardia) return new ControlPelea { Abajo = true, Puno = true };
                if (yo.Estado == EstadoPelea.Gancho && yo.YaPego) return new ControlPelea { Saltar = true };
                if (yo.Estado == EstadoPelea.Salto && yo.Tiempo > 0.12f) return new ControlPelea { Patada = true };
                return default;
            }), "ComboAereo");
            logica.AvanzarLeccion();

            // 10. Defensa (bloquear 3 puños)
            yo = new Peleador { X = -0.9f, Mira = 1 };
            rival = new Peleador { X = 0.9f, Mira = -1 };
            Assert.IsTrue(Simular(logica, yo, rival, 240,
                _ => new ControlPelea { Defensa = true },
                i => (i % 45 == 0) ? new ControlPelea { Puno = true } : default), "Defensa");
        }

        [Test]
        public void SecuenciasIncorrectas_NoCumplenLasLecciones()
        {
            // Tres puños sueltos y separados (esperando volver a Guardia) NO valen como combo de puños
            var logica = new EscuelaPeleaLogica();
            logica.IrALeccion((int)LeccionEscuela.ComboPunos);
            var yo = new Peleador { X = -0.9f, Mira = 1 };
            var rival = new Peleador { X = 0.9f, Mira = -1 };
            bool cumplio = Simular(logica, yo, rival, 180, i => (i % 35 == 0) ? new ControlPelea { Puno = true } : default);
            Assert.IsFalse(cumplio, "Tres puños sueltos no deben contar como combo");
            Assert.AreEqual(0, logica.PasoCombo);

            // Remate con golpes separados tampoco vale
            logica.IrALeccion((int)LeccionEscuela.Remate);
            yo = new Peleador { X = -0.9f, Mira = 1 };
            rival = new Peleador { X = 0.9f, Mira = -1 };
            int golpe = 0;
            Assert.IsFalse(Simular(logica, yo, rival, 160, i =>
            {
                if (i % 40 != 0) return default;
                golpe++;
                return golpe <= 2 ? new ControlPelea { Puno = true } : new ControlPelea { Patada = true };
            }), "Puño-puño-patada separados no forman Remate");

            // Puño normal no cumple Gancho; patada normal no cumple Barrida
            logica.IrALeccion((int)LeccionEscuela.Gancho);
            Assert.IsFalse(Simular(logica, new Peleador { X = -0.9f, Mira = 1 }, new Peleador { X = 0.9f, Mira = -1 }, 60, i => i == 0 ? new ControlPelea { Puno = true } : default));
            logica.IrALeccion((int)LeccionEscuela.Barrida);
            Assert.IsFalse(Simular(logica, new Peleador { X = -0.9f, Mira = 1 }, new Peleador { X = 0.9f, Mira = -1 }, 60, i => i == 0 ? new ControlPelea { Patada = true } : default));

            // Patada aérea sin gancho previo (rival en el piso) no cumple Combo Aéreo
            logica.IrALeccion((int)LeccionEscuela.ComboAereo);
            yo = new Peleador { X = -0.9f, Mira = 1 };
            rival = new Peleador { X = 0.9f, Mira = -1 };
            Assert.IsFalse(Simular(logica, yo, rival, 90, i =>
            {
                if (i == 0) return new ControlPelea { Saltar = true };
                if (i == 12) return new ControlPelea { Patada = true };
                return default;
            }), "Patada aérea contra rival en el piso no cumple Combo Aéreo");

            // Recibir golpe sin defender en Defensa no cumple y muestra consejo
            logica.IrALeccion((int)LeccionEscuela.Defensa);
            yo = new Peleador { X = -0.9f, Mira = 1 };
            rival = new Peleador { X = 0.9f, Mira = -1 };
            Assert.IsFalse(Simular(logica, yo, rival, 60, _ => default, i => i == 0 ? new ControlPelea { Puno = true } : default));
            Assert.AreEqual("Mantén apretada la defensa antes del golpe", logica.ConsejoError);
        }

        [Test]
        public void PreguntaInicial_SaleUnaSolaVez_YNoEnSoloConecta3()
        {
            // Solo Conecta 3 no abre la pregunta ni marca escuelaPeleaPreguntada
            ModoVs? elegido = null;
            ElegirModoVsUI.Abrir("MODOS", m => elegido = m);
            GameObject.Find("Jugar_SoloConecta3").GetComponent<Button>().onClick.Invoke();
            Assert.AreEqual(ModoVs.SoloConecta3, elegido);
            Assert.IsFalse(EscuelaPelea.PreguntaAbierta);
            Assert.IsFalse(_saveMgr.CurrentSave.escuelaPeleaPreguntada);

            // Completo sí abre la pregunta la primera vez y marca escuelaPeleaPreguntada
            elegido = null;
            ElegirModoVsUI.Abrir("MODOS", m => elegido = m);
            GameObject.Find("Jugar_Completo").GetComponent<Button>().onClick.Invoke();
            Assert.IsTrue(EscuelaPelea.PreguntaAbierta);
            Assert.IsTrue(_saveMgr.CurrentSave.escuelaPeleaPreguntada);
            Assert.IsNull(elegido, "Debe esperar a que el jugador responda la pregunta");

            // Al responder NO, continúa al callback
            GameObject.Find("EscuelaNo").GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(EscuelaPelea.PreguntaAbierta);
            Assert.AreEqual(ModoVs.Completo, elegido);

            // Segunda vez (incluso en SoloPelea) ya no pregunta y ejecuta directo
            elegido = null;
            ElegirModoVsUI.Abrir("MODOS", m => elegido = m);
            GameObject.Find("Jugar_SoloPelea").GetComponent<Button>().onClick.Invoke();
            Assert.IsFalse(EscuelaPelea.PreguntaAbierta);
            Assert.AreEqual(ModoVs.SoloPelea, elegido);
        }

        [Test]
        public void TresJuegosDeBotones_TienenSecuenciaDeCadaCombo()
        {
            ModoEntradaEscuela[] modos =
            {
                ModoEntradaEscuela.Teclado,
                ModoEntradaEscuela.Mando,
                ModoEntradaEscuela.Pantalla
            };
            foreach (var modo in modos)
            {
                foreach (LeccionEscuela leccion in Enum.GetValues(typeof(LeccionEscuela)))
                {
                    string[] seq = EscuelaPeleaLogica.SecuenciaBotones(leccion, modo);
                    Assert.IsNotNull(seq, $"{modo} - {leccion}");
                    Assert.Greater(seq.Length, 0, $"{modo} - {leccion} sin botones");
                }
                Assert.AreEqual(3, EscuelaPeleaLogica.SecuenciaBotones(LeccionEscuela.ComboPunos, modo).Length, $"{modo} ComboPunos");
                Assert.AreEqual(3, EscuelaPeleaLogica.SecuenciaBotones(LeccionEscuela.Remate, modo).Length, $"{modo} Remate");
                Assert.AreEqual(1, EscuelaPeleaLogica.SecuenciaBotones(LeccionEscuela.Gancho, modo).Length, $"{modo} Gancho");
                Assert.AreEqual(1, EscuelaPeleaLogica.SecuenciaBotones(LeccionEscuela.Barrida, modo).Length, $"{modo} Barrida");
                Assert.AreEqual(3, EscuelaPeleaLogica.SecuenciaBotones(LeccionEscuela.ComboAereo, modo).Length, $"{modo} ComboAereo");
            }
        }

        [Test]
        public void Demo_ComboPunosYComboAereo_ConectanTodosLosGolpes_ACamaraLenta()
        {
            SimularDemo(LeccionEscuela.ComboPunos, out int golpesPunos, out bool ganchosPunos, out bool aereaPunos);
            Assert.AreEqual(3, golpesPunos, "La demo del combo de puños debe conectar los 3 golpes");
            Assert.IsFalse(ganchosPunos);
            Assert.IsFalse(aereaPunos);

            SimularDemo(LeccionEscuela.ComboAereo, out int golpesAereo, out bool ganchosAereo, out bool aereaAereo);
            Assert.AreEqual(2, golpesAereo, "La demo del combo aéreo debe conectar 2 golpes (gancho + patada aérea)");
            Assert.IsTrue(ganchosAereo, "La demo del combo aéreo debe conectar el gancho");
            Assert.IsTrue(aereaAereo, "La demo del combo aéreo debe conectar la patada aérea con el rival en el aire");
        }

        private static void SimularDemo(LeccionEscuela leccion, out int golpesConectados, out bool conectoGancho, out bool conectoPatadaAerea)
        {
            var yo = new Peleador { X = -1.1f, Mira = 1 };
            var rival = new Peleador { X = 1.0f, Mira = -1 };
            float duracion = EscuelaPeleaLogica.DuracionDemo(leccion);
            float dtCuadro = (1f / 60f) * 0.6f; // cámara lenta 0.6x como en EscuelaPelea.Demostracion
            float sobra = 0f, congelado = 0f, tDemo = 0f;
            int pasoDemo = 0;
            ControlPelea pendiente = default;
            golpesConectados = 0;
            conectoGancho = false;
            conectoPatadaAerea = false;

            while (tDemo < duracion)
            {
                tDemo += dtCuadro;
                if (congelado > 0f) congelado -= dtCuadro;
                else
                {
                    EscuelaPeleaLogica.SiguientePasoDemo(leccion, tDemo, yo, ref pasoDemo, ref pendiente);
                    sobra += dtCuadro;
                    while (sobra >= Dt)
                    {
                        sobra -= Dt;
                        yo.Avanzar(Dt, pendiente, rival.X);
                        pendiente = default;
                        rival.Avanzar(Dt, default, yo.X);
                        if (yo.Conecta(rival, out var g))
                        {
                            bool rivalEnAire = rival.EnElAire;
                            var r = rival.Recibir(g, yo.Mira);
                            golpesConectados++;
                            if (yo.Estado == EstadoPelea.Gancho) conectoGancho = true;
                            if (yo.Estado == EstadoPelea.PatadaAerea && rivalEnAire) conectoPatadaAerea = true;
                            if (r != ResultadoGolpe.Nada)
                            {
                                bool fuerte = r != ResultadoGolpe.Golpe || g.Dano >= 9;
                                congelado = Mathf.Max(congelado, r == ResultadoGolpe.Nocaut ? 0.17f : fuerte ? 0.10f : 0.05f);
                            }
                        }
                        yo.Vida = Peleador.VidaMaxima;
                        rival.Vida = Peleador.VidaMaxima;
                    }
                }
            }
        }

        [Test]
        public void C4_ControlesPelea_MostrarLineaCombos_OcultaYRestauraSinAfectarDefault()
        {
            var canvasGo = new GameObject("TestControlesCanvas", typeof(RectTransform), typeof(Canvas));
            try
            {
                var ctrl = new ControlesPelea((RectTransform)canvasGo.transform);
                var combos = canvasGo.transform.Find("Controles")?.GetComponentInChildren<Text>(true);
                Transform combosTr = null;
                foreach (Transform t in canvasGo.transform.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == "Combos") { combosTr = t; break; }
                }
                Assert.IsNotNull(combosTr, "Debe existir la línea Combos por defecto.");
                Assert.IsTrue(combosTr.gameObject.activeSelf, "Por defecto en pelea normal Combos debe estar visible.");

                ctrl.MostrarLineaCombos(false);
                Assert.IsFalse(combosTr.gameObject.activeSelf, "En lecciones 1..4 Combos debe ocultarse.");

                ctrl.MostrarLineaCombos(true);
                Assert.IsTrue(combosTr.gameObject.activeSelf, "Al pasar de la lección 4 Combos debe volver a mostrarse.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(canvasGo);
            }
        }
    }
}
