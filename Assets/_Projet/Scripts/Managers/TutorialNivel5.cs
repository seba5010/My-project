using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.NPC;
using VillaDelChef.Save;
using VillaDelChef.UI;
using VillaDelChef.UI.Multiplayer;
using VillaDelChef.URBAN;

namespace VillaDelChef.Managers
{
    /// <summary>
    /// Carteles que acompañan la apertura del nivel 5: aviso, ciudad y multijugador.
    /// Es aditivo: no usa TutorialStep ni toca el tutorial del comienzo.
    /// </summary>
    public class TutorialNivel5 : MonoBehaviour
    {
        public enum Cual { Ninguno, Aviso, Ciudad, Multijugador }

        public const int PasoCaminar = 0;
        public const int PasoMapa = 1;
        public const int PasoLocal = 2;
        public const int PasoTransporte = 3;
        public const int PasoVolver = 4;

        private const string EscenaRestaurante = "02_Restaurant";
        private const float DistanciaCaminata = 4f;
        private const float RevisarCada = 0.5f;

        public static TutorialNivel5 Instance { get; private set; }

        /// <summary>Con un cartel a la vista no corre el reloj ni la paciencia (misma pausa del tutorial).</summary>
        public static bool PausaActiva => Instance != null && Instance.Actual != Cual.Ninguno && Instance.Visible;

        public Cual Actual { get; private set; } = Cual.Ninguno;
        public int Paso { get; private set; }
        public bool Visible => vista != null && vista.Visible;
        public TutorialNivel5UI Vista => vista;

