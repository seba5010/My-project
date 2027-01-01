using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace VillaDelChef.Network.Registro
{
    /// <summary>Un informe de error, con los nombres de campo que espera /api/v1/telemetry/errors.</summary>
    [Serializable]
    public sealed class Informe
    {
        public string message = "";
        public string stack = "";
        public string scene = "";
        public string client_version = "";
        public string platform = "";
        public string device_model = "";
        public string ts = "";
        public string install_id = "";
        public string os = "";
        public int ram_mb;
        public int memory_mb;
        public string resolution = "";
        public int session_minutes;
        public int game_day;
        public int level;
        public string previous_log = "";
        public int count = 1;
    }

    /// <summary>Informes pendientes. Su JSON es a la vez el archivo en disco y el cuerpo del envío.</summary>
    [Serializable]
    public sealed class ColaRegistro
    {
        public List<Informe> errors = new List<Informe>();

        /// <summary>Errores distintos aceptados desde que se abrió el juego.</summary>
        [NonSerialized] private HashSet<string> _vistos = new HashSet<string>();

        /// <summary>true si quedó como informe nuevo; false si solo sumó al contador o no cupo.</summary>
        public bool Agregar(Informe informe)
        {
            string huella = RegistroLogica.Huella(informe.message, informe.stack);
            if (Sumar(huella, informe.count)) return false;
            if (!_vistos.Contains(huella))
            {
                if (_vistos.Count >= RegistroLogica.MaxDistintos) return false;
                _vistos.Add(huella);
            }
            errors.Add(informe);
            Recortar();
            return true;
        }

        public bool Sumar(string huella, int veces)
        {
            foreach (var e in errors)
            {
                if (RegistroLogica.Huella(e.message, e.stack) != huella) continue;
                e.count = Math.Min(RegistroLogica.MaxVeces, e.count + veces);
                return true;
            }
            return false;
        }

        /// <summary>Bota los más viejos hasta quedar dentro de los topes.</summary>
        public void Recortar()
        {
            while (errors.Count > RegistroLogica.MaxInformes) errors.RemoveAt(0);
            while (errors.Count > 0 && Encoding.UTF8.GetByteCount(JsonUtility.ToJson(this)) > RegistroLogica.MaxBytes)
                errors.RemoveAt(0);
        }

        /// <summary>Copia de los primeros informes, para que lo que se repita mientras viajan no se pierda.</summary>
        public ColaRegistro Lote()
        {
            var lote = new ColaRegistro();
            for (int i = 0; i < errors.Count && i < RegistroLogica.TamanoLote; i++)
                lote.errors.Add(JsonUtility.FromJson<Informe>(JsonUtility.ToJson(errors[i])));
            return lote;
        }

        public void Confirmar(ColaRegistro enviados)
        {
            foreach (var enviado in enviados.errors)
            {
                string huella = RegistroLogica.Huella(enviado.message, enviado.stack);
                int i = errors.FindIndex(e => RegistroLogica.Huella(e.message, e.stack) == huella);
                if (i < 0) continue;
                errors[i].count -= enviado.count;
                if (errors[i].count <= 0) errors.RemoveAt(i);
            }
        }
    }

    /// <summary>Marca de sesión abierta: si al volver sigue en primer plano, el juego se cerró de golpe.</summary>
    [Serializable]
    public sealed class MarcaSesion
    {
        public bool abierta;
        public bool primer_plano;
        public string scene = "";
        public string client_version = "";
        public List<string> lineas = new List<string>();
    }

    /// <summary>Limpieza de datos privados, agrupación y topes. Sin Unity en marcha.</summary>
    public static class RegistroLogica
    {
        public const int MaxLineas = 60;
        public const int LineasPrevias = 30;
        public const int MaxInformes = 50;
        public const int MaxBytes = 1024 * 1024;
        public const int MaxDistintos = 20;
        public const int TamanoLote = 20;
        public const int MaxVeces = 10000;
        public const int MaxMensaje = 1000;
        public const int MaxPila = 4000;
        public const int MaxLinea = 300;
        public const string MensajeCierre = "El juego se cerró de golpe";

        private const RegexOptions Opciones = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        // El orden importa: primero lo más específico.
        private static readonly (Regex, string)[] Reglas =
        {
            (new Regex(@"eyJ[\w-]+\.[\w-]+\.[\w-]*", Opciones), "<pase>"),
            (new Regex(@"\bBearer\s+[^\s""']+", Opciones), "Bearer <pase>"),
            (new Regex(@"([\w-]*(?:token|password|passwd|contraseña|clave|secret|api_?key|authorization|device_id)[""']?\s*[=:]\s*[""']?)[^\s""'&,;}<]+", Opciones), "$1<oculto>"),
            (new Regex(@"(""(?:text|name|display_?name|username|email|code|access|refresh)""\s*:\s*"")(?:\\.|[^""\\])*", Opciones), "$1<oculto>"),
            (new Regex(@"[\w.+-]+@[\w-]+(?:\.[\w-]+)+", Opciones), "<correo>"),
            // Carpetas con nombre de usuario; el nombre puede llevar espacios si le sigue otra carpeta.
            (new Regex(@"([A-Z]:[\\/]+(?:Users|Documents and Settings)[\\/]+)(?:[^\\/\r\n""':]+(?=[\\/])|[^\\/\s""':]+)", Opciones), "$1<usuario>"),
            (new Regex(@"(/(?:home|Users)/)(?:[^/\r\n""':]+(?=/)|[^/\s""':]+)", Opciones), "$1<usuario>"),
            (new Regex(@"\b((?:https?|wss?)://)[^/\s""'?#]+", Opciones), "$1<servidor>"),
            (new Regex(@"\b(?:\d{1,3}\.){3}\d{1,3}\b", Opciones), "<ip>"),
        };

        private static readonly Regex Variables = new Regex(@"0x[0-9a-f]+|\b(?=[a-f]*\d)[0-9a-f]{8,}\b|\d+", Opciones);

        private static readonly string[] RuidoDeRed =
        {
            "Curl error", "Cannot connect", "Cannot resolve", "Unable to complete SSL", "Insecure connection not allowed"
        };

        /// <param name="privados">Nombres de amigos, el propio y textos de chat conocidos.</param>
        public static string Limpiar(string texto, IEnumerable<string> privados = null)
        {
            if (string.IsNullOrEmpty(texto)) return "";
            foreach (var (patron, reemplazo) in Reglas) texto = patron.Replace(texto, reemplazo);
            if (privados != null)
                foreach (string dato in privados)
                {
                    if (string.IsNullOrWhiteSpace(dato) || dato.Trim().Length < 3) continue;
                    texto = Regex.Replace(texto, @"(?<!\w)" + Regex.Escape(dato.Trim()) + @"(?!\w)", "<privado>", Opciones);
                }
            return texto;
        }

        public static string Cortar(string texto, int maximo) =>
            string.IsNullOrEmpty(texto) ? "" : texto.Length <= maximo ? texto : texto.Substring(0, maximo);

        /// <summary>Los fallos de conexión no son errores del juego (y el envío no puede informarse a sí mismo).</summary>
        public static bool EsRuidoDeRed(string mensaje)
        {
            if (string.IsNullOrEmpty(mensaje)) return true;
            foreach (string s in RuidoDeRed)
                if (mensaje.IndexOf(s, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        /// <summary>Mensaje y 3 primeras líneas de la pila, sin números ni direcciones.</summary>
        public static string Huella(string mensaje, string pila)
        {
            var sb = new StringBuilder(mensaje ?? "");
            int lineas = 0;
            foreach (string linea in (pila ?? "").Split('\n'))
            {
                if (string.IsNullOrWhiteSpace(linea)) continue;
                sb.Append('\n').Append(linea.Trim());
                if (++lineas == 3) break;
            }
            return Variables.Replace(sb.ToString(), "#");
        }

        public static bool FueCierreForzado(MarcaSesion marca) => marca != null && marca.abierta && marca.primer_plano;

        public static string ArmarJson(ColaRegistro lote) => JsonUtility.ToJson(lote);
    }
}
