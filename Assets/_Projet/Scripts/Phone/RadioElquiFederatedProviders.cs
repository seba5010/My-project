using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using VillaDelChef.Phone.MusicProviders;

namespace VillaDelChef.Phone
{
    /// <summary>
    /// Reglas compartidas de Radio Elqui V5: visibilidad temporal de pistas/APIs,
    /// validacion de audio y licencias, y union/deduplicacion de resultados.
    /// No realiza busquedas por si misma: MusicSearchCoordinator sigue siendo el unico coordinador.
    /// </summary>
    public static class RadioElquiFederatedProviders
    {
        public const int MaxResults = 55;
        public const float DefaultFailedTrackCooldownSeconds = 300f;
        public const float DefaultApiBackoffSeconds = 120f;

        /// <summary>Duracion configurable del ocultamiento de una pista que fallo al reproducirse.</summary>
        public static float FailedTrackCooldownSeconds = DefaultFailedTrackCooldownSeconds;
        /// <summary>Base configurable del backoff de una API (se duplica hasta 30 minutos).</summary>
        public static float ApiBackoffSeconds = DefaultApiBackoffSeconds;

        private static readonly Dictionary<string, float> hiddenSongs = new Dictionary<string, float>();
        private static readonly Dictionary<string, float> hiddenApis = new Dictionary<string, float>();
        private static readonly Dictionary<string, int> apiErrorCounts = new Dictionary<string, int>();
        private static bool retryExpired;

        /// <summary>Visible para resultados: excluye pistas ocultas y APIs temporalmente pausadas.</summary>
        public static bool Visible(VillaMusicTrack song)
        {
            if (song == null || string.IsNullOrEmpty(song.provider) || string.IsNullOrEmpty(song.id)) return false;
            RemoveExpired();
            return !hiddenApis.ContainsKey(song.provider) && !IsTrackHidden(song);
        }

        /// <summary>Solo comprueba el ocultamiento de la pista; no bloquea por una API pausada.</summary>
        public static bool IsTrackHidden(VillaMusicTrack song)
        {
            if (song == null || string.IsNullOrEmpty(song.provider) || string.IsNullOrEmpty(song.id)) return false;
            RemoveExpired();
            return hiddenSongs.ContainsKey(TrackKey(song));
        }

        public static bool IsApiPaused(string provider)
        {
            if (string.IsNullOrEmpty(provider)) return false;
            RemoveExpired();
            return hiddenApis.ContainsKey(provider);
        }

        public static string ApiStatusLabel(string provider)
        {
            if (string.IsNullOrEmpty(provider)) return "sin estado";
            RemoveExpired();
            float until;
            if (!hiddenApis.TryGetValue(provider, out until)) return "disponible";
            int seconds = Mathf.Max(0, Mathf.CeilToInt(until - Time.realtimeSinceStartup));
            return "en pausa " + seconds + "s";
        }

        public static void HideFailedTrack(VillaMusicTrack song)
        {
            if (song == null || string.IsNullOrEmpty(song.id)) return;
            float cooldown = Mathf.Max(0f, FailedTrackCooldownSeconds);
            hiddenSongs[TrackKey(song)] = Time.realtimeSinceStartup + cooldown;
        }

        /// <summary>Una reproduccion correcta confirma que la pista volvio a estar accesible.</summary>
        public static void MarkTrackAvailable(VillaMusicTrack song)
        {
            if (song == null || string.IsNullOrEmpty(song.id)) return;
            hiddenSongs.Remove(TrackKey(song));
        }

        public static void HideFailedApi(string provider, long statusCode)
        {
            if (string.IsNullOrEmpty(provider)) return;
            int old;
            apiErrorCounts.TryGetValue(provider, out old);
            int count = Mathf.Min(5, old + 1);
            apiErrorCounts[provider] = count;
            float baseSeconds = statusCode == 429 ? 300f : Mathf.Max(1f, ApiBackoffSeconds);
            float seconds = baseSeconds * Mathf.Pow(2f, count - 1);
            hiddenApis[provider] = Time.realtimeSinceStartup + Mathf.Min(seconds, 1800f);
        }

