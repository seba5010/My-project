using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace VillaDelChef.Phone
{
    /// <summary>
    /// Busqueda federada conservadora: Audius, ccMixter (solo CC BY) y Openverse (CC0/CC BY).
    /// Un fallo de una API no bloquea las otras. No guarda ni elimina playlists.
    /// Los enlaces indexados no equivalen a una garantia de derechos sobre la grabacion.
    /// </summary>
    public static class RadioElquiFederatedProviders
    {
        private static readonly string[] Names = { "audius", "ccmixter", "openverse" };
        private const int MaxResults = 55;
        private const float SongBackoffSeconds = 300f;
        private const float ApiBackoffSeconds = 120f;
        private static readonly Dictionary<string, float> hiddenSongs = new Dictionary<string, float>();
        private static readonly Dictionary<string, float> hiddenApis = new Dictionary<string, float>();
        private static readonly Dictionary<string, int> apiErrorCounts = new Dictionary<string, int>();
        private static bool retryExpired;
        private static readonly List<VillaMusicTrack> lastCandidates = new List<VillaMusicTrack>();
        private static string lastQuery = "";

        public static List<VillaMusicTrack> VisibleCached(string query)
        {
            return string.Equals(lastQuery, query, StringComparison.Ordinal)
                ? Merge(lastCandidates, query) : new List<VillaMusicTrack>();
        }

        public static bool HasExpiredFailures()
        {
            RemoveExpired();
            bool result = retryExpired;
            retryExpired = false;
            return result;
        }

        public static bool Visible(VillaMusicTrack song)
        {
            if (song == null || string.IsNullOrEmpty(song.provider) || string.IsNullOrEmpty(song.id)) return false;
            RemoveExpired();
            return !hiddenApis.ContainsKey(song.provider) && !hiddenSongs.ContainsKey(song.provider + ":" + song.id);
        }

        public static void HideFailedTrack(VillaMusicTrack song)
        {
            if (song == null || string.IsNullOrEmpty(song.id)) return;
            hiddenSongs[song.provider + ":" + song.id] = Time.realtimeSinceStartup + SongBackoffSeconds;
        }

        public static void HideFailedApi(string provider, long statusCode)
        {
            // En 429 y errores de red, no insistir contra un proveedor temporalmente agotado.
            int old = 0;
            apiErrorCounts.TryGetValue(provider, out old);
            int count = Mathf.Min(5, old + 1);
            apiErrorCounts[provider] = count;
            float seconds = (statusCode == 429 ? 300f : ApiBackoffSeconds) * Mathf.Pow(2f, count - 1);
            hiddenApis[provider] = Time.realtimeSinceStartup + Mathf.Min(seconds, 1800f);
        }

        public static bool CanQueryApi(string provider)
        {
            RemoveExpired();
            return !hiddenApis.ContainsKey(provider);
        }

        private static void RemoveExpired()
        {
            float now = Time.realtimeSinceStartup;
            var oldKeys = new List<string>();
            foreach (var kv in hiddenApis) if (now >= kv.Value) oldKeys.Add(kv.Key);
            foreach (string key in oldKeys) { hiddenApis.Remove(key); retryExpired = true; }
            oldKeys.Clear();
            foreach (var kv in hiddenSongs) if (now >= kv.Value) oldKeys.Add(kv.Key);
            foreach (string key in oldKeys) { hiddenSongs.Remove(key); retryExpired = true; }
        }

        private static void MarkApiSuccess(string provider)
        {
            apiErrorCounts.Remove(provider);
            hiddenApis.Remove(provider);
        }

        public static void CancelRunning(MonoBehaviour host, List<Coroutine> running)
        {
            if (host != null)
                foreach (Coroutine handle in running) if (handle != null) host.StopCoroutine(handle);
            running.Clear();
        }

        /// <summary>Paraleliza tres solicitudes; entrega parciales, pero nunca presenta duplicados.</summary>
        public static IEnumerator Search(MonoBehaviour host, List<Coroutine> running, string query,
            string audiusKey, Action<List<VillaMusicTrack>, string> onProgress)
        {
            var pool = new List<VillaMusicTrack>();
            lastQuery = query;
            lastCandidates.Clear();
            var status = new Dictionary<string, string>();
            int completed = 0;
            foreach (string provider in Names)
            {
                if (!CanQueryApi(provider))
                {
                    status[provider] = "en pausa (reintento automático)";
                    completed++;
                    continue;
                }
                var source = provider;
                Coroutine handle = host.StartCoroutine(Fetch(source, query, audiusKey, (songs, message) =>
                {
                    completed++;
                    status[source] = message;
                    foreach (VillaMusicTrack song in songs)
                        if (Visible(song)) pool.Add(song);
                    if (lastQuery == query) { lastCandidates.Clear(); lastCandidates.AddRange(pool); }
                    onProgress(Merge(pool, query), StatusText(status, completed));
                }));
                running.Add(handle);
            }
            onProgress(Merge(pool, query), StatusText(status, completed));
            while (completed < Names.Length) yield return null;
            running.Clear();
            onProgress(Merge(pool, query), StatusText(status, completed));
        }

        private static string StatusText(Dictionary<string, string> status, int completed)
        {
            var sb = new StringBuilder("Radio Elqui: ");
            for (int i = 0; i < Names.Length; i++)
            {
                if (i != 0) sb.Append(" · ");
                string message;
                sb.Append(Names[i]).Append(' ')
                    .Append(status.TryGetValue(Names[i], out message) ? message : "buscando...");
            }
            if (completed == Names.Length) sb.Append(" | Búsqueda terminada.");
            return sb.ToString();
        }

        private static IEnumerator Fetch(string provider, string term, string audiusKey,
            Action<List<VillaMusicTrack>, string> completed)
        {
            string url = provider == "audius"
                ? "https://api.audius.co/v1/tracks/search?query=" + UnityWebRequest.EscapeURL(term) + "&limit=35"
                : provider == "ccmixter"
                    ? "https://ccmixter.org/api/query?f=json&dataview=info&lic=by&search=" + UnityWebRequest.EscapeURL(term) + "&limit=35"
                    : "https://api.openverse.org/v1/audio/?q=" + UnityWebRequest.EscapeURL(term) + "&license=cc0,by&page_size=35";
            var songs = new List<VillaMusicTrack>();
            string result = "sin resultados";
            using (var request = UnityWebRequest.Get(url))
            {
                request.timeout = 12;
                if (provider == "audius" && !string.IsNullOrEmpty(audiusKey))
                    request.SetRequestHeader("x-api-key", audiusKey);
                yield return request.SendWebRequest();
                if (request.result != UnityWebRequest.Result.Success || request.responseCode >= 400)
                {
                    HideFailedApi(provider, request.responseCode);
                    result = "no disponible (HTTP " + request.responseCode + ")";
                    Debug.LogWarning("[RadioElquiV5] " + provider + ": " + request.error + " HTTP " + request.responseCode);
                }
                else
                {
                    bool parsed = false;
                    try
                    {
                        string body = request.downloadHandler.text;
                        if (provider == "audius") parsed = ParseAudius(body, songs);
                        else if (provider == "ccmixter") parsed = ParseCcMixter(body, songs);
                        else parsed = ParseOpenverse(body, songs);
                    }
                    catch (Exception ex)
                    {
                        Debug.LogWarning("[RadioElquiV5] JSON " + provider + ": " + ex.Message);
                    }
                    if (!parsed)
                    {
                        HideFailedApi(provider, 0);
                        result = "respuesta no válida";
                    }
                    else
                    {
                        MarkApiSuccess(provider);
                        result = songs.Count == 0 ? "sin pistas aptas" : songs.Count + " pistas";
                    }
                }
            }
            completed(songs, result);
        }

        [Serializable] private sealed class AudiusResponse { public AudiusItem[] data; }
        [Serializable] private sealed class AudiusItem
        {
            public string id, title, genre, permalink;
            public bool is_streamable;
            public AudiusUser user;
        }
        [Serializable] private sealed class AudiusUser { public string name; }
        private static bool ParseAudius(string json, List<VillaMusicTrack> songs)
        {
            var response = JsonUtility.FromJson<AudiusResponse>(json);
            if (response == null || response.data == null) return false;
            foreach (var item in response.data)
            {
                if (item == null || item.user == null || string.IsNullOrEmpty(item.id) || !item.is_streamable) continue;
                string page = "https://audius.co";
                if (!string.IsNullOrEmpty(item.permalink))
                {
                    if (item.permalink.StartsWith("/", StringComparison.Ordinal)) page += item.permalink;
                    else if (HttpsHost(item.permalink, "audius.co")) page = item.permalink;
                }
                songs.Add(new VillaMusicTrack
                {
                    provider = "audius", id = item.id, title = item.title,
                    artist = item.user.name, genre = string.IsNullOrEmpty(item.genre) ? "Música" : item.genre,
                    creditUrl = page
                });
            }
            return true;
        }

        [Serializable] private sealed class CcEnvelope { public CcItem[] items; public CcItem[] data; public CcItem[] records; }
        [Serializable] private sealed class CcItem
        {
            public int upload_id;
            public string upload_name, user_real_name, user_name, license_url, file_page_url;
            public CcFile[] files;
        }
        [Serializable] private sealed class CcFile
        {
            public string download_url, file_name;
            public CcFormat file_format_info;
        }
        [Serializable] private sealed class CcFormat { public string mime_type; }
        private static bool ParseCcMixter(string json, List<VillaMusicTrack> songs)
        {
            // ccHost usa un array JSON raíz. JsonUtility necesita objeto contenedor.
            string trimmed = (json ?? "").Trim();
            if (trimmed.StartsWith("[", StringComparison.Ordinal)) trimmed = "{\"items\":" + trimmed + "}";
            var response = JsonUtility.FromJson<CcEnvelope>(trimmed);
            if (response == null) return false;
            var items = response.items ?? response.data ?? response.records;
            if (items == null) return false;
            foreach (var item in items)
            {
                if (item == null || item.upload_id <= 0 || !IsCcBy(item.license_url) || item.files == null) continue;
                foreach (var file in item.files)
                {
                    if (file == null) continue;
                    string stream = CcHttpsUrl(file.download_url);
                    if (string.IsNullOrEmpty(stream)) continue;
                    string format = file.file_format_info != null ? file.file_format_info.mime_type : null;
                    string type = GetSupportedAudioType(format, stream);
                    if (type == null) continue;
                    songs.Add(new VillaMusicTrack
                    {
                        provider = "ccmixter", id = item.upload_id.ToString(CultureInfo.InvariantCulture),
                        title = item.upload_name, artist = string.IsNullOrEmpty(item.user_real_name) ? item.user_name : item.user_real_name,
                        genre = "Independiente", streamUrl = stream, mediaType = type,
                        creditUrl = CcHttpsUrl(item.file_page_url), licenseUrl = item.license_url,
                        licenseCode = "CC BY", attribution = item.upload_name + " — " + (item.user_real_name ?? item.user_name)
                    });
                    break; // una sola pista por upload; evitar versiones mp3/ogg duplicadas
                }
            }
            return true;
        }

        [Serializable] private sealed class OpenEnvelope { public OpenItem[] results; }
        [Serializable] private sealed class OpenItem
        {
            public string id, title, creator, url, license, license_url, foreign_landing_url, filetype;
        }
        private static bool ParseOpenverse(string json, List<VillaMusicTrack> songs)
        {
            var response = JsonUtility.FromJson<OpenEnvelope>(json);
            if (response == null || response.results == null) return false;
            foreach (var item in response.results)
            {
                if (item == null || string.IsNullOrEmpty(item.id) || !AllowedOpenLicense(item.license, item.license_url)) continue;
                string type = GetSupportedAudioType(item.filetype, item.url);
                if (type == null || !HttpsUrl(item.url)) continue;
                songs.Add(new VillaMusicTrack
                {
                    provider = "openverse", id = item.id, title = item.title, artist = item.creator,
                    genre = "Música libre", streamUrl = item.url, mediaType = type,
                    creditUrl = HttpsUrl(item.foreign_landing_url) ? item.foreign_landing_url : "https://openverse.org",
                    licenseUrl = item.license_url, licenseCode = item.license.ToUpperInvariant(),
                    attribution = item.title + " — " + item.creator
                });
            }
            return true;
        }

        private static bool AllowedOpenLicense(string name, string url)
        {
            string license = (name ?? "").Trim().ToLowerInvariant();
            if (license != "by" && license != "cc0") return false;
            if (string.IsNullOrEmpty(url) || !HttpsUrl(url)) return false;
            if (license == "by")
                return url.StartsWith("https://creativecommons.org/licenses/by/", StringComparison.OrdinalIgnoreCase);
            return url.StartsWith("https://creativecommons.org/publicdomain/zero/", StringComparison.OrdinalIgnoreCase);
        }
        private static bool IsCcBy(string url)
        {
            return !string.IsNullOrEmpty(url) &&
                   (url.StartsWith("https://creativecommons.org/licenses/by/", StringComparison.OrdinalIgnoreCase) ||
                    url.StartsWith("http://creativecommons.org/licenses/by/", StringComparison.OrdinalIgnoreCase));
        }
        private static bool HttpsUrl(string raw)
        {
            Uri uri;
            return Uri.TryCreate(raw, UriKind.Absolute, out uri) && uri.Scheme == Uri.UriSchemeHttps &&
                   !uri.IsLoopback && !string.IsNullOrEmpty(uri.DnsSafeHost);
        }
        private static bool HttpsHost(string url, string allowed)
        {
            Uri uri;
            return HttpsUrl(url) && Uri.TryCreate(url, UriKind.Absolute, out uri) &&
                   (uri.Host == allowed || uri.Host.EndsWith("." + allowed, StringComparison.OrdinalIgnoreCase));
        }
        private static string CcHttpsUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return null;
            string value = url.StartsWith("http://ccmixter.org/", StringComparison.OrdinalIgnoreCase)
                ? "https://" + url.Substring("http://".Length) : url;
            return HttpsHost(value, "ccmixter.org") ? value : null;
        }
        /// <summary>Solo formatos decodificables por el reproductor actual; null si desconocido.</summary>
        public static string GetSupportedAudioType(string mime, string address)
        {
            string type = (mime ?? "").ToLowerInvariant().Trim();
            if (type == "audio/mpeg" || type == "audio/mp3" || type == "audio/mpeg3") return "audio/mpeg";
            if (type == "audio/ogg" || type == "application/ogg") return "audio/ogg";
            if (type == "audio/wav" || type == "audio/x-wav" || type == "audio/wave") return "audio/wav";
            Uri uri;
            if (!Uri.TryCreate(address, UriKind.Absolute, out uri)) return null;
            string path = uri.AbsolutePath.ToLowerInvariant();
            if (path.EndsWith(".mp3", StringComparison.Ordinal)) return "audio/mpeg";
            if (path.EndsWith(".ogg", StringComparison.Ordinal)) return "audio/ogg";
            if (path.EndsWith(".wav", StringComparison.Ordinal)) return "audio/wav";
            return null;
        }

        public static bool HasValidStream(VillaMusicTrack song)
        {
            if (song == null || (song.provider != "ccmixter" && song.provider != "openverse")) return false;
            if (!HttpsUrl(song.streamUrl) || GetSupportedAudioType(song.mediaType, song.streamUrl) == null) return false;
            if (song.provider == "ccmixter") return HttpsHost(song.streamUrl, "ccmixter.org") && IsCcBy(song.licenseUrl);
            return AllowedOpenLicense(song.licenseCode, song.licenseUrl);
        }

#if UNITY_EDITOR
        public static List<VillaMusicTrack> EditorMergeForTests(List<VillaMusicTrack> all, string query)
        {
            return Merge(all, query);
        }
#endif

        private static List<VillaMusicTrack> Merge(List<VillaMusicTrack> all, string query)
        {
            var best = new Dictionary<string, VillaMusicTrack>();
            foreach (VillaMusicTrack item in all)
            {
                if (!Visible(item)) continue;
                string key = Normalize(item.title) + "|" + Normalize(item.artist);
                if (key == "|" || key.StartsWith("|", StringComparison.Ordinal) || key.EndsWith("|", StringComparison.Ordinal)) continue;
                if (!Relevant(query, item)) continue;
                VillaMusicTrack prior;
                // Audius antes de ccMixter; ccMixter antes de Openverse (que puede indexar ccMixter).
                if (!best.TryGetValue(key, out prior) || Priority(item.provider) < Priority(prior.provider)) best[key] = item;
            }
            var result = new List<VillaMusicTrack>(best.Values);
            result.Sort((a, b) =>
            {
                int rank = Score(query, b).CompareTo(Score(query, a));
                return rank != 0 ? rank : string.CompareOrdinal(a.title, b.title);
            });
            if (result.Count > MaxResults) result.RemoveRange(MaxResults, result.Count - MaxResults);
            return result;
        }
        private static int Priority(string provider) { return provider == "audius" ? 0 : provider == "ccmixter" ? 1 : 2; }
        private static bool Relevant(string q, VillaMusicTrack song) { return Score(q, song) > 0; }
        private static int Score(string raw, VillaMusicTrack song)
        {
            string q = Normalize(raw), name = Normalize(song.title), artist = Normalize(song.artist);
            if (q.Length == 0) return 0;
            if (q == name || q == artist) return 100;
            if (name.Contains(q) || artist.Contains(q)) return 70;
            string[] parts = raw.Split(new[] { ' ', '-', '_', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
            int valid = 0;
            string together = Normalize(song.title + " " + song.artist);
            foreach (string word in parts)
            {
                if (word.Length <= 1) continue;
                valid++;
                if (!together.Contains(Normalize(word))) return 0;
            }
            return valid > 0 ? 30 : 0;
        }
        private static string Normalize(string s)
        {
            var result = new StringBuilder();
            foreach (char c in (s ?? "").Normalize(NormalizationForm.FormD).ToLowerInvariant())
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && char.IsLetterOrDigit(c)) result.Append(c);
            return result.ToString();
        }
    }
}
