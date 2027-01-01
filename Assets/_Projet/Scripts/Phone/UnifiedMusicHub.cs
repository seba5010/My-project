using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
using VillaDelChef.Phone.MusicProviders;

namespace VillaDelChef.Phone
{
    [Serializable]
    public class VillaMusicTrack
    {
        public string id;
        public string title;
        public string artist;
        public string genre;
        public string provider; // "audius", "ccmixter", "openverse" o "local"
        public string sourceLabel;
        public string localPath;
        public string creditUrl;
        public string streamUrl; // URL autorizada, HTTPS y validada, nunca usar en canciones importadas
        public string mediaType; // audio/mpeg, audio/ogg o audio/wav
        public string licenseUrl;
        public string licenseCode;
        public string attribution;
        public MusicAvailability availability;
    }

    [Serializable]
    public class VillaMusicPlaylist
    {
        public string name;
        public List<VillaMusicTrack> tracks = new List<VillaMusicTrack>();
    }

    [Serializable]
    internal class VillaMusicLibraryData
    {
        public int version = 5;
        public int repeatMode; // 0: off, 1: toda la cola, 2: una cancion
        public int currentIndex = -1;
        public int selectedPlaylist;
        public List<VillaMusicTrack> queue = new List<VillaMusicTrack>();
        public List<VillaMusicTrack> history = new List<VillaMusicTrack>();
        public List<VillaMusicPlaylist> playlists = new List<VillaMusicPlaylist>();
    }

    /// <summary>
    /// Radio Elqui: cola, historial, playlists y busqueda Audius.
    /// No recopila datos musicales del usuario; solamente reproduce pistas seleccionadas.
    /// Persistencia local por dispositivo (independiente del save de restaurante).
    /// Futuro: ver IDEA_MUSICA_REACCIONES_CLIENTES.md (Spotify/YouTube Music siguen desactivados
    /// tras VDC_ENABLE_STREAMING_BRIDGES; Radio Elqui es la unica interfaz visible por R29).
    /// </summary>
    public sealed class UnifiedMusicHub : MonoBehaviour
    {
        public static UnifiedMusicHub Instance { get; private set; }
        public event Action OnUpdated;
        public event Action<string> OnGenreChanged;

        [SerializeField] private CustomRadioManager radio;
        [SerializeField] private string audiusApiKey = ""; // API key publica opcional; NUNCA bearer token
        private VillaMusicLibraryData library = new VillaMusicLibraryData();
        private readonly List<VillaMusicTrack> results = new List<VillaMusicTrack>();
        private Coroutine searchRoutine;
        private Coroutine importMatchRoutine;
        private bool resolvingImports;
        private int importedMatched;
        private int importedChecked;
        private int searchToken;
        private bool started;
        private bool searching;
        private bool failureAdvanceRunning;
        private VillaMusicTrack pendingPlaybackTrack;
        private float nextRadioElquiV5Check;
        private string info = "Busca en Audius, ccMixter y Openverse, o explora tu biblioteca local.";
        private string query = "";
        private MusicSearchCoordinator searchCoordinator;
        private LocalMusicProvider localProvider;
        private LocalMusicImportService localImport;

        public IReadOnlyList<VillaMusicTrack> Queue => library.queue;
        public IReadOnlyList<VillaMusicTrack> History => library.history;
        public IReadOnlyList<VillaMusicPlaylist> Playlists => library.playlists;
        public IReadOnlyList<VillaMusicTrack> Results => results;
        public int CurrentIndex => library.currentIndex;
        public int SelectedPlaylistIndex => library.selectedPlaylist;
        public int RepeatMode => library.repeatMode;
        public bool IsSearching => searching;
        public int PlaybackSequence { get; private set; }
        public bool IsAudible => radio != null && radio.IsAudible;
        public bool IsPlaying => radio != null && radio.IsPlaying;
        public bool IsLoading => radio != null && radio.IsLoading;

        public float PlaybackPosition => radio != null ? radio.PlaybackPosition : 0f;
        public float PlaybackDuration => radio != null ? radio.PlaybackDuration : 0f;
        public bool CanSeek => radio != null && radio.CanSeek;

        public bool SeekNormalized(float fraction)
        {
            if (!CanSeek || float.IsNaN(fraction) || float.IsInfinity(fraction)) return false;
            return radio.SeekToSeconds(Mathf.Clamp01(fraction) * PlaybackDuration);
        }

        public bool SkipSeconds(float offset)
        {
            if (!CanSeek) return false;
            return radio.SeekToSeconds(PlaybackPosition + offset);
        }

