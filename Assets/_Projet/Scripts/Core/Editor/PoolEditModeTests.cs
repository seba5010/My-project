#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using VillaDelChef.Economy;
using VillaDelChef.EditorTools;
using VillaDelChef.Network;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Protocol;
using VillaDelChef.NPC;
using VillaDelChef.Pool;
using VillaDelChef.Save;
using VillaDelChef.UI.Pool;
using VillaDelChef.URBAN.Interiores;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_POOL")]
    public sealed class PoolEditModeTests
    {
        private Scene _testScene;
        private string _tempDir;
        private SaveManager _saveMgr;
        private EconomyManager _ecoMgr;

        [SetUp]
        public void SetUp()
        {
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("PoolEditModeTests");
            _testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(_testScene);

            _tempDir = Path.Combine(Path.GetTempPath(), "vdc_pool_tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            PoolRegistro.UsarParaPruebas(new PoolRegistro(Path.Combine(_tempDir, "pool.json")));

            var saveGo = new GameObject("SaveManager_Test");
            SceneManager.MoveGameObjectToScene(saveGo, _testScene);
            _saveMgr = saveGo.AddComponent<SaveManager>();
            _saveMgr.CurrentSave = new SaveData { currentDay = 1, coins = 10000, selectedPlayerCharacterID = "camilo" };

            var ecoGo = new GameObject("EconomyManager_Test");
            SceneManager.MoveGameObjectToScene(ecoGo, _testScene);
            _ecoMgr = ecoGo.AddComponent<EconomyManager>();
            _ecoMgr.RestoreCoinsSnapshot(10000);
        }

        [TearDown]
        public void TearDown()
        {
            if (PoolUI.Activa != null) PoolUI.Activa.Cerrar();
            if (TiendaTacosUI.Activa != null) TiendaTacosUI.Activa.Cerrar();
            PoolRegistro.UsarParaPruebas(null);

            if (_testScene.IsValid() && _testScene.isLoaded)
                EditorSceneManager.CloseScene(_testScene, true);

            try
            {
                if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
                    Directory.Delete(_tempDir, true);
            }
            catch (Exception) { }
        }

        private static PoolFisica.Mesa CargarMesaPrueba()
        {
            var mesa = PoolFisica.CargarMesaDesdeResources();
            if (mesa != null) return mesa;

            string rutaMuestra = Path.GetFullPath(Path.Combine(
                Application.dataPath, "..", "Reports", "Dispatch", "arte", "casino2", "salida", "pool_mesa.json"));
            if (File.Exists(rutaMuestra))
                return PoolFisica.CargarMesa(File.ReadAllText(rutaMuestra));

            return PoolFisica.CrearMesaPorDefecto();
        }

        [Test]
        public void ChoqueFrontal_TraspasaVelocidad()
        {
            var fisica = new PoolFisica(CargarMesaPrueba());
            fisica.ResetearBolas(true);
            fisica.Posiciones[0] = new Vector2(200f, 160f);
            fisica.EnMesa[0] = true;
            fisica.Posiciones[1] = new Vector2(260f, 160f);
            fisica.EnMesa[1] = true;

            fisica.AplicarTiro(0f, 400f);
            for (int i = 0; i < 120; i++)
                fisica.Paso(false);

            Assert.Greater(fisica.Velocidades[1].x, 220f, "La bola objetivo debe recibir la mayor parte de la velocidad.");
            Assert.Less(fisica.Velocidades[0].magnitude, 40f, "La blanca debe quedar casi detenida tras un choque frontal.");
        }

        [Test]
        public void DoscientosSaques_NingunaBolaSeSaleDeLaMesa()
        {
            var mesa = CargarMesaPrueba();
            var reglas = new PoolReglas(new PoolFisica(mesa));
            var rng = new System.Random(12345);

            for (int i = 0; i < 200; i++)
            {
                reglas.IniciarPartida(0);
                float ang = (float)(rng.NextDouble() * 0.5 - 0.25);
                float fuerza = Mathf.Lerp(350f, PoolFisica.FuerzaMaxima, (float)rng.NextDouble());
                reglas.EjecutarTiroCompleto(ang, fuerza);

                for (int b = 0; b < PoolFisica.CantidadBolas; b++)
                {
                    if (!reglas.Fisica.EnMesa[b]) continue;
                    Vector2 p = reglas.Fisica.Posiciones[b];
                    Assert.GreaterOrEqual(p.x, 0f, $"Bola {b} salió por la izquierda en saque {i}.");
                    Assert.LessOrEqual(p.x, mesa.Ancho, $"Bola {b} salió por la derecha en saque {i}.");
                    Assert.GreaterOrEqual(p.y, 0f, $"Bola {b} salió por arriba en saque {i}.");
                    Assert.LessOrEqual(p.y, mesa.Alto, $"Bola {b} salió por abajo en saque {i}.");
                }
            }
        }

        [Test]
        public void MismoTiro_MismoResultadoDeterminista()
        {
            var mesa = CargarMesaPrueba();
            var r1 = new PoolReglas(new PoolFisica(mesa));
            var r2 = new PoolReglas(new PoolFisica(mesa));
            r1.IniciarPartida(0);
            r2.IniciarPartida(0);

            r1.EjecutarTiroCompleto(0.04f, 820f, 0.2f, -0.3f);
            r2.EjecutarTiroCompleto(0.04f, 820f, 0.2f, -0.3f);

            for (int b = 0; b < PoolFisica.CantidadBolas; b++)
            {
                Assert.AreEqual(r1.Fisica.EnMesa[b], r2.Fisica.EnMesa[b]);
                Assert.AreEqual(r1.Fisica.Posiciones[b].x, r2.Fisica.Posiciones[b].x, 1e-4f);
                Assert.AreEqual(r1.Fisica.Posiciones[b].y, r2.Fisica.Posiciones[b].y, 1e-4f);
            }
        }

        [Test]
        public void TiroRectoATronera_Entra()
        {
            var fisica = new PoolFisica(CargarMesaPrueba());
            fisica.ResetearBolas(true);
            Vector2 tronera = fisica.DatosMesa.Troneras[0];
            fisica.Posiciones[1] = tronera + new Vector2(45f, 45f);
            fisica.EnMesa[1] = true;
            fisica.Posiciones[0] = tronera + new Vector2(95f, 95f);
            fisica.EnMesa[0] = true;

            float ang = Mathf.Atan2(fisica.Posiciones[1].y - fisica.Posiciones[0].y, fisica.Posiciones[1].x - fisica.Posiciones[0].x);
            var res = fisica.SimularTiro(ang, 450f);

            Assert.IsFalse(fisica.EnMesa[1], "La bola apuntada recto a la tronera debe entrar.");
            Assert.Contains(1, res.BolasCaidas);
        }

        [Test]
        public void FaltasYFinalesBola8_Completos()
        {
            var mesa = CargarMesaPrueba();
            var reglas = new PoolReglas(new PoolFisica(mesa));

            // 1. No tocar ninguna bola -> falta y bola en mano
            reglas.IniciarPartida(0);
            reglas.EjecutarTiroCompleto(Mathf.PI, 320f);
            Assert.IsTrue(reglas.BolaEnMano);
            Assert.AreEqual(1, reglas.TurnoActual);
            Assert.IsNotEmpty(reglas.UltimaFalta);

            // 2. Meter la blanca -> falta y reposición
            reglas.Fisica.ResetearBolas(true);
            reglas.IniciarPartida(0);
            reglas.Fisica.Posiciones[0] = mesa.Troneras[0] + new Vector2(30f, 30f);
            reglas.Fisica.EnMesa[0] = true;
            float angBlanca = Mathf.Atan2(mesa.Troneras[0].y - reglas.Fisica.Posiciones[0].y, mesa.Troneras[0].x - reglas.Fisica.Posiciones[0].x);
            reglas.EjecutarTiroCompleto(angBlanca, 400f);
            Assert.IsTrue(reglas.Fisica.EnMesa[0]);
            Assert.IsTrue(reglas.BolaEnMano);
            Assert.AreEqual(1, reglas.TurnoActual);

            // 3. Tocar primero bola del rival -> falta
            reglas.IniciarPartida(0);
            reglas.Grupos[0] = GrupoPool.Lisas;
            reglas.Grupos[1] = GrupoPool.Rayadas;
            // Sacar del estado de saque con un tiro cualquiera
            reglas.EjecutarTiroCompleto(0f, 200f);
            reglas.Fisica.ResetearBolas(true);
            reglas.Fisica.Posiciones[0] = new Vector2(180f, 160f);
            reglas.Fisica.EnMesa[0] = true;
            reglas.Fisica.Posiciones[9] = new Vector2(240f, 160f); // rayada
            reglas.Fisica.EnMesa[9] = true;
            reglas.Fisica.Posiciones[1] = new Vector2(400f, 160f); // lisa
            reglas.Fisica.EnMesa[1] = true;
            // Asegurar turno del jugador 0
            if (reglas.TurnoActual != 0)
                reglas.PasarTurnoPorTiempo();
            reglas.EjecutarTiroCompleto(0f, 350f);
            Assert.IsTrue(reglas.BolaEnMano);
            Assert.IsTrue(reglas.UltimaFalta.Contains("rival"));

            // 4. Meter la 8 antes de tiempo -> pierde
            reglas.IniciarPartida(0);
            reglas.EjecutarTiroCompleto(0f, 200f);
            if (reglas.TurnoActual != 0) reglas.PasarTurnoPorTiempo();
            reglas.Grupos[0] = GrupoPool.Lisas;
            reglas.Grupos[1] = GrupoPool.Rayadas;
            reglas.Fisica.ResetearBolas(true);
            reglas.Fisica.Posiciones[1] = new Vector2(400f, 200f);
            reglas.Fisica.EnMesa[1] = true;
            reglas.Fisica.Posiciones[8] = mesa.Troneras[0] + new Vector2(35f, 35f);
            reglas.Fisica.EnMesa[8] = true;
            reglas.Fisica.Posiciones[0] = mesa.Troneras[0] + new Vector2(75f, 75f);
            reglas.Fisica.EnMesa[0] = true;
            float ang8 = Mathf.Atan2(mesa.Troneras[0].y - reglas.Fisica.Posiciones[0].y, mesa.Troneras[0].x - reglas.Fisica.Posiciones[0].x);
            reglas.EjecutarTiroCompleto(ang8, 420f);
            Assert.AreEqual(EstadoPartidaPool.Terminada, reglas.Estado);
            Assert.AreEqual(1, reglas.Ganador);

            // 5. Meter la 8 con grupo limpio -> gana
            reglas.IniciarPartida(0);
            reglas.EjecutarTiroCompleto(0f, 200f);
            if (reglas.TurnoActual != 0) reglas.PasarTurnoPorTiempo();
            reglas.Grupos[0] = GrupoPool.Lisas;
            reglas.Grupos[1] = GrupoPool.Rayadas;
            reglas.Fisica.ResetearBolas(true);
            reglas.Fisica.Posiciones[8] = mesa.Troneras[2] + new Vector2(-35f, 35f);
            reglas.Fisica.EnMesa[8] = true;
            reglas.Fisica.Posiciones[0] = mesa.Troneras[2] + new Vector2(-75f, 75f);
            reglas.Fisica.EnMesa[0] = true;
            float angGanar = Mathf.Atan2(mesa.Troneras[2].y - reglas.Fisica.Posiciones[0].y, mesa.Troneras[2].x - reglas.Fisica.Posiciones[0].x);
            reglas.EjecutarTiroCompleto(angGanar, 420f);
            Assert.AreEqual(EstadoPartidaPool.Terminada, reglas.Estado);
            Assert.AreEqual(0, reglas.Ganador);
        }

        [Test]
        public void Bot_SiempreDevuelveTiroValidoYSinDemoraInfinita()
        {
            var reglas = new PoolReglas(new PoolFisica(CargarMesaPrueba()));
            reglas.IniciarPartida(0);
            var bot = new PoolRival();
            bot.IniciarCalculo(reglas, NivelBotPool.Normal, new System.Random(7));

            int cuadros = 0;
            while (!bot.AvanzarCalculo(3.5) && cuadros < 200)
                cuadros++;

            Assert.IsTrue(bot.CalculoTerminado, "El bot debe terminar su cálculo en pocos cuadros.");
            var tiro = bot.ObtenerResultado();
            Assert.IsFalse(float.IsNaN(tiro.AnguloRad) || float.IsInfinity(tiro.AnguloRad));
            Assert.Greater(tiro.Fuerza, 0f);
            Assert.LessOrEqual(tiro.Fuerza, PoolFisica.FuerzaMaxima);
        }

        [Test]
        public void Bot_Medicion300Posiciones_FijoYLog()
        {
            var mesa = CargarMesaPrueba();
            float medFacil = MedirTasaAciertos(mesa, NivelBotPool.Facil, facilGeo: true, 300, 1001);
            float medNormalFacil = MedirTasaAciertos(mesa, NivelBotPool.Normal, facilGeo: true, 300, 2002);
            float medNormalDificil = MedirTasaAciertos(mesa, NivelBotPool.Normal, facilGeo: false, 300, 3003);
            float medDificil = MedirTasaAciertos(mesa, NivelBotPool.Dificil, facilGeo: true, 300, 4004);

            Debug.Log($"[Pool Bot QA 300 tiros] Fácil(fácil)={medFacil:P1} | Normal(fácil)={medNormalFacil:P1} | Normal(difícil)={medNormalDificil:P1} | Difícil(fácil)={medDificil:P1}");

            Assert.GreaterOrEqual(medNormalFacil, 0.55f, "Normal debe acertar la mayoría de tiros fáciles.");
            Assert.Greater(medDificil, medNormalFacil, "Difícil debe superar a Normal.");
            Assert.Greater(medNormalFacil, medFacil, "Normal debe superar a Fácil.");
        }

        private static float MedirTasaAciertos(PoolFisica.Mesa mesa, NivelBotPool nivel, bool facilGeo, int cantidad, int semilla)
        {
            var rng = new System.Random(semilla);
            int aciertos = 0;

            for (int i = 0; i < cantidad; i++)
            {
                var reglas = new PoolReglas(new PoolFisica(mesa));
                reglas.IniciarPartida(0);
                // Sacar del saque
                reglas.Grupos[0] = GrupoPool.Lisas;
                reglas.Grupos[1] = GrupoPool.Rayadas;
                reglas.Fisica.ResetearBolas(true);

                // Poner bola 1 cerca de la tronera 0 (esquina sup izq) y bola 2 para que no sea la última
                Vector2 tr = mesa.Troneras[0];
                float distTronera = facilGeo ? 70f + (float)rng.NextDouble() * 60f : 190f + (float)rng.NextDouble() * 90f;
                float corteGrados = facilGeo ? (float)(rng.NextDouble() * 20.0 - 10.0) : (float)(rng.NextDouble() * 50.0 + 28.0) * (rng.Next(2) == 0 ? 1f : -1f);

                Vector2 dirDesdeTr = new Vector2(0.75f, 0.66f).normalized;
                Vector2 pos1 = tr + dirDesdeTr * distTronera;
                float angCorte = Mathf.Atan2(dirDesdeTr.y, dirDesdeTr.x) + corteGrados * Mathf.Deg2Rad;
                Vector2 pos0 = pos1 + new Vector2(Mathf.Cos(angCorte), Mathf.Sin(angCorte)) * (facilGeo ? 75f : 120f);

                reglas.Fisica.Posiciones[1] = pos1;
                reglas.Fisica.EnMesa[1] = true;
                reglas.Fisica.Posiciones[2] = new Vector2(500f, 220f);
                reglas.Fisica.EnMesa[2] = true;
                reglas.Fisica.Posiciones[0] = pos0;
                reglas.Fisica.EnMesa[0] = true;

                // Forzar estado fuera de saque sin bola en mano
                var est = reglas.ExportarEstado();
                est.esSaque = false;
                est.bolaEnMano = false;
                est.turnoActual = 0;
                reglas.AplicarEstado(est);

                var tiro = PoolRival.ElegirTiroSync(reglas, nivel, rng);
                reglas.EjecutarTiroCompleto(tiro.AnguloRad, tiro.Fuerza);
                if (!reglas.Fisica.EnMesa[1]) aciertos++;
            }

            return aciertos / (float)cantidad;
        }

        [Test]
        public void PartidaCompleta_DificilContraFacil_TerminaEnMenosDe200Tiros()
        {
            var reglas = new PoolReglas(new PoolFisica(CargarMesaPrueba()));
            reglas.IniciarPartida(0);
            var rng = new System.Random(999);

            int tiros = 0;
            while (reglas.Estado == EstadoPartidaPool.Jugando && tiros < 200)
            {
                var nivel = reglas.TurnoActual == 0 ? NivelBotPool.Dificil : NivelBotPool.Facil;
                var tiro = PoolRival.ElegirTiroSync(reglas, nivel, rng);
                if (tiro.ColocoBlanca)
                    reglas.ColocarBlanca(tiro.PosicionBlanca);
                reglas.EjecutarTiroCompleto(tiro.AnguloRad, tiro.Fuerza);
                tiros++;
            }

            Assert.AreEqual(EstadoPartidaPool.Terminada, reglas.Estado, "La partida debe terminar antes de 200 tiros.");
            Assert.Less(tiros, 200);
        }

        [Test]
        public void PagoIngreso_PrimerDia_SegundoIngresoGratis_Y_DiaSiguiente()
        {
            int saldoInicial = _ecoMgr.Coins; // 10000
            var cuenta = PoolCuenta.Actual;

            var c1 = cuenta.CalcularCobroIngreso();
            Assert.IsTrue(c1.RequierePago);
            Assert.AreEqual(PoolCuenta.CostoEntrada, c1.CostoEntrada);
            Assert.AreEqual(PoolCuenta.CostoArriendoEquipo, c1.CostoEquipo);
            Assert.AreEqual(6500, c1.Total);

            Assert.IsTrue(cuenta.IntentarPagarIngreso(_ecoMgr, out _));
            Assert.AreEqual(saldoInicial - 6500, _ecoMgr.Coins);

            // Segundo ingreso el mismo día -> gratis
            var c2 = cuenta.CalcularCobroIngreso();
            Assert.IsFalse(c2.RequierePago);
            Assert.AreEqual(0, c2.Total);
            Assert.IsTrue(cuenta.IntentarPagarIngreso(_ecoMgr, out _));
            Assert.AreEqual(saldoInicial - 6500, _ecoMgr.Coins);

            // Día siguiente -> vuelve a cobrar
            _saveMgr.CurrentSave.currentDay = 2;
            _ecoMgr.RestoreCoinsSnapshot(20000);
            var c3 = cuenta.CalcularCobroIngreso();
            Assert.IsTrue(c3.RequierePago);
            Assert.AreEqual(6500, c3.Total);
            Assert.IsTrue(cuenta.IntentarPagarIngreso(_ecoMgr, out _));
            Assert.AreEqual(20000 - 6500, _ecoMgr.Coins);
        }

        [Test]
        public void PagoIngreso_TacoPropio_PlataInsuficiente_SinPartida_Y_JsonViejo()
        {
            var cuenta = PoolCuenta.Actual;

            // Plata insuficiente: no cobra nada a medias
            _ecoMgr.RestoreCoinsSnapshot(3000);
            Assert.IsFalse(cuenta.IntentarPagarIngreso(_ecoMgr, out string err));
            Assert.IsNotEmpty(err);
            Assert.AreEqual(3000, _ecoMgr.Coins);
            Assert.IsTrue(cuenta.CalcularCobroIngreso().RequierePago);

            // Taco propio: solo paga entrada ($1.500), arriendo $0
            _ecoMgr.RestoreCoinsSnapshot(50000);
            Assert.IsTrue(cuenta.ComprarTaco("pool_taco_pino", _ecoMgr, out _));
            Assert.AreEqual(25000, _ecoMgr.Coins);

            // Comprar el mismo taco una segunda vez falla y no cobra
            Assert.IsFalse(cuenta.ComprarTaco("pool_taco_pino", _ecoMgr, out _));
            Assert.AreEqual(25000, _ecoMgr.Coins);

            var cobroPropio = cuenta.CalcularCobroIngreso();
            Assert.IsTrue(cobroPropio.TieneTacoPropio);
            Assert.AreEqual(PoolCuenta.CostoEntrada, cobroPropio.CostoEntrada);
            Assert.AreEqual(0, cobroPropio.CostoEquipo);
            Assert.AreEqual(1500, cobroPropio.Total);
            Assert.IsTrue(cuenta.IntentarPagarIngreso(_ecoMgr, out _));
            Assert.AreEqual(23500, _ecoMgr.Coins);

            // Sin partida cargada: no cobra
            _saveMgr.CurrentSave = null;
            Assert.IsFalse(cuenta.CalcularCobroIngreso().RequierePago);
            Assert.IsTrue(cuenta.IntentarPagarIngreso(_ecoMgr, out _));
            Assert.AreEqual(23500, _ecoMgr.Coins);

            // pool.json antiguo sigue leyendo sin romperse
            string rutaViejo = Path.Combine(_tempDir, "viejo.json");
            File.WriteAllText(rutaViejo, "{\"rivales\":[{\"rivalId\":\"elena\",\"ganadas\":3,\"jugadas\":5}]}");
            var regViejo = new PoolRegistro(rutaViejo);
            Assert.AreEqual(3, regViejo.ObtenerGanadas("elena"));
            var cuentaVieja = new PoolCuenta(regViejo);
            Assert.IsFalse(cuentaVieja.TieneTacoPropio);
            Assert.AreEqual(PoolCuenta.TacoArrendadoId, cuentaVieja.TacoActivoId());
            Assert.AreEqual(6500, cuentaVieja.CalcularCobroIngreso(diaOverride: 1).Total);
        }

        [Test]
        public void Sucesos_FormateadosDesdeAmbosLados_Y_SinFraseEnRed()
        {
            foreach (SucesoPool suceso in Enum.GetValues(typeof(SucesoPool)))
            {
                if (suceso == SucesoPool.Ninguno) continue;

                string vista0 = PoolReglas.FormatearSuceso(suceso, actor: 0, turnoActual: 1, ganador: 0, dosEnAparato: false, indiceObservador: 0, nombreRival: "Camilo");
                string vista1 = PoolReglas.FormatearSuceso(suceso, actor: 0, turnoActual: 1, ganador: 0, dosEnAparato: false, indiceObservador: 1, nombreRival: "Ana");
                string vistaLocal = PoolReglas.FormatearSuceso(suceso, actor: 0, turnoActual: 1, ganador: 0, dosEnAparato: true, indiceObservador: 0);

                Assert.IsNotEmpty(vista0, $"Suceso {suceso} vista 0 vacía.");
                Assert.IsNotEmpty(vista1, $"Suceso {suceso} vista 1 vacía.");
                Assert.IsNotEmpty(vistaLocal, $"Suceso {suceso} vista 2 en aparato vacía.");

                if (suceso != SucesoPool.InicioPractica && suceso != SucesoPool.PracticaBlanca &&
                    suceso != SucesoPool.PracticaAcierto && suceso != SucesoPool.PracticaFallo)
                {
                    Assert.AreNotEqual(vista0, vista1, $"Suceso {suceso} debe verse distinto desde jugador 0 y jugador 1.");
                    Assert.IsTrue(vistaLocal.Contains("Jugador 1") || vistaLocal.Contains("Jugador 2"),
                        $"Suceso {suceso} en dos en aparato debe nombrar Jugador 1 o Jugador 2: '{vistaLocal}'");
                }
            }

            // En la red viaja el suceso, no la frase
            var reglasHost = new PoolReglas(new PoolFisica(CargarMesaPrueba()));
            var reglasGuest = new PoolReglas(new PoolFisica(CargarMesaPrueba()));
            reglasHost.IniciarPartida(0);
            reglasGuest.IniciarPartida(0);

            NetworkPacket paqueteEstado = null;
            var redHost = new PoolRed(reglasHost, true, pkt => { if (pkt.Type == NetworkPacketType.PoolEstado) paqueteEstado = pkt; });
            var redGuest = new PoolRed(reglasGuest, false, null);

            reglasHost.EjecutarTiroCompleto(Mathf.PI, 320f); // Falta: no tocó ninguna bola
            redHost.EnviarEstadoFinal();

            Assert.IsNotNull(paqueteEstado);
            var payload = paqueteEstado.GetPayload<PoolEstadoPayload>();
            Assert.IsEmpty(payload.mensajeEstado, "No debe viajar la frase en la red.");
            Assert.AreEqual((int)SucesoPool.FaltaSinContacto, payload.ultimoSuceso);

            Assert.IsTrue(redGuest.RecibirPaquete(paqueteEstado, simularEnMemoria: false));
            string msgHost = reglasHost.FormatearEstado(false, 0, "Invitado");
            string msgGuest = reglasGuest.FormatearEstado(false, 1, "Anfitrión");
            Assert.IsTrue(msgHost.Contains("No tocaste"), msgHost);
            Assert.IsTrue(msgGuest.Contains("para ti"), msgGuest);
        }

        [Test]
        public void PoolRed_EstadoAMitadDeTiro_AntesDelTiro_YNuncaTimeout6s()
        {
            var mesa = CargarMesaPrueba();

            // 1. Estado llega a mitad del tiro: no corta bolas, se aplica al parar sin re-evaluar, y encola tiro siguiente
            var r1 = new PoolReglas(new PoolFisica(mesa));
            r1.IniciarPartida(0); // Turno de 0 (anfitrión)
            var red1 = new PoolRed(r1, soyAnfitrion: false, enviar: null);

            var tiro1 = new NetworkPacket(NetworkPacketType.PoolTiro, "Host", new PoolTiroPayload { angulo = 0f, fuerza = 600f, numeroTiro = 1 });
            Assert.IsTrue(red1.RecibirPaquete(tiro1, simularEnMemoria: false));
            Assert.IsTrue(r1.Fisica.HayBolasEnMovimiento());

            // Llega PoolEstado con posiciones distintas mientras aún ruedan
            var estMitad = new PoolEstadoPayload
            {
                posX = new float[PoolFisica.CantidadBolas],
                posY = new float[PoolFisica.CantidadBolas],
                enMesa = new bool[PoolFisica.CantidadBolas],
                turnoActual = 0,
                numeroTiro = 1,
                ultimoSuceso = (int)SucesoPool.SigueTirando,
                actorSuceso = 0
            };
            for (int i = 0; i < PoolFisica.CantidadBolas; i++)
            {
                estMitad.posX[i] = 120f + i * 20f;
                estMitad.posY[i] = 160f;
                estMitad.enMesa[i] = true;
            }
            Assert.IsTrue(red1.RecibirPaquete(new NetworkPacket(NetworkPacketType.PoolEstado, "Host", estMitad), simularEnMemoria: false));
            Assert.IsTrue(r1.Fisica.HayBolasEnMovimiento(), "Las bolas deben seguir rodando sin cortarse en seco.");
            Assert.AreNotEqual(120f, r1.Fisica.Posiciones[0].x, "El estado no debe aplicarse hasta que paren.");

            // Llega un tiro siguiente mientras tanto -> queda en cola
            var tiro2 = new NetworkPacket(NetworkPacketType.PoolTiro, "Host", new PoolTiroPayload { angulo = 0.1f, fuerza = 400f, numeroTiro = 2 });
            Assert.IsTrue(red1.RecibirPaquete(tiro2, simularEnMemoria: false));
            Assert.AreEqual(1, red1.CantidadTirosEnCola);

            // Al terminar animación, aplica estado pendiente y despacha tiro 2 en orden
            while (r1.Fisica.HayBolasEnMovimiento()) r1.Fisica.Paso(false);
            red1.NotificarBolasDetenidas();
            Assert.AreEqual(SucesoPool.SigueTirando, r1.UltimoSuceso);
            Assert.AreEqual(0, red1.CantidadTirosEnCola);
            Assert.IsTrue(r1.Fisica.HayBolasEnMovimiento(), "El tiro 2 en cola debe haberse iniciado.");

            // 2. Estado llega antes del tiro -> se aplica de inmediato y el tiro viejo se ignora
            var r2 = new PoolReglas(new PoolFisica(mesa));
            r2.IniciarPartida(0);
            var red2 = new PoolRed(r2, soyAnfitrion: false, enviar: null);
            Assert.IsTrue(red2.RecibirPaquete(new NetworkPacket(NetworkPacketType.PoolEstado, "Host", estMitad), simularEnMemoria: false));
            Assert.AreEqual(120f, r2.Fisica.Posiciones[0].x, 0.01f);
            Assert.IsFalse(red2.RecibirPaquete(tiro1, simularEnMemoria: false), "Un tiro ya cubierto por estado previo debe ignorarse.");

            // 3. Estado nunca llega -> tras 6 s de parar las bolas usa resultado propio y sigue
            var r3 = new PoolReglas(new PoolFisica(mesa));
            r3.IniciarPartida(0);
            var red3 = new PoolRed(r3, soyAnfitrion: false, enviar: null);
            Assert.IsTrue(red3.RecibirPaquete(tiro1, simularEnMemoria: false));
            while (r3.Fisica.HayBolasEnMovimiento()) r3.Fisica.Paso(false);
            red3.NotificarBolasDetenidas();
            Assert.IsTrue(red3.EsperandoEstadoRemoto);

            red3.ActualizarTiempo(3f, false);
            Assert.IsTrue(red3.EsperandoEstadoRemoto, "A los 3 s aún debe esperar.");
            red3.ActualizarTiempo(3.5f, false);
            Assert.IsFalse(red3.EsperandoEstadoRemoto, "Pasados 6 s debe usar el resultado propio y seguir.");
        }

        [Test]
        public void Ciudad_ExtPoolEnVeredaNorteYungay_CercaDeHotelViento_Y_Alcanzable()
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

            GameObject cityRoot = PlazaCompositionBuilder.BuildVicunaCity2026InScene(_testScene);
            Assert.IsNotNull(cityRoot);

            ShopDoorTrigger puertaPool = null;
            ShopDoorTrigger puertaHotel = null;
            foreach (var d in UnityEngine.Object.FindObjectsByType<ShopDoorTrigger>(FindObjectsInactive.Include))
            {
                if (d == null) continue;
                if (string.Equals(d.shopID, "pool_taco", StringComparison.OrdinalIgnoreCase)) puertaPool = d;
                if (string.Equals(d.shopID, "hotel_viento", StringComparison.OrdinalIgnoreCase)) puertaHotel = d;
            }
            Assert.IsNotNull(puertaPool, "Debe existir la puerta de EXT-POOL (pool_taco).");
            Assert.IsNotNull(puertaHotel, "Debe existir la puerta de VIC-024 (hotel_viento).");

            GameObject hostPool = puertaPool.transform.parent.gameObject;
            Assert.GreaterOrEqual(hostPool.transform.position.x, 3f);
            Assert.LessOrEqual(hostPool.transform.position.x, 17f);
            Assert.Greater(hostPool.transform.position.y, puertaPool.transform.position.y, "La puerta debe mirar al sur (vereda norte de Yungay).");
            Assert.Less(Vector2.Distance(puertaPool.transform.position, puertaHotel.transform.position), 14f,
                "EXT-POOL debe quedar a menos de 14 casillas de VIC-024.");

            // Ninguna casa Manzana_ puede solapar el lote de EXT-POOL
            BoxCollider2D poolCol = hostPool.GetComponent<BoxCollider2D>();
            Assert.IsNotNull(poolCol);
            foreach (var box in cityRoot.GetComponentsInChildren<BoxCollider2D>(true))
            {
                if (box == null || !box.enabled || box.isTrigger || box == poolCol) continue;
                if (box.name.StartsWith("Manzana_", StringComparison.Ordinal))
                {
                    Assert.IsFalse(poolCol.bounds.Intersects(box.bounds),
                        $"La casa de relleno {box.name} solapa el lote de EXT-POOL.");
                }
            }

            // Puerta alcanzable caminando por BFS desde la plaza
            var solids = new List<BoxCollider2D>();
            foreach (var box in cityRoot.GetComponentsInChildren<BoxCollider2D>(true))
                if (box != null && box.enabled && !box.isTrigger) solids.Add(box);

            var blocked = new HashSet<Vector2Int>();
            foreach (var col in solids)
            {
                Vector2 center = (Vector2)col.transform.position + Vector2.Scale(col.offset, col.transform.lossyScale);
                Vector2 half = Vector2.Scale(col.size, col.transform.lossyScale) * 0.5f;
                for (int x = Mathf.FloorToInt(center.x - half.x - 0.3f) + 1; x < center.x + half.x + 0.3f; x++)
                    for (int y = Mathf.FloorToInt(center.y - half.y - 0.3f) + 1; y < center.y + half.y + 0.3f; y++)
                        blocked.Add(new Vector2Int(x, y));
            }

            var visited = new HashSet<Vector2Int>();
            var q = new Queue<Vector2Int>();
            var start = new Vector2Int(25, 50);
            visited.Add(start);
            q.Enqueue(start);
            Vector2Int[] dirs = { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right };
            while (q.Count > 0)
            {
                var cur = q.Dequeue();
                for (int d = 0; d < 4; d++)
                {
                    var nxt = cur + dirs[d];
                    if (nxt.x < -10 || nxt.x > 40 || nxt.y < 30 || nxt.y > 120) continue;
                    if (!visited.Contains(nxt) && !blocked.Contains(nxt))
                    {
                        visited.Add(nxt);
                        q.Enqueue(nxt);
                    }
                }
            }

            Vector2Int frentePuerta = new Vector2Int(Mathf.RoundToInt(puertaPool.transform.position.x), Mathf.FloorToInt(puertaPool.transform.position.y - 0.8f)); // la vereda, un paso antes de la fachada
            Assert.IsTrue(visited.Contains(frentePuerta), $"La puerta de EXT-POOL en {frentePuerta} debe ser alcanzable caminando.");
        }

        [Test]
        public void AccionTiendaTacos_AbrePantalla()
        {
            Assert.IsFalse(TiendaTacosUI.Abierta);
            InteriorLocalInteraccion.EjecutarAccion("tienda_tacos", "tienda_cachivache");
            Assert.IsTrue(TiendaTacosUI.Abierta);
            TiendaTacosUI.Activa.Cerrar();
            Assert.IsFalse(TiendaTacosUI.Abierta);
        }

        [Test]
        public void PoolRegistro_ArchivoRoto_ParteDeCero()
        {
            string ruta = Path.Combine(_tempDir, "roto.json");
            File.WriteAllText(ruta, "{ esto no es json valido !!!");

            var reg = new PoolRegistro(ruta);
            Assert.AreEqual(0, reg.ObtenerGanadas("elena"));

            reg.RegistrarResultado("elena", true);
            var recargado = new PoolRegistro(ruta);
            Assert.AreEqual(1, recargado.ObtenerGanadas("elena"));
        }

        [Test]
        [Explicit("Simulación larga de 36 partidas con saque alternado")]
        public void MedirVictoriasPorNivel()
        {
            int[] victorias = new int[3];
            for (int a = 0; a < 2; a++)
            for (int b = a + 1; b < 3; b++)
            for (int i = 0; i < 12; i++)
            {
                var reglas = new PoolReglas(new PoolFisica(CargarMesaPrueba()));
                reglas.IniciarPartida(i % 2);
                var rng = new System.Random(1000 + i);
                for (int t = 0; reglas.Estado == EstadoPartidaPool.Jugando && t < 240; t++)
                {
                    var rival = (NivelBotPool)(reglas.TurnoActual == 0 ? a : b);
                    var tiro = PoolRival.ElegirTiroSync(reglas, rival, rng);
                    if (tiro.ColocoBlanca) Assert.IsTrue(reglas.ColocarBlanca(tiro.PosicionBlanca));
                    reglas.EjecutarTiroCompleto(tiro.AnguloRad, tiro.Fuerza);
                }
                Assert.AreEqual(EstadoPartidaPool.Terminada, reglas.Estado);
                victorias[reglas.Ganador == 0 ? a : b]++;
            }
            for (int i = 0; i < 3; i++) Debug.Log($"{(NivelBotPool)i} ganó {victorias[i]} de 24");
        }

        [Test]
        public void RedSimulada_PartidaCompletaQuedaIgualEnAmbosLados()
        {
            var mesa = CargarMesaPrueba();
            var rHost = new PoolReglas(new PoolFisica(mesa));
            var rClient = new PoolReglas(new PoolFisica(mesa));
            rHost.IniciarPartida(0);
            rClient.IniciarPartida(0);

            PoolRed redHost = null;
            PoolRed redClient = null;
            redHost = new PoolRed(rHost, true, pkt => redClient.RecibirPaquete(pkt, simularEnMemoria: true));
            redClient = new PoolRed(rClient, false, pkt => redHost.RecibirPaquete(pkt, simularEnMemoria: true));

            var rng = new System.Random(42);
            int tiros = 0;
            while (rHost.Estado == EstadoPartidaPool.Jugando && tiros < 200)
            {
                var activoRed = redHost.EsMiTurno ? redHost : redClient;
                var activoReglas = activoRed.Reglas;
                var tiro = PoolRival.ElegirTiroSync(activoReglas, NivelBotPool.Dificil, rng);

                Assert.IsTrue(activoRed.EnviarTiroLocal(tiro.AnguloRad, tiro.Fuerza, 0f, 0f, tiro.PosicionBlanca, tiro.ColocoBlanca));
                while (activoReglas.Fisica.HayBolasEnMovimiento())
                    activoReglas.Fisica.Paso(false);
                activoReglas.EvaluarFinDeTiro();
                activoRed.EnviarEstadoFinal();
                tiros++;
            }

            Assert.AreEqual(EstadoPartidaPool.Terminada, rHost.Estado);
            Assert.AreEqual(rHost.Estado, rClient.Estado);
            Assert.AreEqual(rHost.Ganador, rClient.Ganador);
            for (int b = 0; b < PoolFisica.CantidadBolas; b++)
            {
                Assert.AreEqual(rHost.Fisica.EnMesa[b], rClient.Fisica.EnMesa[b]);
                Assert.AreEqual(rHost.Fisica.Posiciones[b].x, rClient.Fisica.Posiciones[b].x, 1e-3f);
                Assert.AreEqual(rHost.Fisica.Posiciones[b].y, rClient.Fisica.Posiciones[b].y, 1e-3f);
            }
        }

        [Test]
        public void RedSimulada_TiroFueraDeTurnoSeIgnora_EstadoSeCorrige_YDesconexionSigueConBot()
        {
            var mesa = CargarMesaPrueba();
            var rHost = new PoolReglas(new PoolFisica(mesa));
            var rClient = new PoolReglas(new PoolFisica(mesa));
            rHost.IniciarPartida(0);
            rClient.IniciarPartida(0);

            PoolRed redHost = null;
            PoolRed redClient = null;
            redHost = new PoolRed(rHost, true, pkt => redClient.RecibirPaquete(pkt, simularEnMemoria: true));
            redClient = new PoolRed(rClient, false, pkt => redHost.RecibirPaquete(pkt, simularEnMemoria: true));

            // Tiro fuera de turno del invitado debe fallar/ignorarse
            Assert.IsFalse(redClient.EnviarTiroLocal(0f, 300f, 0f, 0f, Vector2.zero, false));
            var pktIlegal = new NetworkPacket(NetworkPacketType.PoolTiro, "Client", new PoolTiroPayload
            {
                angulo = 0f,
                fuerza = 400f,
                numeroTiro = 1
            });
            Assert.IsFalse(redHost.RecibirPaquete(pktIlegal, simularEnMemoria: true));

            // Estado divergente se corrige con PoolEstado
            rClient.Fisica.Posiciones[1] = new Vector2(100f, 100f);
            redHost.EnviarEstadoFinal();
            Assert.AreEqual(rHost.Fisica.Posiciones[1].x, rClient.Fisica.Posiciones[1].x, 1e-3f);
            Assert.AreEqual(rHost.Fisica.Posiciones[1].y, rClient.Fisica.Posiciones[1].y, 1e-3f);

            // Si el otro se va, se marca desconexión y el bot puede continuar sobre la misma mesa
            bool aviso = false;
            redHost.RivalSeFueEvento += _ => aviso = true;
            redHost.MarcarRivalDesconectado();
            Assert.IsTrue(aviso);
            Assert.IsTrue(redHost.RivalDesconectado);

            var tiroBot = PoolRival.ElegirTiroSync(rHost, NivelBotPool.Normal, new System.Random(5));
            Assert.Greater(tiroBot.Fuerza, 0f);
        }

        [Test]
        public void AccionPool_AbrePantalla()
        {
            Assert.IsFalse(PoolUI.Abierta);
            InteriorLocalInteraccion.EjecutarAccion("pool", "test_pool");
            Assert.IsTrue(PoolUI.Abierta);
            PoolUI.Activa.Cerrar();
            Assert.IsFalse(PoolUI.Abierta);
        }

        [Test]
        public void ApuestaBot_CobroAlEmpezarYNoAlElegir_GanarOPerderCierraUnaVez()
        {
            _ecoMgr.RestoreCoinsSnapshot(30000);
            PoolRegistro.Actual.Datos.ultimoDiaEntrada = 1;
            PoolRegistro.Actual.Datos.ultimoDiaEquipo = 1;

            var ui = PoolUI.Abrir();
            ui.ElegirApuestaBotParaQa(2000);
            Assert.AreEqual(30000, _ecoMgr.Coins, "Elegir el monto no debe cobrar nada.");

            ui.IniciarUnJugador();
            Assert.AreEqual(28000, _ecoMgr.Coins, "Debe cobrar $2.000 recién al empezar.");
            Assert.AreEqual(1, PoolApuestaBot.Actual.PartidasHoy());
            ui.Cerrar();

            // Ganar da el pozo una sola vez aunque se cierre dos veces
            _ecoMgr.RestoreCoinsSnapshot(30000);
            var bolsaGanar = new BolsaApuesta();
            Assert.IsTrue(bolsaGanar.Poner(2000));
            Assert.AreEqual(28000, _ecoMgr.Coins);
            Assert.IsTrue(bolsaGanar.Cerrar(FinApuesta.Ganada, "Camilo"));
            Assert.IsFalse(bolsaGanar.Cerrar(FinApuesta.Ganada, "Camilo"));
            Assert.AreEqual(32000, _ecoMgr.Coins);

            // Perder no devuelve nada
            var bolsaPerder = new BolsaApuesta();
            Assert.IsTrue(bolsaPerder.Poner(2000));
            Assert.IsTrue(bolsaPerder.Cerrar(FinApuesta.Perdida, "Camilo"));
            Assert.AreEqual(30000, _ecoMgr.Coins);
        }

        [Test]
        public void ApuestaBot_IrseAMitadDePartida_PierdeApuesta()
        {
            _ecoMgr.RestoreCoinsSnapshot(30000);
            PoolRegistro.Actual.Datos.ultimoDiaEntrada = 1;
            PoolRegistro.Actual.Datos.ultimoDiaEquipo = 1;

            var ui = PoolUI.Abrir();
            ui.ElegirApuestaBotParaQa(2000);
            ui.IniciarUnJugador();
            Assert.AreEqual(28000, _ecoMgr.Coins);

            // Primer Cerrar abre confirmación y no cierra todavía
            ui.Cerrar();
            Assert.IsTrue(PoolUI.Abierta);
            var btnIrme = GameObject.Find("BtnConfirmarIrme")?.GetComponent<UnityEngine.UI.Button>();
            Assert.IsNotNull(btnIrme);
            btnIrme.onClick.Invoke();

            Assert.IsFalse(PoolUI.Abierta);
            Assert.AreEqual(28000, _ecoMgr.Coins, "Al irse a mitad de partida debe perder la apuesta.");
        }

        [Test]
        public void ApuestaBot_Limite4PorDiaYSeRenuevaAlDiaSiguiente()
        {
            var botAp = PoolApuestaBot.Actual;
            for (int i = 0; i < PoolApuestaBot.MaxApuestasPorDia; i++)
            {
                Assert.IsTrue(botAp.PuedeApostar(1000, NivelBotPool.Normal, 30000, out _, diaOverride: 1));
                botAp.RegistrarPartidaApostada(diaOverride: 1);
            }

            Assert.IsFalse(botAp.PuedeApostar(1000, NivelBotPool.Normal, 30000, out string motivo, diaOverride: 1));
            Assert.IsNotEmpty(motivo);
            Assert.AreEqual(0, botAp.PartidasRestantesHoy(diaOverride: 1));

            // Día siguiente se renueva
            Assert.IsTrue(botAp.PuedeApostar(1000, NivelBotPool.Normal, 30000, out _, diaOverride: 2));
            Assert.AreEqual(PoolApuestaBot.MaxApuestasPorDia, botAp.PartidasRestantesHoy(diaOverride: 2));
        }

        [Test]
        public void ApuestaBot_Facil_CajaMinima_SinPartida_YJsonAntiguo()
        {
            var botAp = PoolApuestaBot.Actual;

            Assert.IsFalse(botAp.PuedeApostar(1000, NivelBotPool.Facil, 50000, out string mFacil, diaOverride: 1));
            Assert.AreEqual("En Fácil se juega por honor.", mFacil);

            Assert.IsFalse(botAp.PuedeApostar(2000, NivelBotPool.Normal, TarjetaCtm.CajaIntocable + 1000, out string mCaja, diaOverride: 1));
            Assert.IsNotEmpty(mCaja);
            Assert.IsTrue(botAp.PuedeApostar(2000, NivelBotPool.Normal, TarjetaCtm.CajaIntocable + 2000, out _, diaOverride: 1));

            _saveMgr.CurrentSave = null;
            Assert.IsFalse(botAp.PuedeApostar(1000, NivelBotPool.Normal, 50000, out string mSin));
            Assert.IsNotEmpty(mSin);

            string rutaViejo = Path.Combine(_tempDir, "pool_viejo_apuesta.json");
            File.WriteAllText(rutaViejo, "{\"rivales\":[{\"rivalId\":\"camilo\",\"ganadas\":2,\"jugadas\":4}]}");
            var regViejo = new PoolRegistro(rutaViejo);
            var apVieja = new PoolApuestaBot(regViejo);
            Assert.AreEqual(2, regViejo.ObtenerGanadas("camilo"));
            Assert.AreEqual(0, apVieja.PartidasHoy(diaOverride: 1));
            Assert.IsTrue(apVieja.PuedeApostar(1000, NivelBotPool.Dificil, 50000, out _, diaOverride: 1));
        }

        [Test]
        public void ApuestaRed_AcuerdoIdaYVuelta_CambioQuitaAceptado_PoolParteValidadoYRepetido()
        {
            var host = new ApuestaVs(100000);
            var guest = new ApuestaVs(50000); // tope 10.000

            var pktH1 = new NetworkPacket(NetworkPacketType.PoolApuesta, "Host", host.Mensaje());
            guest.Recibir(pktH1.GetPayload<ChefVsChefBetPayload>());
            var pktG1 = new NetworkPacket(NetworkPacketType.PoolApuesta, "Guest", guest.Mensaje());
            host.Recibir(pktG1.GetPayload<ChefVsChefBetPayload>());

            host.Cambiar(5000);
            host.Aceptar();
            guest.Recibir(new NetworkPacket(NetworkPacketType.PoolApuesta, "Host", host.Mensaje()).GetPayload<ChefVsChefBetPayload>());
            Assert.AreEqual(5000, guest.Monto);
            Assert.IsFalse(guest.Acordada);

            guest.Aceptar();
            host.Recibir(new NetworkPacket(NetworkPacketType.PoolApuesta, "Guest", guest.Mensaje()).GetPayload<ChefVsChefBetPayload>());
            Assert.IsTrue(host.Acordada);
            Assert.IsTrue(guest.Acordada);

            // Cambio de monto quita el aceptado del otro
            host.Cambiar(8000);
            guest.Recibir(new NetworkPacket(NetworkPacketType.PoolApuesta, "Host", host.Mensaje()).GetPayload<ChefVsChefBetPayload>());
            Assert.IsFalse(guest.Listo);
            Assert.IsFalse(guest.Acordada);

            // PoolParte con monto no aceptado falla Vale()
            var parteMalo = new NetworkPacket(NetworkPacketType.PoolParte, "Host", new PoolPartePayload { monto = 9000, jugadorQueSaca = 0 });
            Assert.IsFalse(guest.Vale(parteMalo.GetPayload<PoolPartePayload>().monto));

            // PoolParte repetido no cobra dos veces con BolsaApuesta
            _ecoMgr.RestoreCoinsSnapshot(50000);
            var bolsa = new BolsaApuesta();
            Assert.IsTrue(bolsa.Poner(5000));
            Assert.IsFalse(bolsa.Poner(5000), "Un PoolParte repetido no debe cobrar dos veces.");
            Assert.AreEqual(45000, _ecoMgr.Coins);
        }

        [Test]
        public void ApuestaRed_RivalSeSale_ConexionCortada_YRevanchaConTopeNuevo()
        {
            // Rival se sale a propósito -> gana el pozo
            _ecoMgr.RestoreCoinsSnapshot(40000);
            var bolsaSalio = new BolsaApuesta();
            Assert.IsTrue(bolsaSalio.Poner(5000));
            Assert.IsTrue(bolsaSalio.Cerrar(FinApuesta.Ganada, "Rival"));
            Assert.AreEqual(45000, _ecoMgr.Coins);

            // Conexión cortada -> recupera su apuesta
            _ecoMgr.RestoreCoinsSnapshot(40000);
            var bolsaCaida = new BolsaApuesta();
            Assert.IsTrue(bolsaCaida.Poner(5000));
            Assert.IsTrue(bolsaCaida.Cerrar(FinApuesta.Devuelta, "Rival"));
            Assert.AreEqual(40000, _ecoMgr.Coins);

            // Revancha vuelve al acuerdo con último monto recortado al tope nuevo y sin aceptar
            int ultimoMonto = 15000;
            var revancha = new ApuestaVs(30000); // tope nuevo 6.000
            revancha.Cambiar(ultimoMonto);
            Assert.AreEqual(6000, revancha.Monto);
            Assert.IsFalse(revancha.Listo);
            Assert.IsFalse(revancha.OtroListo);
        }

        [Test]
        public void PracticaYDosEnAparato_SiempreSinCobro()
        {
            _ecoMgr.RestoreCoinsSnapshot(30000);
            PoolRegistro.Actual.Datos.ultimoDiaEntrada = 1;
            PoolRegistro.Actual.Datos.ultimoDiaEquipo = 1;

            var ui = PoolUI.Abrir();
            ui.ElegirApuestaBotParaQa(5000);
            ui.IniciarPractica();
            Assert.AreEqual(30000, _ecoMgr.Coins);

            ui.IniciarDosEnAparato();
            Assert.AreEqual(30000, _ecoMgr.Coins);
            ui.Cerrar();
        }
    }
}
#endif
