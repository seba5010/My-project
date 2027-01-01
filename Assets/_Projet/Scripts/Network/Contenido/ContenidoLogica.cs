using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

namespace VillaDelChef.Network.Contenido
{
    [Serializable]
    public class ArchivoRemoto
    {
        public string url;
        public string sha256;
        public long bytes;
    }

    [Serializable]
    public class EscenarioRemotoDto
    {
        public string codigo;
        public string nombre;
        public int orden;
        public ArchivoRemoto dia;
        public ArchivoRemoto noche;
        public bool publico = true;
    }

    [Serializable]
    public class NovedadRemota
    {
        public string codigo;
        public string titulo;
        public string texto;
        public bool fijada;
        public string desde;
        public string hasta;
        public ArchivoRemoto imagen;
    }

    /// <summary>Contrato en Reports/Dispatch/dsh/CONTRATO_CONTENIDO.md. Los campos desconocidos se ignoran.</summary>
    [Serializable]
    public class ManifiestoContenido
    {
        public int revision;
        public string version_minima = "";
        public string mantenimiento = "";
        public bool vs_activo = true;
        public bool ciudad_activa = true;
        public List<EscenarioRemotoDto> escenarios = new List<EscenarioRemotoDto>();
        public List<NovedadRemota> novedades = new List<NovedadRemota>();
    }

    /// <summary>Un archivo que el manifiesto pide tener guardado.</summary>
    public sealed class ArchivoPlanificado
    {
        public ArchivoRemoto Archivo;
        public bool EsEscenario;
    }

    /// <summary>Reglas del contenido remoto, sin red ni escena, para poder probarlas.</summary>
    public static class ContenidoLogica
    {
        public const long LimiteTotal = 60L * 1024 * 1024;
        public const long MaxBytesEscenario = 4L * 1024 * 1024;
        public const long MaxBytesNovedad = 2L * 1024 * 1024;
        public const int MaxBytesManifiesto = 1024 * 1024;
        public const int AnchoEscenario = 1600;
        public const int AltoEscenario = 760;
        public const int LadoMaximoNovedad = 1024;
        /// <summary>Tope de escenarios que viajan en un paquete de sala.</summary>
        public const int MaxClavesPaquete = 30;
        public static readonly TimeSpan EntreConsultas = TimeSpan.FromMinutes(30);

        // ---------- Manifiesto ----------

        /// <summary>Lee el manifiesto y descarta las entradas que no cumplen. Devuelve false si está roto.</summary>
        public static bool Leer(string json, out ManifiestoContenido manifiesto)
        {
            manifiesto = null;
            if (string.IsNullOrWhiteSpace(json) || json.Length > MaxBytesManifiesto) return false;
            string limpio = json.Trim();
            // Una página de error o un "{}" no puede borrar lo que ya había.
            if (!limpio.StartsWith("{", StringComparison.Ordinal) || !limpio.EndsWith("}", StringComparison.Ordinal) ||
                !limpio.Contains("\"revision\"") || !limpio.Contains("\"escenarios\"")) return false;
            ManifiestoContenido m;
            try { m = JsonUtility.FromJson<ManifiestoContenido>(limpio); }
            catch (ArgumentException) { return false; }
            if (m == null) return false;

            var escenarios = new List<EscenarioRemotoDto>();
            var vistos = new HashSet<string>();
            foreach (var e in m.escenarios ?? new List<EscenarioRemotoDto>())
            {
                if (e == null || !CodigoValido(e.codigo) || !ArchivoValido(e.dia, MaxBytesEscenario) || !vistos.Add(e.codigo)) continue;
                e.noche = ArchivoValido(e.noche, MaxBytesEscenario) ? e.noche : null;
                e.nombre = TextoPlano(e.nombre, 40);
                if (e.nombre.Length == 0) e.nombre = e.codigo.ToUpperInvariant();
                escenarios.Add(e);
            }
            escenarios.Sort((a, b) => a.orden != b.orden ? a.orden.CompareTo(b.orden) : string.CompareOrdinal(a.codigo, b.codigo));

            var novedades = new List<NovedadRemota>();
            vistos.Clear();
            foreach (var n in m.novedades ?? new List<NovedadRemota>())
            {
                if (n == null || !CodigoValido(n.codigo) || !vistos.Add(n.codigo)) continue;
                n.titulo = TextoPlano(n.titulo, 80);
                n.texto = TextoPlano(n.texto, 1000);
                if (n.titulo.Length == 0) continue;
                n.imagen = ArchivoValido(n.imagen, MaxBytesNovedad) ? n.imagen : null;
                novedades.Add(n);
            }

            m.escenarios = escenarios;
            m.novedades = novedades;
            m.version_minima = m.version_minima ?? "";
            m.mantenimiento = TextoPlano(m.mantenimiento, 300);
            manifiesto = m;
            return true;
        }

