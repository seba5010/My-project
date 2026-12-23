using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.Economy;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Implementación de VDC-ATR-021: CH21: Integración con Economía CLP.
    /// Este capítulo se integra con el EconomyManager existente usando Pesos Chilenos (CLP).
    /// Aprovecha ChileanCurrency para formateo consistente en todo el proyecto.
    /// </summary>
    public class Chapter21_SistemaEconomia : MonoBehaviour
    {
        [Header("Configuración CH21")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Referencia al EconomyManager del proyecto (opcional, se buscará automáticamente si no se asigna)")]
        public EconomyManager economyManager;

        [Tooltip("Estado: ¿CH21 desbloqueado?")]
        public bool ch21Unlocked = false;

        /// <summary>
        /// Inicializa el capítulo 21.
        /// </summary>
        public void Initialize()
        {
            // Obtener o referenciar EconomyManager
            if (economyManager == null)
            {
                economyManager = FindAnyObjectByType<EconomyManager>();
            }

            if (economyManager != null)
            {
                int currentCoins = economyManager.Coins; // Ya está en CLP por diseño
                Debug.Log($"[Chapter21_SistemaEconomia] Capítulo 21 inicializado con EconomyManager: {currentCoins} CLP");
            }
            else
            {
                Debug.LogWarning("[Chapter21_SistemaEconomia] EconomyManager no encontrado en la escena");
            }

            CheckCH21Progress();
        }

        /// <summary>
        /// Agrega ingresos en CLP usando EconomyManager.
        /// </summary>
        /// <param name="cantidadCLP">Cantidad en pesos chilenos a agregar</param>
        /// <param name="tipo">Tipo de transacción (venta, compra, impuesto)</param>
        /// <param name="descripcion">Descripción de la transacción</param>
        public void AgregarTransaccionCLP(int cantidadCLP, string tipo, string descripcion)
        {
            if (economyManager != null)
            {
                economyManager.AddCoins(cantidadCLP);
                Debug.Log($"[Chapter21_SistemaEconomia] Ingresos CLP: +{cantidadCLP} CLP (Total: {economyManager.Coins} CLP)");
            }
            else
            {
                Debug.LogWarning("[Chapter21_SistemaEconomia] EconomyManager no asignado ni encontrado");
            }

            CheckCH21Progress();
        }

        /// <summary>
        /// Formatea una cantidad en CLP usando ChileanCurrency.
        /// </summary>
        public string FormatearCLP(int cantidad)
        {
            // ChileanCurrency es una clase estática con métodos de formateo
            return ChileanCurrency.Format(cantidad);
        }

        /// <summary>
        /// Formatea de forma concisa usando ChileanCurrency.
        /// </summary>
        public string FormatearCLPCompacto(int cantidad)
        {
            // ChileanCurrency es una clase estática con métodos de formateo
            return ChileanCurrency.FormatCompact(cantidad);
        }

        /// <summary>
        /// Verifica y avanza el progreso CH21.
        /// </summary>
        private void CheckCH21Progress()
        {
            // Condición: Tener 50,000 CLP en EconomyManager
            if (economyManager != null && economyManager.Coins >= 50000 && !ch21Unlocked)
            {
                ch21Unlocked = true;
                Debug.Log("[Chapter21_SistemaEconomia] CH21 desbloqueado: 50,000 CLP alcanzados");

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.ch21Unlocked = true;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH21", "Integración Económica CLP");
            }
        }

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            // Progreso basado en monedas en EconomyManager (50% del progreso)
            if (economyManager != null)
            {
                int meta = 50000; // 50,000 CLP
                int clampedCoins = Mathf.Max(0, economyManager.Coins);
                currentPoints += Mathf.RoundToInt(50f * Mathf.Min(clampedCoins, meta) / meta); // Max 50% a meta
            }

            // Configuración y otros factores (30% del progreso)
            currentPoints += economyManager != null ? 30 : 0;

            // Historial y factores adicionales (20% del progreso)
            currentPoints += ch21Unlocked ? 20 : 0;

            return Mathf.Clamp(currentPoints, 0, 100);
        }

        /// <summary>
        /// OnDestroy - cleanup.
        /// </summary>
        private void OnDestroy()
        {
            // Cleanup if needed - no unsubscripciones necesarias ya que EconomyManager es singleton
        }
    }
}
