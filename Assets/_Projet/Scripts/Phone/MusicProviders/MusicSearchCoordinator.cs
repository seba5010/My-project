using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Phone;

namespace VillaDelChef.Phone.MusicProviders
{
    /// <summary>
    /// Unico coordinador de busqueda de Radio Elqui. Consulta los proveedores en paralelo,
    /// entrega resultados progresivos, cancela los anteriores y aplica la union/deduplicacion V5.
    /// </summary>
    public sealed class MusicSearchCoordinator
    {
        private readonly MonoBehaviour host;
        private readonly List<IMusicProvider> providers;
        private readonly List<Coroutine> running = new List<Coroutine>();

        public MusicSearchCoordinator(MonoBehaviour coroutineHost, IEnumerable<IMusicProvider> musicProviders)
        {
            host = coroutineHost;
            providers = new List<IMusicProvider>(musicProviders);
        }

        public IReadOnlyList<IMusicProvider> Providers => providers;

        /// <summary>Detiene las consultas hijas; el Hub tambien detiene la corrutina de Search.</summary>
        public void Cancel()
        {
            for (int i = 0; i < running.Count; i++)
                if (running[i] != null) host.StopCoroutine(running[i]);
            running.Clear();
        }

        public IEnumerator Search(string query, Func<bool> cancelled,
            Action<List<VillaMusicTrack>, string> completed)
        {
            return Search(query, cancelled, null, completed);
        }

        /// <summary>
        /// Version progresiva: <paramref name="progress"/> se invoca al terminar cada proveedor.
        /// No reconstruye la UI por si misma; el Hub decide cuando notificar.
        /// </summary>
        public IEnumerator Search(string query, Func<bool> cancelled,
            Action<List<VillaMusicTrack>, string> progress,
            Action<List<VillaMusicTrack>, string> completed)
        {
            Cancel();
            var responses = new List<MusicProviderResult>();
            var handles = new List<Coroutine>();
            int pending = 0;

            try
            {
                foreach (IMusicProvider provider in providers)
                {
                    if (provider == null || !provider.IsEnabled || !provider.Capabilities.searchTracks)
                        continue;

                    if (!RadioElquiFederatedProviders.CanQueryApi(provider.Id))
                    {
                        responses.Add(new MusicProviderResult
                        {
                            message = provider.DisplayName + ": " +
                                RadioElquiFederatedProviders.ApiStatusLabel(provider.Id)
                        });
                        continue;
                    }

                    pending++;
                    IMusicProvider current = provider;
                    IEnumerator operation = RunProvider(current,
                        new MusicSearchRequest { query = query, isCancelled = cancelled },
                        response =>
                        {
                            responses.Add(response ?? new MusicProviderResult());
                            pending--;
                            if (!IsCancelled(cancelled)) Report(progress, responses, query);
                        });
                    // En EditMode el host no ejecuta corrutinas hijas. Avanzarlas con Search.
                    if (!Application.isPlaying)
                    {
                        using (operation as IDisposable)
                        {
                            while (operation.MoveNext())
                            {
                                if (IsCancelled(cancelled)) yield break;
                                yield return operation.Current;
                            }
                        }
                        continue;
                    }
                    try
                    {
                        Coroutine handle = host.StartCoroutine(operation);
                        handles.Add(handle);
                        running.Add(handle);
                    }
                    catch (Exception exception)
                    {
                        responses.Add(new MusicProviderResult
                        {
                            message = current.DisplayName + ": " + exception.Message
                        });
                        pending--;
                    }
                }

                Report(progress, responses, query);
                while (pending > 0)
                {
                    if (IsCancelled(cancelled)) yield break;
                    yield return null;
                }
                if (IsCancelled(cancelled)) yield break;

                List<VillaMusicTrack> merged = BuildMerged(responses, query);
                if (completed != null) completed(merged, BuildSummary(responses));
            }
            finally
            {
                for (int i = 0; i < handles.Count; i++)
                {
                    Coroutine handle = handles[i];
                    if (handle == null) continue;
                    host.StopCoroutine(handle);
                    running.Remove(handle);
                }
            }
        }

        private static void Report(Action<List<VillaMusicTrack>, string> progress,
            List<MusicProviderResult> responses, string query)
        {
            if (progress == null) return;
            progress(BuildMerged(responses, query), BuildSummary(responses));
        }

        private static List<VillaMusicTrack> BuildMerged(List<MusicProviderResult> responses, string query)
        {
            var all = new List<VillaMusicTrack>();
            foreach (MusicProviderResult response in responses)
            {
                if (response == null || response.tracks == null) continue;
                all.AddRange(response.tracks);
            }
            return RadioElquiFederatedProviders.MergeForResults(all, query);
        }

        private static string BuildSummary(List<MusicProviderResult> responses)
        {
            var messages = new List<string>();
            foreach (MusicProviderResult response in responses)
            {
                if (response == null || string.IsNullOrWhiteSpace(response.message)) continue;
                if (!messages.Contains(response.message)) messages.Add(response.message);
            }
            return messages.Count == 0 ? "Sin fuentes consultadas." : string.Join(" ", messages);
        }

        private static bool IsCancelled(Func<bool> cancelled)
        {
            return cancelled != null && cancelled();
        }

        private static IEnumerator RunProvider(IMusicProvider provider, MusicSearchRequest request,
            Action<MusicProviderResult> completed)
        {
            bool callbackCalled = false;
            MusicProviderResult response = null;
            Action<MusicProviderResult> once = result =>
            {
                if (callbackCalled) return;
                response = result;
                callbackCalled = true;
            };

            IEnumerator routine = null;
            try
            {
                routine = provider.Search(request, once);
            }
            catch (Exception exception)
            {
                once(new MusicProviderResult { message = provider.DisplayName + ": " + exception.Message });
            }

            try
            {
                if (routine != null)
                {
                    float deadline = Time.realtimeSinceStartup + 30f;
                    while (true)
                    {
                        if (Time.realtimeSinceStartup > deadline)
                        {
                            RadioElquiFederatedProviders.HideFailedApi(provider.Id, 0);
                            once(new MusicProviderResult
                            {
                                message = provider.DisplayName + ": tiempo de espera agotado."
                            });
                            break;
                        }
                        object current;
                        bool moved;
                        try
                        {
                            moved = routine.MoveNext();
                            current = moved ? routine.Current : null;
                        }
                        catch (Exception exception)
                        {
                            once(new MusicProviderResult { message = provider.DisplayName + ": " + exception.Message });
                            break;
                        }
                        if (!moved) break;
                        yield return current;
                    }
                }
            }
            finally
            {
                var disposable = routine as IDisposable;
                if (disposable != null) disposable.Dispose();
            }

            if (!callbackCalled)
                once(new MusicProviderResult { message = provider.DisplayName + ": consulta cancelada." });
            completed(response ?? new MusicProviderResult());
        }
    }
}
