using UnityEngine;
using System.Collections.Generic;
using VillaDelChef.Core;
using VillaDelChef.Save;
using VillaDelChef.Cooking;

namespace VillaDelChef.Managers
{
    public class AudioManager : MonoBehaviour
    {
        private static AudioManager _instance;
        public static AudioManager Instance
        {
            get
            {
                if (_instance == null)
                {
#if UNITY_2023_1_OR_NEWER
                    _instance = FindAnyObjectByType<AudioManager>();
#else
                    _instance = FindObjectOfType<AudioManager>();
#endif
                    if (_instance == null)
                    {
                        var go = new GameObject("AudioManager");
                        _instance = go.AddComponent<AudioManager>();
                    }
                }
                return _instance;
            }
            private set => _instance = value;
        }

        /// <summary>
        /// Devuelve el AudioManager registrado (singleton) o, si aún no fue registrado,
        /// el primero presente en escena, sin crear GameObjects nuevos.
        /// Necesario en EditMode (donde Awake no corre) y para no depender de un
        /// FindAnyObjectByType que pueda devolver otra instancia distinta a la activa.
        /// </summary>
        public static AudioManager ExistingInstance
        {
            get
            {
                if (_instance != null) return _instance;
                return FindAnyObjectByType<AudioManager>(FindObjectsInactive.Include);
            }
        }

        [Header("Audio Sources")]
        public AudioSource musicSource;
        public AudioSource sfxSource;

        [Header("Audio Clips - Gameplay")]
        public AudioClip backgroundMusic;
        public AudioClip coinSFX;
        public AudioClip cookingSFX;
        public AudioClip harvestSFX;
        public AudioClip dishReadySFX;
        public AudioClip levelUpSFX;
        public AudioClip buttonClickSFX;
        public AudioClip doorOpenSFX;
        public AudioClip doorCloseSFX;
        public AudioClip touchPopSFX;
        public AudioClip microwaveHumSFX;
        public AudioClip ovenFlameSFX;

