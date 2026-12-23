using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Networking;
using VillaDelChef.Phone;

namespace VillaDelChef.Phone.MusicProviders
{
    /// <summary>
    /// ccMixter: solo pistas con licencia Creative Commons BY y archivo de audio HTTPS
    /// alojado por ccMixter. La licencia del metadato no se interpreta como permiso
    /// para usar una grabacion ajena fuera de los terminos de esa licencia.
    /// </summary>
    public sealed class CcMixterProvider : IMusicProvider
    {
        public string Id => "ccmixter";
        public string DisplayName => "ccMixter";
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
                ? track.creditUrl : "https://ccmixter.org";
        }

        public IEnumerator Search(MusicSearchRequest request, Action<MusicProviderResult> completed)
        {
            var output = new MusicProviderResult();
            if (!RadioElquiFederatedProviders.CanQueryApi(Id))
            {
                output.message = "ccMixter: " + RadioElquiFederatedProviders.ApiStatusLabel(Id);
                completed(output);
                yield break;
            }

            string url = "https://ccmixter.org/api/query?f=json&dataview=info&lic=by&search=" +
                         UnityWebRequest.EscapeURL(request.query) + "&limit=35";
            using (var web = UnityWebRequest.Get(url))
            {
                web.timeout = 20;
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
                        ? "ccMixter: límite temporal de consultas."
                        : (web.responseCode == 0
                            ? "ccMixter: sin conexión o tiempo de espera agotado."
                            : "ccMixter: no disponible (HTTP " + web.responseCode + ").");
                    Debug.LogWarning("[RadioElquiV5] ccMixter HTTP " + web.responseCode + ": " + web.error);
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
                    Debug.LogWarning("[RadioElquiV5] ccMixter JSON: " + exception.Message);
                }

                if (!parsed)
                {
                    RadioElquiFederatedProviders.HideFailedApi(Id, 0);
                    output.message = "ccMixter: respuesta no válida.";
                    completed(output);
                    yield break;
                }

                RadioElquiFederatedProviders.MarkApiSuccess(Id);
                output.succeeded = true;
                output.message = "ccMixter: " + output.tracks.Count + " pistas CC BY.";
                completed(output);
            }
        }

#pragma warning disable CS0649
        [Serializable]
        private sealed class CcEnvelope
        {
            public CcItem[] items;
            public CcItem[] data;
            public CcItem[] records;
        }

        [Serializable]
        private sealed class CcItem
        {
            public int upload_id;
            public string upload_name;
            public string upload_tags;
            public string user_real_name;
            public string user_name;
            public string license_url;
            public string file_page_url;
            public CcFile[] files;
        }

        [Serializable]
        private sealed class CcFile
        {
            public string download_url;
            public string file_name;
            public CcFormat file_format_info;
        }

        [Serializable]
        private sealed class CcFormat
        {
            public string mime_type;
        }
#pragma warning restore CS0649

        private static bool Parse(string json, string query, List<VillaMusicTrack> songs)
        {
            string trimmed = (json ?? string.Empty).Trim();
            if (trimmed.Length == 0) return false;
            // ccHost entrega un array raiz; JsonUtility necesita un objeto contenedor.
            if (trimmed.StartsWith("[", StringComparison.Ordinal))
                trimmed = "{\"items\":" + trimmed + "}";

            var response = JsonUtility.FromJson<CcEnvelope>(trimmed);
            if (response == null) return false;
            CcItem[] items = response.items ?? response.data ?? response.records;
            if (items == null) return false;

            foreach (CcItem item in items)
            {
                if (item == null || item.upload_id <= 0 || !RadioElquiFederatedProviders.IsCcByLicense(item.license_url) ||
                    item.files == null) continue;

                string title = string.IsNullOrWhiteSpace(item.upload_name) ? "Sin título" : item.upload_name;
                string artist = string.IsNullOrWhiteSpace(item.user_real_name)
                    ? (string.IsNullOrWhiteSpace(item.user_name) ? "Artista sin identificar" : item.user_name)
                    : item.user_real_name;
                string normalizedLicense = RadioElquiFederatedProviders.NormalizeCreativeCommonsHttpsUrl(item.license_url);
                if (string.IsNullOrEmpty(normalizedLicense)) continue;
                // El API de ccMixter ya filtra por la busqueda (incluye etiquetas y descripcion);
                // no se descartan sus resultados por no repetir la palabra en el titulo.
                foreach (CcFile file in item.files)
                {
                    if (file == null) continue;
                    string stream = RadioElquiFederatedProviders.NormalizeCcMixterHttpsUrl(file.download_url);
                    if (string.IsNullOrEmpty(stream)) continue;
                    string mime = file.file_format_info != null ? file.file_format_info.mime_type : null;
                    string mediaType = RadioElquiFederatedProviders.GetSupportedAudioType(mime, stream);
                    if (mediaType == null) continue;

                    string credit = RadioElquiFederatedProviders.NormalizeCcMixterHttpsUrl(item.file_page_url)
                                    ?? "https://ccmixter.org";
                    songs.Add(new VillaMusicTrack
                    {
                        provider = "ccmixter",
                        id = item.upload_id.ToString(CultureInfo.InvariantCulture),
                        title = title,
                        artist = artist,
                        genre = Economy.MusicTasteTipPolicy.CanonicalGenres(item.upload_tags),
                        sourceLabel = "ccMixter",
                        creditUrl = credit,
                        streamUrl = stream,
                        mediaType = mediaType,
                        licenseUrl = normalizedLicense,
                        licenseCode = "CC BY",
                        attribution = title + " — " + artist,
                        availability = MusicAvailability.Streamable
                    });
                    break; // una sola pista por upload; evita duplicar versiones mp3/ogg
                }
            }
            return true;
        }
    }
}
