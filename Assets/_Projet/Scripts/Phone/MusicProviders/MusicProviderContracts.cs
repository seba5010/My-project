using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using VillaDelChef.Phone;

namespace VillaDelChef.Phone.MusicProviders
{
    public enum MusicAvailability
    {
        Unavailable = 0,
        Streamable = 1,
        LocalFile = 2
    }

    public struct MusicProviderCapabilities
    {
        public bool searchTracks;
        public bool searchArtists;
        public bool metadata;
        public bool inGameAudio;
    }

    public sealed class MusicSearchRequest
    {
        public string query;
        public Func<bool> isCancelled;

        public bool IsCancelled => isCancelled != null && isCancelled();
    }

    public sealed class MusicProviderResult
    {
        public readonly List<VillaMusicTrack> tracks = new List<VillaMusicTrack>();
        public string message;
        public bool succeeded;
    }

    public interface IMusicProvider
    {
        string Id { get; }
        string DisplayName { get; }
        bool IsEnabled { get; }
        string DisabledReason { get; }
        MusicProviderCapabilities Capabilities { get; }
        bool CanPlay(VillaMusicTrack track);
        string GetAttributionUrl(VillaMusicTrack track);
        IEnumerator Search(MusicSearchRequest request, Action<MusicProviderResult> completed);
    }

    public static class MusicRightsPolicy
    {
        public static bool CanPlay(VillaMusicTrack track)
        {
            if (track == null) return false;
            if (track.availability == MusicAvailability.LocalFile)
                return !string.IsNullOrWhiteSpace(track.localPath) && File.Exists(track.localPath);
            if (track.availability != MusicAvailability.Streamable) return false;

            if (string.Equals(track.provider, "audius", StringComparison.OrdinalIgnoreCase))
                return !string.IsNullOrWhiteSpace(track.id);
            if (string.Equals(track.provider, "ccmixter", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(track.provider, "openverse", StringComparison.OrdinalIgnoreCase))
                return RadioElquiFederatedProviders.HasValidStream(track);
            return false;
        }

        /// <summary>Comprueba derechos y ademas que la pista no este en cuarentena por un fallo reciente.</summary>
        public static bool CanPlayNow(VillaMusicTrack track)
        {
            return CanPlay(track) && !RadioElquiFederatedProviders.IsTrackHidden(track);
        }

        public static string AvailabilityLabel(VillaMusicTrack track)
        {
            if (track == null) return "NO DISPONIBLE";
            switch (track.availability)
            {
                case MusicAvailability.LocalFile: return "ARCHIVO LOCAL";
                case MusicAvailability.Streamable: return "DISPONIBLE";
                default: return "NO DISPONIBLE";
            }
        }

        public static void MigrateLegacy(VillaMusicTrack track)
        {
            if (track == null) return;
            if (string.IsNullOrWhiteSpace(track.sourceLabel))
            {
                if (track.provider == "audius") track.sourceLabel = "Audius";
                else if (track.provider == "local") track.sourceLabel = "Biblioteca local";
                else if (track.provider == "audiomack") track.sourceLabel = "Audiomack";
                else if (track.provider == "ccmixter") track.sourceLabel = "ccMixter";
                else if (track.provider == "openverse") track.sourceLabel = "Openverse";
                else track.sourceLabel = "Lista importada";
            }

            // Las bibliotecas V2 no serializaban disponibilidad. Se infiere sin borrar datos.
            if (track.availability == MusicAvailability.Unavailable)
            {
                if (track.provider == "local" && !string.IsNullOrWhiteSpace(track.localPath))
                    track.availability = MusicAvailability.LocalFile;
                else if (track.provider == "audius" && !string.IsNullOrWhiteSpace(track.id))
                    track.availability = MusicAvailability.Streamable;
                else if ((track.provider == "ccmixter" || track.provider == "openverse") &&
                         RadioElquiFederatedProviders.HasValidStream(track))
                    track.availability = MusicAvailability.Streamable;
            }
        }

        public static int AvailabilityRank(VillaMusicTrack track)
        {
            if (track == null) return 0;
            if (track.availability == MusicAvailability.LocalFile) return 3;
            if (track.availability == MusicAvailability.Streamable) return 2;
            return 1;
        }
    }
}
