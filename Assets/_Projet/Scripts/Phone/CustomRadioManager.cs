using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;
using VillaDelChef.Managers;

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
            public AudioType audioType;
        }

        private readonly List<LocalTrack> playlist = new List<LocalTrack>();
        private AudioSource radioSource;
        private Coroutine activeLoadRoutine;
        private int currentTrackIndex = -1;
        private bool isScanning;
        private string musicDirectoryPath;
        private float radioVolume = 0.85f;

        public bool IsPlaying => radioSource != null && radioSource.isPlaying;
        public int TrackCount => playlist.Count;
        public int CurrentIndex => currentTrackIndex;
        public float Volume => radioVolume;
        public string MusicDirectory => musicDirectoryPath;

        public string CurrentTrackTitle
        {
            get
            {
                if (currentTrackIndex >= 0 && currentTrackIndex < playlist.Count)
                    return playlist[currentTrackIndex].title;
                return "Ninguna pista seleccionada";
            }
        }

        public event Action<string> OnTrackChanged;
        public event Action<bool> OnPlayStateChanged;
        public event Action<int> OnLibraryRescanned;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(this); return; }
            Instance = this;

            radioSource = gameObject.GetComponent<AudioSource>();
            if (radioSource == null) radioSource = gameObject.AddComponent<AudioSource>();
            radioSource.playOnAwake = false;
            radioSource.loop = false;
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
            // Auto avance de pista al terminar la cancion actual
            if (radioSource != null && radioSource.clip != null && !radioSource.isPlaying)
            {
                if (currentTrackIndex >= 0 && radioSource.time >= radioSource.clip.length - 0.2f)
                {
                    NextTrack();
                }
            }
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
            currentTrackIndex = index;
            LocalTrack track = playlist[index];

            if (activeWebRequest != null && !activeWebRequest.isDone)
            {
                try { activeWebRequest.Abort(); } catch {}
                activeWebRequest = null;
            }
            if (activeLoadRoutine != null) StopCoroutine(activeLoadRoutine);
            activeLoadRoutine = StartCoroutine(LoadAndPlayRoutine(track));
        }

        private IEnumerator LoadAndPlayRoutine(LocalTrack track)
        {
            string url = "file://" + track.filePath.Replace('\\', '/');
            using (UnityWebRequest uwr = UnityWebRequestMultimedia.GetAudioClip(url, track.audioType))
            {
                activeWebRequest = uwr;
                yield return uwr.SendWebRequest();
                activeWebRequest = null;

                if (uwr.result == UnityWebRequest.Result.Success)
                {
                    AudioClip clip = DownloadHandlerAudioClip.GetContent(uwr);
                    if (clip != null)
                    {
                        clip.name = track.title;
                        radioSource.clip = clip;
                        radioSource.time = 0;
                        radioSource.Play();

                        // Pausar la musica ambiental del juego para que no choquen
                        PauseGameBGM();

                        OnTrackChanged?.Invoke(track.title);
                        OnPlayStateChanged?.Invoke(true);
                    }
                }
                else
                {
                    Debug.LogWarning("[CustomRadioManager] No se pudo cargar la cancion: " + track.title + " | " + uwr.error);
                }
            }
            activeLoadRoutine = null;
        }

        public void TogglePlayPause()
        {
            if (radioSource == null) return;

            if (radioSource.isPlaying)
            {
                radioSource.Pause();
                OnPlayStateChanged?.Invoke(false);
            }
            else
            {
                if (radioSource.clip != null)
                {
                    radioSource.UnPause();
                    PauseGameBGM();
                    OnPlayStateChanged?.Invoke(true);
                }
                else if (playlist.Count > 0)
                {
                    PlayTrack(currentTrackIndex >= 0 ? currentTrackIndex : 0);
                }
            }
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
            if (radioSource != null && radioSource.isPlaying)
            {
                radioSource.Stop();
            }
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
            }
        }

        private void ResumeGameBGM()
        {
            AudioManager audio = AudioManager.Instance;
            if (audio != null && audio.musicSource != null && !audio.musicSource.isPlaying)
            {
                audio.musicSource.UnPause();
            }
        }
    }
}
