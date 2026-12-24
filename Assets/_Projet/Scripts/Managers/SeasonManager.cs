using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.Economy;
using VillaDelChef.Core;
using VillaDelChef.Inventory;
using VillaDelChef.Environment;

namespace VillaDelChef.Managers
{
    /// <summary>
    /// Gestor de Estaciones y Eventos Estacionales (VDC-SEASONS-001).
    /// Maneja transiciones de estaciones, eventos, ingredientes de temporada y efectos visuales.
    /// </summary>
    public class SeasonManager : MonoBehaviour
    {
        public static SeasonManager Instance { get; private set; }

        [Header("Configuración")]
        [Tooltip("Lista de todas las estaciones")]
        public List<SeasonSO> allSeasons = new List<SeasonSO>();

        [Header("Estado Actual")]
        [SerializeField] private SeasonSO currentSeason = null;
        [SerializeField] private int currentDayOfSeason = 0;
        [SerializeField] private float seasonProgress = 0f;
        [SerializeField] private List<SeasonalEvent> activeEvents = new List<SeasonalEvent>();

        public static event Action<SeasonSO> OnSeasonChanged;
        public static event Action<SeasonalEvent> OnEventStarted;
        public static event Action<SeasonalEvent> OnEventEnded;

        public int TotalCycleDays
        {
            get
            {
                if (allSeasons == null || allSeasons.Count == 0) return 60;
                int total = 0;
                for (int i = 0; i < allSeasons.Count; i++)
                {
                    if (allSeasons[i] != null) total += allSeasons[i].durationDays;
                }
                return total > 0 ? total : 60;
            }
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
                LoadSeasonsFromResources();
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void Start()
        {
            InitializeSeason();
        }

        private void Update()
        {
            if (currentSeason == null) return;

            UpdateSeasonProgress();
            CheckEventTransitions();
        }

        private void LoadSeasonsFromResources()
        {
            var seasons = Resources.LoadAll<SeasonSO>("Seasons");
            allSeasons.AddRange(seasons);
            allSeasons.Sort((a, b) => a.startDay.CompareTo(b.startDay));
        }

        private void InitializeSeason()
        {
            // Cargar desde save
            if ((SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null) != null)
            {
                var save = SaveManager.Instance.CurrentSave;
                int dayOfPlaythrough = save.currentDay;
                
                // Determinar estación actual
                int cycleDays = TotalCycleDays;
                foreach (var season in allSeasons)
                {
                    if (season != null && season.IsDayInSeason(dayOfPlaythrough, cycleDays))
                    {
                        currentSeason = season;
                        break;
                    }
                }

                if (currentSeason == null && allSeasons.Count > 0)
                    currentSeason = allSeasons[0];

                UpdateSeasonProgress();
            }
            else
            {
                // Primera vez - empezar con la primera estación
                if (allSeasons.Count > 0)
                {
                    currentSeason = allSeasons[0];
                    currentDayOfSeason = 0;
                    seasonProgress = 0f;
                }
            }

            UpdateActiveEvents();
        }

        private void UpdateSeasonProgress()
        {
            if (currentSeason == null) return;

            int cycleDays = TotalCycleDays;
            int dayOfPlaythrough = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave?.currentDay : (int?)null) ?? 1;
            currentDayOfSeason = (dayOfPlaythrough - 1) % cycleDays + 1;
            
            if (currentSeason.IsDayInSeason(dayOfPlaythrough, cycleDays))
            {
                seasonProgress = currentSeason.GetSeasonProgress(dayOfPlaythrough, cycleDays);
                currentDayOfSeason = Mathf.RoundToInt(seasonProgress * currentSeason.durationDays);
            }
            else
            {
                // Cambio de estación
                ChangeSeason();
            }
        }

        private void ChangeSeason()
        {
            int cycleDays = TotalCycleDays;
            int dayOfPlaythrough = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave?.currentDay : (int?)null) ?? 1;
            
