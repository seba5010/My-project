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
            if (_instance == this) _instance = null;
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
            if (microwaveHumSFX == null) microwaveHumSFX = Resources.Load<AudioClip>("SFX/microwave_hum");
            if (ovenFlameSFX == null) ovenFlameSFX = Resources.Load<AudioClip>("SFX/oven_flame");
        }

        private void Start()
        {
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SetMusicVolume(SaveManager.Instance.CurrentSave.musicVolume);
                SetSFXVolume(SaveManager.Instance.CurrentSave.sfxVolume);
            }

            if (PlayerPrefs.HasKey("VDC_MusicVolume"))
            {
                SetMusicVolume(Mathf.Clamp01(PlayerPrefs.GetFloat("VDC_MusicVolume", 1f)));
            }
            if (PlayerPrefs.HasKey("VDC_SfxVolume"))
            {
                SetSFXVolume(Mathf.Clamp01(PlayerPrefs.GetFloat("VDC_SfxVolume", 1f)));
            }

            EnsureMusicPlaying();
            RegisterEvents();
        }

        public void EnsureMusicPlaying()
        {
            if (VillaDelChef.Phone.CustomRadioManager.Instance != null &&
                (VillaDelChef.Phone.CustomRadioManager.Instance.IsPlaying ||
                 VillaDelChef.Phone.CustomRadioManager.Instance.IsLoading)) return;
            if (musicSource != null && backgroundMusic != null && !musicSource.isPlaying)
            {
                musicSource.clip = backgroundMusic;
                musicSource.loop = true;
                musicSource.Play();
            }
        }

        public void PlayMusic(AudioClip clip)
        {
            if (VillaDelChef.Phone.CustomRadioManager.Instance != null &&
                (VillaDelChef.Phone.CustomRadioManager.Instance.IsPlaying ||
                 VillaDelChef.Phone.CustomRadioManager.Instance.IsLoading)) return;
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
            if (musicSource != null && musicSource.isPlaying)
            {
                musicSource.Pause();
            }
        }

        public void ResumeMusic()
        {
            if (VillaDelChef.Phone.CustomRadioManager.Instance != null &&
                (VillaDelChef.Phone.CustomRadioManager.Instance.IsPlaying ||
                 VillaDelChef.Phone.CustomRadioManager.Instance.IsLoading)) return;
            if (musicSource != null && !musicSource.isPlaying && musicSource.clip != null)
            {
                musicSource.UnPause();
            }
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

        private void HandleCoinsChangedSFX(int coins) => PlaySFX(coinSFX);
        private void HandleCropHarvestedSFX(object plot, VillaDelChef.ScriptableObjects.CropSO crop, int amount) => PlaySFX(harvestSFX);
        private void HandleDishReadySFX(object dish) => PlaySFX(dishReadySFX);
        private void HandleLevelUpSFX(int lvl) => PlaySFX(levelUpSFX);
        private void HandleCookingStartedSFX(object st, VillaDelChef.ScriptableObjects.RecipeSO rec) => PlayCookingForStation(st as CookingStation);
        private void HandleBuildModeToggledSFX(bool bm) => PlaySFX(buttonClickSFX);

        public void PlaySFX(AudioClip clip, float volume = 1f)
        {
            if (sfxSource != null && clip != null)
            {
                sfxSource.PlayOneShot(clip, volume);
            }
        }

        private float lastButtonClickTime = -1f;

        public void PlayButtonClick()
        {
            if (Time.unscaledTime - lastButtonClickTime < 0.05f) return;
            lastButtonClickTime = Time.unscaledTime;
            PlaySFX(buttonClickSFX);
        }

        public void PlayCoin()
        {
            PlaySFX(coinSFX);
        }

        public void PlayLevelUp()
        {
            PlaySFX(levelUpSFX);
        }

        public void PlayHarvest()
        {
            PlaySFX(harvestSFX);
        }

        public void PlayDishReady()
        {
            PlaySFX(dishReadySFX);
        }

        public void PlayCooking()
        {
            PlaySFX(cookingSFX);
        }

        public void PlayCookingForStation(CookingStation station, float volume = 1f)
        {
            string id = station?.furnitureData?.furnitureID ?? station?.stationData?.stationID ?? station?.stationType.ToString() ?? "";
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

        public void PlayDoorOpen(float volume = 0.9f) => PlaySFX(doorOpenSFX, volume);
        public void PlayDoorClose(float volume = 0.8f) => PlaySFX(doorCloseSFX, volume);
        public void PlayTouchPop(float volume = 0.45f) => PlaySFX(touchPopSFX, volume);
        public void PlayMicrowave(float volume = 1f) => PlaySFX(microwaveHumSFX != null ? microwaveHumSFX : cookingSFX, volume);
        public void PlayOven(float volume = 1f) => PlaySFX(ovenFlameSFX != null ? ovenFlameSFX : cookingSFX, volume);

        public void SetMusicVolume(float volume)
        {
            if (musicSource != null) musicSource.volume = volume;
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.musicVolume = volume;
            }
        }

        public void SetSFXVolume(float volume)
        {
            if (sfxSource != null) sfxSource.volume = volume;
            if (SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null)
            {
                SaveManager.Instance.CurrentSave.sfxVolume = volume;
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

            if (clip != null && sfxSource != null)
            {
                sfxSource.PlayOneShot(clip, volume);
            }
        }
    }
}
