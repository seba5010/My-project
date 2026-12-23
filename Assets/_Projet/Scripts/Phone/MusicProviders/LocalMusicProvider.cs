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
                VillaMusicTrack track = FromFile(file.filePath);
                if (!string.IsNullOrWhiteSpace(request.query) &&
                    MusicTrackMatcher.Score(request.query, track.title, track.artist, track.genre) <= 0 &&
                    MusicTrackMatcher.Score(request.query, LocalMusicImportService.DisplayTitle(file.filePath), "", "") <= 0) continue;
                output.tracks.Add(track);
            }
            output.message = "Biblioteca local: " + output.tracks.Count + " coincidencias.";
            completed(output);
        }

        public static VillaMusicTrack FromFile(string path)
        {
            var track = new VillaMusicTrack
            {
                id = "local:" + path,
                provider = "local",
                sourceLabel = "Biblioteca local",
                localPath = path,
                availability = File.Exists(path) ? MusicAvailability.LocalFile : MusicAvailability.Unavailable
            };
            LocalTrackMetadata.Apply(track);
            return track;
        }
    }
}