            foreach (var season in allSeasons)
            {
                if (season != null && season.IsDayInSeason(dayOfPlaythrough, cycleDays))
                {
                    if (season != currentSeason)
                    {
                        var oldSeason = currentSeason;
                        currentSeason = season;
                        currentDayOfSeason = 0;
                        seasonProgress = 0f;
                        
                        Debug.Log($"[SeasonManager] Cambio de estación: {(oldSeason != null ? oldSeason.seasonName : null)} -> {currentSeason.seasonName}");
                        
                        // Aplicar efectos visuales
                        ApplySeasonVisuals();
                        
                        OnSeasonChanged?.Invoke(currentSeason);
                        UpdateActiveEvents();
                        
                        // Guardar
                        SaveSeasonData();
                    }
                    break;
                }
            }
        }

        // Última combinación evaluada: Update() llama aquí cada frame y solo
        // hay algo nuevo que calcular cuando cambia la estación, el día o la hora.
        private SeasonSO _lastEvaluatedSeason;
        private int _lastEvaluatedDay = int.MinValue;
        private int _lastEvaluatedHour = int.MinValue;

        private void UpdateActiveEvents()
        {
            if (currentSeason == null) return;

            int dayOfPlaythrough = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave?.currentDay : (int?)null) ?? 1;
            int hour = (WorldClockManager.Instance is var worldClockManagerRef && worldClockManagerRef != null ? worldClockManagerRef.CurrentHour : 12);

            if (currentSeason == _lastEvaluatedSeason && dayOfPlaythrough == _lastEvaluatedDay && hour == _lastEvaluatedHour) return;
            _lastEvaluatedSeason = currentSeason;
            _lastEvaluatedDay = dayOfPlaythrough;
            _lastEvaluatedHour = hour;

            int cycleDays = TotalCycleDays;
            var newActiveEvents = currentSeason.GetActiveEvents(dayOfPlaythrough, hour, cycleDays);
            
            // Detectar nuevos eventos
            foreach (var evt in newActiveEvents)
            {
                if (!activeEvents.Contains(evt))
                {
                    activeEvents.Add(evt);
                    OnEventStarted?.Invoke(evt);
                    Debug.Log($"[SeasonManager] Evento iniciado: {evt.eventName}");
                    
                    // Dar recompensas si es el inicio
                    GrantEventRewards(evt);
                }
            }

            // Detectar eventos terminados
            var endedEvents = new List<SeasonalEvent>();
            foreach (var evt in activeEvents)
            {
                if (!newActiveEvents.Contains(evt))
                {
                    endedEvents.Add(evt);
                }
            }

