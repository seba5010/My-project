using System;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Customers;
using VillaDelChef.Phone;

namespace VillaDelChef.UI.Music
{
    /// <summary>
    /// Widget de música in-game ("Jukebox / TV del Restaurante").
    /// Permite al jugador cambiar de canción con un solo botón en el juego,
    /// extrayendo en tiempo real el Autor, Título y Género musical,
    /// y provocando reacciones inmediatas en los personajes y comensales.
    /// No depende de APIs externas complejas como Spotify o YouTube Music.
    /// Futuro: ver IDEA_MUSICA_REACCIONES_CLIENTES.md (esas integraciones siguen desactivadas
    /// tras VDC_ENABLE_STREAMING_BRIDGES; este widget muestra solo Radio Elqui).
    /// </summary>
    public class InGameMusicJukeboxUI : MonoBehaviour
    {
        public static InGameMusicJukeboxUI Instance { get; private set; }

        public static event Action<string, string, string> OnTrackSwitched; // title, artist, genre

        private static void PublishTrackSwitched(string title, string artist, string genre) =>
            VillaDelChef.Core.GameEvents.SafeInvokeAction(OnTrackSwitched, title, artist, genre, nameof(OnTrackSwitched));

        [Header("UI Controls")]
        [SerializeField] private Button nextTrackButton;
        [SerializeField] private Button prevTrackButton;
        [SerializeField] private Button playPauseButton;
        [SerializeField] private Text playPauseText;

        [Header("Display Labels")]
        [SerializeField] private Text trackTitleText;
        [SerializeField] private Text trackArtistText;
        [SerializeField] private Text trackGenreText;

        [Header("Widget Root")]
        [SerializeField] private GameObject widgetRoot;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
                return;
            }

            RegisterButtons();
        }

        private void RegisterButtons()
        {
            if (nextTrackButton != null) nextTrackButton.onClick.AddListener(OnNextTrackClicked);
            if (prevTrackButton != null) prevTrackButton.onClick.AddListener(OnPrevTrackClicked);
            if (playPauseButton != null) playPauseButton.onClick.AddListener(OnPlayPauseClicked);
        }

        private void Start()
        {
            if (UnifiedMusicHub.Instance != null)
            {
                UnifiedMusicHub.Instance.OnUpdated += RefreshDisplay;
                UnifiedMusicHub.Instance.OnGenreChanged += HandleGenreChanged;
            }

            RefreshDisplay();
        }

        public void ShowWidget()
        {
            if (widgetRoot != null) widgetRoot.SetActive(true);
            RefreshDisplay();
        }

        public void HideWidget()
        {
            if (widgetRoot != null) widgetRoot.SetActive(false);
        }

        public void OnNextTrackClicked()
        {
            if (UnifiedMusicHub.Instance != null)
            {
                UnifiedMusicHub.Instance.Next();
                NotifyTrackSwitched();
            }
        }

        public void OnPrevTrackClicked()
        {
            if (UnifiedMusicHub.Instance != null)
            {
                UnifiedMusicHub.Instance.Previous();
                NotifyTrackSwitched();
            }
        }

        public void OnPlayPauseClicked()
        {
            if (UnifiedMusicHub.Instance != null)
            {
                UnifiedMusicHub.Instance.TogglePlayback();
                RefreshDisplay();
                NotifyTrackSwitched();
            }
        }

        private void HandleGenreChanged(string newGenre)
        {
            RefreshDisplay();
            NotifyTrackSwitched();
        }

        public void RefreshDisplay()
        {
            var hub = UnifiedMusicHub.Instance;
            if (hub == null)
            {
                SetLabels("Sin Radio", "Villa del Chef", "Ambiente");
                return;
            }

            var current = hub.Current;
            if (current != null)
            {
                string title = !string.IsNullOrEmpty(current.title) ? current.title : "Pista Musical";
                string artist = !string.IsNullOrEmpty(current.artist) ? current.artist : "Artista local";
                string genre = !string.IsNullOrEmpty(current.genre) ? current.genre : "Desconocido";
                SetLabels(title, artist, genre);
            }
            else
            {
                SetLabels("Radio Elqui", "En sintonía", "Tranquilo");
            }

            if (playPauseText != null)
            {
                playPauseText.text = hub.IsPlaying ? "⏸ Pausa" : "▶ Reproducir";
            }
        }

        private void SetLabels(string title, string artist, string genre)
        {
            if (trackTitleText != null) trackTitleText.text = $"♪ {title}";
            if (trackArtistText != null) trackArtistText.text = artist;
            if (trackGenreText != null) trackGenreText.text = $"[{genre}]";
        }

        private void NotifyTrackSwitched()
        {
            var hub = UnifiedMusicHub.Instance;
            if (hub == null) return;

            var current = hub.Current;
            if (current != null)
            {
                string title = current.title ?? "Pista";
                string artist = current.artist ?? "Artista";
                string genre = current.genre ?? "Desconocido";

                PublishTrackSwitched(title, artist, genre);
            }
        }

        /// <summary>
        /// Hace que todos los clientes en el restaurante evalúen la canción recién cambiada
        /// y reaccionen si es de su agrado.
        /// </summary>
        public static void TriggerCustomerReactions(string title, string artist, string genre)
        {
            var customers = FindObjectsByType<CustomerController>(FindObjectsInactive.Exclude);
            if (customers == null || customers.Length == 0) return;

            foreach (var customer in customers)
            {
                if (customer != null && customer.gameObject.activeInHierarchy)
                {
                    customer.ReactToMusicTrack(title, artist, genre);
                }
            }
        }

        private void OnDestroy()
        {
            if (UnifiedMusicHub.Instance != null)
            {
                UnifiedMusicHub.Instance.OnUpdated -= RefreshDisplay;
                UnifiedMusicHub.Instance.OnGenreChanged -= HandleGenreChanged;
            }
        }
    }
}
