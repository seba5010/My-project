using System;
using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.ScriptableObjects
{
    /// <summary>
    /// Definición de un Milagro del Chef (VDC-MIRACLES-001).
    /// Los Milagros son habilidades especiales que el chef puede activar durante el servicio.
    /// </summary>
    [CreateAssetMenu(fileName = "NewMiracle", menuName = "Villa del Chef/Miracle")]
    public class MiracleSO : ScriptableObject
    {
        [Header("Identidad")]
        public string miracleID;
        public string miracleName;
        [TextArea(2, 4)] public string description;

        [Header("Requisitos")]
        public int unlockLevel = 10;
        public int miraclePointsCost = 100;

        [Header("Efecto")]
        public MiracleType miracleType;
        public float duration = 30f;
        public float cooldown = 300f;

        [Header("Fatiga y Debuffs")]
        [Tooltip("Duración de la fatiga en segundos después de activarse")]
        public float fatigueDuration = 6f;

        [Tooltip("Multiplicador de velocidad de movimiento durante la fatiga (1.0 = normal)")]
        public float moveSpeedMultiplierDuringFatigue = 0.85f;

        [Tooltip("Multiplicador de velocidad de cocina durante la fatiga (1.0 = normal)")]
        public float cookSpeedMultiplierDuringFatigue = 0.85f;

        [Header("Efectos Especificos")]
        [Tooltip("Multiplicador de velocidad de coccion (1.0 = normal)")]
        public float cookSpeedMultiplier = 1.0f;

        [Tooltip("Multiplicador de velocidad de movimiento")]
        public float moveSpeedMultiplier = 1.0f;

        [Tooltip("Multiplicador de oro ganado")]
        public float goldMultiplier = 1.0f;

        [Tooltip("Multiplicador de XP ganado")]
        public float xpMultiplier = 1.0f;

        [Tooltip("Multiplicador de reputacion")]
        public float reputationMultiplier = 1.0f;

        [Tooltip("Probabilidad de critico (0-1)")]
        public float criticalChance = 0f;

        [Tooltip("Reduccion de costo de ingredientes (0-1)")]
        public float ingredientCostReduction = 0f;

        [Tooltip("Curacion de estres/burnout")]
        public bool healsStress = false;

        [Tooltip("Revive plato quemado")]
        public bool revivesBurnedDish = false;

        [Tooltip("Multiplicador de decremento de paciencia del cliente durante fatiga (1.0 = normal)")]
        public float customerPatienceDecayMultiplier = 1f;

        public enum MiracleFeat
        {
            Ninguna,
            ClientesAtendidos,
            RecetasDesbloqueadas,
            NivelAlcanzado
        }

        [Header("Desbloqueo por Hazaña (Feat)")]
        public MiracleFeat unlockFeat = MiracleFeat.Ninguna;
        public int unlockFeatTarget = 0;

        [Header("Visual/Audio")]
        public Sprite icon;
        public GameObject activationVFX;
        public AudioClip activationSFX;
        public UnityEngine.Color miracleColor = UnityEngine.Color.clear;

        public enum MiracleType
        {
            Blessing,
            Speed,
            Wealth,
            Mastery,
            Blessing_Kitchen,
            Blessing_Service,
            Blessing_Wealth,
            Blessing_Mastery,
            Miracle_Revive,
            Miracle_Phoenix,
        }
    }
}