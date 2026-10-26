using System;
using System.Collections;

namespace VillaDelChef.Phone.MusicProviders
{
    /// <summary>
    /// Punto de extension deliberadamente desactivado. Audiomack documenta OAuth 1.0a y
    /// requiere credenciales de consumidor; Radio Elqui no incrusta secretos ni presume
    /// derechos comerciales de reproduccion que el proyecto no haya obtenido por escrito.
    /// </summary>
    public sealed class AudiomackProvider : IMusicProvider
    {
        public string Id => "audiomack";
        public string DisplayName => "Audiomack";
        public bool IsEnabled => false;
        public string DisabledReason => "requiere credenciales y autorizacion comercial verificable";
        public MusicProviderCapabilities Capabilities => new MusicProviderCapabilities
        {
            searchTracks = true,
            searchArtists = true,
            metadata = true,
            inGameAudio = false
        };

        public bool CanPlay(VillaMusicTrack track) => false;
        public string GetAttributionUrl(VillaMusicTrack track) => track != null ? track.creditUrl : string.Empty;

        public IEnumerator Search(MusicSearchRequest request, Action<MusicProviderResult> completed)
        {
            completed(new MusicProviderResult { message = "Audiomack desactivado: " + DisabledReason });
            yield break;
        }
    }
}