        public static bool CanQueryApi(string provider)
        {
            if (string.IsNullOrEmpty(provider)) return false;
            RemoveExpired();
            return !hiddenApis.ContainsKey(provider);
        }

        public static void MarkApiSuccess(string provider)
        {
            if (string.IsNullOrEmpty(provider)) return;
            apiErrorCounts.Remove(provider);
            hiddenApis.Remove(provider);
        }

        /// <summary>Consume el aviso de que una pista o API puede reintentarse.</summary>
        public static bool HasExpiredFailures()
        {
            RemoveExpired();
            bool result = retryExpired;
            retryExpired = false;
            return result;
        }

        public static void ClearTemporaryFailuresForTests()
        {
            hiddenSongs.Clear();
            hiddenApis.Clear();
            apiErrorCounts.Clear();
            retryExpired = false;
            FailedTrackCooldownSeconds = DefaultFailedTrackCooldownSeconds;
            ApiBackoffSeconds = DefaultApiBackoffSeconds;
        }

#if UNITY_EDITOR
        /// <summary>Fuerza el vencimiento para probar la reaparicion sin esperar cinco minutos.</summary>
        public static void ExpireTemporaryFailuresForTests()
        {
            float expired = Time.realtimeSinceStartup - 1f;
            var songKeys = new List<string>(hiddenSongs.Keys);
            foreach (string key in songKeys) hiddenSongs[key] = expired;
            var apiKeys = new List<string>(hiddenApis.Keys);
            foreach (string key in apiKeys) hiddenApis[key] = expired;
        }
#endif

        private static string TrackKey(VillaMusicTrack song)
        {
            return (song.provider ?? string.Empty) + ":" + (song.id ?? string.Empty);
        }

        private static void RemoveExpired()
        {
            float now = Time.realtimeSinceStartup;
            var expired = new List<string>();
            foreach (var pair in hiddenApis)
                if (now >= pair.Value) expired.Add(pair.Key);
            foreach (string key in expired)
            {
                hiddenApis.Remove(key);
                retryExpired = true;
            }

            expired.Clear();
            foreach (var pair in hiddenSongs)
                if (now >= pair.Value) expired.Add(pair.Key);
            foreach (string key in expired)
            {
                hiddenSongs.Remove(key);
                retryExpired = true;
            }
        }

        /// <summary>Solo formatos decodificables por el reproductor actual; null si es desconocido.</summary>
        public static string GetSupportedAudioType(string mime, string address)
        {
            string type = (mime ?? string.Empty).ToLowerInvariant().Trim();
            if (type == "audio/mpeg" || type == "audio/mp3" || type == "audio/mpeg3" ||
                type == "audio/x-mpeg" || type == "mp3" || type == "mpeg") return "audio/mpeg";
            if (type == "audio/ogg" || type == "application/ogg" || type == "audio/vorbis" ||
                type == "ogg" || type == "oga") return "audio/ogg";
            if (type == "audio/wav" || type == "audio/x-wav" || type == "audio/wave" ||
                type == "audio/vnd.wave" || type == "wav") return "audio/wav";

            Uri uri;
            if (!Uri.TryCreate(address, UriKind.Absolute, out uri)) return null;
            string path = uri.AbsolutePath.ToLowerInvariant();
            if (path.EndsWith(".mp3", StringComparison.Ordinal)) return "audio/mpeg";
            if (path.EndsWith(".ogg", StringComparison.Ordinal)) return "audio/ogg";
            if (path.EndsWith(".wav", StringComparison.Ordinal)) return "audio/wav";
            return null;
        }