            foreach (var evt in endedEvents)
            {
                activeEvents.Remove(evt);
                OnEventEnded?.Invoke(evt);
                Debug.Log($"[SeasonManager] Evento finalizado: {evt.eventName}");
            }
        }

        private void CheckEventTransitions()
        {
            UpdateActiveEvents();
        }

        public bool IsRewardClaimed(SeasonalEvent evt)
        {
            if (evt == null || string.IsNullOrEmpty(evt.eventID)) return false;
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save == null || save.claimedSeasonalEventRewards == null) return false;
            
            int dayOfPlaythrough = save.currentDay;
            int cycleDays = TotalCycleDays;
            int currentYear = ((dayOfPlaythrough - 1) / cycleDays) + 1;
            string key = evt.repeatsYearly ? $"{evt.eventID}_year_{currentYear}" : evt.eventID;
            return save.claimedSeasonalEventRewards.Contains(key);
        }

        public bool IsRestaurantClosedDueToHoliday()
        {
            if (activeEvents == null) return false;
            for (int i = 0; i < activeEvents.Count; i++)
            {
                if (activeEvents[i] != null && activeEvents[i].closesRestaurant)
                    return true;
            }
            return false;
        }

        private void GrantEventRewards(SeasonalEvent evt)
        {
            if (evt == null) return;
            if (IsRewardClaimed(evt))
            {
                Debug.Log($"[SeasonManager] Recompensa para evento '{evt.eventName}' ya fue reclamada en este ciclo. Omitiendo duplicado.");
                return;
            }

            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                if (save.claimedSeasonalEventRewards == null)
                    save.claimedSeasonalEventRewards = new List<string>();

                int dayOfPlaythrough = save.currentDay;
                int cycleDays = TotalCycleDays;
                int currentYear = ((dayOfPlaythrough - 1) / cycleDays) + 1;
                string key = evt.repeatsYearly ? $"{evt.eventID}_year_{currentYear}" : evt.eventID;
                if (!save.claimedSeasonalEventRewards.Contains(key))
                    save.claimedSeasonalEventRewards.Add(key);
            }

            if (EconomyManager.Instance != null && evt.coinReward > 0)
                EconomyManager.Instance.AddCoins(evt.coinReward);

            if (evt.xpReward > 0)
                GameEvents.TriggerExperienceGained(evt.xpReward);

            if (evt.reputationReward > 0)
                { if (EconomyManager.Instance is var economyManagerRef && economyManagerRef != null) economyManagerRef.ModifyReputation(evt.reputationReward); }

            if (evt.ingredientRewards != null && InventoryManager.Instance != null)
            {
                foreach (var ing in evt.ingredientRewards)
                    if (ing != null) InventoryManager.Instance.AddItem(ing.ingredientID, 1);
            }

            if (evt.miracleRewards != null && MiracleManager.Instance != null)
            {
                foreach (var miracle in evt.miracleRewards)
                    if (miracle != null) MiracleManager.Instance.TryUnlockMiracle(miracle.miracleID);
            }
        }

        private void ApplySeasonVisuals()
        {
            if (currentSeason == null) return;

            // Cambiar skybox/color de fondo
            Camera mainCam = VillaDelChef.Core.MainCameraCache.Get();
            if (mainCam != null)
            {
                VillaDelChef.Environment.DayNightVisualController.PaintSky(mainCam, currentSeason.skyColor);
            }

            // Configurar luz direccional
            var sun = FindAnyObjectByType<UnityEngine.Light>();
            if (sun != null && sun.type == LightType.Directional)
            {
                sun.color = currentSeason.sunlightColor;
                sun.intensity = currentSeason.sunIntensity;
            }

            // Configurar niebla
            RenderSettings.fogColor = currentSeason.fogColor;

            // Activar partículas estacionales
            if (currentSeason.seasonalParticles != null)
            {
                var existing = FindAnyObjectByType<SeasonalParticleSystem>();
                if (existing != null) Destroy(existing.gameObject);

                var go = new GameObject("SeasonalParticles");
                if (mainCam != null) go.transform.position = mainCam.transform.position;
                var ps = go.AddComponent<SeasonalParticleSystem>();
                ps.Initialize(currentSeason);
            }
        }

        public void SaveSeasonData()
        {
            if ((SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null) != null && currentSeason != null)
            {
                var save = SaveManager.Instance.CurrentSave;
                save.currentSeason = currentSeason.seasonID;
                save.seasonProgress = seasonProgress;
                save.dayOfSeason = currentDayOfSeason;
            }
        }

        // API Pública
        public SeasonSO CurrentSeason => currentSeason;
        public float SeasonProgress => seasonProgress;
        public int DayOfSeason => currentDayOfSeason;
        public IReadOnlyList<SeasonSO> AllSeasons => allSeasons;
        public IReadOnlyList<SeasonalEvent> ActiveEvents => activeEvents;
        public SeasonSO GetCurrentSeason() => currentSeason;

        public bool IsIngredientInSeason(IngredientSO ingredient)
        {
            return currentSeason != null && currentSeason.IsIngredientInSeason(ingredient);
        }

        public float GetIngredientPriceMultiplier(IngredientSO ingredient)
        {
            return currentSeason != null ? currentSeason.GetIngredientPriceMultiplier(ingredient) : 1f;
        }

        public float GetCropGrowthMultiplier(CropSO crop)
        {
            return currentSeason != null ? currentSeason.GetCropGrowthMultiplier(crop) : 1f;
        }

        public float GetCookSpeedMultiplier()
        {
            return currentSeason != null ? currentSeason.cookSpeedMultiplier : 1f;
        }

        public float GetCustomerSpeedMultiplier()
        {
            return currentSeason != null ? currentSeason.customerSpeedMultiplier : 1f;
        }

        public float GetTipMultiplier()
        {
            return currentSeason != null ? currentSeason.tipMultiplier : 1f;
        }

        public float GetReputationMultiplier()
        {
            return currentSeason != null ? currentSeason.reputationMultiplier : 1f;
        }

        public List<SeasonalEvent> GetActiveEvents()
        {
            return new List<SeasonalEvent>(activeEvents);
        }

        public SeasonSO GetSeasonByID(string id)
        {
            return allSeasons.Find(s => s.seasonID == id);
        }
    }
}