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
        public static CustomRadioManager Instance { get; private set; }

        public sealed class LocalTrack
        {
            public string title;
            public string filePath;
            public string audiusId;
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
        private bool endedNotified;
        private bool startedClip;
        private bool pausedBgmByRadio;
        private string unifiedTitle;
        private AudioClip loadedClip;
        private string musicDirectoryPath;
        private float radioVolume = 0.85f;
        private int playbackGeneration;

        public bool IsPlaying => radioSource != null && radioSource.isPlaying;
        public bool IsLoading => isLoading;
        public int TrackCount => playlist.Count;
        public int CurrentIndex => currentTrackIndex;
        public float Volume => radioVolume;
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

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;

            radioSource = gameObject.GetComponent<AudioSource>();
            if (radioSource == null) radioSource = gameObject.AddComponent<AudioSource>();
            radioSource.playOnAwake = false;
            radioSource.loop = false;
            radioSource.spatialBlend = 0f;
            radioSource.mute = false;
            radioSource.ignoreListenerPause = true;
            radioSource.priority = 0;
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
            ResumeGameBGM();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (radioSource == null || radioSource.clip == null || isLoading || isPaused || endedNotified || !startedClip || radioSource.isPlaying)
                return;
            startedClip = false;
            endedNotified = true;
            if (unifiedPlayback) OnUnifiedTrackEnded?.Invoke();
            else NextTrack();
        }

        private void InitDirectory()
        {
            try
            {
                musicDirectoryPath = Path.Combine(Application.persistentDataPath, "RadioLocal");
                if (!Directory.Exists(musicDirectoryPath))
                {
                    Directory.CreateDirectory(musicDirectoryPath);
                }

                string readme = Path.Combine(musicDirectoryPath, "LEEME_COMO_AGREGAR_MUSICA.txt");
                if (!File.Exists(readme))
                {
                    File.WriteAllText(readme,
                        "=======================================================\n" +
                        "VILLA DEL CHEF — RADIO PERSONALIZADA (ESTILO SELF RADIO)\n" +
                        "=======================================================\n\n" +
                        "¡Bienvenido a la radio local de Villa del Chef!\n\n" +
                        "Puedes agregar tus canciones favoritas directamente en esta carpeta\n" +
                        "para escucharlas dentro de tu restaurante sin necesitar conexion a internet ni servidores.\n\n" +
                        "FORMATOS SOPORTADOS:\n" +
                        "- .mp3 (Audio MPEG)\n" +
                        "- .wav (Audio Waveform)\n" +
                        "- .ogg (Audio Ogg Vorbis)\n\n" +
                        "INSTRUCCIONES:\n" +
                        "1. Copia o arrastra tus archivos de musica (.mp3, .wav, .ogg) a esta carpeta.\n" +
                        "2. En el juego, abre el Telefono -> MUSICA -> RADIO PERSONALIZADA.\n" +
                        "3. Toca el boton 'REESCANEAR CARPETA'.\n" +
                        "4. ¡Selecciona cualquier pista o presiona PLAY para escuchar tu musica!\n\n" +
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
                    string[] files = Directory.GetFiles(musicDirectoryPath, "*.*", SearchOption.TopDirectoryOnly);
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
                OnLibraryRescanned?.Invoke(playlist.Count);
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

        /// <summary>Entrada unica de la Radio Elqui para archivos locales y Audius.</summary>
        public void PlayUnifiedTrack(VillaMusicTrack music)
        {
            if (music == null) return;
            if (!MusicRightsPolicy.CanPlay(music))
            {
                OnPlaybackError?.Invoke("La fuente no autoriza audio reproducible para esta pista");
                return;
            }
            AudioType type = AudioType.UNKNOWN;
            string path = music.localPath;
            string audiusId = null;
            if (music.provider == "audius")
            {
                if (string.IsNullOrEmpty(music.id)) return;
                type = AudioType.MPEG;
                audiusId = music.id;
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
                OnPlaybackError?.Invoke("Formato de audio no compatible");
                return;
            }
            unifiedPlayback = true;
            unifiedTitle = music.title;
            currentTrackIndex = -1;
            StartLoad(new LocalTrack { title = music.title, filePath = path, audiusId = audiusId, audioType = type });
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
            string url;
            if (!string.IsNullOrEmpty(track.audiusId))
                url = "https://api.audius.co/v1/tracks/" + UnityWebRequest.EscapeURL(track.audiusId) + "/stream";
            else if (!string.IsNullOrEmpty(track.filePath) && File.Exists(track.filePath))
                url = new UriBuilder(Uri.UriSchemeFile, "", -1, Path.GetFullPath(track.filePath)).Uri.AbsoluteUri;
            else
            {
                isLoading = false;
                ResumeGameBGM();
                OnPlaybackError?.Invoke("Archivo musical no encontrado");
                yield break;
            }
            using (UnityWebRequest uwr = UnityWebRequestMultimedia.GetAudioClip(url, track.audioType))
            {
                activeWebRequest = uwr;
                if (uwr.downloadHandler is DownloadHandlerAudioClip audioHandler)
                    audioHandler.streamAudio = true;
                uwr.timeout = 30;
                yield return uwr.SendWebRequest();
                if (generation != playbackGeneration) yield break;
                activeWebRequest = null;
                isLoading = false;
                if (uwr.result == UnityWebRequest.Result.Success)
                {
                    AudioClip clip = DownloadHandlerAudioClip.GetContent(uwr);
                    if (clip != null)
                    {
                        clip.name = track.title;
                        loadedClip = clip;
                        radioSource.clip = clip;
                        radioSource.time = 0;
                        radioSource.volume = Mathf.Max(0.05f, radioVolume);
                        radioSource.Play();
                        startedClip = radioSource.isPlaying;
                        if (startedClip)
                        {
                            PauseGameBGM();
                            OnTrackChanged?.Invoke(track.title);
                            OnPlayStateChanged?.Invoke(true);
                        }
                        else
                        {
                            ResumeGameBGM();
                            OnPlaybackError?.Invoke("El dispositivo no pudo iniciar la salida de audio");
                        }
                    }
                    else { ResumeGameBGM(); OnPlaybackError?.Invoke("Audio devuelto no es compatible con Unity"); }
                }
                else
                {
                    Debug.LogWarning("[RadioElqui] No se pudo cargar: " + track.title + " | " + uwr.error);
                    ResumeGameBGM();
                    OnPlaybackError?.Invoke("Pista no disponible o formato no compatible");
                }
            }
            activeLoadRoutine = null;
        }

        public void TogglePlayPause()
        {
            if (radioSource == null || isLoading) return;
            if (radioSource.isPlaying)
            {
                isPaused = true;
                radioSource.Pause();
                OnPlayStateChanged?.Invoke(false);
            }
            else if (radioSource.clip != null)
            {
                isPaused = false;
                radioSource.UnPause();
                PauseGameBGM();
                OnPlayStateChanged?.Invoke(true);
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
            OnPlayStateChanged?.Invoke(false);
        }

        public void SetVolume(float vol)
        {
            radioVolume = Mathf.Clamp01(vol);
            if (radioSource != null) radioSource.volume = radioVolume;
        }

        public void OpenMusicFolder()
        {
            if (!string.IsNullOrEmpty(musicDirectoryPath) && Directory.Exists(musicDirectoryPath))
            {
                Application.OpenURL("file://" + musicDirectoryPath.Replace('\\', '/'));
            }
        }

        private void PauseGameBGM()
        {
            AudioManager audio = AudioManager.Instance;
            if (audio != null && audio.musicSource != null && audio.musicSource.isPlaying)
            {
                audio.musicSource.Pause();
                pausedBgmByRadio = true;
            }
        }

        private void ResumeGameBGM()
        {
            if (!pausedBgmByRadio) return;
            pausedBgmByRadio = false;
            AudioManager audio = AudioManager.Instance;
            if (audio != null && audio.musicSource != null && !audio.musicSource.isPlaying)
                audio.musicSource.UnPause();
        }
    }
}
