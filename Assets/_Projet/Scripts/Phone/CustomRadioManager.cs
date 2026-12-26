using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using VillaDelChef.Managers;
using VillaDelChef.Phone.MusicProviders;

namespace VillaDelChef.Phone
{
    /// <summary>
    /// Radio Personalizada estilo GTA (Self Radio / User Music).
    /// Permite cargar y reproducir archivos locales (.mp3, .wav, .ogg) desde una carpeta del sistema
    /// sin depender de un servidor externo de streaming.
    /// Coordina automaticamente con AudioManager para silenciar el BGM del juego mientras la radio esta activa.
    /// </summary>
    public sealed class CustomRadioManager : MonoBehaviour
    {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        private static bool warnedPlaybackPosition;
#endif

        public static CustomRadioManager Instance { get; private set; }

        public sealed class LocalTrack
        {
            public string title;
            public string filePath;
            public string audiusId;
            public string sourceUrl; // URL remota para ccmixter/openverse
            public AudioType audioType;
        }

        private readonly List<LocalTrack> playlist = new List<LocalTrack>();
        private AudioSource radioSource;
        private Coroutine activeLoadRoutine;
        private int currentTrackIndex = -1;
        private bool isScanning;
        private bool unifiedPlayback;
        private bool isLoading;
        private bool isPaused;
        private bool menuPaused;
        private bool appSuspended;
        private bool resumeTrackAfterPause;
        private bool endedNotified;
        private bool startedClip;
        private bool pausedBgmByRadio;
        private string unifiedTitle;
        private AudioClip loadedClip;
        private string musicDirectoryPath;
        private const string RadioVolumePrefsKey = "VDC_RadioVolume";
        private float radioVolume = 0.85f;
        private int playbackGeneration;

        public bool IsAudible => unifiedPlayback && IsPlaying && !radioSource.mute && radioSource.volume > 0f
            && AudioListener.volume > 0f && !AudioListener.pause;
        public bool IsPlaying => radioSource != null && radioSource.isPlaying;
        public bool IsLoading => isLoading;
        // Pause puede cambiar isPlaying. La pista conserva el canal hasta Stop o fin.
        internal bool BlocksGameMusic => startedClip || isLoading || pausedBgmByRadio || IsPlaying;
        public int TrackCount => playlist.Count;
        public int CurrentIndex => currentTrackIndex;
        public float Volume => radioVolume;

        /// <summary>Duracion de la pista cargada, en segundos.</summary>
        public float PlaybackDuration
        {
            get
            {
                float seconds = radioSource != null && radioSource.clip != null ? radioSource.clip.length : 0f;
                return float.IsNaN(seconds) || float.IsInfinity(seconds) ? 0f : Mathf.Max(0f, seconds);
            }
        }

        /// <summary>Posicion incluso cuando esta pausada (time se pone en 0 en ciertos estados).</summary>
        public float PlaybackPosition
        {
            get
            {
                if (radioSource == null || radioSource.clip == null || PlaybackDuration <= 0f) return 0f;
                try
                {
                    float seconds = (float)radioSource.timeSamples / Mathf.Max(1, radioSource.clip.frequency);
                    return Mathf.Clamp(seconds, 0f, PlaybackDuration);
                }
                catch (System.Exception)
                {
#if UNITY_EDITOR || DEVELOPMENT_BUILD
                    if (!warnedPlaybackPosition)
                    {
                        warnedPlaybackPosition = true;
                        Debug.LogWarning("[CustomRadioManager] No se pudo leer la posicion de la radio desde timeSamples. Se devuelve 0 s.");
                    }
#endif
                    return 0f;
                }
            }
        }

        public bool CanSeek => !isLoading && radioSource != null && radioSource.clip != null &&
            PlaybackDuration > 0.1f && (radioSource.isPlaying || isPaused);

