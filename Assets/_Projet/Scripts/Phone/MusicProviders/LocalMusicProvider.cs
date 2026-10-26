using System;
using System.Collections;
using System.IO;

namespace VillaDelChef.Phone.MusicProviders
{
    public sealed class LocalMusicProvider : IMusicProvider
    {
        private readonly CustomRadioManager radio;

        public LocalMusicProvider(CustomRadioManager radioManager) { radio = radioManager; }
        public string Id => "local";
        public string DisplayName => "Biblioteca local";
        public bool IsEnabled => radio != null;
        public string DisabledReason => IsEnabled ? string.Empty : "reproductor local no disponible";
        public MusicProviderCapabilities Capabilities => new MusicProviderCapabilities
        {
            searchTracks = true,
            searchArtists = false,
            metadata = true,
            inGameAudio = true
        };

        public bool CanPlay(VillaMusicTrack track) => MusicRightsPolicy.CanPlay(track) && track.provider == Id;
        public string GetAttributionUrl(VillaMusicTrack track) => string.Empty;

        public IEnumerator Search(MusicSearchRequest request, Action<MusicProviderResult> completed)
        {
            var output = new MusicProviderResult { succeeded = IsEnabled };
            if (!IsEnabled)
            {
                output.message = "Biblioteca local no disponible.";
                completed(output);
                yield break;
            }

            radio.ScanTracks();
            foreach (CustomRadioManager.LocalTrack file in radio.GetTracks())
            {
                if (request.IsCancelled) yield break;
                string title = LocalMusicImportService.DisplayTitle(file.filePath);
                if (!string.IsNullOrWhiteSpace(request.query) &&
                    MusicTrackMatcher.Score(request.query, title, "Archivo personal", "") <= 0) continue;
                output.tracks.Add(new VillaMusicTrack
                {
                    id = "local:" + file.filePath,
                    provider = Id,
                    sourceLabel = DisplayName,
                    localPath = file.filePath,
                    title = title,
                    artist = "Archivo personal",
                    genre = "Desconocido",
                    availability = File.Exists(file.filePath) ? MusicAvailability.LocalFile : MusicAvailability.Unavailable
                });
            }
            output.message = "Biblioteca local: " + output.tracks.Count + " coincidencias.";
            completed(output);
        }
    }
}
