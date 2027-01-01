using UnityEngine;
using System.Collections.Generic;
using VillaDelChef.Core;
using VillaDelChef.Save;
using VillaDelChef.Cooking;

namespace VillaDelChef.Managers
{
    public enum ServiceSfx
    {
        CustomerArrived,
        CustomerSeated,
        DishBurnt,
        DishServed,
        TipReceived,
        CustomerLeftHappy,
        CustomerLeftAngry,
        ParcelArrived,
        RestaurantOpened,
        RestaurantClosed
    }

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

        [Header("Audio Clips - Service SFX (opcionales, fallback Resources/SFX/sfx_{nombre})")]
        public AudioClip sfxCustomerArrived;
        public AudioClip sfxCustomerSeated;
        public AudioClip sfxDishBurnt;
        public AudioClip sfxDishServed;
        public AudioClip sfxTipReceived;
        public AudioClip sfxCustomerLeftHappy;
        public AudioClip sfxCustomerLeftAngry;
        public AudioClip sfxParcelArrived;
        public AudioClip sfxRestaurantOpened;
        public AudioClip sfxRestaurantClosed;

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
                    // Con lista de canciones, cambiar de escena no corta la que está sonando.
                    if (!_instance.HasPlaylist) _instance.PlayMusic(this.backgroundMusic);
                }

                StopOwnedDuplicateSources();

                bool isSharedObject = (transform.parent != null) || (GetComponents<MonoBehaviour>().Length > 1);
                if (isSharedObject || ContainsActiveSource(_instance.musicSource) ||
                    ContainsActiveSource(_instance.sfxSource) || ContainsActiveSource(_instance.pitchedSfxSource))
                {
                    if (Application.isPlaying) Destroy(this);
                    else DestroyImmediate(this);
                }
                else
                {
                    if (Application.isPlaying) Destroy(gameObject);
                    else DestroyImmediate(gameObject);
                }
            }
        }

        private bool ContainsActiveSource(AudioSource source) =>
            source != null && source.transform.IsChildOf(transform);

        private bool CanCleanSource(AudioSource source) =>
            source != null && (_instance == null || _instance == this ||
                (source != _instance.musicSource && source != _instance.sfxSource &&
                 source != _instance.pitchedSfxSource));

        private void StopOwnedDuplicateSources()
        {
            if (_instance == this) return;
            StopAndDisarmSource(musicSource);
            StopAndDisarmSource(sfxSource);
            StopAndDisarmSource(pitchedSfxSource);
        }

        private void StopAndDisarmSource(AudioSource source)
        {
            if (!CanCleanSource(source)) return;
            source.playOnAwake = false;
            source.Stop();
            source.clip = null;
        }

        private void CleanupAudioSourcesOnDestroy()
        {
            if (CanCleanSource(musicSource))
            {
                musicSource.Stop();
                musicSource.clip = null;
            }
            if (CanCleanSource(sfxSource))
            {
                sfxSource.Stop();
            }
            if (CanCleanSource(pitchedSfxSource))
            {
                pitchedSfxSource.Stop();
                if (Application.isPlaying) Destroy(pitchedSfxSource);
                else DestroyImmediate(pitchedSfxSource);
                pitchedSfxSource = null;
            }
        }

        private void OnDestroy()
        {
            UnregisterEvents();
            CleanupAudioSourcesOnDestroy();
            if (_instance != this) return;
            _instance = null;
            backgroundSuspended = false;
            MenuPaused = false;
            serviceSfxResourceCache.Clear();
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

        private const string VolumenGeneralPrefsKey = "VDC_VolumenGeneral";

        /// <summary>Volumen de todo el juego junto: música, radio, efectos y voces.</summary>
        public static float VolumenGeneral => Mathf.Clamp01(PlayerPrefs.GetFloat(VolumenGeneralPrefsKey, 1f));

        public static void FijarVolumenGeneral(float volumen)
        {
            PlayerPrefs.SetFloat(VolumenGeneralPrefsKey, Mathf.Clamp01(volumen));
            PlayerPrefs.Save();
            AudioListener.volume = VolumenGeneral;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void AplicarVolumenGeneral() => AudioListener.volume = VolumenGeneral;

        internal static bool MusicBlocked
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
            if (HasPlaylist)
            {
                if (musicSource != null && !musicSource.isPlaying) PlayNextSong();
                return;
            }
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
                playlistSongActive = false;
                musicSource.clip = clip;
                musicSource.loop = true;
                musicSource.Play();
            }
        }

        // ── Lista de canciones del restaurante (2026-12-25) ─────────────────────────
        // Antes sonaba un único bucle de 12 s sin fin. Ahora se turnan canciones completas
        // de Resources/Music/Restaurante, barajadas y con un respiro entre una y otra.
        private const string PlaylistFolder = "Music/Restaurante";
        private const float SilenceBetweenSongs = 4f;

        private AudioClip[] playlist;
        private readonly List<int> songBag = new List<int>();
        private int lastSong = -1;
        private bool playlistSongActive;
        private float silenceElapsed;

        internal bool HasPlaylist
        {
            get
            {
                if (playlist == null) playlist = Resources.LoadAll<AudioClip>(PlaylistFolder);
                return playlist.Length > 0;
            }
        }

        /// <summary>Saca la siguiente canción de la bolsa; no repite hasta haber pasado todas.</summary>
        internal static int DrawSong(List<int> bag, int count, int last)
        {
            if (count <= 0) return -1;
            if (bag.Count == 0)
            {
                for (int i = 0; i < count; i++) bag.Add(i);
            }
            int pick = Random.Range(0, bag.Count);
            // Al rellenar la bolsa, evita que la primera sea la que acaba de sonar.
            if (bag[pick] == last && bag.Count > 1) pick = (pick + 1) % bag.Count;
            int song = bag[pick];
            bag.RemoveAt(pick);
            return song;
        }

        private void PlayNextSong()
        {
            lastSong = DrawSong(songBag, playlist.Length, lastSong);
            musicSource.clip = playlist[lastSong];
            musicSource.loop = false;
            musicSource.Play();
            playlistSongActive = true;
            silenceElapsed = 0f;
        }

        private void Update()
        {
            if (!playlistSongActive || musicSource == null) return;
            if (musicSource.isPlaying)
            {
                silenceElapsed = 0f;
                return;
            }
            // Una canción pausada (radio, menú) conserva su posición; una terminada vuelve a 0.
            if (MusicBlocked || musicSource.timeSamples > 0) return;
            silenceElapsed += Time.unscaledDeltaTime;
            if (silenceElapsed >= SilenceBetweenSongs) PlayNextSong();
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
            GameEvents.OnCustomerArrived += HandleCustomerArrivedSFX;
            GameEvents.OnDishBurnt += HandleDishBurntSFX;
            GameEvents.OnDishDelivered += HandleDishDeliveredSFX;
            GameEvents.OnCustomerServed += HandleCustomerServedSFX;
            GameEvents.OnPhoneShopParcelClaimed += HandlePhoneShopParcelClaimedSFX;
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
            GameEvents.OnCustomerArrived -= HandleCustomerArrivedSFX;
            GameEvents.OnDishBurnt -= HandleDishBurntSFX;
            GameEvents.OnDishDelivered -= HandleDishDeliveredSFX;
            GameEvents.OnCustomerServed -= HandleCustomerServedSFX;
            GameEvents.OnPhoneShopParcelClaimed -= HandlePhoneShopParcelClaimedSFX;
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
        private void HandleCustomerArrivedSFX(object customer) => PlayServiceSfx(ServiceSfx.CustomerArrived);
        private void HandleDishBurntSFX(object station) => PlayServiceSfx(ServiceSfx.DishBurnt);
        private void HandleDishDeliveredSFX(object dishInstance, object table) => PlayServiceSfx(ServiceSfx.DishServed);
        private void HandleCustomerServedSFX(object customer, bool satisfied)
        {
            if (satisfied)
            {
                // Propina/cobro feliz: se disparan en el servicio satisfactorio (pago).
                PlayServiceSfx(ServiceSfx.TipReceived);
                PlayServiceSfx(ServiceSfx.CustomerLeftHappy);
            }
            else
            {
                PlayServiceSfx(ServiceSfx.CustomerLeftAngry);
            }
        }
        private void HandlePhoneShopParcelClaimedSFX(string itemID, int quantity) => PlayServiceSfx(ServiceSfx.ParcelArrived);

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

        private bool musicaMudaPorCero;
        private bool efectosMudosPorCero;

        /// <summary>En 0 % la fuente queda muda; al subir se quita solo ese silencio, no el que haya puesto otro sistema.</summary>
        private static void SilenciarPorCero(AudioSource fuente, float volumen, ref bool mudaPorCero)
        {
            if (volumen <= 0.0001f)
            {
                if (fuente.mute) return;
                fuente.mute = mudaPorCero = true;
            }
            else if (mudaPorCero)
            {
                fuente.mute = mudaPorCero = false;
            }
        }

        public void SetMusicVolume(float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            if (musicSource != null)
            {
                musicSource.volume = clamped;
                SilenciarPorCero(musicSource, clamped, ref musicaMudaPorCero);
            }
            // A6: todo cambio de volumen debe ensuciar el guardado para que el
            // autosave (SaveManager.cs:291-305) lo vuelque sin depender de cierres.
            SaveManager saveManager = SaveManager.Instance;
            if (saveManager != null)
            {
                if (saveManager.CurrentSave != null)
                {
                    saveManager.CurrentSave.musicVolume = clamped;
                }
                saveManager.MarkDirty();
            }
        }

        public void SetSFXVolume(float volume)
        {
            float clamped = Mathf.Clamp01(volume);
            if (sfxSource != null)
            {
                sfxSource.volume = clamped;
                SilenciarPorCero(sfxSource, clamped, ref efectosMudosPorCero);
            }
            SyncPitchedSFX();
            // A6: ídem SetMusicVolume.
            SaveManager saveManager = SaveManager.Instance;
            if (saveManager != null)
            {
                if (saveManager.CurrentSave != null)
                {
                    saveManager.CurrentSave.sfxVolume = clamped;
                }
                saveManager.MarkDirty();
            }
        }

        public static string GetServiceSfxResourceName(ServiceSfx tipo)
        {
            switch (tipo)
            {
                case ServiceSfx.CustomerArrived: return "sfx_customer_arrived";
                case ServiceSfx.CustomerSeated: return "sfx_customer_seated";
                case ServiceSfx.DishBurnt: return "sfx_dish_burnt";
                case ServiceSfx.DishServed: return "sfx_dish_served";
                case ServiceSfx.TipReceived: return "sfx_tip_received";
                case ServiceSfx.CustomerLeftHappy: return "sfx_customer_left_happy";
                case ServiceSfx.CustomerLeftAngry: return "sfx_customer_left_angry";
                case ServiceSfx.ParcelArrived: return "sfx_parcel_arrived";
                case ServiceSfx.RestaurantOpened: return "sfx_restaurant_opened";
                case ServiceSfx.RestaurantClosed: return "sfx_restaurant_closed";
                default: return null;
            }
        }

        private readonly Dictionary<ServiceSfx, AudioClip> serviceSfxResourceCache = new Dictionary<ServiceSfx, AudioClip>();
        public int ServiceSfxResourceLoadCount { get; private set; }

        public void PlayServiceSfx(ServiceSfx tipo)
        {
            if (PlaybackPaused) return;
            AudioClip clip = GetServiceSfxClip(tipo);
            if (clip == null)
            {
                clip = GetCachedServiceSfxResource(tipo);
            }

            if (clip == null) return;
            PlaySFX(clip);
        }

        private AudioClip GetCachedServiceSfxResource(ServiceSfx tipo)
        {
            if (serviceSfxResourceCache.TryGetValue(tipo, out AudioClip cached))
            {
                return cached;
            }

            AudioClip loaded = null;
            string resourceName = GetServiceSfxResourceName(tipo);
            if (!string.IsNullOrEmpty(resourceName))
            {
                ServiceSfxResourceLoadCount++;
                loaded = Resources.Load<AudioClip>("Audio/SFX/" + resourceName);
            }

            // Cachea también los ausentes (null) para no repetir Resources.Load.
            serviceSfxResourceCache[tipo] = loaded;
            return loaded;
        }

        private AudioClip GetServiceSfxClip(ServiceSfx tipo)
        {
            switch (tipo)
            {
                case ServiceSfx.CustomerArrived: return sfxCustomerArrived;
                case ServiceSfx.CustomerSeated: return sfxCustomerSeated;
                case ServiceSfx.DishBurnt: return sfxDishBurnt;
                case ServiceSfx.DishServed: return sfxDishServed;
                case ServiceSfx.TipReceived: return sfxTipReceived;
                case ServiceSfx.CustomerLeftHappy: return sfxCustomerLeftHappy;
                case ServiceSfx.CustomerLeftAngry: return sfxCustomerLeftAngry;
                case ServiceSfx.ParcelArrived: return sfxParcelArrived;
                case ServiceSfx.RestaurantOpened: return sfxRestaurantOpened;
                case ServiceSfx.RestaurantClosed: return sfxRestaurantClosed;
                default: return null;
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