        /// <summary>Comprueba la firma real del archivo para no reproducir HTML/errores disfrazados de audio.</summary>
        public static bool HasAudioSignature(byte[] data, string mediaType)
        {
            if (data == null || data.Length < 4) return false;
            string type = GetSupportedAudioType(mediaType, string.Empty);
            if (type == "audio/ogg")
                return data[0] == (byte)'O' && data[1] == (byte)'g' && data[2] == (byte)'g' && data[3] == (byte)'S';
            if (type == "audio/wav")
                return data.Length >= 12 && data[0] == (byte)'R' && data[1] == (byte)'I' &&
                       data[2] == (byte)'F' && data[3] == (byte)'F' &&
                       data[8] == (byte)'W' && data[9] == (byte)'A' &&
                       data[10] == (byte)'V' && data[11] == (byte)'E';
            // MP3: etiqueta ID3 o sincronía de trama MPEG (11 bits en 1).
            if (data[0] == (byte)'I' && data[1] == (byte)'D' && data[2] == (byte)'3') return true;
            return data[0] == 0xFF && (data[1] & 0xE0) == 0xE0;
        }

        public static bool HasValidStream(VillaMusicTrack song)
        {
            if (song == null || (song.provider != "ccmixter" && song.provider != "openverse")) return false;
            if (!IsHttpsUrl(song.streamUrl)) return false;
            if (GetSupportedAudioType(song.mediaType, song.streamUrl) == null) return false;
            if (song.provider == "ccmixter")
                return IsCcMixterHost(song.streamUrl) && IsCcByLicense(song.licenseUrl);
            return IsAllowedOpenLicense(song.licenseCode, song.licenseUrl);
        }

        public static bool IsAllowedOpenLicense(string name, string url)
        {
            string license = (name ?? string.Empty).Trim().ToLowerInvariant();
            if (license != "by" && license != "cc0") return false;
            if (!IsHttpsUrl(url)) return false;
            if (license == "by")
                return url.StartsWith("https://creativecommons.org/licenses/by/", StringComparison.OrdinalIgnoreCase);
            return url.StartsWith("https://creativecommons.org/publicdomain/zero/", StringComparison.OrdinalIgnoreCase);
        }