        public string Info => info;
        public string Query => query;
        public bool ResolvingImports => resolvingImports;
        public int ImportedMatched => importedMatched;
        public int ImportedChecked => importedChecked;
        public VillaMusicTrack Current => library.currentIndex >= 0 && library.currentIndex < library.queue.Count
            ? library.queue[library.currentIndex] : null;

        private string SavePath => Path.Combine(Application.persistentDataPath, "RadioElqui", "musica_usuario.json");
        private const string ShareListeningPrefKey = "VDC_RadioShareListening";
        private const string MusicTelemetryPath = "/api/v1/telemetry/music";
        private float nextMusicReportAt;
        private string lastMusicReportKey;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            radio = radio != null ? radio : (CustomRadioManager.Instance != null ? CustomRadioManager.Instance : GetComponent<CustomRadioManager>());
            if (radio == null) radio = gameObject.AddComponent<CustomRadioManager>();
            localProvider = new LocalMusicProvider(radio);
            searchCoordinator = new MusicSearchCoordinator(this, new IMusicProvider[]
            {
                new AudiusProvider(() => audiusApiKey),
                new CcMixterProvider(),
                new OpenverseProvider(),
                localProvider,
                new AudiomackProvider()
            });
            localImport = GetComponent<LocalMusicImportService>();
            if (localImport == null) localImport = gameObject.AddComponent<LocalMusicImportService>();
            localImport.OnImportCompleted += OnLocalImportCompleted;
            localImport.OnImportError += OnLocalImportError;
            ReadLibrary();
            if (DeviceNowPlayingService.Supported(Application.platform) && DeviceNowPlayingService.Instance == null)
                gameObject.AddComponent<DeviceNowPlayingService>();
        }

        private void OnEnable()
        {
            if (radio == null) radio = CustomRadioManager.Instance != null ? CustomRadioManager.Instance : GetComponent<CustomRadioManager>();
            if (radio != null)
            {
                radio.OnUnifiedTrackEnded -= OnTrackEnded;
                radio.OnUnifiedTrackEnded += OnTrackEnded;
                radio.OnPlayStateChanged -= OnPlayStateChanged;
                radio.OnPlayStateChanged += OnPlayStateChanged;
                radio.OnTrackChanged -= OnTrackStarted;
                radio.OnTrackChanged += OnTrackStarted;
                radio.OnPlaybackError -= OnPlaybackError;
                radio.OnPlaybackError += OnPlaybackError;
                radio.OnStatusMessage -= OnRadioStatusMessage;
                radio.OnStatusMessage += OnRadioStatusMessage;
            }
            var device = DeviceNowPlayingService.Instance;
            if (device != null)
            {
                device.Changed -= OnDeviceMusicChanged;
                device.Changed += OnDeviceMusicChanged;
            }
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRadioElquiV5Check) return;
            nextRadioElquiV5Check = Time.unscaledTime + 6f;
            if (searching || string.IsNullOrEmpty(query) || query.Length < 2) return;

