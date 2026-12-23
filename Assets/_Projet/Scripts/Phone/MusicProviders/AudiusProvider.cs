using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
using VillaDelChef.Phone;

namespace VillaDelChef.Phone.MusicProviders
{
#pragma warning disable CS0649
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
#pragma warning restore CS0649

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
            MusicRightsPolicy.CanPlay(track);

        public string GetAttributionUrl(VillaMusicTrack track) => track != null ? track.creditUrl : string.Empty;

        public IEnumerator Search(MusicSearchRequest request, Action<MusicProviderResult> completed)
        {
            var output = new MusicProviderResult();
            if (!RadioElquiFederatedProviders.CanQueryApi(Id))
            {
                output.message = "Audius: " + RadioElquiFederatedProviders.ApiStatusLabel(Id);
                completed(output);
                yield break;
            }

            string url = "https://api.audius.co/v1/tracks/search?query=" +
                         UnityWebRequest.EscapeURL(request.query) + "&limit=35&sort_method=relevant";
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
                if (request.IsCancelled) yield break;

                if (web.result != UnityWebRequest.Result.Success || web.responseCode >= 400)
                {
                    RadioElquiFederatedProviders.HideFailedApi(Id, web.responseCode);
                    output.message = web.responseCode == 429
                        ? "Audius: límite temporal de consultas."
                        : (web.responseCode == 0
                            ? "Audius: sin conexión o tiempo de espera agotado."
                            : "Audius: no disponible (HTTP " + web.responseCode + ").");
                    Debug.LogWarning("[RadioElquiV5] Audius HTTP " + web.responseCode + ": " + web.error);
                    completed(output);
                    yield break;
                }

                AudiusSearchResponse parsed = null;
                try { parsed = JsonUtility.FromJson<AudiusSearchResponse>(web.downloadHandler.text); }
                catch (Exception exception)
                {
                    Debug.LogWarning("[RadioElquiV5] Audius JSON: " + exception.Message);
                }
                if (parsed == null || parsed.data == null)
                {
                    RadioElquiFederatedProviders.HideFailedApi(Id, 0);
                    output.message = "Audius: respuesta no válida.";
                    completed(output);
                    yield break;
                }

                int received = parsed.data.Length;
                foreach (AudiusSearchTrack item in parsed.data)
                {
                    if (item == null || string.IsNullOrWhiteSpace(item.id) || !item.is_streamable) continue;
                    // La busqueda de Audius ya ordena por relevancia; se conservan sus resultados
                    // aunque la palabra buscada aparezca en genero o etiquetas y no en el titulo.
                    output.tracks.Add(new VillaMusicTrack
                    {
                        id = item.id,
                        title = string.IsNullOrWhiteSpace(item.title) ? "Sin título" : item.title,
                        artist = item.user != null && !string.IsNullOrWhiteSpace(item.user.name)
                            ? item.user.name : "Artista sin identificar",
                        genre = Economy.MusicTasteTipPolicy.CanonicalGenres(item.genre),
                        provider = Id,
                        sourceLabel = DisplayName,
                        creditUrl = AudiusCredit(item.permalink),
                        availability = MusicAvailability.Streamable
                    });
                }

                RadioElquiFederatedProviders.MarkApiSuccess(Id);
                output.succeeded = true;
                output.message = output.tracks.Count > 0
                    ? "Audius: " + output.tracks.Count + " coincidencias relevantes."
                    : "Audius: sin coincidencias claras (" + received + " revisadas).";
                completed(output);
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
