// Futuro: ver IDEA_MUSICA_REACCIONES_CLIENTES.md
// R29 (AGENTS.md): Radio Elqui es la unica interfaz de musica visible del juego.
// El puente de Spotify se conserva integro, pero desactivado tras este simbolo
// (VDC_ENABLE_STREAMING_BRIDGES no esta definido en el proyecto).
#if VDC_ENABLE_STREAMING_BRIDGES
using System;
using UnityEngine;

namespace VillaDelChef.Phone
{
    public enum SpotifyRemoteState
    {
        Desconectado,
        Conectando,
        ActivoRemoto,
        Error
    }

    /// <summary>
    /// Puente de Control Remoto para Spotify (Estilo PlayStation / Spotify Connect).
    /// Permite controlar la reproduccion de la aplicacion oficial de Spotify en segundo plano
    /// sin extraer audio ni violar las politicas de la plataforma.
    /// Tambien provee los campos de API (Client ID / Redirect URI) para cuando se configure el SDK oficial.
    /// </summary>
    public sealed class SpotifyRemoteBridge : MonoBehaviour
    {
        public static SpotifyRemoteBridge Instance { get; private set; }

        [Header("Credenciales de Desarrollador (Para SDK Oficial Futuro)")]
        [SerializeField] private string clientId = "";
        [SerializeField] private string redirectUri = "villadelchef://spotify-callback";

        [Header("Estado del Control Remoto")]
        public SpotifyRemoteState State { get; private set; } = SpotifyRemoteState.Desconectado;
        public string CurrentTrack { get; private set; } = "Spotify en segundo plano";
        public string CurrentArtist { get; private set; } = "Control Remoto";
        public bool IsPlaying { get; private set; } = false;

        public event Action<SpotifyRemoteState> OnStateChanged;
        public event Action<string, string, bool> OnTrackChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Lanza la aplicacion oficial de Spotify en el dispositivo o la version web oficial.
        /// </summary>
        public void LaunchSpotifyApp()
        {
            try
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var packageManager = currentActivity.Call<AndroidJavaObject>("getPackageManager"))
                {
                    var launchIntent = packageManager.Call<AndroidJavaObject>("getLaunchIntentForPackage", "com.spotify.music");
                    if (launchIntent != null)
                    {
                        currentActivity.Call("startActivity", launchIntent);
                        State = SpotifyRemoteState.ActivoRemoto;
                        OnStateChanged?.Invoke(State);
                        return;
                    }
                }
#endif
                // Windows / Mac / Editor / Fallback:
                Application.OpenURL("spotify:");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SpotifyRemoteBridge] Abriendo navegador web oficial: " + ex.Message);
                Application.OpenURL("https://open.spotify.com/");
            }

            State = SpotifyRemoteState.ActivoRemoto;
            OnStateChanged?.Invoke(State);
        }

        /// <summary>
        /// Envia orden remota de Play / Pausa a la app oficial de Spotify.
        /// </summary>
        public void TogglePlayPauseRemote()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            SendAndroidMediaCommand("TOGGLE_PAUSE");
#endif
            IsPlaying = !IsPlaying;
            OnTrackChanged?.Invoke(CurrentTrack, CurrentArtist, IsPlaying);
        }

        /// <summary>
        /// Salta a la siguiente cancion en Spotify.
        /// </summary>
        public void NextTrackRemote()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            SendAndroidMediaCommand("NEXT");
#endif
            OnTrackChanged?.Invoke(CurrentTrack, CurrentArtist, IsPlaying);
        }

        /// <summary>
        /// Vuelve a la cancion anterior en Spotify.
        /// </summary>
        public void PreviousTrackRemote()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            SendAndroidMediaCommand("PREVIOUS");
#endif
            OnTrackChanged?.Invoke(CurrentTrack, CurrentArtist, IsPlaying);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void SendAndroidMediaCommand(string command)
        {
            try
            {
                using (var unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var intent = new AndroidJavaObject("android.content.Intent", "com.spotify.music.playbackcontrol.ACTION_" + command))
                {
                    intent.Call<AndroidJavaObject>("setPackage", "com.spotify.music");
                    currentActivity.Call("sendBroadcast", intent);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SpotifyRemoteBridge] Error enviando comando Android: " + ex.Message);
            }
        }
#endif

        /// <summary>
        /// Permite inyectar las credenciales cuando el desarrollador las obtenga en developer.spotify.com.
        /// </summary>
        public void ConfigureApiCredentials(string newClientId, string newRedirectUri)
        {
            clientId = newClientId;
            redirectUri = newRedirectUri;
        }

        public string GetClientId() => clientId;
        public string GetRedirectUri() => redirectUri;
        public bool HasConfiguredCredentials() => !string.IsNullOrWhiteSpace(clientId);
    }
}
#endif