        /// <summary>Solicita seek. En MP3 comprimidos puede tener precision de paquete (varios segundos).</summary>
        public bool SeekToSeconds(float seconds)
        {
            if (!CanSeek || float.IsNaN(seconds) || float.IsInfinity(seconds)) return false;
            float target = Mathf.Clamp(seconds, 0f, Mathf.Max(0f, PlaybackDuration - 0.15f));
            try
            {
                radioSource.time = target;
                endedNotified = false;
                return true;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[RadioElqui] No se pudo desplazar la pista: " + ex.Message);
                return false;
            }
        }

        public string MusicDirectory => musicDirectoryPath;

        public string CurrentTrackTitle
        {
            get
            {
                if (unifiedPlayback && !string.IsNullOrEmpty(unifiedTitle)) return unifiedTitle;
                if (currentTrackIndex >= 0 && currentTrackIndex < playlist.Count)
                    return playlist[currentTrackIndex].title;
                return "Ninguna pista seleccionada";
            }
        }

        public event Action<string> OnTrackChanged;
        public event Action<bool> OnPlayStateChanged;
        public event Action<int> OnLibraryRescanned;
        public event Action OnUnifiedTrackEnded;
        public event Action<string> OnPlaybackError;
        /// <summary>Aviso informativo para la UI de Radio (por ejemplo, la ruta de la carpeta local).</summary>
        public event Action<string> OnStatusMessage;

        public const string PersistentHostName = "RadioElqui_Persistent";

