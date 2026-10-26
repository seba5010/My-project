using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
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
        public int version = 3;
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
        private readonly List<Coroutine> providerRoutines = new List<Coroutine>();
        private Coroutine importMatchRoutine;
        private bool resolvingImports;
        private int importedMatched;
        private int importedChecked;
        private int searchToken;
        private bool started;
        private bool searching;
        private string info = "Busca una cancion o explora tu biblioteca local.";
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

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;
            radio = radio != null ? radio : GetComponent<CustomRadioManager>();
            if (radio == null) radio = gameObject.AddComponent<CustomRadioManager>();
            localProvider = new LocalMusicProvider(radio);
            searchCoordinator = new MusicSearchCoordinator(this, new IMusicProvider[]
            {
                new AudiusProvider(() => audiusApiKey),
                localProvider,
                new AudiomackProvider()
            });
            localImport = GetComponent<LocalMusicImportService>();
            if (localImport == null) localImport = gameObject.AddComponent<LocalMusicImportService>();
            localImport.OnImportCompleted += OnLocalImportCompleted;
            localImport.OnImportError += OnLocalImportError;
            ReadLibrary();
        }

        private void OnEnable()
        {
            if (radio == null) radio = GetComponent<CustomRadioManager>();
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
            }
        }

        private void OnDisable()
        {
            searchToken++;
            if (searchRoutine != null) StopCoroutine(searchRoutine);
            searchRoutine = null;
            searching = false;
            if (importMatchRoutine != null) StopCoroutine(importMatchRoutine);
            resolvingImports = false;
            if (radio != null)
            {
                radio.OnUnifiedTrackEnded -= OnTrackEnded;
                radio.OnPlayStateChanged -= OnPlayStateChanged;
                radio.OnTrackChanged -= OnTrackStarted;
                radio.OnPlaybackError -= OnPlaybackError;
            }
            Persist();
        }

        private void OnDestroy()
        {
            if (localImport != null)
            {
                localImport.OnImportCompleted -= OnLocalImportCompleted;
                localImport.OnImportError -= OnLocalImportError;
            }
            if (Instance == this) Instance = null;
        }

        private void OnPlayStateChanged(bool playing)
        {
            if (playing) info = "Reproduciendo musica";
            Notify();
        }

        private void OnTrackStarted(string title)
        {
            var track = Current;
            if (track == null) return;
            if (library.history.Count >= 100) library.history.RemoveAt(0);
            library.history.Add(Clone(track));
            OnGenreChanged?.Invoke(track.genre);
            Persist();
            Notify();
        }

        private void OnPlaybackError(string message)
        {
            started = false;
            OnGenreChanged?.Invoke(null);
            info = message;
            Notify();
        }

        private void Notify() { OnUpdated?.Invoke(); }

        private void ReadLibrary()
        {
            try
            {
                if (File.Exists(SavePath))
                    library = JsonUtility.FromJson<VillaMusicLibraryData>(File.ReadAllText(SavePath));
            }
            catch (Exception e)
            {
                Debug.LogWarning("[RadioElqui] No se pudo leer biblioteca: " + e.Message);
            }
            if (library == null) library = new VillaMusicLibraryData();
            if (library.queue == null) library.queue = new List<VillaMusicTrack>();
            if (library.history == null) library.history = new List<VillaMusicTrack>();
            if (library.playlists == null) library.playlists = new List<VillaMusicPlaylist>();
            if (library.playlists.Count == 0) library.playlists.Add(new VillaMusicPlaylist { name = "Mis favoritas" });
            MigrateTracks(library.queue);
            MigrateTracks(library.history);
            foreach (VillaMusicPlaylist playlist in library.playlists)
            {
                if (playlist.tracks == null) playlist.tracks = new List<VillaMusicTrack>();
                MigrateTracks(playlist.tracks);
            }
            library.version = 3;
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
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SavePath));
                string temp = SavePath + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(library, true));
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
            if (searchRoutine != null) StopCoroutine(searchRoutine);
            searchToken++;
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
            info = "Buscando en fuentes autorizadas y biblioteca local...";
            Notify();
            List<VillaMusicTrack> found = null;
            string summary = string.Empty;
            yield return searchCoordinator.Search(term, () => token != searchToken,
                (tracks, message) => { found = tracks; summary = message; });
            if (token != searchToken) yield break;
            results.Clear();
            if (found != null) results.AddRange(found);
            info = results.Count > 0
                ? results.Count + " coincidencias para «" + term + "». " + summary
                : "No hay coincidencias claras para «" + term + "». " + summary;
            searching = false;
            searchRoutine = null;
            Notify();
        }

        private IEnumerator SearchAudius(string term, int token)
        {
            searching = true;
            info = "Conectando con Audius...";
            Notify();
            string url = "https://api.audius.co/v1/tracks/search?query=" +
                UnityWebRequest.EscapeURL(term) + "&limit=35&sort_method=relevant";
            using (var request = UnityWebRequest.Get(url))
            {
                request.timeout = 15;
                if (!string.IsNullOrEmpty(audiusApiKey)) request.SetRequestHeader("x-api-key", audiusApiKey);
                yield return request.SendWebRequest();
                if (token != searchToken) yield break;
                results.Clear();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    info = request.responseCode == 429 ? "Audius está limitando las consultas. Intenta más tarde." :
                        "No se pudo conectar con Audius (HTTP " + request.responseCode + ").";
                    Debug.LogWarning("[RadioElqui] Busqueda Audius: " + request.error + " HTTP " + request.responseCode);
                }
                else
                {
                    AudiusSearchResponse found = null;
                    try { found = JsonUtility.FromJson<AudiusSearchResponse>(request.downloadHandler.text); }
                    catch (Exception ex) { Debug.LogWarning("[RadioElqui] Respuesta inesperada de Audius: " + ex.Message); }
                    var ranked = new List<VillaMusicTrack>();
                    var scores = new List<int>();
                    int received = found != null && found.data != null ? found.data.Length : 0;
                    if (found != null && found.data != null)
                    {
                        foreach (var track in found.data)
                        {
                            if (track == null || string.IsNullOrEmpty(track.id) || !track.is_streamable) continue;
                            int score = MusicRelevance(term, track);
                            if (score <= 0) continue; // No mostrar canciones ajenas a la consulta.
                            string pageUrl = "https://audius.co";
                            if (!string.IsNullOrEmpty(track.permalink))
                            {
                                if (track.permalink.StartsWith("https://audius.co/", StringComparison.OrdinalIgnoreCase))
                                    pageUrl = track.permalink;
                                else if (track.permalink.StartsWith("/", StringComparison.Ordinal))
                                    pageUrl += track.permalink;
                            }
                            var song = new VillaMusicTrack
                            {
                                id = track.id,
                                title = string.IsNullOrEmpty(track.title) ? "Sin título" : track.title,
                                artist = track.user != null ? track.user.name : "Artista sin identificar",
                                genre = string.IsNullOrEmpty(track.genre) ? "Desconocido" : track.genre,
                                provider = "audius",
                                creditUrl = pageUrl
                            };
                            int pos = 0;
                            while (pos < scores.Count && scores[pos] >= score) pos++;
                            ranked.Insert(pos, song);
                            scores.Insert(pos, score);
                        }
                    }
                    results.AddRange(ranked);
                    if (found == null || found.data == null)
                        info = "Audius respondió, pero los datos no se pudieron interpretar.";
                    else if (results.Count > 0)
                        info = "Audius conectado: " + results.Count + " coincidencias para «" + term + "».";
                    else
                        info = "Audius conectado (" + received + " resultados), pero ninguno coincide " +
                            "claramente con «" + term + "». Revisa la escritura o prueba otro artista.";
                    Debug.Log("[RadioElqui] Consulta '" + term + "': HTTP " + request.responseCode +
                              ", recibidos=" + received + ", relevantes=" + results.Count);
                }
                searching = false;
                searchRoutine = null;
                Notify();
            }
        }

        // RadioElquiMobilePatch_v1: coincidencia por titulo/artista/genero, con tolerancia a errores leves.
        private static int MusicRelevance(string term, AudiusSearchTrack track)
        {
            return RadioElquiRelevance(term, track.title,
                track.user != null ? track.user.name : "", track.genre);
        }

        public static int RadioElquiRelevance(string term, string trackTitle, string artistName, string trackGenre)
        {
            return MusicTrackMatcher.Score(term, trackTitle, artistName, trackGenre);
        }

        private static string MusicNormalize(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            var text = value.Normalize(System.Text.NormalizationForm.FormD).ToLowerInvariant();
            var builder = new System.Text.StringBuilder(text.Length);
            foreach (char c in text)
            {
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) ==
                    System.Globalization.UnicodeCategory.NonSpacingMark) continue;
                if (char.IsLetterOrDigit(c)) builder.Append(c);
            }
            return builder.ToString();
        }

        private static int MusicEditDistance(string a, string b)
        {
            int[] previous = new int[b.Length + 1];
            int[] current = new int[b.Length + 1];
            for (int j = 0; j <= b.Length; j++) previous[j] = j;
            for (int i = 1; i <= a.Length; i++)
            {
                current[0] = i;
                for (int j = 1; j <= b.Length; j++)
                    current[j] = Math.Min(Math.Min(current[j - 1] + 1, previous[j] + 1),
                        previous[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
                var temp = previous;
                previous = current;
                current = temp;
            }
            return previous[b.Length];
        }

        public void ShowLocalLibrary()
        {
            if (searchRoutine != null) StopCoroutine(searchRoutine);
            searchToken++;
            searching = false;
            results.Clear();
            radio.ScanTracks();
            foreach (var file in radio.GetTracks())
            {
                results.Add(new VillaMusicTrack
                {
                    id = "local:" + file.filePath,
                    provider = "local",
                    sourceLabel = "Biblioteca local",
                    localPath = file.filePath,
                    title = LocalMusicImportService.DisplayTitle(file.filePath),
                    artist = "Archivo personal",
                    genre = "Desconocido",
                    availability = File.Exists(file.filePath) ? MusicAvailability.LocalFile : MusicAvailability.Unavailable
                });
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
            info = "No se importo el archivo: " + message;
            Notify();
        }

        public void AddToQueue(VillaMusicTrack track)
        {
            if (track == null || !MusicRightsPolicy.CanPlay(track) || library.queue.Count >= 200)
            {
                if (track != null && !MusicRightsPolicy.CanPlay(track)) { info = "La pista no tiene audio autorizado."; Notify(); }
                return;
            }
            library.queue.Add(Clone(track));
            info = "Anadida a la cola: " + track.title;
            if (Current == null && !started) PlayIndex(0);
            else { Persist(); Notify(); }
        }

        public void PlayNow(VillaMusicTrack track)
        {
            if (track == null || !MusicRightsPolicy.CanPlay(track))
            {
                info = "Esa canción todavía no tiene audio autorizado."; Notify(); return;
            }
            if (library.queue.Count >= 200) library.queue.Clear();
            library.queue.Add(Clone(track));
            PlayIndex(library.queue.Count - 1);
        }

        public void PlayIndex(int index)
        {
            if (index < 0 || index >= library.queue.Count) return;
            if (!MusicRightsPolicy.CanPlay(library.queue[index]))
            {
                info = "Pista no disponible. Se conserva en la lista, pero no puede reproducirse.";
                Notify();
                return;
            }
            library.currentIndex = index;
            var track = library.queue[index];
            started = true;
            if (radio == null) { info = "Reproductor no disponible"; Notify(); return; }
            info = "Cargando: " + track.title;
            radio.PlayUnifiedTrack(track);
            Persist();
            Notify();
        }

        private void OnTrackEnded()
        {
            if (library.repeatMode == 2 && MusicRightsPolicy.CanPlay(Current))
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
            radio?.StopRadio();
            OnGenreChanged?.Invoke(null);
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
                if (MusicRightsPolicy.CanPlay(library.queue[index])) return index;
                index += direction;
            }
            return -1;
        }

        public void Next()
        {
            if (library.queue.Count == 0) return;
            int next = FindPlayableIndex(library.currentIndex + 1, 1, true);
            if (next >= 0) PlayIndex(next);
        }

        public void Previous()
        {
            if (library.queue.Count == 0) return;
            int previous = FindPlayableIndex(library.currentIndex - 1, -1, true);
            if (previous >= 0) PlayIndex(previous);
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
            radio?.StopRadio();
            OnGenreChanged?.Invoke(null);
            info = "Reproduccion detenida";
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
                radio?.StopRadio();
                OnGenreChanged?.Invoke(null);
                library.currentIndex = -1;
                if (library.queue.Count > 0) PlayIndex(Mathf.Min(index, library.queue.Count - 1));
            }
            else if (index < library.currentIndex) library.currentIndex--;
            Persist(); Notify();
        }

        public void ClearQueue()
        {
            started = false;
            radio?.StopRadio();
            library.queue.Clear();
            library.currentIndex = -1;
            OnGenreChanged?.Invoke(null);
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
            if (library.playlists.Count >= 30) { info = "Limite de 30 playlists."; Notify(); return 0; }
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
                    info = "No hay CSV/TXT (maximo 256 KiB) en RadioElqui/Importaciones.";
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
            foreach (VillaMusicTrack item in playlist.tracks)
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
                    if (request.result == UnityWebRequest.Result.Success)
                    {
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
                }
                info = "Revisadas: " + importedChecked + " | Coincidencias: " + importedMatched;
                Persist(); Notify();
                yield return new WaitForSecondsRealtime(0.18f);
            }
            resolvingImports = false;
            importMatchRoutine = null;
            info = "Listo: " + importedMatched + " coincidencias exactas de " + importedChecked +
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
            radio?.StopRadio();
            library.queue.Clear();
            int pending = 0;
            foreach (var track in list)
            {
                if (!MusicRightsPolicy.CanPlay(track)) { pending++; continue; }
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
                availability = src.availability
            };
        }
    }
}
