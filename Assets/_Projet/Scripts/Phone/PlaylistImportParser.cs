using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace VillaDelChef.Phone
{
    /// <summary>
    /// Importa únicamente títulos y artistas de archivos TXT/CSV exportados por el usuario.
    /// No extrae audio de Spotify/YouTube ni utiliza sus APIs.
    /// No asume que dos grabaciones con título parecido son la misma.
    /// </summary>
    public static class PlaylistImportParser
    {
        public sealed class ImportedSong
        {
            public string title;
            public string artist;
        }

        public sealed class Result
        {
            public readonly List<ImportedSong> songs = new List<ImportedSong>();
            public int discardedLines;
            public string warning = "";
        }

        private static readonly string[] TitleHeaders = { "title", "track", "track name", "track title", "song", "song title", "cancion", "nombre de cancion", "titulo", "nombre" };
        private static readonly string[] ArtistHeaders = { "artist", "artist name", "artist names", "artist name(s)", "artists", "performer", "artista", "interprete", "nombre del artista" };
        private const int MaxTracks = 200;
        private const int MaxChars = 262144;

        /// <param name="artistFirstForTxt">En TXT: true = Artista - Canción; false = Canción - Artista.</param>
        public static Result Parse(string raw, bool artistFirstForTxt = true)
        {
            Result report = new Result();
            if (string.IsNullOrWhiteSpace(raw)) { report.warning = "No hay texto para importar."; return report; }
            if (raw.Length > MaxChars) { report.warning = "Archivo demasiado grande (máximo 256 KiB)."; return report; }
            raw = raw.TrimStart('\ufeff');
            string first = FirstNonemptyLine(raw);
            char delimiter = FindCsvDelimiter(first);
            if (delimiter != '\0')
            {
                var table = ReadCsv(raw, delimiter);
                if (table.Count > 0)
                {
                    int ti = IndexOfHeader(table[0], TitleHeaders);
                    int ai = IndexOfHeader(table[0], ArtistHeaders);
                    if (ti >= 0 && ai >= 0)
                    {
                        for (int i = 1; i < table.Count; i++)
                        {
                            var line = table[i];
                            if (ti < line.Count && ai < line.Count) AddSong(report, line[ti], line[ai]);
                            else report.discardedLines++;
                            if (report.songs.Count >= MaxTracks) break;
                        }
                        if (report.songs.Count == MaxTracks) report.warning = "Se importaron las primeras 200 canciones.";
                        return report;
                    }
                    // No adivinar qué columna de un CSV contiene el artista.
                    if (LooksLikeHeader(first))
                    {
                        report.warning = "CSV sin columnas reconocibles: se necesitan título y artista.";
                        return report;
                    }
                }
            }
            // TXT: cada línea debe tener 'Artista - Canción' o 'Canción - Artista'.
            string[] lines = raw.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            foreach (string original in lines)
            {
                string line = (original ?? "").Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal) ||
                    line.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
                    line.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) continue;
                int sep = line.IndexOf(" - ", StringComparison.Ordinal);
                if (sep < 1) sep = line.IndexOf(" – ", StringComparison.Ordinal);
                if (sep < 1) { report.discardedLines++; continue; }
                string left = line.Substring(0, sep).Trim();
                string right = line.Substring(sep + 3).Trim();
                if (artistFirstForTxt) AddSong(report, right, left);
                else AddSong(report, left, right);
                if (report.songs.Count >= MaxTracks) break;
            }
            if (report.songs.Count == MaxTracks) report.warning = "Se importaron las primeras 200 canciones.";
            else if (report.songs.Count == 0) report.warning = "Usa CSV con columnas Track Name/Artist Name, o TXT Artista - Canción.";
            return report;
        }

        private static bool LooksLikeHeader(string line)
        {
            string n = Normalize(line);
            return n.Contains("track") || n.Contains("artist") || n.Contains("cancion") || n.Contains("titulo");
        }

        private static void AddSong(Result result, string title, string artist)
        {
            title = Unquote(title);
            artist = Unquote(artist);
            if (title.Length == 0 || artist.Length == 0 || title.Length > 180 || artist.Length > 180)
            { result.discardedLines++; return; }
            result.songs.Add(new ImportedSong { title = title, artist = artist });
        }

        private static string Unquote(string s)
        {
            s = (s ?? "").Trim();
            if (s.Length >= 2 && s.StartsWith("\"", StringComparison.Ordinal) && s.EndsWith("\"", StringComparison.Ordinal))
            {
                s = s.Substring(1, s.Length - 2).Trim();
            }
            return s;
        }

        private static string FirstNonemptyLine(string text)
        {
            foreach (string line in text.Replace("\r\n", "\n").Split('\n'))
                if (!string.IsNullOrWhiteSpace(line)) return line.Trim();
            return "";
        }

        private static char FindCsvDelimiter(string first)
        {
            // Comparar encabezados antes de intentar interpretar texto libre.
            char best = '\0'; int bestCount = 0;
            foreach (char c in new[] { ',', ';', '\t' })
            {
                var cols = ReadCsv(first, c);
                if (cols.Count == 0) continue;
                int match = (IndexOfHeader(cols[0], TitleHeaders) >= 0 ? 1 : 0) +
                            (IndexOfHeader(cols[0], ArtistHeaders) >= 0 ? 1 : 0);
                if (match > bestCount) { bestCount = match; best = c; }
            }
            return bestCount == 2 ? best : '\0';
        }

        private static int IndexOfHeader(List<string> fields, string[] allowed)
        {
            for (int i = 0; i < fields.Count; i++)
            {
                string value = Normalize(fields[i]);
                foreach (string header in allowed)
                    if (value == Normalize(header)) return i;
            }
            return -1;
        }

        private static List<List<string>> ReadCsv(string raw, char delimiter)
        {
            var rows = new List<List<string>>();
            var row = new List<string>();
            var field = new StringBuilder();
            bool quoted = false;
            for (int i = 0; i < raw.Length; i++)
            {
                char c = raw[i];
                if (c == '"')
                {
                    if (quoted && i + 1 < raw.Length && raw[i + 1] == '"') { field.Append('"'); i++; }
                    else quoted = !quoted;
                }
                else if (!quoted && c == delimiter) { row.Add(field.ToString()); field.Length = 0; }
                else if (!quoted && (c == '\n' || c == '\r'))
                {
                    row.Add(field.ToString()); field.Length = 0;
                    if (row.Count > 1 || row[0].Length > 0) rows.Add(row);
                    row = new List<string>();
                    if (c == '\r' && i + 1 < raw.Length && raw[i + 1] == '\n') i++;
                }
                else field.Append(c);
            }
            row.Add(field.ToString());
            if (row.Count > 1 || row[0].Length > 0) rows.Add(row);
            return rows;
        }

        /// <summary>Estricto: sólo coincide si coinciden título Y artista normalizados.</summary>
        public static bool ExactMatch(string titleA, string artistA, string titleB, string artistB)
        {
            return Normalize(titleA) == Normalize(titleB) && Normalize(artistA) == Normalize(artistB);
        }

        private static string Normalize(string text)
        {
            string decomp = (text ?? "").Normalize(NormalizationForm.FormD).ToLowerInvariant();
            var sb = new StringBuilder();
            foreach (char c in decomp)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark) continue;
                if (char.IsLetterOrDigit(c)) sb.Append(c);
            }
            return sb.ToString();
        }
    }
}