        public static bool CodigoValido(string codigo)
        {
            if (codigo == null || codigo.Length < 3 || codigo.Length > 40) return false;
            foreach (char c in codigo)
                if (!(c >= 'a' && c <= 'z' || c >= '0' && c <= '9' || c == '-')) return false;
            return true;
        }

        private static bool ArchivoValido(ArchivoRemoto a, long maximo)
        {
            if (a == null || string.IsNullOrEmpty(a.url) || a.bytes <= 0 || a.bytes > maximo || a.sha256 == null || a.sha256.Length != 64) return false;
            a.sha256 = a.sha256.ToLowerInvariant();
            foreach (char c in a.sha256)
                if (!(c >= '0' && c <= '9' || c >= 'a' && c <= 'f')) return false;
            return true;
        }

        /// <summary>Quita los caracteres de control (salvo el salto de línea) y recorta.</summary>
        public static string TextoPlano(string texto, int maximo)
        {
            if (string.IsNullOrEmpty(texto)) return "";
            var salida = new StringBuilder(texto.Length);
            foreach (char c in texto)
                if (c == '\n' || !char.IsControl(c)) salida.Append(c);
            string r = salida.ToString().Trim();
            return r.Length > maximo ? r.Substring(0, maximo) : r;
        }

        // ---------- Direcciones ----------

        /// <summary>Solo direcciones del mismo servidor y sin rutas que suban de carpeta.</summary>
        public static bool ResolverUrl(string urlBase, string url, out string absoluta)
        {
            absoluta = "";
            if (string.IsNullOrWhiteSpace(url) || url.Contains("\\") || url.Contains("..")) return false;
            string minusculas = url.ToLowerInvariant();
            if (minusculas.Contains("%2e") || minusculas.Contains("%2f") || minusculas.Contains("%5c") || minusculas.Contains("%25")) return false;
            if (url.StartsWith("//", StringComparison.Ordinal)) return false;
            bool completa = url.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || url.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
            if (!completa && !url.StartsWith("/", StringComparison.Ordinal)) return false;
            if (!Uri.TryCreate(urlBase, UriKind.Absolute, out Uri baseUri)) return false;
            Uri destino;
            if (completa) { if (!Uri.TryCreate(url, UriKind.Absolute, out destino)) return false; }
            else if (!Uri.TryCreate(baseUri, url, out destino)) return false;
            if (destino.Scheme != baseUri.Scheme || destino.Port != baseUri.Port || destino.UserInfo.Length > 0 ||
                !string.Equals(destino.Host, baseUri.Host, StringComparison.OrdinalIgnoreCase)) return false;
            absoluta = destino.AbsoluteUri;
            return true;
        }

        // ---------- Archivos ----------

        /// <summary>El nombre sale del hash: la dirección del servidor nunca decide dónde se escribe.</summary>
        public static string NombreArchivo(ArchivoRemoto a) => a.sha256 + ".img";

