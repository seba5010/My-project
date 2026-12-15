using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.ScriptableObjects
{
    /// <summary>
    /// Definición de una Estación del Año (VDC-SEASONS-001).
    /// Cada estación tiene duración, efectos visuales, ingredientes de temporada y eventos.
    /// </summary>
    [CreateAssetMenu(fileName = "NewSeason", menuName = "Villa del Chef/Season")]
    public class SeasonSO : ScriptableObject
    {
        [Header("Identidad")]
        public string seasonID;
        public string seasonName;
        [TextArea(2, 4)] public string description;

        [Header("Duración y Tiempo")]
        [Tooltip("Días de juego que dura esta estación")]
        public int durationDays = 15;
        
        [Tooltip("Día de inicio (1-360)")]
        public int startDay = 1;

        [Header("Efectos Visuales")]
        [Tooltip("Color del cielo durante esta estación")]
        public Color skyColor = Color.blue;
        
        [Tooltip("Color de niebla/ambiente")]
        public Color fogColor = Color.gray;
        
        [Tooltip("Intensidad de la luz solar")]
        public float sunIntensity = 1f;
        
        [Tooltip("Color de la luz solar")]
        public Color sunlightColor = Color.white;

        [Header("Partículas Estacionales")]
        public GameObject seasonalParticles; // Hojas, nieve, polen, etc.
        public int particleCount = 20;

        [Header("Ingredientes de Temporada")]
        [Tooltip("Ingredientes que están en temporada (más baratos, mejor calidad)")]
        public List<IngredientSO> seasonalIngredients = new List<IngredientSO>();
        
        [Tooltip("Multiplicador de precio para ingredientes de temporada (0.5 = 50% precio)")]
        public float seasonalPriceMultiplier = 0.7f;
        
        [Tooltip("Multiplicador de calidad para ingredientes de temporada")]
        public float seasonalQualityMultiplier = 1.2f;

        [Header("Eventos Estacionales")]
        public List<SeasonalEvent> seasonalEvents = new List<SeasonalEvent>();

        [Header("Cultivos de Temporada")]
        public List<CropSO> seasonalCrops = new List<CropSO>();
        
        [Tooltip("Multiplicador de velocidad de crecimiento para cultivos de temporada")]
        public float cropGrowthMultiplier = 1.0f;

        [Header("Efectos en Jugabilidad")]
        [Tooltip("Multiplicador de velocidad de cocción")]
        public float cookSpeedMultiplier = 1.0f;
        
        [Tooltip("Multiplicador de velocidad de clientes")]
        public float customerSpeedMultiplier = 1.0f;
        
        [Tooltip("Multiplicador de propinas")]
        public float tipMultiplier = 1.0f;
        
        [Tooltip("Multiplicador de reputación")]
        public float reputationMultiplier = 1.0f;

        public const int DefaultCycleDays = 60; // 4 estaciones de 15 días cada una

        /// <summary>
        /// Verifica si un día dado cae en esta estación dentro del ciclo anual (por defecto 60 días).
        /// </summary>
        public bool IsDayInSeason(int dayOfPlaythrough, int cycleDays = DefaultCycleDays)
        {
            if (cycleDays <= 0) cycleDays = DefaultCycleDays;
            int yearDay = ((dayOfPlaythrough - 1) % cycleDays) + 1;
            int endDay = startDay + durationDays - 1;
            
            if (endDay <= cycleDays)
            {
                return yearDay >= startDay && yearDay <= endDay;
            }
            else
            {
                // Cruza el cambio de ciclo
                return yearDay >= startDay || yearDay <= (endDay - cycleDays);
            }
        }

        /// <summary>
        /// Obtiene el progreso normalizado (0-1) dentro de la estación.
        /// </summary>
        public float GetSeasonProgress(int dayOfPlaythrough, int cycleDays = DefaultCycleDays)
        {
            if (cycleDays <= 0) cycleDays = DefaultCycleDays;
            int yearDay = ((dayOfPlaythrough - 1) % cycleDays) + 1;
            int endDay = startDay + durationDays - 1;
            
            if (endDay <= cycleDays)
            {
                if (yearDay < startDay) return 0f;
                if (yearDay > endDay) return 1f;
                return Mathf.Clamp01((float)(yearDay - startDay) / Mathf.Max(1, durationDays));
            }
            else
            {
                if (yearDay >= startDay)
                    return Mathf.Clamp01((float)(yearDay - startDay) / Mathf.Max(1, durationDays));
                else
                    return Mathf.Clamp01((float)(yearDay + cycleDays - startDay) / Mathf.Max(1, durationDays));
            }
        }

        /// <summary>
        /// Verifica si un ingrediente está en temporada
        /// </summary>
        public bool IsIngredientInSeason(IngredientSO ingredient)
        {
            return seasonalIngredients != null && seasonalIngredients.Contains(ingredient);
        }

        /// <summary>
        /// Verifica si un cultivo está en temporada
        /// </summary>
        public bool IsCropInSeason(CropSO crop)
        {
            return seasonalCrops != null && seasonalCrops.Contains(crop);
        }

        /// <summary>
        /// Obtiene el multiplicador de precio para un ingrediente
        /// </summary>
        public float GetIngredientPriceMultiplier(IngredientSO ingredient)
        {
            return IsIngredientInSeason(ingredient) ? seasonalPriceMultiplier : 1f;
        }

        /// <summary>
        /// Obtiene el multiplicador de velocidad de crecimiento para un cultivo
        /// </summary>
        public float GetCropGrowthMultiplier(CropSO crop)
        {
            return IsCropInSeason(crop) ? cropGrowthMultiplier : 1f;
        }

        /// <summary>
        /// Obtiene los eventos activos para hoy
        /// </summary>
        public List<SeasonalEvent> GetActiveEvents(int dayOfPlaythrough, int hour, int cycleDays = DefaultCycleDays)
        {
            var active = new List<SeasonalEvent>();
            if (!IsDayInSeason(dayOfPlaythrough, cycleDays)) return active;

            if (seasonalEvents != null)
            {
                foreach (var evt in seasonalEvents)
                {
                    if (evt != null)
                    {
                        evt.SetParentSeason(this);
                        if (evt.IsActive(dayOfPlaythrough, hour))
                            active.Add(evt);
                    }
                }
            }
            return active;
        }
    }
}