        [Header("Audio Clips - Ambient Events (Día/Noche)")]
        public AudioClip dawnChorusClip;      // Amanecer: canto de pájaros
        public AudioClip dayStartClip;         // Inicio día: campanas suaves
        public AudioClip noonBellsClip;        // Mediodía: campanas
        public AudioClip sunsetCallClip;       // Atardecer: llamado
        public AudioClip nightFallClip;        // Caída noche: grillos/buho
        public AudioClip nightDeepClip;        // Noche profunda: ambiente

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                if (Application.isPlaying)
                    DontDestroyOnLoad(gameObject);
                if (musicSource == null) musicSource = gameObject.AddComponent<AudioSource>();
                if (sfxSource == null) sfxSource = gameObject.AddComponent<AudioSource>();
                AutoResolveClips();
                // F10: las escenas serializan estos AudioSource con playOnAwake = 1 y clip = null.
                DisablePlayOnAwakeWithoutClip(musicSource);
                DisablePlayOnAwakeWithoutClip(sfxSource);
            }
            else if (_instance != this)
            {
                // A20: Copiar clips no nulos de la nueva escena hacia el singleton persistente
                if (_instance.backgroundMusic == null && this.backgroundMusic != null) _instance.backgroundMusic = this.backgroundMusic;
                if (_instance.coinSFX == null && this.coinSFX != null) _instance.coinSFX = this.coinSFX;
                if (_instance.cookingSFX == null && this.cookingSFX != null) _instance.cookingSFX = this.cookingSFX;
                if (_instance.harvestSFX == null && this.harvestSFX != null) _instance.harvestSFX = this.harvestSFX;
                if (_instance.dishReadySFX == null && this.dishReadySFX != null) _instance.dishReadySFX = this.dishReadySFX;
                if (_instance.levelUpSFX == null && this.levelUpSFX != null) _instance.levelUpSFX = this.levelUpSFX;
                if (_instance.buttonClickSFX == null && this.buttonClickSFX != null) _instance.buttonClickSFX = this.buttonClickSFX;
                if (_instance.doorOpenSFX == null && this.doorOpenSFX != null) _instance.doorOpenSFX = this.doorOpenSFX;
                if (_instance.doorCloseSFX == null && this.doorCloseSFX != null) _instance.doorCloseSFX = this.doorCloseSFX;
                if (_instance.touchPopSFX == null && this.touchPopSFX != null) _instance.touchPopSFX = this.touchPopSFX;
                if (_instance.microwaveHumSFX == null && this.microwaveHumSFX != null) _instance.microwaveHumSFX = this.microwaveHumSFX;
                if (_instance.ovenFlameSFX == null && this.ovenFlameSFX != null) _instance.ovenFlameSFX = this.ovenFlameSFX;

                if (this.backgroundMusic != null && this.backgroundMusic != _instance.backgroundMusic)
                {
                    _instance.backgroundMusic = this.backgroundMusic;
                    _instance.PlayMusic(this.backgroundMusic);
                }

                bool isSharedObject = (transform.parent != null) || (GetComponents<MonoBehaviour>().Length > 1);
                if (isSharedObject)
                {
                    Destroy(this);
                }
                else
                {
                    Destroy(gameObject);
                }
            }
        }

        private void OnDestroy()
        {
            UnregisterEvents();
            if (_instance != this) return;
            _instance = null;
            backgroundSuspended = false;
            MenuPaused = false;
            var radio = VillaDelChef.Phone.CustomRadioManager.Instance;
            if (radio != null)
            {
                radio.SetMenuPaused(false);
                radio.SetAppSuspended(false);
            }
        }

        /// <summary>
        /// F10: la escena del restaurante trae los AudioSource del AudioManager con
        /// playOnAwake = 1 y clip = null. Se desactiva por código para que no queden
        /// fuentes armadas para reproducir sin contenido.
        /// </summary>
        private static void DisablePlayOnAwakeWithoutClip(AudioSource source)
        {
            if (source != null && source.clip == null) source.playOnAwake = false;
        }

        // ── F1: audio en segundo plano (Android/iOS) ────────────────────────────────
        // Al enviar la app a segundo plano se pausa TODO el audio: el AudioListener
        // (música, SFX de estaciones, puertas, ambientes y objetos) y la Radio Elqui,
        // que es inmune al listener (ignoreListenerPause = true) y se pausa aparte.
        // Al volver solo se reanuda si el menú de pausa no está abierto (F1 + F9).

        private static bool backgroundSuspended;

        /// <summary>
        /// Pausa del menú de pausa (PauseMenuUI). Mientras esté activa, volver del
        /// segundo plano NO reanuda música ni efectos.
        /// </summary>
        private static bool menuPaused;
        public static bool MenuPaused
        {
            get => menuPaused;
            set
            {
                menuPaused = value;
                AudioListener.pause = PlaybackPaused;
            }
        }

        internal static bool PlaybackPaused => backgroundSuspended || MenuPaused;
        internal static bool BackgroundSuspended => backgroundSuspended;

        private readonly AppInterruption interruption = new AppInterruption();

        private void OnApplicationPause(bool pauseStatus)
        {
            interruption.SetPause(pauseStatus);
            ApplyInterruption();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            // En escritorio el foco se pierde al cambiar de ventana (alt-tab) y silenciar
            // allí no es deseado: este canal solo actúa en móvil.
            if (!Application.isMobilePlatform) return;
            interruption.SetFocus(hasFocus);
            ApplyInterruption();
        }

        private void ApplyInterruption()
        {
            if (interruption.Suspended) SuspendAudioForBackground();
            else ResumeAudioFromBackground();
        }

        public void SuspendAudioForBackground()
        {
            if (backgroundSuspended) return;
            backgroundSuspended = true;
            AudioListener.pause = true;
            PauseMusic();
            PauseSFX();
            VillaDelChef.Phone.CustomRadioManager radio = VillaDelChef.Phone.CustomRadioManager.Instance;
            if (radio != null) radio.SetAppSuspended(true);
        }

        public void ResumeAudioFromBackground()
        {
            if (!backgroundSuspended) return;
            backgroundSuspended = false;
            AudioListener.pause = PlaybackPaused;
            VillaDelChef.Phone.CustomRadioManager radio = VillaDelChef.Phone.CustomRadioManager.Instance;
            if (radio != null) radio.SetAppSuspended(false);

            if (MenuPaused)
            {
                // La pausa del menú sigue vigente: el listener no debe devolver el audio.
                PauseMusic();
                PauseSFX();
                return;
            }

            ResumeMusic();
            ResumeSFX();
        }

        public void AutoResolveClips()
        {
            if (coinSFX == null) coinSFX = Resources.Load<AudioClip>("SFX/coin_clink");
            if (cookingSFX == null) cookingSFX = Resources.Load<AudioClip>("SFX/cooking_sizzle");
            if (harvestSFX == null) harvestSFX = Resources.Load<AudioClip>("SFX/crop_harvest");
            if (dishReadySFX == null) dishReadySFX = Resources.Load<AudioClip>("SFX/dish_ready");
            if (levelUpSFX == null) levelUpSFX = Resources.Load<AudioClip>("SFX/level_up");
            if (buttonClickSFX == null) buttonClickSFX = Resources.Load<AudioClip>("SFX/button_click");
            if (doorOpenSFX == null) doorOpenSFX = Resources.Load<AudioClip>("SFX/door_open");
            if (doorCloseSFX == null) doorCloseSFX = Resources.Load<AudioClip>("SFX/door_close");
            if (touchPopSFX == null) touchPopSFX = Resources.Load<AudioClip>("SFX/touch_pop");
#if UNITY_EDITOR
            if (touchPopSFX == null)
                touchPopSFX = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/SFX/touch_pop.wav");
#endif
            if (microwaveHumSFX == null) microwaveHumSFX = Resources.Load<AudioClip>("SFX/microwave_hum");
            if (ovenFlameSFX == null) ovenFlameSFX = Resources.Load<AudioClip>("SFX/oven_flame");

            // F8 (L4_12): cableado de los 6 eventos ambientales día/noche. Los clips aún
            // deben añadirse a Resources/SFX/ con estos nombres; mientras no existan,
            // Resources.Load devuelve null y PlayAmbientEvent sigue siendo inocuo.
            if (dawnChorusClip == null) dawnChorusClip = Resources.Load<AudioClip>("SFX/dawn_chorus");
            if (dayStartClip == null) dayStartClip = Resources.Load<AudioClip>("SFX/day_start");
            if (noonBellsClip == null) noonBellsClip = Resources.Load<AudioClip>("SFX/noon_bells");
            if (sunsetCallClip == null) sunsetCallClip = Resources.Load<AudioClip>("SFX/sunset_call");
            if (nightFallClip == null) nightFallClip = Resources.Load<AudioClip>("SFX/night_fall");
            if (nightDeepClip == null) nightDeepClip = Resources.Load<AudioClip>("SFX/night_deep");

            // F11 (L4_12): respaldo del BGM para aperturas directas de 03_Prologue, cuya
            // escena trae el AudioManager con backgroundMusic nulo (sin tocar la escena).
            if (backgroundMusic == null)
            {
                backgroundMusic = Resources.Load<AudioClip>("Music/cozy_restaurant_bgm");
#if UNITY_EDITOR
                if (backgroundMusic == null)
                {
                    backgroundMusic = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/Music/cozy_restaurant_bgm.wav");
                }
#endif
            }
        }

        private const string MusicVolumePrefsKey = "VDC_MusicVolume";
        private const string SfxVolumePrefsKey = "VDC_SfxVolume";

        private void Start()
        {
            // A1: SaveData.musicVolume/sfxVolume es la única fuente de verdad de volumen.
            // PlayerPrefs solo se usa como legado: si SaveData aún está en su valor por
            // defecto (1f, SaveData.cs:393-394) y existe la clave del teléfono, se migra
            // una sola vez a SaveData; en cualquier otro caso se ignora (y se borra) la
            // clave antigua para que nunca pise un ajuste posterior del menú/teléfono.
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveData save = SaveManager.Instance.CurrentSave;
                SetMusicVolume(ResolveInitialVolume(save.musicVolume, MusicVolumePrefsKey));
                SetSFXVolume(ResolveInitialVolume(save.sfxVolume, SfxVolumePrefsKey));
            }
            else
            {
                // Sin SaveData disponible aún: degradación legacy, PlayerPrefs manda
                // solo esta vez sobre las fuentes (comportamiento previo a A1).
                if (PlayerPrefs.HasKey(MusicVolumePrefsKey))
                {
                    SetMusicVolume(Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumePrefsKey, 1f)));
                }
                if (PlayerPrefs.HasKey(SfxVolumePrefsKey))
                {
                    SetSFXVolume(Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumePrefsKey, 1f)));
                }
            }

            EnsureMusicPlaying();
            RegisterEvents();
        }

        /// <summary>
        /// A1 (migración única): devuelve el volumen inicial de un canal.
        /// Migra PlayerPrefs -> SaveData solo si SaveData sigue en el defecto 1f
        /// (todavía no guardado por el jugador); si SaveData ya tiene un valor del
        /// jugador, gana SaveData. En ambos casos la clave legacy se consume
        /// (DeleteKey + Save) para que no resucite en arranques siguientes.
        /// </summary>
        private static float ResolveInitialVolume(float savedVolume, string prefsKey)
        {
            if (!PlayerPrefs.HasKey(prefsKey))
                return savedVolume;

            float migratedVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(prefsKey, 1f));
            PlayerPrefs.DeleteKey(prefsKey);
            PlayerPrefs.Save();

            return Mathf.Approximately(savedVolume, 1f) ? migratedVolume : savedVolume;
        }

        private static bool MusicBlocked
        {
            get
            {
                var radio = VillaDelChef.Phone.CustomRadioManager.Instance;
                return PlaybackPaused || (radio != null && radio.BlocksGameMusic);
            }
        }

        public void EnsureMusicPlaying()
        {
            if (MusicBlocked) return;
            if (musicSource != null && backgroundMusic != null && !musicSource.isPlaying)
            {
                musicSource.clip = backgroundMusic;
                musicSource.loop = true;
                musicSource.Play();
            }
        }

        public void PlayMusic(AudioClip clip)
        {
            if (MusicBlocked) return;
            if (musicSource == null) return;
            if (clip != null)
            {
                if (musicSource.clip == clip && musicSource.isPlaying) return;
                musicSource.clip = clip;
                musicSource.loop = true;
                musicSource.Play();
            }
        }

        public void PauseMusic()
        {
            if (musicSource != null) musicSource.Pause();
        }

        public void ResumeMusic()
        {
            if (MusicBlocked) return;
            if (musicSource != null && musicSource.clip != null)
            {
                musicSource.UnPause();
            }
        }

        /// <summary>F2: la pausa del menú también detiene los efectos ya lanzados.</summary>
        public void PauseSFX()
        {
            if (sfxSource != null) sfxSource.Pause();
            if (pitchedSfxSource != null) pitchedSfxSource.Pause();
        }

        /// <summary>F2: reanuda los efectos detenidos por la pausa del menú.</summary>
        public void ResumeSFX()
        {
            if (PlaybackPaused) return;
            if (sfxSource != null) sfxSource.UnPause();
            if (pitchedSfxSource != null) pitchedSfxSource.UnPause();
        }

        public bool IsMusicPlaying => musicSource != null && musicSource.isPlaying;

        private bool eventsRegistered;

        private void RegisterEvents()
        {
            if (eventsRegistered) return;
            GameEvents.OnCoinsChanged += HandleCoinsChangedSFX;
            GameEvents.OnCropHarvested += HandleCropHarvestedSFX;
            GameEvents.OnDishReady += HandleDishReadySFX;
            GameEvents.OnLevelUp += HandleLevelUpSFX;
            GameEvents.OnCookingStarted += HandleCookingStartedSFX;
            GameEvents.OnBuildModeToggled += HandleBuildModeToggledSFX;
            eventsRegistered = true;
        }

        private void UnregisterEvents()
        {
            if (!eventsRegistered) return;
            GameEvents.OnCoinsChanged -= HandleCoinsChangedSFX;
            GameEvents.OnCropHarvested -= HandleCropHarvestedSFX;
            GameEvents.OnDishReady -= HandleDishReadySFX;
            GameEvents.OnLevelUp -= HandleLevelUpSFX;
            GameEvents.OnCookingStarted -= HandleCookingStartedSFX;
            GameEvents.OnBuildModeToggled -= HandleBuildModeToggledSFX;
            eventsRegistered = false;
        }

        private float lastDishReadySfxTime = -1f;
        private float lastLevelUpSfxTime = -1f;

        private void HandleCoinsChangedSFX(int coins) => PlayCoin();
        private void HandleCropHarvestedSFX(object plot, VillaDelChef.ScriptableObjects.CropSO crop, int amount) => PlaySFX(harvestSFX);
        private void HandleDishReadySFX(object dish) => PlayDishReady();
        private void HandleLevelUpSFX(int lvl) => PlayLevelUp();
        private void HandleCookingStartedSFX(object st, VillaDelChef.ScriptableObjects.RecipeSO rec) => PlayCookingForStation(st as CookingStation);
        private void HandleBuildModeToggledSFX(bool bm) => PlaySFX(buttonClickSFX);

        public void PlaySFX(AudioClip clip, float volume = 1f)
        {
            // Durante pausa de menú/fondo el AudioListener ya silencia las fuentes;
            // evitamos además encolar one-shots que sonarían al reanudar.
            if (PlaybackPaused) return;
            PlaySFXInternal(clip, volume);
        }

        private void PlaySFXInternal(AudioClip clip, float volume)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip, volume);
            }
        }

        // F5 (L4_12): fuente auxiliar para micro-variación de tono. PlayOneShot no
        // admite pitch por llamada y cambiar el pitch del sfxSource principal
        // alteraría también los efectos que ya están sonando, así que los SFX con
        // pitch usan su propia fuente 2D (respeta AudioListener.pause y el volumen).
        private AudioSource pitchedSfxSource;

        /// <summary>
        /// F5 (L4_12): variante opcional de <see cref="PlaySFX(AudioClip, float)"/> con
        /// pitch. Con pitch ≈ 1 delega en el camino original, sin cambios de conducta.
        /// </summary>
        public void PlaySFX(AudioClip clip, float volume, float pitch)
        {
            if (Mathf.Approximately(pitch, 1f))
            {
                PlaySFX(clip, volume);
                return;
            }
            if (PlaybackPaused) return;
            if (clip == null || sfxSource == null) return;

            if (pitchedSfxSource == null)
            {
                pitchedSfxSource = gameObject.AddComponent<AudioSource>();
                pitchedSfxSource.playOnAwake = false;
                pitchedSfxSource.loop = false;
                pitchedSfxSource.spatialBlend = 0f;
                pitchedSfxSource.ignoreListenerPause = false;
            }

            // Mismo volumen de canal que sfxSource: el pitch no evade el ajuste de Efectos.
            SyncPitchedSFX();
            pitchedSfxSource.pitch = Mathf.Clamp(pitch, 0.5f, 2f);
            pitchedSfxSource.PlayOneShot(clip, volume);
        }

        private void SyncPitchedSFX()
        {
            if (pitchedSfxSource == null || sfxSource == null) return;
            pitchedSfxSource.volume = sfxSource.volume;
            pitchedSfxSource.mute = sfxSource.mute;
        }

        private void LateUpdate()
        {
            // El canal público permite cambiar mute directamente durante un one-shot.
            if (pitchedSfxSource != null && sfxSource != null && pitchedSfxSource.mute != sfxSource.mute)
                pitchedSfxSource.mute = sfxSource.mute;
        }

        private float lastButtonClickTime = -1f;

        public void PlayButtonClick()
        {
            if (Time.unscaledTime - lastButtonClickTime < 0.05f) return;
            lastButtonClickTime = Time.unscaledTime;
            PlaySFXInternal(buttonClickSFX, 1f);
        }

        private int lastCoinFrame = -1;

        public void PlayCoin()
        {
            // El saldo, el bono de nivel y el aviso de cobro pueden coincidir.
            if (lastCoinFrame == Time.frameCount) return;
            lastCoinFrame = Time.frameCount;
            PlaySFX(coinSFX);
        }

        public void PlayLevelUp()
        {
            if (Time.unscaledTime - lastLevelUpSfxTime < 0.15f) return;
            lastLevelUpSfxTime = Time.unscaledTime;
            PlaySFX(levelUpSFX);
        }

        public void PlayHarvest()
        {
            PlaySFX(harvestSFX);
        }

        public void PlayDishReady()
        {
            if (Time.unscaledTime - lastDishReadySfxTime < 0.15f) return;
            lastDishReadySfxTime = Time.unscaledTime;
            PlaySFX(dishReadySFX);
        }

        public void PlayCooking()
        {
            PlaySFX(cookingSFX);
        }

        public void PlayCookingForStation(CookingStation station, float volume = 1f)
        {
            string id = (station != null ? (station.furnitureData != null ? station.furnitureData.furnitureID : null) : null) ?? (station != null ? (station.stationData != null ? station.stationData.stationID : null) : null) ?? (station != null ? station.stationType.ToString() : null) ?? "";
            if (!string.IsNullOrEmpty(id))
            {
                id = id.ToLowerInvariant();
                if (id.Contains("microondas") && microwaveHumSFX != null)
                {
                    PlaySFX(microwaveHumSFX, volume);
                    return;
                }
                if (id.Contains("horno") && ovenFlameSFX != null)
                {
                    PlaySFX(ovenFlameSFX, volume);
                    return;
                }
            }
            PlaySFX(cookingSFX, volume);
        }

        public void PlayDoorOpen(float volume = 0.9f, float pitch = 1f) => PlaySFX(doorOpenSFX, volume, pitch);
        public void PlayDoorClose(float volume = 0.8f, float pitch = 1f) => PlaySFX(doorCloseSFX, volume, pitch);
        public void PlayTouchPop(float volume = 0.45f, float pitch = 1f) => PlaySFX(touchPopSFX, volume, pitch);
        public void PlayMicrowave(float volume = 1f) => PlaySFX(microwaveHumSFX != null ? microwaveHumSFX : cookingSFX, volume);
        public void PlayOven(float volume = 1f) => PlaySFX(ovenFlameSFX != null ? ovenFlameSFX : cookingSFX, volume);

        public void SetMusicVolume(float volume)
        {
            if (musicSource != null) musicSource.volume = volume;
            // A6: todo cambio de volumen debe ensuciar el guardado para que el
            // autosave (SaveManager.cs:291-305) lo vuelque sin depender de cierres.
            SaveManager saveManager = SaveManager.Instance;
            if (saveManager != null)
            {
                if (saveManager.CurrentSave != null)
                {
                    saveManager.CurrentSave.musicVolume = volume;
                }
                saveManager.MarkDirty();
            }
        }

        public void SetSFXVolume(float volume)
        {
            if (sfxSource != null) sfxSource.volume = volume;
            SyncPitchedSFX();
            // A6: ídem SetMusicVolume.
            SaveManager saveManager = SaveManager.Instance;
            if (saveManager != null)
            {
                if (saveManager.CurrentSave != null)
                {
                    saveManager.CurrentSave.sfxVolume = volume;
                }
                saveManager.MarkDirty();
            }
        }

        public void PlayAmbientEvent(string eventName)
        {
            AudioClip clip = null;
            float volume = 0.3f;

            switch (eventName)
            {
                case "DawnChorus":
                    clip = dawnChorusClip;
                    volume = 0.25f;
                    break;
                case "DayStart":
                    clip = dayStartClip;
                    volume = 0.2f;
                    break;
                case "NoonBells":
                    clip = noonBellsClip;
                    volume = 0.3f;
                    break;
                case "SunsetCall":
                    clip = sunsetCallClip;
                    volume = 0.25f;
                    break;
                case "NightFall":
                    clip = nightFallClip;
                    volume = 0.3f;
                    break;
                case "NightDeep":
                    clip = nightDeepClip;
                    volume = 0.2f;
                    break;
            }

            if (clip != null)
            {
                PlaySFX(clip, volume);
            }
        }
    }
}
