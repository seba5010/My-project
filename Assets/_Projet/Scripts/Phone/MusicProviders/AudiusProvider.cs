using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

namespace VillaDelChef.Phone.MusicProviders
{
    [Serializable]
    internal sealed class AudiusSearchResponse { public AudiusSearchTrack[] data; }

    [Serializable]
    internal sealed class AudiusSearchTrack
    {
        public string id;
        public string title;
        public string genre;
        public string permalink;
        public bool is_streamable;
        public AudiusArtist user;
    }

    [Serializable]
    internal sealed class AudiusArtist { public string name; }

    public sealed class AudiusProvider : IMusicProvider
    {
        private readonly Func<string> apiKey;

        public AudiusProvider(Func<string> apiKeyAccessor) { apiKey = apiKeyAccessor; }
        public string Id => "audius";
        public string DisplayName => "Audius";
        public bool IsEnabled => true;
        public string DisabledReason => string.Empty;
        public MusicProviderCapabilities Capabilities => new MusicProviderCapabilities
        {
            searchTracks = true,
            searchArtists = true,
            metadata = true,
            inGameAudio = true
        };

        public bool CanPlay(VillaMusicTrack track) => track != null && track.provider == Id &&
            track.availability == MusicAvailability.Streamable && !string.IsNullOrWhiteSpace(track.id);

        public string GetAttributionUrl(VillaMusicTrack track) => track != null ? track.creditUrl : string.Empty;

        public IEnumerator Search(MusicSearchRequest request, Action<MusicProviderResult> completed)
        {
            var output = new MusicProviderResult();
            string url = "https://api.audius.co/v1/tracks/search?query=" +
                         UnityWebRequest.EscapeURL(request.query) + "&limit=35&sort_method=relevant";
            const int attempts = 2;
            for (int attempt = 0; attempt < attempts; attempt++)
            {
                if (request.IsCancelled) yield break;
                using (var web = UnityWebRequest.Get(url))
                {
                    web.timeout = 15;
                    string key = apiKey != null ? apiKey() : string.Empty;
                    if (!string.IsNullOrWhiteSpace(key)) web.SetRequestHeader("x-api-key", key);
                    UnityWebRequestAsyncOperation operation = web.SendWebRequest();
                    while (!operation.isDone)
                    {
                        if (request.IsCancelled) { web.Abort(); yield break; }
                        yield return null;
                    }

                    if (web.result == UnityWebRequest.Result.Success)
                    {
                        AudiusSearchResponse parsed = null;
                        try { parsed = JsonUtility.FromJson<AudiusSearchResponse>(web.downloadHandler.text); }
                        catch (Exception exception)
                        {
                            Debug.LogWarning("[RadioElqui] Respuesta Audius invalida: " + exception.Message);
                        }

                        int received = parsed != null && parsed.data != null ? parsed.data.Length : 0;
                        if (parsed != null && parsed.data != null)
                        {
                            foreach (AudiusSearchTrack item in parsed.data)
                            {
                                if (item == null || string.IsNullOrWhiteSpace(item.id)) continue;
                                int score = MusicTrackMatcher.Score(request.query, item.title,
                                    item.user != null ? item.user.name : string.Empty, item.genre);
                                if (score <= 0) continue;
                                string credit = AudiusCredit(item.permalink);
                                output.tracks.Add(new VillaMusicTrack
                                {
                                    id = item.id,
                                    title = string.IsNullOrWhiteSpace(item.title) ? "Sin titulo" : item.title,
                                    artist = item.user != null && !string.IsNullOrWhiteSpace(item.user.name)
                                        ? item.user.name : "Artista sin identificar",
                                    genre = string.IsNullOrWhiteSpace(item.genre) ? "Desconocido" : item.genre,
                                    provider = Id,
                                    sourceLabel = DisplayName,
                                    creditUrl = credit,
                                    availability = item.is_streamable ? MusicAvailability.Streamable : MusicAvailability.Unavailable
                                });
                            }
                        }

                        output.succeeded = true;
                        output.message = output.tracks.Count > 0
                            ? "Audius: " + output.tracks.Count + " coincidencias relevantes."
                            : "Audius no encontro una coincidencia clara (" + received + " resultados revisados).";
                        completed(output);
                        yield break;
                    }

                    bool transient = web.responseCode == 0 || web.responseCode == 429 || web.responseCode >= 500;
                    if (!transient || attempt + 1 >= attempts)
                    {
                        output.message = web.responseCode == 429
                            ? "Audius limita temporalmente las consultas."
                            : "Audius no respondio (HTTP " + web.responseCode + ").";
                        completed(output);
                        yield break;
                    }
                }

                float until = Time.realtimeSinceStartup + 0.6f * (attempt + 1);
                while (Time.realtimeSinceStartup < until)
                {
                    if (request.IsCancelled) yield break;
                    yield return null;
                }
            }
        }

        private static string AudiusCredit(string permalink)
        {
            if (string.IsNullOrWhiteSpace(permalink)) return "https://audius.co";
            if (permalink.StartsWith("/", StringComparison.Ordinal)) return "https://audius.co" + permalink;
            return permalink.StartsWith("https://audius.co/", StringComparison.OrdinalIgnoreCase)
                ? permalink : "https://audius.co";
        }
    }
}
