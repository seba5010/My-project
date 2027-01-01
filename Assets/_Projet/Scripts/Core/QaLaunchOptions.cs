#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.Core
{
    /// <summary>
    /// Solo en builds de desarrollo: revisa el juego en pantalla sin tocar la partida real.
    /// -qaDir "carpeta" (guardado aislado y capturas) -qaScene 02_Restaurant -qaEvery 3 -qaSeconds 60 -qaTour 1 -qaNoIntro 1
    /// </summary>
    public sealed class QaLaunchOptions : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            string dir = Arg("-qaDir");
            if (string.IsNullOrEmpty(dir)) return;
            Directory.CreateDirectory(dir);
            SaveManager.SetSaveFilePathForTests(Path.Combine(dir, "villadelchef_save.json"));
            var go = new GameObject("[QaLaunchOptions]");
            DontDestroyOnLoad(go);
            go.AddComponent<QaLaunchOptions>().StartCoroutine(Run(dir));
        }

        private static IEnumerator Run(string dir)
        {
            if (Arg("-qaTransporte") == "1")
            {
                GameObject player = null;
                yield return PrepararCiudadSecciones(p => player = p);
                yield return QaTransporte.Ejecutar(dir, player);
                Application.Quit();
                yield break;
            }

            string qaInteriores = Arg("-qaInteriores");
            if (!string.IsNullOrEmpty(qaInteriores))
            {
                GameObject player = null;
                yield return PrepararCiudadSecciones(p => player = p);
                int exitCode = 0;
                yield return QaInteriores.Ejecutar(dir, qaInteriores, player, c => exitCode = c);
                Application.Quit(exitCode);
                yield break;
            }

            if (Arg("-qaCiudadSecciones") == "1")
            {
                yield return QaCiudadSecciones(dir);
                Application.Quit();
                yield break;
            }

            if (!string.IsNullOrEmpty(Arg("-qaIrA")))
            {
                yield return QaCiudadSecciones(dir);
                Application.Quit();
                yield break;
            }

            float every = Number("-qaEvery", 3f);
            float total = Number("-qaSeconds", 60f);
            string scene = Arg("-qaScene");
            bool jumped = string.IsNullOrEmpty(scene);
            float start = Time.realtimeSinceStartup;
            int shot = 0;
            while (Time.realtimeSinceStartup - start < total)
            {
                yield return new WaitForSecondsRealtime(every);
                string active = SceneManager.GetActiveScene().name;
                QaCaptura.Guardar(Path.Combine(dir, $"{shot++:000}_{active}.png"));
                yield return null;
                if (!jumped && active == "01_MainMenu")
                {
                    jumped = true;
                    if (Arg("-qaCampania") != null) yield return QaCampania.EntrarDesdeElMenu(scene);
                    else SceneManager.LoadScene(scene);
                }
                if (jumped && active == "02_Restaurant" && Arg("-qaEscuela") != null)
                {
                    yield return QaEscuela(dir);
                    break;
                }
                if (jumped && active == "02_Restaurant" && !string.IsNullOrEmpty(Arg("-qaVs")))
                {
                    yield return PartidaVs(dir);
                    break;
                }
                if (jumped && active == "02_Restaurant" && !string.IsNullOrEmpty(Arg("-qaSocial")))
                {
                    yield return QaSocial.Ejecutar(dir);
                    break;
                }
                if (jumped && active == "02_Restaurant" && Arg("-qaCampania") != null)
                {
                    yield return QaCampania.Ejecutar(dir, Number("-qaCampania", 300f), Number("-qaVelocidad", 4f));
                    break;
                }
                if (jumped && active == "02_Restaurant" && !string.IsNullOrEmpty(Arg("-qaTutorial")))
                {
                    yield return QaTutorial.Correr(dir);
                    break;
                }
                if (jumped && active == "02_Restaurant" && Arg("-qaSecretos") == "1")
                {
                    yield return QaSecretos(dir);
                    break;
                }
                if (jumped && active == "02_Restaurant" && Arg("-qaTour") == "1")
                {
                    yield return Tour(dir);
                    break;
                }
                if (jumped && active == "02_Restaurant" && Arg("-qaNuevos") == "1")
                {
                    yield return QaNuevos.Ejecutar(dir);
                    break;
                }
            }
            Application.Quit();
        }

        private static IEnumerator PrepararCiudadSecciones(Action<GameObject> onPlayerReady)
        {
            PlayerPrefs.SetInt("VillaDelChef_TutorialCompleted", 1);
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.tutorialCompleted = true;
                SaveManager.Instance.SaveGame();
            }

            SceneManager.LoadScene(VillaDelChef.URBAN.CiudadSecciones.EscenaBase);
            while (SceneManager.GetActiveScene().name != VillaDelChef.URBAN.CiudadSecciones.EscenaBase)
                yield return null;

            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.tutorialCompleted = true;
                SaveManager.Instance.SaveGame();
            }
            if (TutorialManager.Instance != null)
                TutorialManager.Instance.SkipTutorial();

            yield return new WaitForSecondsRealtime(0.5f);

            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                player.transform.position = new Vector3(56f, -5.5f, 0f);

            // Esperar a que cargue la seccion inicial
            float waitLimit = Time.realtimeSinceStartup + 15f;
            while (VillaDelChef.URBAN.CiudadSeccionLoader.Instance != null &&
                   VillaDelChef.URBAN.CiudadSeccionLoader.Instance.IsOperationInProgress &&
                   Time.realtimeSinceStartup < waitLimit)
            {
                yield return null;
            }
            yield return new WaitForSecondsRealtime(0.5f);
            onPlayerReady?.Invoke(player);
        }

        private static IEnumerator QaCiudadSecciones(string dir)
        {
            GameObject player = null;
            yield return PrepararCiudadSecciones(p => player = p);
            float hora = Number("-qaHora", -1f);
            if (hora >= 0f && WorldClockManager.Instance != null)
            {
                for (int guard = 0; guard < 1440 && WorldClockManager.Instance.CurrentHour != (int)hora; guard++)
                    WorldClockManager.Instance.AdvanceGameMinute();
                yield return new WaitForSecondsRealtime(3f);
            }
            QaCaptura.Guardar(Path.Combine(dir, "ciudad_00_inicio.png"));

            string irAId = Arg("-qaIrA");
            if (!string.IsNullOrEmpty(irAId) && player != null)
            {
                yield return QaIrADestino(dir, player, irAId);
                yield break;
            }

            string caminar = Arg("-qaCaminar");
            if (!string.IsNullOrEmpty(caminar) && player != null)
            {
                string[] rawPoints = caminar.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < rawPoints.Length; i++)
                {
                    if (player == null || SceneManager.GetActiveScene().name == NPC.ShopTransitionManager.ShopInteriorSceneName)
                        yield break;

                    string[] xy = rawPoints[i].Split(',');
                    if (xy.Length < 2) continue;
                    if (!float.TryParse(xy[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float px)) continue;
                    if (!float.TryParse(xy[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float py)) continue;

                    Vector3 target = new Vector3(px, py, player.transform.position.z);
                    float walkTimeout = Time.realtimeSinceStartup + 45f;
                    while (player != null &&
                           SceneManager.GetActiveScene().name != NPC.ShopTransitionManager.ShopInteriorSceneName &&
                           Vector2.Distance(player.transform.position, target) > 0.25f &&
                           Time.realtimeSinceStartup < walkTimeout)
                    {
                        player.transform.position = Vector3.MoveTowards(player.transform.position, target, 6f * Time.unscaledDeltaTime);
                        if (player.TryGetComponent(out Rigidbody2D rbPaseo)) { rbPaseo.linearVelocity = Vector2.zero; rbPaseo.position = player.transform.position; }
                        yield return null;
                    }
                    if (player == null || SceneManager.GetActiveScene().name == NPC.ShopTransitionManager.ShopInteriorSceneName)
                        yield break;

                    yield return new WaitForSecondsRealtime(0.4f);
                    QaCaptura.Guardar(Path.Combine(dir, $"ciudad_{i + 1:00}_{px:0}_{py:0}.png"));
                    yield return null;
                }
            }

            var phone = FindAnyObjectByType<PhoneUIController>(FindObjectsInactive.Include);
            if (phone != null)
            {
                phone.TogglePhone();
                phone.ShowMapa();
                yield return new WaitForSecondsRealtime(1.2f);
                QaCaptura.Guardar(Path.Combine(dir, "mapa_completo.png"));
                yield return null;
                yield return phone.AcercarMapaParaQa(2.2f);
                QaCaptura.Guardar(Path.Combine(dir, "mapa_cerca.png"));
                yield return null;
            }
        }

        private static IEnumerator QaIrADestino(string dir, GameObject player, string destinoId)
        {
            if (!VillaDelChef.URBAN.GuiaCiudad.ActivarGuia(destinoId, player.transform.position))
            {
                Debug.LogWarning($"[QA -qaIrA] No se encontro destino '{destinoId}'.");
                yield break;
            }

            // Captura del mapa con la ruta activa
            var phone = FindAnyObjectByType<PhoneUIController>(FindObjectsInactive.Include);
            if (phone != null)
            {
                phone.OpenToView(PhoneUIController.View.Mapa);
                yield return new WaitForSecondsRealtime(0.6f);
                QaCaptura.Guardar(Path.Combine(dir, $"qa_ira_{destinoId}_mapa.png"));
                yield return null;
                if (phone.IsOpenForTests) phone.TogglePhone();
                yield return new WaitForSecondsRealtime(0.3f);
            }

            bool EntroAlLocal() =>
                player == null ||
                SceneManager.GetActiveScene().name == NPC.ShopTransitionManager.ShopInteriorSceneName;

            IEnumerator CapturarEntradaYSalir()
            {
                yield return new WaitForSecondsRealtime(1f);
                QaCaptura.Guardar(Path.Combine(dir, $"qa_ira_{destinoId}_dentro.png"));
                Debug.Log($"[QA -qaIrA] entro al local {destinoId}");
            }

            // Caminar siguiendo la ruta y capturar en cada cruce
            var ruta = new List<Vector2>(VillaDelChef.URBAN.GuiaCiudad.RutaActual);
            int cruceIdx = 0;
            Rigidbody2D rbQa = player.GetComponent<Rigidbody2D>();
            Vector3 posQa = player.transform.position;
            for (int i = 1; i < ruta.Count; i++)
            {
                if (EntroAlLocal())
                {
                    yield return CapturarEntradaYSalir();
                    yield break;
                }

                Vector3 target = new Vector3(ruta[i].x, ruta[i].y, player.transform.position.z);
                float timeout = Time.realtimeSinceStartup + 45f;
                while (!EntroAlLocal() &&
                       Vector2.Distance(player.transform.position, target) > 0.35f &&
                       Time.realtimeSinceStartup < timeout &&
                       VillaDelChef.URBAN.GuiaCiudad.GuiaActiva)
                {
                    posQa = Vector3.MoveTowards(
                        posQa,
                        target,
                        VillaDelChef.URBAN.GuiaCiudad.VelocidadCaminata * Time.unscaledDeltaTime);
                    player.transform.position = posQa;
                    if (rbQa != null)
                    {
                        // La interpolación del cuerpo físico devolvía al jugador si solo se movía el transform.
                        rbQa.linearVelocity = Vector2.zero;
                        rbQa.position = posQa;
                    }
                    VillaDelChef.URBAN.GuiaCiudad.ActualizarProgreso(
                        player.transform.position,
                        SceneManager.GetActiveScene().name);
                    yield return null;
                }

                if (EntroAlLocal())
                {
                    yield return CapturarEntradaYSalir();
                    yield break;
                }

                // Esperar si se esta cargando una seccion aditiva
                float waitLoad = Time.realtimeSinceStartup + 8f;
                while (VillaDelChef.URBAN.CiudadSeccionLoader.Instance != null &&
                       VillaDelChef.URBAN.CiudadSeccionLoader.Instance.IsOperationInProgress &&
                       Time.realtimeSinceStartup < waitLoad)
                {
                    yield return null;
                }

                yield return new WaitForSecondsRealtime(0.25f);
                if (EntroAlLocal())
                {
                    yield return CapturarEntradaYSalir();
                    yield break;
                }

                QaCaptura.Guardar(Path.Combine(dir, $"qa_ira_{destinoId}_cruce_{cruceIdx++:00}.png"));
                yield return null;
                if (EntroAlLocal())
                {
                    yield return CapturarEntradaYSalir();
                    yield break;
                }
                if (!VillaDelChef.URBAN.GuiaCiudad.GuiaActiva) break;
            }
        }

        /// <summary>
        /// Juega sola una partida de Chef VS Chef. -qaVs practica | crear | entrar.
        /// Con -qaCodigo "archivo" quien crea la sala deja ahí el código y quien entra lo lee.
        /// </summary>
        private static IEnumerator PartidaVs(string dir)
        {
            int n = 0;
            void Foto(string name) => QaCaptura.Guardar(Path.Combine(dir, $"vs_{n++:00}_{name}.png"));
            string papel = Arg("-qaVs"), archivo = Arg("-qaCodigo");
            Network.Modes.ChefVsChefController.QaPlaytestUnlockEnabled = true;
            UI.Multiplayer.Junta3UI.PeleaAutomatica = true;
            UI.Multiplayer.Junta3UI.EmpateForzado = !string.IsNullOrEmpty(Arg("-qaEmpate"));
            UI.Multiplayer.Junta3UI.EmpatePeleaForzado = Arg("-qaEmpatePelea") == "1";
            if (!string.IsNullOrEmpty(Arg("-qaGanaAsaltos")))
                UI.Multiplayer.Junta3UI.GanaAsaltosQa = Arg("-qaGanaAsaltos").Split(',');
            UI.Multiplayer.Junta3UI.VotoEmpateQa = string.Equals(Arg("-qaVotoEmpate"), "empate", StringComparison.OrdinalIgnoreCase)
                ? Network.Modes.EleccionEmpate.Empate
                : Network.Modes.EleccionEmpate.Desempate;
            if (!string.IsNullOrEmpty(Arg("-qaChefs"))) UI.Multiplayer.Junta3UI.ChefsDePrueba = Arg("-qaChefs").Split(',');
            UI.Multiplayer.Junta3UI.EscenarioDePrueba = Network.Modes.EscenarioPelea.Parse(Arg("-qaEscenario"));
            UI.Multiplayer.Junta3UI.CieloDePrueba = Network.Modes.EscenarioPelea.ParseCielo(Arg("-qaCielo"));
            UI.Multiplayer.ControlesPelea.MostrarTactil = !string.IsNullOrEmpty(Arg("-qaTactil"));
            float.TryParse(Arg("-qaRonda"), out float corta); // segundos por ronda en la práctica
            UI.Multiplayer.ApuestaUI.Automatica = int.TryParse(Arg("-qaApuesta"), out int apuesta) ? apuesta : 0;
            yield return new WaitForSecondsRealtime(3f);
            TutorialManager.Instance.SkipTutorial();
            yield return new WaitForSecondsRealtime(1f);
            int monedas = Economy.EconomyManager.Instance.Coins;
            var phone = FindAnyObjectByType<PhoneUIController>(FindObjectsInactive.Include);
            phone.TogglePhone();
            phone.ShowMultijugador();
            yield return new WaitForSecondsRealtime(1f);
            Foto("telefono");
            yield return null;
            phone.TogglePhone();

            // -qaGrabar 60 deja los cuadros y el sonido en la carpeta "video", para armar los videos del juego.
            float porSegundo = Number("-qaGrabar", 0f);
            var grabadora = porSegundo > 0f ? GrabadoraQa.Empezar(dir, porSegundo) : null;
            var elegidos = UI.Multiplayer.Junta3UI.ChefsDePrueba;
            if (elegidos != null) SaveManager.Instance.CurrentSave.playerName = Characters.CharacterCatalog.Load(elegidos[0])?.displayName ?? elegidos[0];

            var modoQa = ModoQa();
            if (papel == "practica")
            {
                UI.Multiplayer.ElegirModoVsUI.Abrir("¿CÓMO QUIERES JUGAR?", m => UI.Multiplayer.Junta3UI.Practicar(m));
                yield return new WaitForSecondsRealtime(grabadora != null ? 4.5f : 1.6f);
                Foto("modos");
                yield return null;
                Tocar("Jugar_" + modoQa);
                yield return null;
                if (GameObject.Find("EscuelaNo") != null)
                {
                    yield return new WaitForSecondsRealtime(0.4f);
                    Foto("escuela_pregunta");
                    yield return null;
                    Tocar("EscuelaNo");
                }
            }
            else
            {
                UI.Multiplayer.MultiplayerLobbyUI.ShowLobby();
                yield return new WaitForSecondsRealtime(1f);
                Tocar("TabVs");
                if (papel == "crear")
                {
                    var red = Network.MultiplayerManager.Instance;
                    Tocar("CreateOnlineBtn");
                    yield return new WaitForSecondsRealtime(0.5f);
                    Foto("modos");
                    yield return null;
                    Tocar("Jugar_" + modoQa);
                    yield return null;
                    if (GameObject.Find("EscuelaNo") != null)
                    {
                        yield return new WaitForSecondsRealtime(0.4f);
                        Foto("escuela_pregunta");
                        yield return null;
                        Tocar("EscuelaNo");
                    }
                    for (float t = 0f; t < 20f && string.IsNullOrEmpty(red.OnlineCode); t += Time.unscaledDeltaTime) yield return null;
                    Debug.Log($"[QA vs] sala {(string.IsNullOrEmpty(red.OnlineCode) ? "NO creada" : "creada")}");
                    if (!string.IsNullOrEmpty(red.OnlineCode)) File.WriteAllText(archivo, red.OnlineCode);
                }
                else
                {
                    for (float t = 0f; t < 60f && !File.Exists(archivo); t += Time.unscaledDeltaTime) yield return null;
                    yield return new WaitForSecondsRealtime(1f);
                    GameObject.Find("OnlineCodeInput").GetComponent<UnityEngine.UI.InputField>().text = File.ReadAllText(archivo);
                    Foto("codigo");
                    yield return null;
                    Tocar("JoinOnlineBtn");
                }
                yield return new WaitForSecondsRealtime(0.5f);
                Foto("sala");
                for (float t = 0f; t < 60f && UI.Multiplayer.ApuestaUI.Activa == null; t += Time.unscaledDeltaTime) yield return null;
                for (int i = 0; i < 4 && UI.Multiplayer.ApuestaUI.Activa != null; i++)
                {
                    yield return new WaitForSecondsRealtime(1.3f);
                    Foto("apuesta");
                }
                for (float t = 0f; t < 60f && !UI.Multiplayer.Junta3UI.Abierta; t += Time.unscaledDeltaTime) yield return null;
            }

            var vs = Network.Modes.ChefVsChefController.Instance;
            Debug.Log($"[QA vs] partida {(UI.Multiplayer.Junta3UI.Abierta ? "abierta" : "NO abierta")} como {papel}");
            if (!UI.Multiplayer.Junta3UI.Abierta) yield break;
            // Con la misma semilla y las mismas jugadas las ventas quedan iguales: obliga a pelear.
            int jugadas = 0;
            float proxima = 0f, foto = 0.2f, limite = Time.realtimeSinceStartup + 400f;
            int ronda = vs.Ronda;
            while (GameObject.Find("Junta3_Canvas/Resultado") == null && Time.realtimeSinceStartup < limite)
            {
                if (ronda != vs.Ronda) { ronda = vs.Ronda; jugadas = 0; }
                if (corta > 0f && papel == "practica") vs.AcortarRonda(corta);
                if (Time.realtimeSinceStartup > proxima)
                {
                    proxima = Time.realtimeSinceStartup + (grabadora != null ? 0.5f : 1.2f);
                    if ((jugadas < 12 || grabadora != null) && UI.Multiplayer.Junta3UI.Activa != null && UI.Multiplayer.Junta3UI.Activa.JugarSola()) jugadas++;
                }
                foto -= Time.unscaledDeltaTime;
                if (foto <= 0f && grabadora == null) { foto = vs.State == Network.Modes.ChefVsChefState.InMatch ? (vs.Arranque > 0f ? 0.4f : 14f) : 0.7f; Foto("partida"); }
                yield return null;
            }
            yield return new WaitForSecondsRealtime(1f);
            Foto("final");
            var banco = SaveManager.Instance.CurrentSave.bankMovements;
            Debug.Log($"[QA vs] {papel}: apuesta {apuesta}, monedas {monedas} -> {Economy.EconomyManager.Instance.Coins}, banco '{(banco.Count > 0 ? banco[0].label + " " + banco[0].amount : "sin movimientos")}'");
            yield return null;
            Debug.Log($"[QA vs] {papel}: modo {vs.Modo}, ventas {string.Join("+", vs.VentasPorRondaLocal)} contra {string.Join("+", vs.VentasPorRondaRival)}, rondas {vs.RondasLocal} a {vs.RondasRival}, asaltos {UI.Multiplayer.Junta3UI.Activa?.AsaltosLocal ?? 0} a {UI.Multiplayer.Junta3UI.Activa?.AsaltosRival ?? 0}, pelea {vs.HayDesempate}, gana {vs.WinnerId}, récord '{GameObject.Find("Junta3_Canvas/Resultado/Cartel/Record")?.GetComponent<UnityEngine.UI.Text>().text}'");
            yield return new WaitForSecondsRealtime(grabadora != null ? 4f : 1.5f);
            if (grabadora != null) yield return grabadora.Terminar();
        }

        private static IEnumerator QaEscuela(string dir)
        {
            Network.Modes.ChefVsChefController.QaPlaytestUnlockEnabled = true;
            UI.Multiplayer.EscuelaPelea.GuionAutomatico = true;
            UI.Multiplayer.ControlesPelea.MostrarTactil = !string.IsNullOrEmpty(Arg("-qaTactil"));
            yield return new WaitForSecondsRealtime(3f);
            TutorialManager.Instance.SkipTutorial();
            yield return new WaitForSecondsRealtime(1f);

            var phone = FindAnyObjectByType<PhoneUIController>(FindObjectsInactive.Include);
            phone.TogglePhone();
            phone.ShowMultijugador();
            yield return new WaitForSecondsRealtime(0.6f);
            phone.TogglePhone();

            UI.Multiplayer.ElegirModoVsUI.Abrir("¿CÓMO QUIERES JUGAR?", m => UI.Multiplayer.Junta3UI.Practicar(m));
            yield return new WaitForSecondsRealtime(1f);
            Tocar("EscuelaBtn");
            yield return null;

            int ultima = 0;
            float limite = Time.realtimeSinceStartup + 240f;
            while (UI.Multiplayer.EscuelaPelea.Abierta && Time.realtimeSinceStartup < limite)
            {
                var esc = UI.Multiplayer.EscuelaPelea.Activa;
                if (esc.EnCierre)
                {
                    yield return new WaitForSecondsRealtime(0.8f);
                    QaCaptura.Guardar(Path.Combine(dir, "escuela_final.png"));
                    yield return new WaitForSecondsRealtime(0.4f);
                    Tocar("EscuelaListo");
                    break;
                }
                if (esc.LeccionNumero > ultima && esc.LeccionNumero <= 10)
                {
                    ultima = esc.LeccionNumero;
                    yield return new WaitForSecondsRealtime(0.4f);
                    QaCaptura.Guardar(Path.Combine(dir, $"escuela_{ultima:00}.png"));
                }
                yield return null;
            }
            UI.Multiplayer.EscuelaPelea.GuionAutomatico = false;
        }

        private static Network.Modes.ModoVs ModoQa()
        {
            string raw = Arg("-qaModo");
            if (string.Equals(raw, "conecta3", StringComparison.OrdinalIgnoreCase)) return Network.Modes.ModoVs.SoloConecta3;
            if (string.Equals(raw, "pelea", StringComparison.OrdinalIgnoreCase)) return Network.Modes.ModoVs.SoloPelea;
            return Network.Modes.ModoVs.Completo;
        }

        private static void Tocar(string boton)
        {
            var go = GameObject.Find(boton);
            var button = go != null ? go.GetComponent<UnityEngine.UI.Button>() : null;
            if (button != null && button.interactable) button.onClick.Invoke();
        }

        private static IEnumerator QaSecretos(string dir)
        {
            int n = 0;
            IEnumerator Step(string name, Action action, float wait = 0.8f)
            {
                try { action?.Invoke(); }
                catch (Exception e) { Debug.LogException(e); }
                yield return new WaitForSecondsRealtime(wait);
                QaCaptura.Guardar(Path.Combine(dir, $"secretos_{n++:00}_{name}.png"));
                yield return null;
            }

            yield return new WaitForSecondsRealtime(3f);
            if (TutorialManager.Instance != null) TutorialManager.Instance.SkipTutorial();
            yield return new WaitForSecondsRealtime(1f);

            var save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null) save.level = 12;
            var prog = Progression.ProgressionManager.Instance;
            if (prog != null)
            {
                int guard = 0;
                while (prog.CurrentLevel < 12 && guard++ < 50)
                    prog.AddExperience(500);
            }

            var inv = Inventory.InventoryManager.Instance;
            var rm = RecipeManager.Instance;
            string[] targetIds =
            {
                "rec_dulce_papaya_elqui",
                "rec_churrasca_queso_cabra",
                "rec_empanada_secreta_elqui",
                "rec_cabrito_al_jugo"
            };
            var usedByTargets = new HashSet<string>(StringComparer.Ordinal);
            if (inv != null && rm != null)
            {
                foreach (string rid in targetIds)
                {
                    var rec = rm.GetRecipeByID(rid);
                    if (rec == null || rec.requiredIngredients == null) continue;
                    foreach (var req in rec.requiredIngredients)
                    {
                        if (req == null || req.ingredient == null || string.IsNullOrEmpty(req.ingredient.ingredientID)) continue;
                        usedByTargets.Add(req.ingredient.ingredientID);
                        inv.AddItem(req.ingredient.ingredientID, 12);
                    }
                }
                inv.AddItem("ing_tomate", 10);
                inv.AddItem("ing_lechuga", 10);
            }

            string badIngredientId = !usedByTargets.Contains("ing_tomate") ? "ing_tomate"
                : (!usedByTargets.Contains("ing_lechuga") ? "ing_lechuga" : "ing_cebolla");

            var targets = new (ScriptableObjects.StationType st, string recipeId, string label)[]
            {
                (ScriptableObjects.StationType.Parrilla, "rec_churrasca_queso_cabra", "parrilla"),
                (ScriptableObjects.StationType.Cocina, "rec_dulce_papaya_elqui", "cocina"),
                (ScriptableObjects.StationType.Horno, "rec_empanada_secreta_elqui", "horno")
            };

            var stations = FindObjectsByType<Cooking.CookingStation>(FindObjectsInactive.Exclude);
            for (int t = 0; t < targets.Length; t++)
            {
                var target = targets[t];
                Cooking.CookingStation station = null;
                foreach (var s in stations)
                {
                    if (s == null) continue;
                    if (s.stationType == target.st || (target.st == ScriptableObjects.StationType.Horno && s.stationType == ScriptableObjects.StationType.HornoIndustrial))
                    {
                        station = s;
                        break;
                    }
                }
                if (station == null || rm == null) continue;
                var recipe = rm.GetRecipeByID(target.recipeId);
                if (recipe == null) continue;

                yield return Step($"{target.label}_abrir", () =>
                {
                    CookStationUI.Instance.OpenForStation(station);
                    Tocar("ExperimentButton");
                });

                yield return Step($"{target.label}_pagina", () => Tocar("Page_" + recipe.recipeID), 0.4f);

                // 1. Intento malo
                int beforeBad = inv != null ? inv.GetItemCount(badIngredientId) : 0;
                yield return Step($"{target.label}_malo", () =>
                {
                    Tocar("Pantry_" + badIngredientId);
                    Tocar("BtnTry");
                });
                int afterBad = inv != null ? inv.GetItemCount(badIngredientId) : 0;
                Debug.Log($"[QA secretos] {target.label} malo ({badIngredientId}): stock {beforeBad} -> {afterBad}, gastado={afterBad < beforeBad}");

                // 2. Intento parcial (primer ingrediente real)
                string firstRealId = recipe.requiredIngredients != null && recipe.requiredIngredients.Count > 0 && recipe.requiredIngredients[0]?.ingredient != null
                    ? recipe.requiredIngredients[0].ingredient.ingredientID
                    : null;
                if (!string.IsNullOrEmpty(firstRealId))
                {
                    int beforePartial = inv != null ? inv.GetItemCount(firstRealId) : 0;
                    yield return Step($"{target.label}_parcial", () =>
                    {
                        Tocar("BtnClear");
                        Tocar("Pantry_" + firstRealId);
                        Tocar("BtnTry");
                    });
                    int afterPartial = inv != null ? inv.GetItemCount(firstRealId) : 0;
                    Debug.Log($"[QA secretos] {target.label} parcial ({firstRealId}): stock {beforePartial} -> {afterPartial}, gastado={afterPartial < beforePartial}");

                    // 3. Intento repetido (misma combinacion que el parcial: no debe gastar)
                    int beforeRep = inv != null ? inv.GetItemCount(firstRealId) : 0;
                    yield return Step($"{target.label}_repetido", () =>
                    {
                        Tocar("Pantry_" + firstRealId);
                        Tocar("BtnTry");
                    });
                    int afterRep = inv != null ? inv.GetItemCount(firstRealId) : 0;
                    Debug.Log($"[QA secretos] {target.label} repetido ({firstRealId}): stock {beforeRep} -> {afterRep}, gastado={afterRep < beforeRep}");
                }

                // 4. Intento correcto
                int beforeOk = !string.IsNullOrEmpty(firstRealId) && inv != null ? inv.GetItemCount(firstRealId) : 0;
                yield return Step($"{target.label}_correcto", () =>
                {
                    Tocar("BtnClear");
                    if (recipe.requiredIngredients != null)
                    {
                        foreach (var req in recipe.requiredIngredients)
                        {
                            if (req == null || req.ingredient == null) continue;
                            for (int c = 0; c < req.amount; c++)
                                Tocar("Pantry_" + req.ingredient.ingredientID);
                        }
                    }
                    string targetTechLabel = Discovery.PistasExperimento.NombreTecnica(recipe.experimentMethod);
                    for (int i = 0; i < 5; i++)
                    {
                        var techGo = GameObject.Find("Technique_" + i);
                        if (techGo == null) continue;
                        var txt = techGo.GetComponentInChildren<UnityEngine.UI.Text>(true);
                        if (txt != null && txt.text == targetTechLabel)
                        {
                            Tocar("Technique_" + i);
                            break;
                        }
                    }
                    Tocar("BtnTry");
                }, 1.0f);
                int afterOk = !string.IsNullOrEmpty(firstRealId) && inv != null ? inv.GetItemCount(firstRealId) : 0;
                Debug.Log($"[QA secretos] {target.label} correcto ({recipe.recipeID}): desbloqueada={rm.IsRecipeUnlocked(recipe.recipeID)}, gastado={afterOk < beforeOk}");

                if (t == targets.Length - 1)
                {
                    yield return Step($"{target.label}_cocinar_ahora", () => Tocar("BtnCookNow"), 0.8f);
                    yield return Step($"{target.label}_cerrar_cocina", () => CookStationUI.Instance?.Close(), 0.4f);
                }
                else
                {
                    yield return Step($"{target.label}_seguir", () => Tocar("BtnSeguirProbando"), 0.4f);
                    yield return Step($"{target.label}_cerrar", () => Tocar("CloseBtn"), 0.4f);
                }
            }

            var phone = FindAnyObjectByType<PhoneUIController>(FindObjectsInactive.Include);
            if (phone != null)
            {
                yield return Step("telefono_cuaderno", () =>
                {
                    if (!phone.BlocksWorldInput) phone.TogglePhone();
                    phone.ShowRecipeBookExperiment();
                });
                yield return Step("telefono_recetario", () => phone.ShowRecipeBook());
                yield return Step("telefono_cerrar", () => phone.TogglePhone(), 0.4f);
            }

            Debug.Log("[QA secretos] COMPLETO");
        }

        private static IEnumerator Tour(string dir)
        {
            int n = 0;
            IEnumerator Step(string name, Action action, float wait = 1.2f)
            {
                try { action?.Invoke(); }
                catch (Exception e) { Debug.LogException(e); }
                yield return new WaitForSecondsRealtime(wait);
                QaCaptura.Guardar(Path.Combine(dir, $"tour_{n++:00}_{name}.png"));
                yield return null;
                yield return null;
            }

            var phone = FindAnyObjectByType<PhoneUIController>(FindObjectsInactive.Include);
            yield return Step("tutorial", null, 4f);
            yield return Step("hud", () => TutorialManager.Instance.SkipTutorial(), 3f);
            yield return Step("telefono", () => phone.TogglePhone());
            yield return Step("tienda", () => phone.ShowShop());
            yield return Step("misiones", () => phone.ShowMissions());
            yield return Step("expansiones", () => phone.ShowExpansions());
            yield return Step("recetario", () => phone.ShowRecipeBook());
            yield return Step("midia", () => phone.ShowMiDia());
            yield return Step("recetario_plato", () => phone.ShowRecipeBookPage(RecipeManager.Instance.GetRecipeByID("rec_completo_italiano")));
            yield return Step("carta", () => phone.ShowDishMenu());
            yield return Step("chat", () => phone.ShowChat());
            yield return Step("mensajes", () => phone.ShowMessages());
            var correo = Narrative.VillageMessageService.Instance;
            if (correo != null)
            {
                for (int i = 1; i <= 4; i++)
                    correo.QueueMessage(new Narrative.VillageMessage
                    {
                        messageId = "qa_msg_" + i, dayGenerated = i,
                        senderFictionalName = i % 2 == 0 ? "Elena (Mercader del pueblo)" : "Benja Caba",
                        senderRole = i % 2 == 0 ? Narrative.SenderRole.Merchant : Narrative.SenderRole.Friend,
                        text = "Mensaje de prueba " + i + ". Hoy llegaron verduras frescas y te guardé las mejores. Pasa cuando cierres el restaurante y conversamos con calma."
                    });
                void Pulsar(string boton) => GameObject.Find(boton).GetComponent<UnityEngine.UI.Button>().onClick.Invoke();
                yield return Step("mensajes_lista", () => phone.ShowMessages());
                yield return Step("mensaje_abierto", () => GameObject.Find("MessageContainer").GetComponentInChildren<UnityEngine.UI.Button>().onClick.Invoke());
                yield return Step("mensaje_leido", () => Pulsar("MarkReadButton"));
                yield return Step("mensaje_eliminado", () => { int antes = correo.GetMessagesForPhone().Count; Pulsar("DeleteButton"); Debug.Log($"[QA] mensajes {antes} -> {correo.GetMessagesForPhone().Count}"); });
            }
            float letraPrevia = UIFontHelper.GetTextScale();
            yield return Step("grande_ajustes", () => { PhoneUIController.SetTextScaleSettingExtraLarge(); phone.ShowAjustes(); });
            yield return Step("grande_inicio", () => phone.ShowHome());
            yield return Step("grande_mensajes", () => phone.ShowMessages());
            yield return Step("grande_misiones", () => phone.ShowMissions());
            yield return Step("grande_mapa", () => phone.ShowMapa());
            yield return Step("grande_banco", () => phone.ShowBank());
            yield return Step("grande_normal", () => { UIFontHelper.SetTextScale(letraPrevia); phone.ShowHome(); });
            yield return Step("amigos", () => phone.ShowAmigos());
            yield return Step("personal", () => phone.ShowPersonal());
            yield return Step("milagros", () => phone.ShowMilagros());
            yield return Step("perfil", () => phone.ShowProfile());
            yield return Step("radio", () => phone.ShowMusic());
            yield return Step("ajustes", () => phone.ShowAjustes());
            yield return Step("transferencias", () => phone.ShowTransferencias());
            yield return Step("mapa", () => phone.ShowMapa());
            yield return Step("album", () => phone.ShowAlbum());
            yield return Step("album_cerrado", () => AlbumUI.EnsureInstance().Hide(), 0.5f);
            yield return Step("inicio", () => phone.ShowHome());
            yield return Step("sin_telefono", () => phone.TogglePhone());
            yield return Step("pausa", () => FindAnyObjectByType<PauseMenuUI>(FindObjectsInactive.Include).ProcessEscapeAndBack(true, false, false), 0.8f);
            yield return Step("pausa_cerrada", () => FindAnyObjectByType<PauseMenuUI>(FindObjectsInactive.Include).ProcessEscapeAndBack(true, false, false), 0.6f);
            yield return Step("inventario", () => InventoryUI.Instance.Toggle());
            yield return Step("inventario_cerrado", () => InventoryUI.Instance.Toggle(), 0.6f);
            foreach (var recipe in Resources.LoadAll<ScriptableObjects.RecipeSO>("Recipes"))
                if (recipe.recipeID.Contains("completo_italiano") || recipe.recipeID.Contains("ensalada_chilena"))
                    Debug.Log($"[QA] precio {recipe.recipeID} = {recipe.sellPrice}");
            foreach (string button in new[] { "staffButton", "masteryButton" })
            {
                var hud = FindAnyObjectByType<HUDController>();
                var target = button == "staffButton" ? hud.staffButton : hud.masteryButton;
                yield return Step(button, () => target.onClick.Invoke());
                yield return Step(button + "_cerrado", () => target.onClick.Invoke(), 0.6f);
            }
            yield return Step("construir", () => FindAnyObjectByType<HUDController>().OpenBuildMode());
            yield return Step("construir_cerrado", () => Building.BuildManager.Instance.SetBuildMode(false), 0.6f);
            foreach (var station in FindObjectsByType<Cooking.CookingStation>(FindObjectsInactive.Exclude))
            {
                yield return Step("cocina_" + station.name.Replace(' ', '_'), () => CookStationUI.Instance.OpenForStation(station));
                yield return Step("cocina_cerrada", () => CookStationUI.Instance.Close(), 0.3f);
                if (n > 36) break;
            }
            Vector3 dining = new Vector3(0f, -1.5f, 0f);
            yield return Step("pago_efectivo", () => Economy.RestaurantPayments.Instance.Receive(3050, 300, 0, 0, "Millaray", "Completo italiano", "qa", dining, false), 0.8f);
            yield return Step("boleta_dos_platos", () => Economy.RestaurantPayments.Instance.Receive(950, 100, 0, 0, "Seba", "Ensalada Chilena Fresca", "qa", dining, false), 0.8f);
            yield return Step("cobrar", () => Economy.RestaurantPayments.Instance.CollectCash(true), 0.3f);
            yield return Step("pago_tarjeta", () => Economy.RestaurantPayments.Instance.Receive(5250, 500, 0, 0, "Seba", "Preparar Cazuela", "", dining, true), 0.8f);
            yield return Step("telefono_banco", () => { phone.TogglePhone(); phone.ShowHome(); });
            yield return Step("banco", () => phone.ShowBank());
            yield return Step("banco_cuentas", () =>
            {
                // Una semana de trabajo de mentira, para ver la boleta de luz, agua y gas.
                var cuentas = SaveManager.Instance.CurrentSave.utilityBills;
                SaveManager.Instance.CurrentSave.tutorialCompleted = true;
                Economy.CuentasDelMes.Anotar(Economy.GastoDeCasa.HornoIndustrial, 9400);
                Economy.CuentasDelMes.Anotar(Economy.GastoDeCasa.CocinaGas, 12350);
                Economy.CuentasDelMes.Anotar(Economy.GastoDeCasa.Lavado, 3175);
                cuentas.diasContados = Economy.CuentasDelMes.DiasPorBoleta - 1;
                cuentas.emitidas = 1;
                cuentas.ultimoDia = 0;
                Economy.CuentasDelMes.CerrarDia();
                phone.ShowBank();
                var lista = GameObject.Find("BankBills").GetComponentInParent<UnityEngine.UI.ScrollRect>();
                if (lista != null) lista.verticalNormalizedPosition = 0.45f;
            });
            yield return Step("banco_pagadas", () => GameObject.Find("PillBtn_PAGAR")?.GetComponent<UnityEngine.UI.Button>().onClick.Invoke());
            int enCaja = Economy.EconomyManager.Instance.Coins;
            GameObject.Find("BankAmount").GetComponentInChildren<UnityEngine.UI.InputField>().text = "100000";
            yield return Step("banco_monto", null, 0.4f);
            yield return Step("banco_guardado", () => GameObject.Find("PillBtn_GUARDAR").GetComponent<UnityEngine.UI.Button>().onClick.Invoke());
            Debug.Log($"[QA banco] caja {enCaja} -> {Economy.EconomyManager.Instance.Coins}, ahorro {Economy.BancoAhorro.Saldo}");
            yield return Step("banco_presupuesto", () =>
            {
                SaveManager.Instance.CurrentSave.tutorialCompleted = true;
                phone.ShowBank();
                var card = GameObject.Find("BankPresupuesto");
                var scroll = card != null ? card.GetComponentInParent<UnityEngine.UI.ScrollRect>() : null;
                if (scroll != null) scroll.verticalNormalizedPosition = 0.65f;
            });
            int cajaAntesCredito = Economy.EconomyManager.Instance.Coins;
            yield return Step("banco_credito", () =>
            {
                var save = SaveManager.Instance.CurrentSave;
                save.tutorialCompleted = true;
                if (save.level < 5) save.level = 5;
                var prog = Progression.ProgressionManager.Instance;
                int guard = 0;
                while (prog != null && prog.CurrentLevel < 5 && guard++ < 50)
                    prog.AddExperience(500);
                phone.ShowTarjetaPedir();
                var campo = GameObject.Find("TarjetaAmount")?.GetComponentInChildren<UnityEngine.UI.InputField>();
                if (campo != null) campo.text = "100000";
                GameObject.Find("PillBtn_6 cuotas")?.GetComponent<UnityEngine.UI.Button>()?.onClick.Invoke();
            });
            yield return Step("banco_credito_confirmar", () => GameObject.Find("ActionBtn_PEDIR")?.GetComponent<UnityEngine.UI.Button>()?.onClick.Invoke(), 0.4f);
            yield return Step("banco_credito_pedido", () => GameObject.Find("ActionBtn_PEDIR")?.GetComponent<UnityEngine.UI.Button>()?.onClick.Invoke());
            Debug.Log($"[QA credito] caja {cajaAntesCredito} -> {Economy.EconomyManager.Instance.Coins}, deuda {Economy.TarjetaCtm.Deuda}");
            yield return Step("banco_cuotas", () => phone.ShowTarjetaCuotas());
            yield return Step("banco_mora", () =>
            {
                var prestamos = SaveManager.Instance.CurrentSave.creditLoans;
                if (prestamos != null && prestamos.Count > 0)
                {
                    prestamos[0].vencidas = Math.Max(1, prestamos[0].vencidas);
                    prestamos[0].diasMora = 3;
                    if (prestamos[0].recargo <= 0) prestamos[0].recargo = 1750;
                }
                phone.ShowTarjetaCuotas();
            });
            yield return Step("boletas", () => phone.ShowReceipts());
            yield return Step("boleta", () => GameObject.Find("ReceiptRow").GetComponent<UnityEngine.UI.Button>().onClick.Invoke());
            yield return Step("sin_telefono", () => phone.TogglePhone(), 0.5f);
            var player = FindAnyObjectByType<Characters.PlayerController>();
            yield return Step("comedor", () => player.transform.position = dining, 2f);
            yield return Step("abierto", () => FindAnyObjectByType<HUDController>().openCloseButton.onClick.Invoke(), 3f);
            float serviceSeconds = Number("-qaService", 0f);
            var orders = new Dictionary<string, float>();
            float serviceStart = Time.time, nextShot = 0f, nextTap = 0f;
            int served = 0, lost = 0;
            var seatedSeen = new HashSet<string>();
            bool rightSpeechSeen = false;
            void Left(Customers.CustomerController customer)
            {
                if (!orders.TryGetValue(customer.CustomerSessionId, out float since)) return;
                orders.Remove(customer.CustomerSessionId);
                lost++;
                Debug.Log($"[QA servicio] SE FUE {customer.orderedDish?.recipeName} esperó {Time.time - since:0} s, paciencia {customer.maxPatience:0} s");
            }
            void Delivered(object dish, object table)
            {
                foreach (var customer in FindObjectsByType<Customers.CustomerController>(FindObjectsInactive.Exclude))
                {
                    if (customer.currentState != Customers.CustomerState.Eating || !orders.TryGetValue(customer.CustomerSessionId, out float since)) continue;
                    orders.Remove(customer.CustomerSessionId);
                    served++;
                    Debug.Log($"[QA servicio] SERVIDO {customer.orderedDish.recipeName} en {Time.time - since:0} s, calculado {customer.ExpectedServiceSeconds:0} s, " +
                        $"paciencia {customer.maxPatience:0} s, contento {customer.currentPatience / customer.maxPatience:P0}");
                }
            }
            GameEvents.OnDishDelivered += Delivered;
            var shots = new Dictionary<string, int>();
            bool Fresh(string name, bool visible)
            {
                shots.TryGetValue(name, out int seen);
                if (!visible) { shots[name] = Mathf.Abs(seen); return false; }
                if (seen < 0 || seen >= 3) return false; // tres apariciones distintas bastan
                shots[name] = -(seen + 1);
                return true;
            }
            UI.HelperIntroDialogUI.ShowIfAvailable();
            yield return Step("invitacion_ayudante", null, 0.6f);
            UI.HelperIntroDialogUI.Instance?.HideTransient();
            while (Time.time - serviceStart < serviceSeconds)
            {
                if (Fresh("falta_comprar", GameObject.Find("MissingIngredientsBar/Panel") != null)) yield return Step("falta_comprar", null, 0.3f);
                bool talking = false;
                foreach (var customer in FindObjectsByType<Customers.CustomerController>(FindObjectsInactive.Exclude)) talking |= customer.IsDialogueActive;
                if (Fresh("dialogo", talking)) yield return Step("dialogo", null, 0.2f);
                if (Time.time >= nextTap)
                {
                    nextTap = Time.time + 0.7f; // ritmo de una persona tocando la pantalla
                    try { PlayOneTap(orders, Left); }
                    catch (Exception e) { Debug.LogException(e); nextTap = Time.time + 5f; }
                }
                if (Time.time >= nextShot)
                {
                    nextShot = Time.time + 12f;
                    yield return Step("servicio", null, 0f);
                    // La cámara sigue al chef: mirar un momento a quien esté sentado.
                    var camera = PlayerInput.CameraController2D.Instance;
                    foreach (var customer in FindObjectsByType<Customers.CustomerController>(FindObjectsInactive.Exclude))
                    {
                        if (camera == null || customer.assignedChair == null || !seatedSeen.Add(customer.CustomerSessionId) ||
                            Vector3.Distance(customer.transform.position, customer.assignedChair.GetSitPosition()) > 0.05f) continue;
                        Debug.Log($"[QA servicio] SENTADO {customer.characterAppearance?.name} en {customer.assignedChair.name} giro {customer.assignedChair.rotationDegrees}");
                        camera.SetTarget(customer.transform, true);
                        yield return Step("sentado", null, 0.3f);
                        if (customer != null && customer.assignedChair != null && customer.assignedChair.rotationDegrees == 270 && !rightSpeechSeen)
                        {
                            // El panel de comandas está de ese lado: el globo no puede quedar debajo.
                            rightSpeechSeen = true;
                            customer.ShowInWorldSpeech("Hola, vengo apurado: atiéndanme cuando puedan.", 1.5f);
                            yield return Step("globo_derecha", null, 0.3f);
                        }
                        camera.SetTarget(player.transform, true);
                        break;
                    }
                }
                yield return null;
            }
            GameEvents.OnDishDelivered -= Delivered;
            Debug.Log($"[QA servicio] RESUMEN servidos {served}, perdidos {lost}, sin terminar {orders.Count}");
        }

        private static float shoppingSince;

        /// <summary>Una decisión por toque, usando solo lo que el jugador puede tocar.</summary>
        internal static void PlayOneTap(Dictionary<string, float> orders, Action<Customers.CustomerController> left)
        {
            var actor = Cooking.KitchenActor.DefaultActor;
            var waiting = new List<ScriptableObjects.RecipeSO>();
            var customers = FindObjectsByType<Customers.CustomerController>(FindObjectsInactive.Exclude);
            foreach (var customer in customers)
            {
                if (customer.currentState == Customers.CustomerState.Leaving) left(customer);
                if (customer.BillRequested)
                {
                    customer.Interact();
                    Debug.Log($"[QA servicio] CUENTA {customer.name}, esperó {customer.BillWaited:0.0} s");
                    return;
                }
                if (customer.currentState == Customers.CustomerState.WaitingForOrderTaking)
                {
                    customer.Interact();
                    orders[customer.CustomerSessionId] = Time.time;
                    Debug.Log($"[QA servicio] PEDIDO {customer.orderedDish?.recipeName}, calculado {customer.ExpectedServiceSeconds:0} s, paciencia {customer.maxPatience:0} s");
                    return;
                }
                if (customer.currentState == Customers.CustomerState.WaitingForFood && customer.orderedDish != null) waiting.Add(customer.orderedDish);
            }
            foreach (var station in Cooking.CookingStation.activeStations)
                if (station.CanAdvancePreparation) { station.AdvancePreparation(station.PreparationStep); return; }
            foreach (var appliance in Cooking.ApplianceWorkstation.Active)
                if (appliance.CanAdvancePreparation) { appliance.AdvancePreparation(appliance.PreparationStep); return; }
            var shopping = Economy.OrderShopping.Current;
            if (shopping.items.Count == 0) shoppingSince = Time.time;
            else if (Time.time - shoppingSince > 2.5f) // lo que tarda una persona en ver la franja y tocar COMPRAR
            {
                shoppingSince = Time.time;
                bool bought = Economy.OrderShopping.TryBuy(shopping, 1, out string message);
                Debug.Log($"[QA servicio] COMPRA {bought}: {message}");
                if (bought) return;
            }
            if (actor == null || actor.IsBusy) return;
            foreach (var customer in customers)
            {
                if (customer.currentState != Customers.CustomerState.WaitingForFood || customer.orderedDish == null) continue;
                bool ready = Restaurant.DeliveryCounter.Instance.FindMatchingDish(customer.orderedDish) != null;
                foreach (var station in Cooking.CookingStation.activeStations)
                    ready |= station.State == Cooking.StationState.DishReady && station.currentRecipe != null &&
                        station.currentRecipe.recipeID == customer.orderedDish.recipeID;
                if (!ready) continue;
                customer.Interact();
                return;
            }
            foreach (var station in Cooking.CookingStation.activeStations)
                if (station.State == Cooking.StationState.DishReady || station.State == Cooking.StationState.Burnt) { station.Interact(); return; }
            foreach (var appliance in Cooking.ApplianceWorkstation.Active)
                if (appliance.State == Cooking.StationState.DishReady) { appliance.CollectResult(); return; }
            foreach (var table in Restaurant.Table.ActiveTables)
                if (table.needsCleaning) { table.Interact(); return; }
            foreach (var recipe in waiting)
            {
                if (Workers.WorkerProductionPlanner.IsOrderCovered(recipe, waiting)) continue;
                foreach (var station in Cooking.CookingStation.activeStations)
                    if (station.CanCook(recipe, out _) && actor.RequestCook(station, recipe)) return;
            }
            Workers.WorkerProductionPlanner.TryAdvanceWaitingOrders(actor, waiting);
        }

        private static float Number(string name, float fallback) =>
            float.TryParse(Arg(name), System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture, out float value) && value > 0f ? value : fallback;

        public static bool Active => !string.IsNullOrEmpty(Arg("-qaDir"));
        public static bool SkipIntro => Arg("-qaNoIntro") == "1";

        internal static string Arg(string name)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, name);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
        }
    }
}
#endif
