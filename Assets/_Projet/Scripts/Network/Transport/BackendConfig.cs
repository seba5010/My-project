using System;
using UnityEngine;

namespace VillaDelChef.Network.Transport
{
    /// <summary>
    /// Dirección del servidor Django. Orden: "-servidor URL" al abrir el juego, preferencia guardada
    /// y Resources/Backend/servidor.txt. En desarrollo, si no hay nada, usa el servidor de este mismo PC.
    /// </summary>
    public static class BackendConfig
    {
        public const string PreferenciaUrl = "backend_url";
        private const string PreferenciaEquipo = "backend_device_id";

        public static string UrlBase
        {
            get
            {
                string url = ArgumentoServidor();
                if (string.IsNullOrWhiteSpace(url)) url = PlayerPrefs.GetString(PreferenciaUrl, "");
                if (string.IsNullOrWhiteSpace(url))
                {
                    var archivo = Resources.Load<TextAsset>("Backend/servidor");
                    if (archivo != null) url = archivo.text;
                }
                if (string.IsNullOrWhiteSpace(url) && (Application.isEditor || Debug.isDebugBuild)) url = "http://127.0.0.1:8000";
                return Normalizar(url);
            }
        }

        public static bool HayServidor => !string.IsNullOrEmpty(UrlBase);

        /// <summary>Identificador al azar de esta instalación; no contiene datos del jugador ni del equipo.</summary>
        public static string IdEquipo
        {
            get
            {
                string extra = Argumento("-equipo"); // permite probar dos jugadores en el mismo PC
                string id = PlayerPrefs.GetString(PreferenciaEquipo, "");
                if (string.IsNullOrEmpty(id))
                {
                    id = Guid.NewGuid().ToString("N");
                    PlayerPrefs.SetString(PreferenciaEquipo, id);
                    PlayerPrefs.Save();
                }
                return string.IsNullOrEmpty(extra) ? id : id + "-" + extra;
            }
        }

        public static string Normalizar(string url)
        {
            url = (url ?? "").Trim().TrimEnd('/');
            if (url.Length == 0) return "";
            if (!url.Contains("://")) url = "http://" + url;
            return Uri.TryCreate(url, UriKind.Absolute, out Uri uri) && (uri.Scheme == "http" || uri.Scheme == "https") ? url : "";
        }

        public static string UrlPartidas(string urlBase, string token) =>
            (urlBase.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                ? "wss://" + urlBase.Substring(8)
                : "ws://" + urlBase.Substring(7)) + "/ws/match/?token=" + Uri.EscapeDataString(token ?? "");

        private static string ArgumentoServidor() => Argumento("-servidor");

        private static string Argumento(string nombre)
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, nombre);
            return i >= 0 && i + 1 < args.Length ? args[i + 1] : "";
        }
    }
}