        /// <summary>
        /// D20 / R37: Asegura un host persistente (DontDestroyOnLoad en PlayMode) para Radio Elqui
        /// (CustomRadioManager + UnifiedMusicHub) para que la música no se corte ni duplique al
        /// cambiar entre 02_Restaurant, 05_Vicuna y 04_ShopInterior.
        /// </summary>
        public static CustomRadioManager EnsurePersistentInstance()
        {
            if (Instance != null)
            {
                if (UnifiedMusicHub.Instance == null && Instance.GetComponent<UnifiedMusicHub>() == null)
                {
                    Instance.gameObject.AddComponent<UnifiedMusicHub>();
                }
                return Instance;
            }

            CustomRadioManager existing = FindAnyObjectByType<CustomRadioManager>(FindObjectsInactive.Include);
            if (existing != null)
            {
                if (UnifiedMusicHub.Instance == null && existing.GetComponent<UnifiedMusicHub>() == null)
                {
                    existing.gameObject.AddComponent<UnifiedMusicHub>();
                }
                return existing;
            }

            GameObject host = new GameObject(PersistentHostName);
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(host);
            }
            CustomRadioManager radio = host.AddComponent<CustomRadioManager>();
            if (host.GetComponent<UnifiedMusicHub>() == null)
            {
                host.AddComponent<UnifiedMusicHub>();
            }
            return radio;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying) Destroy(this);
                else DestroyImmediate(this);
                return;
            }
            Instance = this;
            menuPaused = AudioManager.MenuPaused;
            appSuspended = AudioManager.BackgroundSuspended;
            if (Application.isPlaying && transform.parent == null && gameObject.name == PersistentHostName)
            {
                DontDestroyOnLoad(gameObject);
            }

            radioSource = gameObject.GetComponent<AudioSource>();
            if (radioSource == null) radioSource = gameObject.AddComponent<AudioSource>();
            radioSource.playOnAwake = false;
            radioSource.loop = false;
            radioSource.spatialBlend = 0f;
            radioSource.mute = false;
            radioSource.ignoreListenerPause = true;
            radioSource.priority = 0;
            // F3 (L4_12): restaurar el volumen de la radio. Solo en ejecución real para que
            // los tests EditMode sigan partiendo del valor por defecto 0.85.
            if (Application.isPlaying)
                radioVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(RadioVolumePrefsKey, radioVolume));
            radioSource.volume = radioVolume;

            InitDirectory();
            ScanTracks();
        }

        private void OnDestroy()
        {
            if (activeLoadRoutine != null) StopCoroutine(activeLoadRoutine);
            if (activeWebRequest != null && !activeWebRequest.isDone)
            {
                try { activeWebRequest.Abort(); } catch {}
                activeWebRequest = null;
            }
            if (Instance == this)
            {
                if (radioSource != null) { radioSource.Stop(); radioSource.clip = null; }
                if (loadedClip != null) { Destroy(loadedClip); loadedClip = null; }
                Instance = null;
            }
            ResumeGameBGM();
        }

        private static void SafeInvoke(Action evt, string name)
        {
            if (evt == null) return;
            foreach (Delegate d in evt.GetInvocationList())
            {
                try { if (d.Target is UnityEngine.Object unityObj && unityObj == null) continue; ((Action)d)(); }
                catch (Exception ex) { Debug.LogWarning($"[CustomRadioManager] Excepcion aislada en suscriptor de {name}: {ex.Message}"); }
            }
        }

        private static void SafeInvoke<T>(Action<T> evt, T arg, string name)
        {
            if (evt == null) return;
            foreach (Delegate d in evt.GetInvocationList())
            {
                try { if (d.Target is UnityEngine.Object unityObj && unityObj == null) continue; ((Action<T>)d)(arg); }
                catch (Exception ex) { Debug.LogWarning($"[CustomRadioManager] Excepcion aislada en suscriptor de {name}: {ex.Message}"); }
            }
        }

        // La pausa manual del reproductor y la del menú tienen propietarios distintos.
        internal void SetMenuPaused(bool paused)
        {
            if (menuPaused == paused) return;
            menuPaused = paused;
            if (!appSuspended) ApplyPlaybackPause(paused);
        }

        // F1: la app en segundo plano pausa la radio, que es inmune a AudioListener.pause
        // (ignoreListenerPause = true). El flag es independiente de la pausa del menú
        // para que ambas puedan coexistir sin pisarse.
        internal void SetAppSuspended(bool suspended)
        {
            if (appSuspended == suspended) return;
            appSuspended = suspended;
            if (!menuPaused) ApplyPlaybackPause(suspended);
        }

        // Solo la primera pausa detiene la pista y solo la última salida la libera.
        private void ApplyPlaybackPause(bool paused)
        {
            if (paused)
            {
                resumeTrackAfterPause = !isPaused && (startedClip || IsPlaying);
                if (resumeTrackAfterPause && radioSource != null) radioSource.Pause();
                return;
            }
            bool resume = resumeTrackAfterPause;
            resumeTrackAfterPause = false;
            if (isLoading)
            {
                // Si falla la descarga, devolver la música que pausó el menú o la app.
                pausedBgmByRadio = true;
                return;
            }
            if (resume && !isPaused && radioSource != null && radioSource.clip != null)
                radioSource.UnPause();
            else if (!startedClip) ResumeGameBGM();
        }

        private void Update()
        {
            if (menuPaused || appSuspended) return;
            if (radioSource == null || radioSource.clip == null || isLoading || isPaused || endedNotified || !startedClip || radioSource.isPlaying)
                return;
            startedClip = false;
            endedNotified = true;
            if (unifiedPlayback) SafeInvoke(OnUnifiedTrackEnded, nameof(OnUnifiedTrackEnded));
            else NextTrack();
        }

        private void InitDirectory()
        {
            musicDirectoryPath = null;
            try
            {
                string folder = Path.Combine(Application.persistentDataPath, "RadioLocal");
                Directory.CreateDirectory(folder);
                musicDirectoryPath = folder;

                string readme = Path.Combine(musicDirectoryPath, "LEEME_COMO_AGREGAR_MUSICA.txt");
                if (!File.Exists(readme))
                {
                    File.WriteAllText(readme,
                        "=======================================================\n" +
                        "VILLA DEL CHEF — RADIO PERSONALIZADA (ESTILO SELF RADIO)\n" +
                        "=======================================================\n\n" +
                        "¡Bienvenido a la radio local de Villa del Chef!\n\n" +
                        "Puedes agregar tus canciones favoritas directamente en esta carpeta\n" +
                        "para escucharlas dentro de tu restaurante sin necesitar conexión a internet ni servidores.\n\n" +
                        "FORMATOS SOPORTADOS:\n" +
                        "- .mp3 (Audio MPEG)\n" +
                        "- .wav (Audio Waveform)\n" +
                        "- .ogg (Audio Ogg Vorbis)\n\n" +
                        "INSTRUCCIONES:\n" +
                        "1. Copia o arrastra tus archivos de música (.mp3, .wav, .ogg) a esta carpeta.\n" +
                        "2. En el juego, abre el Teléfono -> MÚSICA -> RADIO PERSONALIZADA.\n" +
                        "3. Toca el boton 'REESCANEAR CARPETA'.\n" +
                        "4. ¡Selecciona cualquier pista o presiona Reproducir para escuchar tu música!\n\n" +
                        "Ubicacion actual:\n" + musicDirectoryPath + "\n" +
                        "=======================================================\n"
                    );
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[CustomRadioManager] Error inicializando directorio de musica: " + ex.Message);
            }
        }

        public void ScanTracks()
        {
            if (isScanning) return;
            isScanning = true;
            playlist.Clear();

            try
            {
                if (Directory.Exists(musicDirectoryPath))
                {
                    var files = new List<string>(Directory.GetFiles(musicDirectoryPath));
                    // Solo un nivel de carpetas de género, sin seguir enlaces.
                    foreach (string folder in Directory.GetDirectories(musicDirectoryPath))
                    {
                        if (Economy.MusicTasteTipPolicy.NormalizeGenre(Path.GetFileName(folder)).Length == 0) continue;
                        try
                        {
                            if ((File.GetAttributes(folder) & FileAttributes.ReparsePoint) == 0)
                                files.AddRange(Directory.GetFiles(folder));
                        }
                        catch (IOException) { }
                        catch (UnauthorizedAccessException) { }
                    }
                    foreach (string file in files)
                    {
                        string ext = Path.GetExtension(file).ToLowerInvariant();
                        AudioType type = AudioType.UNKNOWN;
                        if (ext == ".mp3") type = AudioType.MPEG;
                        else if (ext == ".wav") type = AudioType.WAV;
                        else if (ext == ".ogg") type = AudioType.OGGVORBIS;

                        if (type != AudioType.UNKNOWN)
                        {
                            playlist.Add(new LocalTrack
                            {
                                title = Path.GetFileNameWithoutExtension(file),
                                filePath = file,
                                audioType = type
                            });
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[CustomRadioManager] Error al escanear pistas: " + ex.Message);
            }
            finally
            {
                isScanning = false;
                SafeInvoke(OnLibraryRescanned, playlist.Count, nameof(OnLibraryRescanned));
            }
        }

        public IReadOnlyList<LocalTrack> GetTracks() => playlist;

        private UnityWebRequest activeWebRequest;

        public void PlayTrack(int index)
        {
            if (index < 0 || index >= playlist.Count) return;
            unifiedPlayback = false;
            unifiedTitle = null;
            currentTrackIndex = index;
            StartLoad(playlist[index]);
        }

        /// <summary>Entrada unica de la Radio Elqui para archivos locales, Audius, ccMixter y Openverse.</summary>
        public void PlayUnifiedTrack(VillaMusicTrack music)
        {
            if (music == null) return;
            if (!MusicRightsPolicy.CanPlay(music))
            {
                SafeInvoke(OnPlaybackError, "La fuente no autoriza audio reproducible para esta pista", nameof(OnPlaybackError));
                return;
            }
            if (RadioElquiFederatedProviders.IsTrackHidden(music))
            {
                SafeInvoke(OnPlaybackError, "La pista está oculta temporalmente por un fallo anterior", nameof(OnPlaybackError));
                return;
            }

            AudioType type = AudioType.UNKNOWN;
            string path = music.localPath;
            string audiusId = null;
            string sourceUrl = null;
            if (music.provider == "audius")
            {
                if (string.IsNullOrEmpty(music.id)) return;
                type = AudioType.MPEG;
                audiusId = music.id;
            }
            else if (music.provider == "ccmixter" || music.provider == "openverse")
            {
                if (!RadioElquiFederatedProviders.HasValidStream(music))
                {
                    SafeInvoke(OnPlaybackError, "La fuente remota no tiene un audio HTTPS autorizado", nameof(OnPlaybackError));
                    return;
                }
                string mime = RadioElquiFederatedProviders.GetSupportedAudioType(music.mediaType, music.streamUrl);
                type = mime == "audio/mpeg" ? AudioType.MPEG :
                       mime == "audio/ogg" ? AudioType.OGGVORBIS :
                       mime == "audio/wav" ? AudioType.WAV : AudioType.UNKNOWN;
                sourceUrl = music.streamUrl;
            }
            else if (music.provider == "local" && !string.IsNullOrEmpty(path))
            {
                switch (Path.GetExtension(path).ToLowerInvariant())
                {
                    case ".mp3": type = AudioType.MPEG; break;
                    case ".wav": type = AudioType.WAV; break;
                    case ".ogg": type = AudioType.OGGVORBIS; break;
                }
            }
            if (type == AudioType.UNKNOWN)
            {
                SafeInvoke(OnPlaybackError, "Formato de audio no compatible", nameof(OnPlaybackError));
                return;
            }
            unifiedPlayback = true;
            unifiedTitle = music.title;
            currentTrackIndex = -1;
            StartLoad(new LocalTrack
            {
                title = music.title,
                filePath = path,
                audiusId = audiusId,
                sourceUrl = sourceUrl,
                audioType = type
            });
        }

        private void StartLoad(LocalTrack track)
        {
            int generation = ++playbackGeneration;
            if (activeWebRequest != null && !activeWebRequest.isDone)
            {
                try { activeWebRequest.Abort(); } catch { }
            }
            if (activeLoadRoutine != null) StopCoroutine(activeLoadRoutine);
            activeWebRequest = null;
            radioSource.Stop();
            resumeTrackAfterPause = false;
            radioSource.clip = null;
            if (loadedClip != null) { Destroy(loadedClip); loadedClip = null; }
            isLoading = true;
            isPaused = false;
            endedNotified = false;
            startedClip = false;
            activeLoadRoutine = StartCoroutine(LoadAndPlayRoutine(track, generation));
        }

        private IEnumerator LoadAndPlayRoutine(LocalTrack track, int generation)
        {
            bool isAudius = !string.IsNullOrEmpty(track.audiusId);
            bool isRemoteFile = !string.IsNullOrEmpty(track.sourceUrl) &&
                                track.sourceUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase);
            string url;
            if (isAudius)
                url = "https://api.audius.co/v1/tracks/" + UnityWebRequest.EscapeURL(track.audiusId) + "/stream";
            else if (isRemoteFile)
                url = track.sourceUrl;
            else if (!string.IsNullOrEmpty(track.filePath) && File.Exists(track.filePath))
                url = new UriBuilder(Uri.UriSchemeFile, "", -1, Path.GetFullPath(track.filePath)).Uri.AbsoluteUri;
            else
            {
                isLoading = false;
                ResumeGameBGM();
                SafeInvoke(OnPlaybackError, "Archivo musical no encontrado", nameof(OnPlaybackError));
                yield break;
            }

            AudioClip clip = null;
            string loadError = null;
            bool remote = isAudius || isRemoteFile;
            string temporaryFile = null;

            if (remote)
            {
                // Se descarga a memoria y se escribe un archivo temporal. DownloadHandlerFile
                // y DownloadHandlerAudioClip fallaron al escribir el stream de Audius en este
                // entorno; el buffer permite validar la firma antes de decodificar.
                string extension = isAudius ? ".mp3" : AudioExtension(track.audioType);
                temporaryFile = Path.Combine(Application.temporaryCachePath,
                    "radio_elqui_" + generation + "_" + Guid.NewGuid().ToString("N") + extension);
                using (UnityWebRequest download = UnityWebRequest.Get(url))
                {
                    activeWebRequest = download;
                    download.timeout = 30;
                    UnityWebRequestAsyncOperation downloadOperation = download.SendWebRequest();
                    float downloadDeadline = Time.realtimeSinceStartup + 30f;
                    while (!downloadOperation.isDone && Time.realtimeSinceStartup < downloadDeadline)
                        yield return null;
                    if (!downloadOperation.isDone)
                    {
                        download.Abort();
                        loadError = "Tiempo de espera agotado";
                    }
                    if (generation != playbackGeneration)
                    {
                        activeWebRequest = null;
                        DeleteTemporaryAudio(temporaryFile);
                        yield break;
                    }

                    if (download.result != UnityWebRequest.Result.Success || download.responseCode >= 400)
                    {
                        if (loadError == null)
                            loadError = string.IsNullOrEmpty(download.error)
                                ? "HTTP " + download.responseCode : download.error;
                    }
                    else
                    {
                        string contentType = download.GetResponseHeader("Content-Type") ?? string.Empty;
                        byte[] payload = download.downloadHandler != null ? download.downloadHandler.data : null;
                        if (contentType.IndexOf("html", StringComparison.OrdinalIgnoreCase) >= 0 ||
                            contentType.StartsWith("text/", StringComparison.OrdinalIgnoreCase))
                            loadError = "La respuesta no es un archivo de audio";
                        else if (payload == null || payload.Length <= 0)
                            loadError = "El archivo de audio llegó vacío";
                        else if (!RadioElquiFederatedProviders.HasAudioSignature(payload, AudioMime(track.audioType)))
                            loadError = "La respuesta no tiene una firma de audio compatible";
                        else
                        {
                            try { File.WriteAllBytes(temporaryFile, payload); }
                            catch (Exception exception)
                            {
                                loadError = "No se pudo guardar el audio temporal: " + exception.Message;
                            }
                        }
                    }
                }

                if (loadError == null)
                {
                    string localUrl = new UriBuilder(Uri.UriSchemeFile, "", -1,
                        Path.GetFullPath(temporaryFile)).Uri.AbsoluteUri;
                    using (UnityWebRequest decode = UnityWebRequestMultimedia.GetAudioClip(localUrl, track.audioType))
                    {
                        activeWebRequest = decode;
                        if (decode.downloadHandler is DownloadHandlerAudioClip handler)
                            handler.streamAudio = false;
                        decode.timeout = 30;
                        UnityWebRequestAsyncOperation decodeOperation = decode.SendWebRequest();
                        float decodeDeadline = Time.realtimeSinceStartup + 30f;
                        while (!decodeOperation.isDone && Time.realtimeSinceStartup < decodeDeadline)
                            yield return null;
                        if (!decodeOperation.isDone)
                        {
                            decode.Abort();
                            loadError = "Tiempo de espera agotado";
                        }
                        if (generation != playbackGeneration)
                        {
                            activeWebRequest = null;
                            DeleteTemporaryAudio(temporaryFile);
                            yield break;
                        }
                        if (decode.result == UnityWebRequest.Result.Success)
                            clip = DownloadHandlerAudioClip.GetContent(decode);
                        else if (loadError == null)
                            loadError = decode.error;
                    }
                }
                DeleteTemporaryAudio(temporaryFile);
            }
            else
            {
                long fileLength = 0;
                try { fileLength = new FileInfo(track.filePath).Length; }
                catch (Exception) { fileLength = 0; }
                if (fileLength <= 0)
                {
                    loadError = "El archivo de audio está vacío o corrupto";
                }
                else
                {
                    using (UnityWebRequest uwr = UnityWebRequestMultimedia.GetAudioClip(url, track.audioType))
                    {
                        activeWebRequest = uwr;
                        if (uwr.downloadHandler is DownloadHandlerAudioClip audioHandler)
                            audioHandler.streamAudio = true;
                        uwr.timeout = 30;
                        yield return uwr.SendWebRequest();
                        if (generation != playbackGeneration)
                        {
                            activeWebRequest = null;
                            yield break;
                        }
                        if (uwr.result == UnityWebRequest.Result.Success)
                        {
                            try { clip = DownloadHandlerAudioClip.GetContent(uwr); }
                            catch (Exception ex) { loadError = ex.Message; }
                            if (clip != null && (clip.samples <= 0 || clip.length <= 0f))
                            {
                                Destroy(clip);
                                clip = null;
                                loadError = "Archivo de audio corrupto o no decodificable";
                            }
                        }
                        else
                            loadError = uwr.error;
                    }
                }
            }

            activeWebRequest = null;
            // Una descarga puede terminar con el menú abierto. Diferir también el
            // manejo de errores, que podría reactivar la música de fondo.
            loadedClip = clip;
            while (menuPaused || appSuspended) yield return null;
            isLoading = false;
            if (clip != null)
            {
                clip.name = track.title;
                radioSource.clip = clip;
                radioSource.time = 0;
                // F4 (L4_12): sin suelo artificial 0.05; el volumen configurado manda (0 = silencio).
                radioSource.volume = radioVolume;
                radioSource.Play();
                startedClip = radioSource.isPlaying;
                if (startedClip)
                {
                    PauseGameBGM();
                    SafeInvoke(OnTrackChanged, track.title, nameof(OnTrackChanged));
                    SafeInvoke(OnPlayStateChanged, true, nameof(OnPlayStateChanged));
                }
                else
                {
                    ResumeGameBGM();
                    SafeInvoke(OnPlaybackError, "El dispositivo no pudo iniciar la salida de audio", nameof(OnPlaybackError));
                }
            }
            else
            {
                if (!string.IsNullOrEmpty(loadError))
                    Debug.LogWarning("[RadioElqui] No se pudo cargar: " + track.title + " | " + loadError);
                ResumeGameBGM();
                SafeInvoke(OnPlaybackError, string.IsNullOrEmpty(loadError)
                    ? "Audio devuelto no es compatible con Unity"
                    : "Pista no disponible o formato no compatible", nameof(OnPlaybackError));
            }
            activeLoadRoutine = null;
        }

        private static string AudioExtension(AudioType type)
        {
            if (type == AudioType.MPEG) return ".mp3";
            if (type == AudioType.OGGVORBIS) return ".ogg";
            if (type == AudioType.WAV) return ".wav";
            return ".audio";
        }

        private static string AudioMime(AudioType type)
        {
            if (type == AudioType.MPEG) return "audio/mpeg";
            if (type == AudioType.OGGVORBIS) return "audio/ogg";
            if (type == AudioType.WAV) return "audio/wav";
            return string.Empty;
        }

        private static void DeleteTemporaryAudio(string path)
        {
            if (string.IsNullOrEmpty(path)) return;
            try { if (File.Exists(path)) File.Delete(path); }
            catch (Exception ex) { Debug.LogWarning("[RadioElqui] No se pudo limpiar cache temporal: " + ex.Message); }
        }

        public void TogglePlayPause()
        {
            if (menuPaused || appSuspended || radioSource == null || isLoading) return;
            if (radioSource.isPlaying)
            {
                isPaused = true;
                radioSource.Pause();
                SafeInvoke(OnPlayStateChanged, false, nameof(OnPlayStateChanged));
            }
            else if (radioSource.clip != null)
            {
                isPaused = false;
                radioSource.UnPause();
                PauseGameBGM();
                SafeInvoke(OnPlayStateChanged, true, nameof(OnPlayStateChanged));
            }
            else if (playlist.Count > 0 && !unifiedPlayback)
                PlayTrack(currentTrackIndex >= 0 ? currentTrackIndex : 0);
        }

        public void NextTrack()
        {
            if (playlist.Count == 0) return;
            int next = (currentTrackIndex + 1) % playlist.Count;
            PlayTrack(next);
        }

        public void PreviousTrack()
        {
            if (playlist.Count == 0) return;
            int prev = currentTrackIndex - 1;
            if (prev < 0) prev = playlist.Count - 1;
            PlayTrack(prev);
        }

        public void StopRadio()
        {
            resumeTrackAfterPause = false;
            playbackGeneration++;
            if (activeWebRequest != null && !activeWebRequest.isDone)
            {
                try { activeWebRequest.Abort(); } catch { }
            }
            if (activeLoadRoutine != null) StopCoroutine(activeLoadRoutine);
            activeWebRequest = null;
            activeLoadRoutine = null;
            isLoading = false;
            isPaused = false;
            endedNotified = true;
            startedClip = false;
            if (radioSource != null) { radioSource.Stop(); radioSource.clip = null; }
            if (loadedClip != null) { Destroy(loadedClip); loadedClip = null; }
            ResumeGameBGM();
            SafeInvoke(OnPlayStateChanged, false, nameof(OnPlayStateChanged));
        }

        /// <summary>Calla la radio un momento, sin detenerla ni cambiar el volumen que eligió el jugador.</summary>
        internal void Silenciar(bool callar)
        {
            if (radioSource != null) radioSource.mute = callar;
        }

        public void SetVolume(float vol)
        {
            radioVolume = Mathf.Clamp01(vol);
            if (radioSource != null) radioSource.volume = radioVolume;
            // F3 (L4_12): persistir el volumen de Radio Elqui sin tocar SaveData (R29).
            // Solo en ejecución real para no contaminar los tests EditMode con PlayerPrefs.
            if (Application.isPlaying)
            {
                PlayerPrefs.SetFloat(RadioVolumePrefsKey, radioVolume);
                PlayerPrefs.Save();
            }
        }

        /// <summary>
        /// En PC abre la carpeta local en el explorador. En Android/iOS una URL file:// no abre nada,
        /// asi que se informa la ruta por la UI de Radio para que el jugador copie sus canciones alli.
        /// </summary>
        public void OpenMusicFolder()
        {
            if (string.IsNullOrEmpty(musicDirectoryPath)) InitDirectory();
            string folder = musicDirectoryPath;
            if (string.IsNullOrEmpty(folder))
            {
                SafeInvoke(OnStatusMessage, "La carpeta de música no está disponible en este dispositivo.", nameof(OnStatusMessage));
                return;
            }

            if (Application.isMobilePlatform)
            {
                SafeInvoke(OnStatusMessage, "Copia tus canciones (.mp3/.wav/.ogg) en: " + folder, nameof(OnStatusMessage));
                return;
            }

            if (Directory.Exists(folder))
            {
                Application.OpenURL("file://" + folder.Replace('\\', '/'));
            }
            else
            {
                SafeInvoke(OnStatusMessage, "La carpeta de música aún no existe: " + folder, nameof(OnStatusMessage));
            }
        }

        private void PauseGameBGM()
        {
            AudioManager audio = AudioManager.ExistingInstance;
            if (audio != null && audio.musicSource != null && audio.musicSource.isPlaying)
            {
                audio.musicSource.Pause();
                pausedBgmByRadio = true;
            }
        }

        private void ResumeGameBGM()
        {
            // Si la cola se cancela durante la pausa, devolver el BGM al cerrar el menú.
            // F1: tampoco debe sonar mientras la app está en segundo plano.
            if (!pausedBgmByRadio || menuPaused || appSuspended) return;
            pausedBgmByRadio = false;
            AudioManager audio = AudioManager.ExistingInstance;
            if (audio != null) audio.ResumeMusic();
        }
    }
}
