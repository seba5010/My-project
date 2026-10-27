using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.Phone.MusicProviders
{
    public sealed class MusicSearchCoordinator
    {
        private readonly MonoBehaviour host;
        private readonly List<IMusicProvider> providers;

        public MusicSearchCoordinator(MonoBehaviour coroutineHost, IEnumerable<IMusicProvider> musicProviders)
        {
            host = coroutineHost;
            providers = new List<IMusicProvider>(musicProviders);
        }

        public IReadOnlyList<IMusicProvider> Providers => providers;

        public IEnumerator Search(string query, Func<bool> cancelled,
            Action<List<VillaMusicTrack>, string> completed)
        {
            var responses = new List<MusicProviderResult>();
            int pending = 0;
            foreach (IMusicProvider provider in providers)
            {
                if (!provider.IsEnabled || !provider.Capabilities.searchTracks) continue;
                pending++;
                host.StartCoroutine(RunProvider(provider,
                    new MusicSearchRequest { query = query, isCancelled = cancelled },
                    response => { responses.Add(response); pending--; }));
            }

            while (pending > 0)
            {
                if (cancelled != null && cancelled()) yield break;
                yield return null;
            }
            if (cancelled != null && cancelled()) yield break;

            var unique = new Dictionary<string, VillaMusicTrack>();
            var messages = new List<string>();
            foreach (MusicProviderResult response in responses)
            {
                if (!string.IsNullOrWhiteSpace(response.message)) messages.Add(response.message);
                foreach (VillaMusicTrack track in response.tracks)
                {
                    string key = MusicTrackMatcher.DedupeKey(track);
                    if (key.Length == 1) key = track.provider + ":" + track.id;
                    if (!unique.TryGetValue(key, out VillaMusicTrack existing) ||
                        MusicRightsPolicy.AvailabilityRank(track) > MusicRightsPolicy.AvailabilityRank(existing))
                        unique[key] = track;
                }
            }

            var merged = new List<VillaMusicTrack>(unique.Values);
            merged.Sort((left, right) =>
            {
                int score = MusicTrackMatcher.Score(query, right.title, right.artist, right.genre)
                    .CompareTo(MusicTrackMatcher.Score(query, left.title, left.artist, left.genre));
                if (score != 0) return score;
                return MusicRightsPolicy.AvailabilityRank(right).CompareTo(MusicRightsPolicy.AvailabilityRank(left));
            });
            if (merged.Count > 60) merged.RemoveRange(60, merged.Count - 60);
            completed(merged, string.Join(" ", messages));
        }

        private static IEnumerator RunProvider(IMusicProvider provider, MusicSearchRequest request,
            Action<MusicProviderResult> completed)
        {
            bool callbackCalled = false;
            MusicProviderResult response = null;
            IEnumerator routine = null;
            try { routine = provider.Search(request, result => { response = result; callbackCalled = true; }); }
            catch (Exception exception)
            {
                response = new MusicProviderResult { message = provider.DisplayName + ": " + exception.Message };
                callbackCalled = true;
            }

            if (routine != null)
            {
                while (true)
                {
                    object current;
                    bool moved;
                    try { moved = routine.MoveNext(); current = moved ? routine.Current : null; }
                    catch (Exception exception)
                    {
                        response = new MusicProviderResult { message = provider.DisplayName + ": " + exception.Message };
                        callbackCalled = true;
                        break;
                    }
                    if (!moved) break;
                    yield return current;
                }
            }
            if (!callbackCalled) response = new MusicProviderResult { message = provider.DisplayName + ": consulta cancelada." };
            completed(response);
        }
    }
}