        /// <summary>Ancho y alto leídos de la cabecera PNG o JPG, sin decodificar la imagen.</summary>
        public static bool MedirImagen(string ruta, out int ancho, out int alto)
        {
            ancho = alto = 0;
            try
            {
                using (var f = File.OpenRead(ruta))
                {
                    var cab = new byte[24];
                    if (f.Read(cab, 0, 24) < 24) return false;
                    if (cab[0] == 0x89 && cab[1] == 'P' && cab[2] == 'N' && cab[3] == 'G' && cab[12] == 'I' && cab[13] == 'H' && cab[14] == 'D' && cab[15] == 'R')
                    {
                        ancho = (cab[16] << 24) | (cab[17] << 16) | (cab[18] << 8) | cab[19];
                        alto = (cab[20] << 24) | (cab[21] << 16) | (cab[22] << 8) | cab[23];
                        return ancho > 0 && alto > 0;
                    }
                    if (cab[0] != 0xFF || cab[1] != 0xD8) return false;
                    f.Position = 2;
                    while (f.Position < f.Length)
                    {
                        if (f.ReadByte() != 0xFF) return false;
                        int marca = f.ReadByte();
                        while (marca == 0xFF) marca = f.ReadByte();
                        if (marca < 0) return false;
                        if (marca == 0x01 || marca >= 0xD0 && marca <= 0xD7) continue;
                        int largo = (f.ReadByte() << 8) | f.ReadByte();
                        if (largo < 2) return false;
                        if (marca >= 0xC0 && marca <= 0xCF && marca != 0xC4 && marca != 0xC8 && marca != 0xCC)
                        {
                            f.ReadByte(); // precisión
                            alto = (f.ReadByte() << 8) | f.ReadByte();
                            ancho = (f.ReadByte() << 8) | f.ReadByte();
                            return ancho > 0 && alto > 0;
                        }
                        f.Position += largo - 2;
                    }
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return false;
        }

        public static string Sha256(string ruta)
        {
            using (var f = File.OpenRead(ruta))
            using (var sha = SHA256.Create())
            {
                var salida = new StringBuilder(64);
                foreach (byte b in sha.ComputeHash(f)) salida.Append(b.ToString("x2"));
                return salida.ToString();
            }
        }

        /// <summary>Acepta la descarga solo si coinciden bytes, sha256 y medidas. Sirve en un hilo aparte.</summary>
        public static bool ValidarDescarga(string ruta, ArchivoRemoto a, bool esEscenario)
        {
            try
            {
                var info = new FileInfo(ruta);
                if (!info.Exists || info.Length != a.bytes) return false;
                if (!MedirImagen(ruta, out int ancho, out int alto)) return false;
                if (esEscenario ? ancho != AnchoEscenario || alto != AltoEscenario : ancho > LadoMaximoNovedad || alto > LadoMaximoNovedad) return false;
                return string.Equals(Sha256(ruta), a.sha256, StringComparison.OrdinalIgnoreCase);
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        /// <summary>Archivos que corresponde guardar, escenarios primero, sin pasar del límite.</summary>
        public static List<ArchivoPlanificado> Planificar(ManifiestoContenido m, long limite = LimiteTotal)
        {
            var plan = new List<ArchivoPlanificado>();
            var vistos = new HashSet<string>();
            long total = 0;
            void Sumar(ArchivoRemoto a, bool escenario)
            {
                if (a == null || vistos.Contains(a.sha256) || total + a.bytes > limite) return;
                vistos.Add(a.sha256);
                total += a.bytes;
                plan.Add(new ArchivoPlanificado { Archivo = a, EsEscenario = escenario });
            }
            if (m == null) return plan;
            foreach (var e in m.escenarios) { Sumar(e.dia, true); Sumar(e.noche, true); }
            foreach (var n in m.novedades) Sumar(n.imagen, false);
            return plan;
        }

        /// <summary>Borra, solo dentro de la carpeta de imágenes, lo que el plan ya no usa.</summary>
        public static void Limpiar(string carpetaImagenes, List<ArchivoPlanificado> plan)
        {
            if (!Directory.Exists(carpetaImagenes)) return;
            var quedan = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var p in plan) quedan.Add(NombreArchivo(p.Archivo));
            foreach (string ruta in Directory.GetFiles(carpetaImagenes))
            {
                if (quedan.Contains(Path.GetFileName(ruta))) continue;
                try { File.Delete(ruta); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }

        public static bool Guardado(string carpetaImagenes, ArchivoRemoto a)
        {
            if (a == null) return false;
            var info = new FileInfo(Path.Combine(carpetaImagenes, NombreArchivo(a)));
            return info.Exists && info.Length == a.bytes;
        }

        public static void EscribirAtomico(string ruta, string texto)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ruta));
            string tmp = ruta + ".tmp";
            File.WriteAllText(tmp, texto, new UTF8Encoding(false));
            Reemplazar(tmp, ruta);
        }

        public static void Reemplazar(string origen, string destino)
        {
            if (File.Exists(destino)) File.Replace(origen, destino, null);
            else File.Move(origen, destino);
        }

        // ---------- Escenarios entre dos personas ----------

        /// <summary>Código y hash de los dibujos: dos equipos comparten un escenario solo si la clave es igual.</summary>
        public static string Clave(EscenarioRemotoDto e) =>
            e.codigo + ":" + e.dia.sha256 + (e.noche != null ? ":" + e.noche.sha256 : "");

        /// <summary>Claves de los escenarios con todos sus dibujos ya guardados.</summary>
        public static string[] ClavesListas(ManifiestoContenido m, string carpetaImagenes)
        {
            var claves = new List<string>();
            if (m != null)
                foreach (var e in m.escenarios)
                    if (claves.Count < MaxClavesPaquete && Guardado(carpetaImagenes, e.dia) && (e.noche == null || Guardado(carpetaImagenes, e.noche)))
                        claves.Add(Clave(e));
            return claves.ToArray();
        }

        /// <summary>Los que tienen los dos, en el orden de quien crea la sala. Un rival sin el campo comparte cero.</summary>
        public static string[] Compartidos(string[] mias, string[] delOtro)
        {
            var salida = new List<string>();
            if (mias == null || delOtro == null) return salida.ToArray();
            var otras = new HashSet<string>(delOtro);
            foreach (string clave in mias)
                if (salida.Count < MaxClavesPaquete && !string.IsNullOrEmpty(clave) && otras.Contains(clave))
                    salida.Add(clave);
            return salida.ToArray();
        }

        // ---------- Versiones y fechas ----------

        public static int CompararVersiones(string a, string b)
        {
            string[] x = (a ?? "").Split('.'), y = (b ?? "").Split('.');
            for (int i = 0; i < Mathf.Max(x.Length, y.Length); i++)
            {
                int n = 0, k = 0;
                if (i < x.Length) int.TryParse(x[i], out n);
                if (i < y.Length) int.TryParse(y[i], out k);
                if (n != k) return n.CompareTo(k);
            }
            return 0;
        }

        /// <summary>Ya empezó y no ha vencido; una fecha ilegible no esconde la novedad.</summary>
        public static bool Vigente(NovedadRemota n, DateTime ahoraUtc)
        {
            if (Fecha(n.desde, out DateTime desde) && desde > ahoraUtc.AddDays(1)) return false; // margen por el reloj del aparato
            return !Fecha(n.hasta, out DateTime hasta) || hasta > ahoraUtc;
        }

        private static bool Fecha(string texto, out DateTime fecha) =>
            DateTime.TryParse(texto, CultureInfo.InvariantCulture, DateTimeStyles.AdjustToUniversal | DateTimeStyles.AssumeUniversal, out fecha);

        public static bool TocaConsultar(long ultimaTicksUtc, DateTime ahoraUtc)
        {
            long pasado = ahoraUtc.Ticks - ultimaTicksUtc;
            return ultimaTicksUtc <= 0 || pasado < 0 || pasado >= EntreConsultas.Ticks; // negativo: movieron el reloj
        }
    }
}
