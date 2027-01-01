using System;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace VillaDelChef.Save
{
    /// <summary>Metadatos de una revisión del servidor (/api/v1/save/meta y /save/history).</summary>
    [Serializable]
    public sealed class CloudSaveMetaDto
    {
        public int revision;
        public int save_version;
        public int level;
        public int day;
        public string client_updated_at;
        public int size;
        public string created_at;
    }

    [Serializable]
    public sealed class CloudSaveHistoryDto
    {
        public System.Collections.Generic.List<CloudSaveMetaDto> revisions = new System.Collections.Generic.List<CloudSaveMetaDto>();
    }

    [Serializable]
    public sealed class CloudTokenDto
    {
        public string access;
        public string refresh;
    }

    [Serializable]
    public sealed class CloudErrorDto
    {
        public string error;
        public string detail;
        public CloudSaveMetaDto meta;
    }

    [Serializable]
    public sealed class CloudNestedErrorBodyDto
    {
        public string code;
        public string detail;
    }

    [Serializable]
    public sealed class CloudNestedErrorDto
    {
        public CloudNestedErrorBodyDto error;
    }

    /// <summary>Datos que se muestran al jugador para elegir entre dos partidas.</summary>
    public sealed class CloudSaveSnapshot
    {
        public string Json = "";
        public CloudSaveMetaDto Meta;
        public int Day;
        public int Level;
        public int Coins;
        public long TimestampSeconds;
        public string FechaTexto = "";
        public string Resumen = "";
    }

    public sealed class CloudSaveConflict
    {
        public CloudSaveSnapshot Local;
        public CloudSaveSnapshot Nube;
        public int RevisionBase;
    }

    /// <summary>
    /// Reglas puras de guardado en la nube: comparación de partidas, resumen para la
    /// pantalla de elección, compresión gzip y nombres de copia de la descartada.
    /// Sin red ni escena, para probar en EditMode.
    /// </summary>
    public static class CloudSaveLogic
    {
        public const long MaxBytes = 2 * 1024 * 1024;

        [Serializable]
        public sealed class EstadisticasSave
        {
            public bool hasStartedGame;
            public int coins;
            public int level;
            public int currentDay;
            public int gameDay;
            public long lastSaveTimestampSeconds;
        }

        private static readonly Regex MarcaTiempo =
            new Regex("\"lastSaveTimestampSeconds\"\\s*:\\s*-?\\d+", RegexOptions.CultureInvariant);

        public static string FormatearPlata(int coins)
        {
            bool negativo = coins < 0;
            string digitos = Math.Abs((long)coins).ToString(CultureInfo.InvariantCulture);
            var sb = new StringBuilder();
            for (int i = 0; i < digitos.Length; i++)
            {
                if (i > 0 && (digitos.Length - i) % 3 == 0) sb.Append('.');
                sb.Append(digitos[i]);
            }
            return (negativo ? "-$" : "$") + sb;
        }

        public static string FormatearFecha(long unixSeconds)
        {
            if (unixSeconds <= 0) return "";
            try
            {
                return DateTimeOffset.FromUnixTimeSeconds(unixSeconds)
                    .ToLocalTime()
                    .ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture);
            }
            catch (ArgumentOutOfRangeException) { return ""; }
        }

        public static EstadisticasSave LeerEstadisticas(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return null;
            string limpio = json.Trim();
            if (!limpio.StartsWith("{", StringComparison.Ordinal)) return null;
            try { return JsonUtility.FromJson<EstadisticasSave>(limpio); }
            catch (ArgumentException) { return null; }
        }

        public static bool TienePartida(string json)
        {
            var stats = LeerEstadisticas(json);
            return stats != null && stats.hasStartedGame;
        }

        /// <summary>Huella del contenido ignorando solo la hora del último guardado local.</summary>
        public static string Huella(string json)
        {
            if (string.IsNullOrWhiteSpace(json)) return "";
            string normalizado = MarcaTiempo.Replace(json.Trim(), "");
            using (var sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(normalizado));
                var sb = new StringBuilder(hash.Length * 2);
                for (int i = 0; i < hash.Length; i++) sb.Append(hash[i].ToString("x2", CultureInfo.InvariantCulture));
                return sb.ToString();
            }
        }

        public static bool SonDistintas(string localJson, string nubeJson) =>
            TienePartida(localJson) && TienePartida(nubeJson) && Huella(localJson) != Huella(nubeJson);

        public static CloudSaveSnapshot CrearSnapshot(string json, CloudSaveMetaDto meta)
        {
            var stats = LeerEstadisticas(json) ?? new EstadisticasSave();
            int dia = stats.currentDay > 0 ? stats.currentDay : stats.gameDay;
            long fecha = stats.lastSaveTimestampSeconds > 0
                ? stats.lastSaveTimestampSeconds
                : (meta != null && !string.IsNullOrEmpty(meta.client_updated_at) &&
                   long.TryParse(meta.client_updated_at, NumberStyles.Integer, CultureInfo.InvariantCulture, out long unix)
                    ? unix
                    : DateTimeOffset.UtcNow.ToUnixTimeSeconds());

            return new CloudSaveSnapshot
            {
                Json = json ?? "",
                Meta = meta,
                Day = Mathf.Max(0, dia),
                Level = Mathf.Max(0, stats.level),
                Coins = stats.coins,
                TimestampSeconds = fecha,
                FechaTexto = FormatearFecha(fecha),
                Resumen = "Día " + Mathf.Max(1, dia) + " · Nivel " + Mathf.Max(1, stats.level) +
                          " · " + FormatearPlata(stats.coins)
            };
        }

        public static string CodificarGzipBase64(string json)
        {
            if (string.IsNullOrEmpty(json)) throw new ArgumentException("Partida vacía.");
            byte[] utf8 = Encoding.UTF8.GetBytes(json);
            if (utf8.Length > MaxBytes) throw new IOException("La partida supera los 2 MB.");
            using (var ms = new MemoryStream())
            {
                using (var gzip = new GZipStream(ms, CompressionMode.Compress, true))
                {
                    gzip.Write(utf8, 0, utf8.Length);
                }
                return Convert.ToBase64String(ms.ToArray());
            }
        }

        public static string DecodificarGzipBase64(string datos)
        {
            byte[] raw = Convert.FromBase64String(datos);
            using (var ms = new MemoryStream(raw))
            {
                try
                {
                    using (var gzip = new GZipStream(ms, CompressionMode.Decompress))
                    using (var salida = new MemoryStream())
                    {
                        gzip.CopyTo(salida);
                        if (salida.Length > MaxBytes) throw new IOException("La partida supera los 2 MB.");
                        return Encoding.UTF8.GetString(salida.ToArray());
                    }
                }
                catch (InvalidDataException)
                {
                    if (raw.Length > MaxBytes) throw new IOException("La partida supera los 2 MB.");
                    return Encoding.UTF8.GetString(raw);
                }
            }
        }

        /// <summary>Ruta para guardar la copia de la partida descartada, sin sobrescribir nada.</summary>
        public static string RutaCopiaDescartada(string rutaGuardado, DateTimeOffset momento, string etiqueta)
        {
            string sufijo = string.IsNullOrEmpty(etiqueta) ? "" : "-" + etiqueta;
            string basePath = rutaGuardado + ".descartada" + sufijo + "-" + momento.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
            string candidato = basePath;
            int intento = 1;
            while (File.Exists(candidato))
            {
                candidato = basePath + "-" + intento.ToString(CultureInfo.InvariantCulture);
                intento++;
            }
            return candidato;
        }

        public static bool EsDireccionSeguraParaClave(string urlBase)
        {
            if (string.IsNullOrWhiteSpace(urlBase)) return false;
            string url = urlBase.Trim();
            if (url.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return true;
            if (!url.StartsWith("http://", StringComparison.OrdinalIgnoreCase)) return false;

            string resto = url.Substring("http://".Length);
            string host = resto;
            int corte = host.IndexOfAny(new[] { ':', '/', '?', '#' });
            if (corte >= 0) host = host.Substring(0, corte);
            if (string.Equals(host, "localhost", StringComparison.OrdinalIgnoreCase)) return true;
            // Solo números de IP: "10.algo.com" no es una red de casa.
            if (!System.Net.IPAddress.TryParse(host, out var ip) || ip.ToString() != host) return false;
            if (host == "127.0.0.1") return true;
            if (host.StartsWith("10.", StringComparison.Ordinal)) return true;
            if (host.StartsWith("192.168.", StringComparison.Ordinal)) return true;
            if (host.StartsWith("172.", StringComparison.Ordinal))
            {
                string[] partes = host.Split('.');
                if (partes.Length >= 2 && int.TryParse(partes[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out int segundo))
                    return segundo >= 16 && segundo <= 31;
            }
            return false;
        }

        public static string MensajeFallo(long codigo, string errorCode)
        {
            if (codigo == 0 || errorCode == "sin_conexion")
                return "Sin conexión. Tu partida sigue en el equipo.";
            if (errorCode == "cuenta_no_existe")
                return "No existe una cuenta con este correo. Usa Crear cuenta.";
            if (errorCode == "cuenta_ya_existe")
                return "Esta cuenta ya existe. Usa Entrar.";
            if (errorCode == "clave_debil")
                return "Esa clave no es segura. Prueba con una más larga.";
            if (errorCode == "correo_invalido")
                return "Escribe un correo válido.";
            if (errorCode == "datos_invalidos" || errorCode == "clave_invalida" || errorCode == "clave_corta")
                return "Revisa el correo y la clave.";
            if (errorCode == "credenciales_invalidas")
                return "Correo o clave incorrectos.";
            if (codigo == 401)
                return "Sesión vencida. Vuelve a entrar.";
            if (codigo == 409 || errorCode == "revision_conflict")
                return "Hay otra partida en la nube. Elige cuál usar.";
            if (codigo == 413 || errorCode == "payload_too_large")
                return "La partida es muy grande para la nube.";
            if (codigo == 429)
                return "Demasiados intentos. Espera un rato.";
            return "No se pudo guardar en la nube. Tu partida sigue en el equipo.";
        }

        public static bool DebeAvisarFallo(long codigo, string errorCode)
        {
            if (codigo == 409 || errorCode == "revision_conflict") return false; // abre la elección
            return true;
        }
    }
}