        public static bool IsCcByLicense(string url)
        {
            if (string.IsNullOrEmpty(url)) return false;
            return url.StartsWith("https://creativecommons.org/licenses/by/", StringComparison.OrdinalIgnoreCase) ||
                   url.StartsWith("http://creativecommons.org/licenses/by/", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>Normaliza enlaces de licencia Creative Commons a HTTPS para no abrir enlaces inseguros.</summary>
        public static string NormalizeCreativeCommonsHttpsUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
            string value = url.Trim();
            if (value.StartsWith("http://creativecommons.org/", StringComparison.OrdinalIgnoreCase))
                value = "https://" + value.Substring("http://".Length);
            Uri uri;
            if (!Uri.TryCreate(value, UriKind.Absolute, out uri) || uri.Scheme != Uri.UriSchemeHttps)
                return null;
            return uri.Host.Equals("creativecommons.org", StringComparison.OrdinalIgnoreCase) ||
                   uri.Host.EndsWith(".creativecommons.org", StringComparison.OrdinalIgnoreCase)
                ? value : null;
        }

        public static bool IsHttpsUrl(string raw)
        {
            Uri uri;
            return Uri.TryCreate(raw, UriKind.Absolute, out uri) && uri.Scheme == Uri.UriSchemeHttps &&
                   !uri.IsLoopback && !string.IsNullOrEmpty(uri.DnsSafeHost);
        }

        public static bool IsCcMixterHost(string url)
        {
            Uri uri;
            return IsHttpsUrl(url) && Uri.TryCreate(url, UriKind.Absolute, out uri) &&
                   (uri.Host.Equals("ccmixter.org", StringComparison.OrdinalIgnoreCase) ||
                    uri.Host.EndsWith(".ccmixter.org", StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>ccMixter puede devolver enlaces http; se normalizan solo si pertenecen a su dominio.</summary>
        public static string NormalizeCcMixterHttpsUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
            string value = url.Trim();
            if (value.StartsWith("http://ccmixter.org/", StringComparison.OrdinalIgnoreCase))
                value = "https://" + value.Substring("http://".Length);
            else if (value.StartsWith("http://www.ccmixter.org/", StringComparison.OrdinalIgnoreCase))
                value = "https://" + value.Substring("http://".Length);
            return IsCcMixterHost(value) ? value : null;
        }

        /// <summary>Union final: relevancia, sin duplicados exactos y prioridad Audius -> ccMixter -> Openverse.</summary>
        public static List<VillaMusicTrack> MergeForResults(List<VillaMusicTrack> all, string query)
        {
            var best = new Dictionary<string, VillaMusicTrack>();
            if (all != null)
            {
                foreach (VillaMusicTrack item in all)
                {
                    if (!Visible(item)) continue;
                    // El contrato V5 no debe presentar respuestas sin relación textual
                    // con la consulta, aunque una API externa las haya devuelto.
                    if (Score(query, item) <= 0) continue;
                    string key = Normalize(item.title) + "|" + Normalize(item.artist);
                    if (key == "|" || key.StartsWith("|", StringComparison.Ordinal) ||
                        key.EndsWith("|", StringComparison.Ordinal)) continue;

                    VillaMusicTrack prior;
                    if (!best.TryGetValue(key, out prior) || IsBetter(item, prior))
                        best[key] = item;
                }
            }

            var result = new List<VillaMusicTrack>(best.Values);
            result.Sort((a, b) =>
            {
                int score = Score(query, b).CompareTo(Score(query, a));
                if (score != 0) return score;
                int playable = PlayabilityRank(a).CompareTo(PlayabilityRank(b));
                if (playable != 0) return playable;
                int priority = ProviderPriority(a.provider).CompareTo(ProviderPriority(b.provider));
                return priority != 0 ? priority : string.CompareOrdinal(a.title, b.title);
            });
            if (result.Count > MaxResults)
                result.RemoveRange(MaxResults, result.Count - MaxResults);
            return result;
        }

#if UNITY_EDITOR
        public static List<VillaMusicTrack> EditorMergeForTests(List<VillaMusicTrack> all, string query)
        {
            return MergeForResults(all, query);
        }
#endif

        private static bool IsBetter(VillaMusicTrack candidate, VillaMusicTrack prior)
        {
            int playable = PlayabilityRank(candidate).CompareTo(PlayabilityRank(prior));
            if (playable != 0) return playable < 0;
            int priority = ProviderPriority(candidate.provider).CompareTo(ProviderPriority(prior.provider));
            return priority < 0;
        }

        private static int PlayabilityRank(VillaMusicTrack song)
        {
            return MusicRightsPolicy.CanPlay(song) ? 0 : 1;
        }

        private static int ProviderPriority(string provider)
        {
            if (provider == "audius") return 0;
            if (provider == "ccmixter") return 1;
            if (provider == "openverse") return 2;
            if (provider == "local") return 3;
            return 4;
        }

        private static int Score(string raw, VillaMusicTrack song)
        {
            string query = Normalize(raw);
            string name = Normalize(song.title);
            string artist = Normalize(song.artist);
            if (query.Length == 0) return 0;
            if (query == name || query == artist) return 100;
            if (name.Contains(query) || artist.Contains(query)) return 70;

            string[] parts = (raw ?? string.Empty).Split(
                new[] { ' ', '-', '_', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            int valid = 0;
            string together = Normalize((song.title ?? string.Empty) + " " + (song.artist ?? string.Empty));
            foreach (string word in parts)
            {
                if (word.Length <= 1) continue;
                valid++;
                if (!together.Contains(Normalize(word))) return 0;
            }
            return valid > 0 ? 30 : 0;
        }

        private static string Normalize(string value)
        {
            var result = new StringBuilder();
            foreach (char c in (value ?? string.Empty).Normalize(NormalizationForm.FormD).ToLowerInvariant())
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c))
                    result.Append(c);
            return result.ToString();
        }
    }
}
