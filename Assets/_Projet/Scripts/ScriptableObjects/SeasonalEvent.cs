using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.ScriptableObjects
{
    /// <summary>
    /// Evento estacional (VDC-SEASONS-001)
    /// </summary>
    [Serializable]
    public class SeasonalEvent
    {
        [Header("Identidad")]
        public string eventID;
        public string eventName;
        [TextArea(2, 4)] public string description;

        [Header("Tiempo")]
        [Tooltip("Día de la estación cuando comienza (1 = primer día)")]
        public int startDay = 1;
        
        [Tooltip("Día de la estación cuando termina")]
        public int endDay = 1;
        
        [Tooltip("Hora de inicio (0-23)")]
        public int startHour = 0;
        
        [Tooltip("Hora de fin (0-23)")]
        public int endHour = 23;

        [Tooltip("Se repite cada año")]
        public bool repeatsYearly = true;

        [Tooltip("Si es verdadero, el restaurante permanece cerrado por festividad/evento comunal")]
        public bool closesRestaurant = false;

        [Header("Recompensas")]
        public int coinReward = 0;
        public int xpReward = 0;
        public int reputationReward = 0;
        public List<IngredientSO> ingredientRewards = new List<IngredientSO>();
        public List<MiracleSO> miracleRewards = new List<MiracleSO>();

        [Header("Requisitos")]
        public int minPlayerLevel = 1;
        public List<string> requiredCompletedObjectives = new List<string>();

        [Header("Visual")]
        public Sprite eventIcon;
        public Color eventColor = Color.yellow;

        [NonSerialized] private SeasonSO parentSeason;

        public void SetParentSeason(SeasonSO season)
        {
            parentSeason = season;
        }

        /// <summary>
        /// Verifica si el evento está activo en un día/hora dados
        /// </summary>
        public bool IsActive(int dayOfPlaythrough, int hour)
        {
            if (parentSeason == null) return false;
            
            if (!parentSeason.IsDayInSeason(dayOfPlaythrough)) return false;
            
            int dayOfSeason = (int)(parentSeason.GetSeasonProgress(dayOfPlaythrough) * parentSeason.durationDays);
            if (dayOfSeason < startDay || dayOfSeason > endDay) return false;
            
            return hour >= startHour && hour <= endHour;
        }
    }
}