        private TutorialNivel5UI vista;
        private string[] textos = Array.Empty<string>();
        private bool ofreceEscuela;
        private float proximaRevision;
        private float caminado;
        private Vector3 ultimaPosicion;
        private bool hayPosicion;
        private bool modoQa;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Arrancar()
        {
            if (Instance != null) return;
            var go = new GameObject("TutorialNivel5");
            DontDestroyOnLoad(go);
            go.AddComponent<TutorialNivel5>();
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            modoQa = EsModoQa();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private static bool EsModoQa()
        {
            if (Application.isBatchMode) return true;
            foreach (string arg in System.Environment.GetCommandLineArgs())
                if (arg.StartsWith("-qa", StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private static SaveData Partida =>
            SaveManager.ExistingInstance != null ? SaveManager.ExistingInstance.CurrentSave : null;

        public static bool YaVisto(Cual cual, SaveData save)
        {
            if (save == null) return true;
            switch (cual)
            {
                case Cual.Aviso: return save.avisoNivel5Visto;
                case Cual.Ciudad: return save.tutorialCiudadVisto;
                case Cual.Multijugador: return save.tutorialMultijugadorVisto;
                default: return true;
            }
        }

        /// <summary>Qué cartel toca según la partida, la escena y si está abierta la pantalla de multijugador.</summary>
        public static Cual Candidato(SaveData save, string escena, bool pantallaMultijugador)
        {
            if (save == null) return Cual.Ninguno;
            if (pantallaMultijugador)
                return !YaVisto(Cual.Multijugador, save) && MultijugadorAcceso.Permitido(out _) ? Cual.Multijugador : Cual.Ninguno;
            if (CiudadSecciones.EsEscenaCiudad(escena))
                return !YaVisto(Cual.Ciudad, save) && RestaurantExitDoorTrigger.IsCityAccessAllowed(out _) ? Cual.Ciudad : Cual.Ninguno;
            if (escena == EscenaRestaurante)
                return !YaVisto(Cual.Aviso, save) && MultijugadorAcceso.Permitido(out _) ? Cual.Aviso : Cual.Ninguno;
            return Cual.Ninguno;
        }

        /// <summary>Muestra el cartel y lo deja anotado en la partida. False si ya salió antes.</summary>
        public bool Iniciar(Cual cual, SaveData save)
        {
            if (cual == Cual.Ninguno || Actual != Cual.Ninguno || YaVisto(cual, save)) return false;

            if (cual == Cual.Aviso) save.avisoNivel5Visto = true;
            else if (cual == Cual.Ciudad) save.tutorialCiudadVisto = true;
            else save.tutorialMultijugadorVisto = true;
            var saves = SaveManager.ExistingInstance;
            if (saves != null)
            {
                saves.RequestSaveSoon("TutorialNivel5");
                if (!save.hasStartedGame) saves.MarkDirty();
            }

            Actual = cual;
            Paso = 0;
            ofreceEscuela = cual == Cual.Multijugador && EscuelaPelea.DebePreguntar();
            textos = Textos(cual, ofreceEscuela);
            caminado = 0f;
            hayPosicion = false;
            if (vista == null)
            {
                vista = TutorialNivel5UI.Crear(transform);
                vista.AlSeguir = Siguiente;
                vista.AlSaltar = Cerrar;
            }
            Pintar();
            vista.Mostrar(true);
            return true;
        }

        public void Siguiente()
        {
            if (Actual == Cual.Ninguno) return;
            if (Paso + 1 < textos.Length)
            {
                Paso++;
                Pintar();
                return;
            }
            bool abrirEscuela = ofreceEscuela;
            Cerrar();
            if (abrirEscuela) EscuelaPelea.PreguntarSiHaceFalta(null);
        }

        public void Cerrar()
        {
            Actual = Cual.Ninguno;
            Paso = 0;
            if (vista != null) vista.Mostrar(false);
        }

        private void Pintar()
        {
            bool ultimo = Paso == textos.Length - 1;
            string boton = !ultimo ? "SIGUIENTE" : ofreceEscuela ? "VER ESCUELA" : "LISTO";
            vista.Pintar(textos[Paso], $"{Paso + 1}/{textos.Length}", boton, Actual == Cual.Multijugador);
        }

        public static string[] Textos(Cual cual, bool ofreceEscuela)
        {
            switch (cual)
            {
                case Cual.Aviso:
                    return new[]
                    {
                        "¡Llegaste al nivel 5! Se abrieron la ciudad de Vicuña y el multijugador.",
                        "A la ciudad sales por la puerta doble del comedor. El multijugador está en el teléfono, en Multijugador."
                    };
                case Cual.Ciudad:
                    return new[]
                    {
                        "Ya estás en la ciudad. Camina un poco para agarrarle la mano.",
                        "Abre el mapa del teléfono, elige un lugar y sigue la guía.",
                        "A un local se entra por su puerta. Acércate y entra.",
                        $"Si queda lejos, en la plaza están los colectivos negros, que acá les decimos coletos: el coleto cuesta {ChileanCurrency.Format(ChileEconomyPrices.TarifaColectivoClp)} y el taxi {ChileanCurrency.Format(ChileEconomyPrices.TarifaTaxiClp)}.",
                        "Cuando quieras, vuelve a tu restaurante. Te está esperando."
                    };
                case Cual.Multijugador:
                    return new[]
                    {
                        "Crea una sala y pásale el código a otro chef, o júntense en el mismo Wi-Fi.",
                        "El VS tiene tres modos: Duelo completo, Solo conecta 3 y Pura pelea.",
                        "Si no hay nadie, practica contra la máquina.",
                        "Las apuestas son con plata del juego y solo si los dos quieren.",
                        ofreceEscuela
                            ? "Antes de pelear, pásate por la escuela de pelea."
                            : "Eso es todo. ¡Que gane el mejor chef!"
                    };
                default:
                    return Array.Empty<string>();
            }
        }

        private void Update()
        {
            if (modoQa) return;
            if (Actual != Cual.Ninguno)
            {
                Seguir(SceneManager.GetActiveScene().name);
                return;
            }

            if (Time.unscaledTime < proximaRevision) return;
            proximaRevision = Time.unscaledTime + RevisarCada;

            SaveData save = Partida;
            bool multi = PantallaMultijugadorAbierta();
            Cual cual = Candidato(save, SceneManager.GetActiveScene().name, multi);
            if (cual == Cual.Ninguno || !PantallaLibre()) return;
            if (!multi && (UIInputFocusGuard.BlocksWorldMovementAndCamera || MultiplayerLobbyUI.Visible || UIInputFocusGuard.IsBuildModeActive)) return;
            if (cual == Cual.Aviso && !LocalTranquilo()) return;
            Iniciar(cual, save);
        }

        private static bool PantallaMultijugadorAbierta()
        {
            if (MultiplayerLobbyUI.Visible) return true;
            var phone = PhoneUIController.Instance;
            return phone != null && phone.BlocksWorldInput && phone.CurrentView == PhoneUIController.View.Multijugador;
        }

        /// <summary>Nada encima: ni otro tutorial, ni ventanas propias de otro momento.</summary>
        private static bool PantallaLibre()
        {
            if (Time.timeScale <= 0f || PauseMenuUI.IsPaused || ShopTransitionManager.IsTransitioning) return false;
            if (ContextualTutorialManager.IsNonGameplayMenuOrIntroScene(SceneManager.GetActiveScene().name) &&
                !MultiplayerLobbyUI.Visible) return false;
            if (TutorialManager.IsTutorialInProgress || TutorialUI.IsPanelShowing) return false;
            if (EscuelaPelea.Abierta || EscuelaPelea.PreguntaAbierta || Junta3UI.Abierta || ApuestaUI.Activa != null) return false;
            if (HelperIntroDialogUI.Instance != null && HelperIntroDialogUI.Instance.IsModalVisible) return false;
            var nivel = LevelUpModalUI.Instance;
            return nivel == null || nivel.panelRoot == null || !nivel.panelRoot.activeInHierarchy;
        }

        private static bool LocalTranquilo()
        {
            var clientes = CustomerManager.Instance;
            if (clientes != null && clientes.ActiveCustomerCount > 0) return false;
            foreach (var estacion in FindObjectsByType<CookingStation>())
                if (estacion.State == StationState.Cooking || estacion.State == StationState.Preparing) return false;
            return true;
        }

        /// <summary>Con el cartel abierto: lo oculta si algo lo tapa y avanza cuando el jugador hace la acción.</summary>
        private void Seguir(string escena)
        {
            bool enInterior = escena == ShopTransitionManager.ShopInteriorSceneName;
            bool libre = PantallaLibre();

            if (Actual == Cual.Multijugador)
            {
                // Ventanas que se abren desde esta pantalla (modos, escuela, práctica) lo cierran.
                if (!PantallaMultijugadorAbierta()) { Cerrar(); return; }
                vista.Mostrar(libre);
            }
            else if (Actual == Cual.Aviso)
            {
                if (escena != EscenaRestaurante) { Cerrar(); return; }
                vista.Mostrar(libre && !UIInputFocusGuard.BlocksWorldMovementAndCamera);
            }
            else
            {
                if (ShopTransitionManager.IsTransitioning) { vista.Mostrar(false); return; }
                if (!enInterior && !CiudadSecciones.EsEscenaCiudad(escena)) { Cerrar(); return; }
                vista.Mostrar(libre && !UIInputFocusGuard.BlocksWorldMovementAndCamera);
                DetectarAccion(enInterior);
            }

            if (Visible && !UIInputFocusGuard.IsTextInputFocused) LeerAtajos();
        }

        private void DetectarAccion(bool enInterior)
        {
            if (Paso == PasoCaminar)
            {
                var player = PlayerController.Instance;
                if (player == null) return;
                Vector3 pos = player.transform.position;
                if (hayPosicion)
                {
                    float tramo = Vector3.Distance(pos, ultimaPosicion);
                    if (tramo < 1f) caminado += tramo; // los saltos de escena no cuentan
                }
                ultimaPosicion = pos;
                hayPosicion = true;
                if (caminado >= DistanciaCaminata) Siguiente();
            }
            else if (Paso == PasoMapa && GuiaCiudad.GuiaActiva) Siguiente();
            else if (Paso == PasoLocal && enInterior) Siguiente();
        }

        private void LeerAtajos()
        {
            bool seguir = Input.GetKeyDown(KeyCode.N);
            bool saltar = Input.GetKeyDown(KeyCode.Backspace);
#if ENABLE_INPUT_SYSTEM
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad != null)
            {
                seguir |= pad.buttonWest.wasPressedThisFrame;
                saltar |= pad.leftShoulder.wasPressedThisFrame;
            }
#else
            seguir |= Input.GetKeyDown(KeyCode.JoystickButton2);
            saltar |= Input.GetKeyDown(KeyCode.JoystickButton4);
#endif
            if (saltar) Cerrar();
            else if (seguir) Siguiente();
        }
    }
}
