using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Networking;
using VillaDelChef.Phone;

namespace VillaDelChef.Phone.MusicProviders
{
    /// <summary>
    /// Openverse: solo audio con licencia CC0 o CC BY, URL HTTPS y formato compatible.
    /// Openverse indexa obras de terceros; se conserva el enlace de atribucion y la licencia.
    /// </summary>
    public sealed class OpenverseProvider : IMusicProvider
    {
        public string Id => "openverse";
        public string DisplayName => "Openverse";
        public bool IsEnabled => true;
        public string DisabledReason => string.Empty;
        public MusicProviderCapabilities Capabilities => new MusicProviderCapabilities
        {
            searchTracks = true,
            searchArtists = false,
            metadata = true,
            inGameAudio = true
        };

        public bool CanPlay(VillaMusicTrack track)
        {
            return track != null && track.provider == Id && MusicRightsPolicy.CanPlay(track);
        }

        public string GetAttributionUrl(VillaMusicTrack track)
        {
            return track != null && !string.IsNullOrWhiteSpace(track.creditUrl)
                ? track.creditUrl : "https://openverse.org";
        }

        public IEnumerator Search(MusicSearchRequest request, Action<MusicProviderResult> completed)
        {
            var output = new MusicProviderResult();
            if (!RadioElquiFederatedProviders.CanQueryApi(Id))
            {
                output.message = "Openverse: " + RadioElquiFederatedProviders.ApiStatusLabel(Id);
                completed(output);
                yield break;
            }

            // Sin cuenta, Openverse acepta como máximo 20 por página; con más responde 401.
            string url = "https://api.openverse.org/v1/audio/?q=" +
                         UnityWebRequest.EscapeURL(request.query) + "&license=cc0,by&page_size=20";
            using (var web = UnityWebRequest.Get(url))
            {
                web.timeout = 20;
                web.SetRequestHeader("Accept", "application/json");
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
                        ? "Openverse: límite temporal de consultas."
                        : (web.responseCode == 0
                            ? "Openverse: sin conexión o tiempo de espera agotado."
                            : "Openverse: no disponible (HTTP " + web.responseCode + ").");
                    Debug.LogWarning("[RadioElquiV5] Openverse HTTP " + web.responseCode + ": " + web.error);
                    completed(output);
                    yield break;
                }

                bool parsed = false;
                try
                {
                    parsed = Parse(web.downloadHandler.text, request.query, output.tracks);
                }
                catch (Exception exception)
                {
                    Debug.LogWarning("[RadioElquiV5] Openverse JSON: " + exception.Message);
                }

                if (!parsed)
                {
                    RadioElquiFederatedProviders.HideFailedApi(Id, 0);
                    output.message = "Openverse: respuesta no válida.";
                    completed(output);
                    yield break;
                }

                RadioElquiFederatedProviders.MarkApiSuccess(Id);
                output.succeeded = true;
                output.message = "Openverse: " + output.tracks.Count + " pistas CC0/CC BY.";
                completed(output);
            }
        }

#pragma warning disable CS0649
        [Serializable]
        private sealed class OpenEnvelope
        {
            public OpenItem[] results;
        }

        [Serializable]
        private sealed class OpenTag { public string name; }

        [Serializable]
        private sealed class OpenItem
        {
            public string id;
            public string title;
            public OpenTag[] tags;
            public string creator;
            public string url;
            public string license;
            public string license_url;
            public string foreign_landing_url;
            public string filetype;
            public string attribution;
        }
#pragma warning restore CS0649

        private static bool Parse(string json, string query, List<VillaMusicTrack> songs)
        {
            if (string.IsNullOrWhiteSpace(json)) return false;
            var response = JsonUtility.FromJson<OpenEnvelope>(json);
            if (response == null || response.results == null) return false;

            foreach (OpenItem item in response.results)
            {
                if (item == null || string.IsNullOrEmpty(item.id) ||
                    !RadioElquiFederatedProviders.IsAllowedOpenLicense(item.license, item.license_url))
                    continue;
                if (!RadioElquiFederatedProviders.IsHttpsUrl(item.url)) continue;
                string mediaType = RadioElquiFederatedProviders.GetSupportedAudioType(item.filetype, item.url);
                if (mediaType == null) continue;

                string title = string.IsNullOrWhiteSpace(item.title) ? "Sin título" : item.title;
                string artist = string.IsNullOrWhiteSpace(item.creator) ? "Artista sin identificar" : item.creator;
                // La API de Openverse ya aplica la busqueda sobre titulo, descripcion y etiquetas.
                // No se descarta el resultado solo porque la palabra no aparezca en el titulo.
                string credit = "https://openverse.org/audio/" + Uri.EscapeDataString(item.id);
                string attributionText = string.IsNullOrWhiteSpace(item.attribution)
                    ? title + " — " + artist : item.attribution;
                songs.Add(new VillaMusicTrack
                {
                    provider = "openverse",
                    id = item.id,
                    title = title,
                    artist = artist,
                    genre = Economy.MusicTasteTipPolicy.CanonicalGenres(item.tags == null ? null :
                        string.Join(",", Array.ConvertAll(item.tags, tag => tag?.name))),
                    sourceLabel = "Openverse",
                    creditUrl = credit,
                    streamUrl = item.url,
                    mediaType = mediaType,
                    licenseUrl = item.license_url,
                    licenseCode = (item.license ?? string.Empty).ToUpperInvariant(),
                    attribution = attributionText,
                    availability = MusicAvailability.Streamable
                });
            }
            return true;
        }
    }
}