            // Solo reintentar mientras la app de musica esta visible; evita trafico de fondo.
            var phone = (VillaDelChef.UI.PhoneUIController.Instance is var phoneUIControllerRef && phoneUIControllerRef != null ? phoneUIControllerRef : GetComponent<VillaDelChef.UI.PhoneUIController>());
            if (phone != null && !phone.RadioElquiV5IsVisible) return;
            if (RadioElquiFederatedProviders.HasExpiredFailures()) SearchOnline(query);
        }

        private void OnDisable()
        {
            searchToken++;
            if (searchRoutine != null) StopCoroutine(searchRoutine);
            searchRoutine = null;
            if (searchCoordinator != null) searchCoordinator.Cancel();
            searching = false;
            pendingPlaybackTrack = null;
            if (importMatchRoutine != null) StopCoroutine(importMatchRoutine);
            resolvingImports = false;
            var device = DeviceNowPlayingService.Instance;
            if (device != null) device.Changed -= OnDeviceMusicChanged;
            if (radio != null)
            {
                radio.OnUnifiedTrackEnded -= OnTrackEnded;
                radio.OnPlayStateChanged -= OnPlayStateChanged;
                radio.OnTrackChanged -= OnTrackStarted;
                radio.OnPlaybackError -= OnPlaybackError;
                radio.OnStatusMessage -= OnRadioStatusMessage;
            }
            Persist();
        }

        private void OnDestroy()
        {
            if (searchCoordinator != null) searchCoordinator.Cancel();
            if (localImport != null)
            {
                localImport.OnImportCompleted -= OnLocalImportCompleted;
                localImport.OnImportError -= OnLocalImportError;
            }
            if (Instance == this) Instance = null;
        }

        private void OnPlayStateChanged(bool playing)
        {
            if (playing) info = "Reproduciendo música";
            Notify();
        }

        private void OnTrackStarted(string title)
        {
            pendingPlaybackTrack = null;
            var track = Current;
            if (track == null) return;
            // Una reproduccion correcta confirma que la pista volvio a estar accesible.
            RadioElquiFederatedProviders.MarkTrackAvailable(track);
            if (library.history.Count >= 100) library.history.RemoveAt(0);
            library.history.Add(Clone(track));
            PlaybackSequence++;
            ReportListening(track);
            NotifyGenreChanged(track.genre);
            Persist();
            Notify();
        }

        private void OnDeviceMusicChanged()
        {
            var device = DeviceNowPlayingService.Instance;
            if (device == null) return;
            var track = device.Current;
            if (track != null) ReportListening(track);
        }

        private void OnRadioStatusMessage(string message)
        {
            if (string.IsNullOrEmpty(message)) return;
            info = message;
            Notify();
        }

        private void OnPlaybackError(string message)
        {
            VillaMusicTrack failed = pendingPlaybackTrack ?? Current;
            pendingPlaybackTrack = null;
            started = false;
            NotifyGenreChanged(null);

            if (failed != null)
            {
                RadioElquiFederatedProviders.HideFailedTrack(failed);
                results.RemoveAll(song => song != null && song.provider == failed.provider && song.id == failed.id);
                int cooldown = Mathf.RoundToInt(Mathf.Max(0f, RadioElquiFederatedProviders.FailedTrackCooldownSeconds));
                info = "Pista oculta temporalmente (" + cooldown + " s): " + failed.title + ". " + message;
                if (!failureAdvanceRunning) StartCoroutine(RadioElquiAdvanceAfterFailure(failed));
            }
            else
            {
                info = message;
            }
            Notify();
        }

        private IEnumerator RadioElquiAdvanceAfterFailure(VillaMusicTrack failed)
        {
            failureAdvanceRunning = true;
            yield return null; // deja que termine la corrutina que notifico el fallo
            failureAdvanceRunning = false;
            if (failed == null || Current == null ||
                Current.provider != failed.provider || Current.id != failed.id) yield break;

            int next = FindPlayableIndex(library.currentIndex + 1, 1, library.repeatMode == 1);
            if (next >= 0 && next != library.currentIndex)
            {
                PlayIndex(next);
            }
            else
            {
                FinishQueue();
                info = "No hay más canciones disponibles. Las pistas fallidas se reintentarán.";
                Notify();
            }
        }

        private void Notify()
        {
            SafeInvoke(OnUpdated, nameof(OnUpdated));
        }

        private void NotifyGenreChanged(string genre)
        {
            SafeInvoke(OnGenreChanged, genre, nameof(OnGenreChanged));
        }

        private static void SafeInvoke(Action evt, string name)
        {
            if (evt == null) return;
            foreach (Delegate d in evt.GetInvocationList())
            {
                try
                {
                    if (d.Target is UnityEngine.Object unityObj && unityObj == null) continue;
                    ((Action)d)();
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[UnifiedMusicHub] Excepcion aislada en suscriptor de {name}: {ex.Message}");
                }
            }
        }

        private static void SafeInvoke<T>(Action<T> evt, T arg, string name)
        {
            if (evt == null) return;
            foreach (Delegate d in evt.GetInvocationList())
            {
                try
                {
                    if (d.Target is UnityEngine.Object unityObj && unityObj == null) continue;
                    ((Action<T>)d)(arg);
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[UnifiedMusicHub] Excepcion aislada en suscriptor de {name}: {ex.Message}");
                }
            }
        }

        public static bool ShareListeningEnabled => PlayerPrefs.GetInt(ShareListeningPrefKey, 0) == 1;

        public static void SetShareListeningEnabled(bool enabled)
        {
            PlayerPrefs.SetInt(ShareListeningPrefKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        private void ReportListening(VillaMusicTrack track)
        {
            if (!ShareListeningEnabled || track == null) return;
            if (!VillaDelChef.Network.Transport.BackendConfig.HayServidor) return;

            string title = (track.title ?? string.Empty).Trim();
            string artist = (track.artist ?? string.Empty).Trim();
            string genre = Economy.MusicTasteTipPolicy.CanonicalGenres(track.genre);
            if (string.IsNullOrEmpty(title) || title.Length > 200) title = title.Length > 200 ? title.Substring(0, 200) : title;
            if (string.IsNullOrEmpty(title)) return;
            if (artist.Length > 200) artist = artist.Substring(0, 200);
            if (genre.Length > 80) genre = genre.Substring(0, 80);

            string key = title + "\n" + artist + "\n" + genre;
            if (key == lastMusicReportKey && Time.unscaledTime < nextMusicReportAt) return;
            lastMusicReportKey = key;
            nextMusicReportAt = Time.unscaledTime + 30f;

            StartCoroutine(SendMusicReport(title, artist, genre));
        }

        private IEnumerator SendMusicReport(string title, string artist, string genre)
        {
            string url = VillaDelChef.Network.Transport.BackendConfig.UrlBase + MusicTelemetryPath;
            string json = "{\"title\":" + JsonString(title) + ",\"artist\":" + JsonString(artist) + ",\"genre\":" + JsonString(genre) + "}";
            byte[] body = System.Text.Encoding.UTF8.GetBytes(json);
            using (UnityWebRequest request = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                request.uploadHandler = new UploadHandlerRaw(body);
                request.downloadHandler = new DownloadHandlerBuffer();
                request.SetRequestHeader("Content-Type", "application/json");
                request.timeout = 8;
                yield return request.SendWebRequest();
                // Silencioso: si no hay internet o falla, el juego sigue normal.
            }
        }

        private static string JsonString(string value)
        {
            if (value == null) return "\"\"";
            return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"")
                .Replace("\n", " ").Replace("\r", " ").Replace("\t", " ") + "\"";
        }

        private bool libraryReadFailed;

        private void ReadLibrary()
        {
            try
            {
                if (File.Exists(SavePath))
                    library = JsonUtility.FromJson<VillaMusicLibraryData>(File.ReadAllText(SavePath));
            }
            catch (ArgumentException e)
            {
                // Archivo dañado: se guarda una copia y la biblioteca vuelve a poder guardarse.
                Debug.LogWarning("[RadioElqui] Biblioteca dañada, se empieza una nueva: " + e.Message);
                try { File.Copy(SavePath, SavePath + ".danado", true); File.Delete(SavePath); }
                catch (Exception) { libraryReadFailed = true; }
            }
            catch (Exception e)
            {
                libraryReadFailed = true;
                Debug.LogWarning("[RadioElqui] No se pudo leer biblioteca: " + e.Message);
            }
            if (library == null) library = new VillaMusicLibraryData();
            if (library.queue == null) library.queue = new List<VillaMusicTrack>();
            if (library.history == null) library.history = new List<VillaMusicTrack>();
            if (library.playlists == null) library.playlists = new List<VillaMusicPlaylist>();
            library.playlists.RemoveAll(playlist => playlist == null);
            if (library.playlists.Count == 0) library.playlists.Add(new VillaMusicPlaylist { name = "Mis favoritas" });
            MigrateTracks(library.queue);
            MigrateTracks(library.history);
            foreach (VillaMusicPlaylist playlist in library.playlists)
            {
                if (playlist.tracks == null) playlist.tracks = new List<VillaMusicTrack>();
                MigrateTracks(playlist.tracks);
            }
            library.version = 5;
            library.selectedPlaylist = Mathf.Clamp(library.selectedPlaylist, 0, library.playlists.Count - 1);
            library.currentIndex = -1; // Nunca auto-reproducir al abrir el juego
        }

        private static void MigrateTracks(List<VillaMusicTrack> tracks)
        {
            if (tracks == null) return;
            foreach (VillaMusicTrack track in tracks) MusicRightsPolicy.MigrateLegacy(track);
        }

        private void Persist()
        {
            if (libraryReadFailed) return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
                JObject root = JObject.Parse(JsonUtility.ToJson(library, true));
                if (File.Exists(SavePath))
                {
                    JObject existing = JObject.Parse(File.ReadAllText(SavePath));
                    if (existing["deviceMusic"] != null)
                        root["deviceMusic"] = existing["deviceMusic"];
                }
                string temp = SavePath + ".tmp";
                File.WriteAllText(temp, root.ToString(Formatting.Indented));
                if (!File.Exists(SavePath)) File.Move(temp, SavePath);
                else
                {
                    string backup = SavePath + ".previous";
                    try
                    {
                        File.Replace(temp, SavePath, backup, true);
                        if (File.Exists(backup)) File.Delete(backup);
                    }
                    catch (PlatformNotSupportedException)
                    {
                        File.Copy(temp, SavePath, true);
                        File.Delete(temp);
                    }
                }
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RadioElqui] No se pudo guardar biblioteca: " + e.Message);
            }
        }

        public void SearchOnline(string text)
        {
            query = (text ?? "").Trim();
            searchToken++;
            if (searchRoutine != null) StopCoroutine(searchRoutine);
            searchRoutine = null;
            if (searchCoordinator != null) searchCoordinator.Cancel();
            results.Clear();
            if (query.Length < 2)
            {
                searching = false;
                info = "Escribe al menos dos caracteres.";
                Notify();
                return;
            }
            searchRoutine = StartCoroutine(SearchProviders(query, searchToken));
        }

        private IEnumerator SearchProviders(string term, int token)
        {
            searching = true;
            info = "Buscando en Audius + ccMixter + Openverse y biblioteca local...";
            Notify();

            if (searchCoordinator == null)
            {
                searching = false;
                searchRoutine = null;
                info = "El coordinador de búsqueda no está disponible.";
                Notify();
                yield break;
            }

            bool finished = false;
            yield return searchCoordinator.Search(term, () => token != searchToken,
                (tracks, summary) =>
                {
                    if (token != searchToken) return;
                    results.Clear();
                    if (tracks != null) results.AddRange(tracks);
                    info = "Buscando... " + results.Count + " resultados. " + summary;
                    Notify();
                },
                (tracks, summary) =>
                {
                    if (token != searchToken) return;
                    results.Clear();
                    if (tracks != null) results.AddRange(tracks);
                    info = results.Count > 0
                        ? results.Count + " coincidencias para «" + term + "». " + summary
                        : "No hay coincidencias claras para «" + term + "». " + summary;
                    searching = false;
                    searchRoutine = null;
                    finished = true;
                    Notify();
                });

            if (!finished && token == searchToken)
            {
                searching = false;
                searchRoutine = null;
                Notify();
            }
        }

        // RadioElquiMobilePatch_v1: coincidencia por titulo/artista/genero, con tolerancia a errores leves.
        public static int RadioElquiRelevance(string term, string trackTitle, string artistName, string trackGenre)
        {
            return MusicTrackMatcher.Score(term, trackTitle, artistName, trackGenre);
        }

        public void ShowLocalLibrary()
        {
            if (searchRoutine != null) StopCoroutine(searchRoutine);
            searchRoutine = null;
            searchToken++;
            if (searchCoordinator != null) searchCoordinator.Cancel();
            searching = false;
            results.Clear();
            if (radio == null)
            {
                query = "";
                info = "Biblioteca local no disponible.";
                Notify();
                return;
            }
            radio.ScanTracks();
            foreach (var file in radio.GetTracks())
            {
                results.Add(LocalMusicProvider.FromFile(file.filePath));
            }
            query = "";
            info = results.Count + " archivos locales";
            Notify();
        }

        public void SelectLocalAudio()
        {
            if (localImport == null) { info = "Selector local no disponible."; Notify(); return; }
            info = "Abriendo selector de archivos personales...";
            Notify();
            localImport.PickAudioFile();
        }

        private void OnLocalImportCompleted(string path)
        {
            info = "Archivo local importado: " + LocalMusicImportService.DisplayTitle(path);
            ShowLocalLibrary();
        }

        private void OnLocalImportError(string message)
        {
            info = "No se importó el archivo: " + message;
            Notify();
        }

        public void AddToQueue(VillaMusicTrack track)
        {
            if (track == null || library.queue.Count >= 200) return;
            if (!MusicRightsPolicy.CanPlayNow(track))
            {
                info = RadioElquiFederatedProviders.IsTrackHidden(track)
                    ? "Pista oculta temporalmente; se conserva en tus listas."
                    : "La pista no tiene audio autorizado.";
                Notify();
                return;
            }
            library.queue.Add(Clone(track));
            info = "Añadida a la cola: " + track.title;
            if (Current == null && !started) PlayIndex(0);
            else { Persist(); Notify(); }
        }

        public void PlayNow(VillaMusicTrack track)
        {
            if (track == null || !MusicRightsPolicy.CanPlayNow(track))
            {
                info = track != null && RadioElquiFederatedProviders.IsTrackHidden(track)
                    ? "Pista oculta temporalmente; espera el reintento."
                    : "Esa canción todavía no tiene audio autorizado.";
                Notify();
                return;
            }
            if (library.queue.Count >= 200) library.queue.RemoveAt(0); // sale la más antigua, no toda la cola
            library.queue.Add(Clone(track));
            PlayIndex(library.queue.Count - 1);
        }

        public void PlayIndex(int index)
        {
            if (index < 0 || index >= library.queue.Count) return;
            var track = library.queue[index];
            if (!MusicRightsPolicy.CanPlay(track))
            {
                info = "Pista no disponible. Se conserva en la lista, pero no puede reproducirse.";
                Notify();
                return;
            }
            if (RadioElquiFederatedProviders.IsTrackHidden(track))
            {
                info = "Pista oculta temporalmente. Se reintentará automáticamente.";
                Notify();
                return;
            }
            if (track.provider == "local") LocalTrackMetadata.Apply(track);
            else track.genre = Economy.MusicTasteTipPolicy.CanonicalGenres(track.genre);
            library.currentIndex = index;
            pendingPlaybackTrack = track;
            started = true;
            if (radio == null) { info = "Reproductor no disponible"; Notify(); return; }
            info = "Cargando: " + track.title;
            radio.PlayUnifiedTrack(track);
            Persist();
            Notify();
        }

        private void OnTrackEnded()
        {
            if (library.repeatMode == 2 && MusicRightsPolicy.CanPlayNow(Current))
                PlayIndex(library.currentIndex);
            else
            {
                int next = FindPlayableIndex(library.currentIndex + 1, 1, library.repeatMode == 1);
                if (next >= 0) PlayIndex(next);
                else FinishQueue();
            }
        }

        private void FinishQueue()
        {
            started = false;
            if (radio != null) radio.StopRadio();
            NotifyGenreChanged(null);
            info = "Cola finalizada";
            Persist();
            Notify();
        }

        private int FindPlayableIndex(int start, int direction, bool wrap)
        {
            if (library.queue.Count == 0) return -1;
            int index = start;
            for (int checkedCount = 0; checkedCount < library.queue.Count; checkedCount++)
            {
                if (index < 0 || index >= library.queue.Count)
                {
                    if (!wrap) return -1;
                    index = direction > 0 ? 0 : library.queue.Count - 1;
                }
                if (MusicRightsPolicy.CanPlayNow(library.queue[index])) return index;
                index += direction;
            }
            return -1;
        }

        public void Next()
        {
            if (library.queue.Count == 0) return;
            int next = FindPlayableIndex(library.currentIndex + 1, 1, true);
            if (next >= 0) PlayIndex(next);
            else { info = "La cola no tiene canciones disponibles."; Notify(); }
        }

        public void Previous()
        {
            if (library.queue.Count == 0) return;
            int previous = FindPlayableIndex(library.currentIndex - 1, -1, true);
            if (previous >= 0) PlayIndex(previous);
            else { info = "La cola no tiene canciones disponibles."; Notify(); }
        }

        public void TogglePlayback()
        {
            if (radio == null) { info = "Reproductor no disponible"; Notify(); return; }
            if (radio.IsLoading) return;
            if (!started && library.queue.Count > 0) { PlayIndex(library.currentIndex < 0 ? 0 : library.currentIndex); return; }
            if (!started && library.queue.Count == 0)
            {
                info = "Elige una pista de Resultados o abre tus archivos locales.";
                Notify();
                return;
            }
            radio.TogglePlayPause();
            Notify();
        }

        public void StopPlayback()
        {
            started = false;
            if (radio != null) radio.StopRadio();
            NotifyGenreChanged(null);
            info = "Reproducción detenida";
            Notify();
        }

        public void RemoveFromQueue(int index)
        {
            if (index < 0 || index >= library.queue.Count) return;
            bool removingCurrent = index == library.currentIndex;
            library.queue.RemoveAt(index);
            if (removingCurrent)
            {
                started = false;
                if (radio != null) radio.StopRadio();
                NotifyGenreChanged(null);
                library.currentIndex = -1;
                if (library.queue.Count > 0) PlayIndex(Mathf.Min(index, library.queue.Count - 1));
            }
            else if (index < library.currentIndex) library.currentIndex--;
            Persist(); Notify();
        }

        public void ClearQueue()
        {
            started = false;
            if (radio != null) radio.StopRadio();
            library.queue.Clear();
            library.currentIndex = -1;
            NotifyGenreChanged(null);
            info = "Cola vaciada";
            Persist(); Notify();
        }

        public void CycleRepeat()
        {
            library.repeatMode = (library.repeatMode + 1) % 3;
            Persist(); Notify();
        }

        /// <summary>
        /// Importa metadatos escritos por el usuario. No consulta Spotify ni YouTube,
        /// no descarga contenido y conserva pistas sin audio disponible.
        /// </summary>
        public int ImportPlaylistText(string name, string text, bool artistFirstTxt = true)
        {
            var parsed = PlaylistImportParser.Parse(text, artistFirstTxt);
            if (parsed.songs.Count == 0) { info = parsed.warning; Notify(); return 0; }
            if (library.playlists.Count >= 30) { info = "Límite de 30 listas."; Notify(); return 0; }
            name = (name ?? "").Trim();
            if (string.IsNullOrEmpty(name)) name = "Playlist importada";
            name = name.Substring(0, Mathf.Min(name.Length, 48));
            var list = new VillaMusicPlaylist { name = name };
            for (int i = 0; i < parsed.songs.Count; i++)
            {
                var entry = parsed.songs[i];
                list.tracks.Add(new VillaMusicTrack
                {
                    // ID único por posición: no descartar canciones repetidas ni alterar el orden.
                    id = "import:" + Guid.NewGuid().ToString("N"),
                    title = entry.title, artist = entry.artist, genre = "Desconocido",
                    provider = "import",
                    sourceLabel = "Lista importada",
                    availability = MusicAvailability.Unavailable
                });
            }
            library.playlists.Add(list);
            library.selectedPlaylist = library.playlists.Count - 1;
            info = list.tracks.Count + " canciones importadas; falta buscar audio autorizado.";
            if (!string.IsNullOrEmpty(parsed.warning)) info += " " + parsed.warning;
            Persist(); Notify();
            return list.tracks.Count;
        }

        /// <summary>
        /// Para PC: lee un TXT/CSV depositado en persistentDataPath/RadioElqui/Importaciones.
        /// No intenta abrir rutas fuera de ese directorio ni leer notificaciones del sistema.
        /// Para Android se puede pegar el texto mientras no exista un selector SAF.
        /// </summary>
        public int ImportLatestFile(string name, bool artistFirstTxt = true)
        {
            try
            {
                var directory = Path.Combine(Application.persistentDataPath, "RadioElqui", "Importaciones");
                Directory.CreateDirectory(directory);
                string best = null;
                DateTime latest = DateTime.MinValue;
                foreach (string file in Directory.GetFiles(directory))
                {
                    string ext = Path.GetExtension(file).ToLowerInvariant();
                    if (ext != ".csv" && ext != ".txt") continue;
                    var f = new FileInfo(file);
                    if (f.Length > 262144 || f.Length == 0) continue;
                    if (f.LastWriteTimeUtc > latest) { latest = f.LastWriteTimeUtc; best = file; }
                }
                if (best == null)
                {
                    info = "No hay CSV/TXT (máximo 256 KiB) en RadioElqui/Importaciones.";
                    Notify(); return 0;
                }
                return ImportPlaylistText(string.IsNullOrWhiteSpace(name) ? Path.GetFileNameWithoutExtension(best) : name,
                    File.ReadAllText(best), artistFirstTxt);
            }
            catch (Exception e)
            {
                info = "No se pudo importar el archivo: " + e.Message;
                Notify(); return 0;
            }
        }

        /// <summary>
        /// Comprueba hasta 50 canciones pendientes de la playlist seleccionada.
        /// Acepta sólo título Y artista exactos normalizados; nunca sustituye versiones.
        /// Las que no coincidan permanecen pendientes para una futura búsqueda.
        /// </summary>
        public void ResolveSelectedPlaylist()
        {
            if (resolvingImports || library.playlists.Count == 0) return;
            if (!RadioElquiFederatedProviders.CanQueryApi("audius"))
            {
                info = "Audius: " + RadioElquiFederatedProviders.ApiStatusLabel("audius") +
                       ". Revisa tu conexión e inténtalo luego.";
                Notify();
                return;
            }
            importMatchRoutine = StartCoroutine(ResolveImports(library.playlists[library.selectedPlaylist]));
        }

        private IEnumerator ResolveImports(VillaMusicPlaylist playlist)
        {
            resolvingImports = true;
            importedMatched = 0;
            importedChecked = 0;
            info = "Buscando coincidencias exactas en Audius...";
            Notify();
            int checkedCount = 0;
            int consecutiveFailures = 0;
            string abortedReason = null;
            var snapshot = new List<VillaMusicTrack>(playlist.tracks);
            foreach (VillaMusicTrack item in snapshot)
            {
                if (item == null || item.provider != "import") continue;
                if (checkedCount++ >= 50) break;
                string requestUrl = "https://api.audius.co/v1/tracks/search?query=" +
                    UnityWebRequest.EscapeURL(item.title) + "&limit=20";
                using (var request = UnityWebRequest.Get(requestUrl))
                {
                    request.timeout = 12;
                    if (!string.IsNullOrEmpty(audiusApiKey)) request.SetRequestHeader("x-api-key", audiusApiKey);
                    yield return request.SendWebRequest();
                    importedChecked++;
                    if (request.result == UnityWebRequest.Result.Success && request.responseCode < 400)
                    {
                        consecutiveFailures = 0;
                        RadioElquiFederatedProviders.MarkApiSuccess("audius");
                        AudiusSearchResponse found = null;
                        try { found = JsonUtility.FromJson<AudiusSearchResponse>(request.downloadHandler.text); }
                        catch (Exception e) { Debug.LogWarning("[RadioElqui] JSON de coincidencias: " + e.Message); }
                        if (found != null && found.data != null)
                        {
                            foreach (var candidate in found.data)
                            {
                                if (candidate == null || candidate.user == null || string.IsNullOrEmpty(candidate.id)) continue;
                                if (!PlaylistImportParser.ExactMatch(item.title, item.artist, candidate.title, candidate.user.name)) continue;
                                item.id = candidate.id;
                                item.provider = "audius";
                                item.sourceLabel = "Audius";
                                item.availability = candidate.is_streamable
                                    ? MusicAvailability.Streamable : MusicAvailability.Unavailable;
                                item.genre = string.IsNullOrEmpty(candidate.genre) ? "Desconocido" : candidate.genre;
                                if (!string.IsNullOrEmpty(candidate.permalink))
                                {
                                    string credit = candidate.permalink.StartsWith("/", StringComparison.Ordinal)
                                        ? "https://audius.co" + candidate.permalink : candidate.permalink;
                                    if (credit.StartsWith("https://audius.co/", StringComparison.OrdinalIgnoreCase))
                                        item.creditUrl = credit;
                                }
                                importedMatched++;
                                break;
                            }
                        }
                    }
                    else
                    {
                        consecutiveFailures++;
                        RadioElquiFederatedProviders.HideFailedApi("audius", request.responseCode);
                        if (request.responseCode == 429 || consecutiveFailures >= 2)
                        {
                            abortedReason = request.responseCode == 429
                                ? "Audius alcanzó el límite temporal de consultas."
                                : (request.responseCode == 0
                                    ? "Sin conexión o tiempo de espera agotado al consultar Audius."
                                    : "Error de API Audius (HTTP " + request.responseCode + ").");
                            break;
                        }
                    }
                }
                info = "Revisadas: " + importedChecked + " | Coincidencias: " + importedMatched;
                Persist(); Notify();
                yield return new WaitForSecondsRealtime(0.18f);
            }
            resolvingImports = false;
            importMatchRoutine = null;
            info = !string.IsNullOrEmpty(abortedReason)
                ? abortedReason + " Coincidencias encontradas: " + importedMatched + "."
                : "Listo: " + importedMatched + " coincidencias exactas de " + importedChecked +
                  " revisadas. Las restantes siguen pendientes.";
            Persist(); Notify();
        }

        public void CreatePlaylist(string name)
        {
            name = (name ?? "").Trim();
            if (name.Length == 0 || library.playlists.Count >= 30) return;
            library.playlists.Add(new VillaMusicPlaylist { name = name.Substring(0, Mathf.Min(name.Length, 48)) });
            library.selectedPlaylist = library.playlists.Count - 1;
            Persist(); Notify();
        }

        public void SelectPlaylist(int index)
        {
            if (index < 0 || index >= library.playlists.Count) return;
            library.selectedPlaylist = index;
            Persist(); Notify();
        }

        public void AddToSelectedPlaylist(VillaMusicTrack track)
        {
            if (track == null || library.playlists.Count == 0) return;
            var list = library.playlists[library.selectedPlaylist].tracks;
            if (list.Count >= 200 || list.Exists(x => x.id == track.id && x.provider == track.provider)) return;
            list.Add(Clone(track));
            info = "Guardada en " + library.playlists[library.selectedPlaylist].name;
            Persist(); Notify();
        }

        public void RemoveFromSelectedPlaylist(int index)
        {
            var list = library.playlists[library.selectedPlaylist].tracks;
            if (index < 0 || index >= list.Count) return;
            list.RemoveAt(index);
            Persist(); Notify();
        }

        public void PlaySelectedPlaylist()
        {
            var list = library.playlists[library.selectedPlaylist].tracks;
            if (list.Count == 0) return;
            if (radio != null) radio.StopRadio();
            library.queue.Clear();
            int pending = 0;
            foreach (var track in list)
            {
                if (!MusicRightsPolicy.CanPlayNow(track)) { pending++; continue; }
                library.queue.Add(Clone(track));
            }
            library.currentIndex = -1;
            if (library.queue.Count == 0)
            {
                info = "Lista guardada, pero sin canciones reproducibles. Busca coincidencias.";
                Persist(); Notify(); return;
            }
            if (pending > 0) info = pending + " canciones pendientes omitidas.";
            library.repeatMode = 1; // Una playlist elegida se repite en bucle hasta que el jugador lo cambie.
            PlayIndex(0);
        }

        public void ClearHistory()
        {
            library.history.Clear();
            Persist(); Notify();
        }

        private static VillaMusicTrack Clone(VillaMusicTrack src)
        {
            return new VillaMusicTrack
            {
                id = src.id,
                title = src.title,
                artist = src.artist,
                genre = src.genre,
                provider = src.provider,
                sourceLabel = src.sourceLabel,
                localPath = src.localPath,
                creditUrl = src.creditUrl,
                streamUrl = src.streamUrl,
                mediaType = src.mediaType,
                licenseUrl = src.licenseUrl,
                licenseCode = src.licenseCode,
                attribution = src.attribution,
                availability = src.availability
            };
        }
    }
}
