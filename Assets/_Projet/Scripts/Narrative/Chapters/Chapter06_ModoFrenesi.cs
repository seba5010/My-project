using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.Progression;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Customers;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Implementación de CH06: Modo Frenesí.
    /// Este capítulo define el sistema de activación, gestión y progreso
    /// del modo frenesí culinario, donde las velocidades y ganancias se duplican.
    /// </summary>
    public class Chapter06_ModoFrenesi : MonoBehaviour
    {
        [Header("Configuración CH06")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Progreso: Veces que se activó el frenesí")]
        public int frenzyActivations = 0;

        [Tooltip("Progreso: Duración total en modo frenesí (minutos)")]
        public float totalFrenzyDurationMinutes = 0f;

        [Tooltip("Progreso: Oro ganado durante frenesí")]
        public int goldDuringFrenzy = 0;

        [Tooltip("Estado: ¿Modo frenesí activo actualmente?")]
        public bool isFrenzyActive = false;

        [Tooltip("Estado: ¿CH06 desbloqueado?")]
        public bool ch06Unlocked = false;

        [Tooltip("Historial de activaciones de frenesí")]
        public List<FrenzyHistorial> frenzyHistory = new List<FrenzyHistorial>();

        [Serializable]
        public class FrenzyHistorial
        {
            public string fechaActivacion;
            public float duracionMinutos;
            public int oroGanado;
            public int pedidosServidosDuranteFrenzy;
            public bool exitosa;
        }

        /// <summary>
        /// Inicializa el capítulo 6.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = SaveManager.Instance?.CurrentSave;
            if (save != null)
            {
                frenzyActivations = save.frenzyActivations >= 0 ? save.frenzyActivations : 0;
                totalFrenzyDurationMinutes = save.totalFrenzyDurationMinutes >= 0f ? save.totalFrenzyDurationMinutes : 0f;
                goldDuringFrenzy = save.goldDuringFrenzy >= 0 ? save.goldDuringFrenzy : 0;
                ch06Unlocked = save.ch06Unlocked;
                frenzyHistory = save.frenzyHistory ?? new List<FrenzyHistorial>();
            }

            // Registrar eventos
            ChapterGameEvents.OnFrenzyModeChanged += OnFrenzyModeChanged;
            ChapterGameEvents.OnGoldChanged += OnGoldChanged;

            Debug.Log("[Chapter06_ModoFrenesi] Capítulo 6 inicializado");
        }

        /// <summary>
        /// Evento cuando cambia el modo frenesí.
        /// </summary>
        /// <param name="isActive">True si el modo frenesí se activó</param>
        /// <param name="remainingTime">Tiempo restante en minutos</param>
        private void OnFrenzyModeChanged(bool isActive, float remainingTime)
        {
            isFrenzyActive = isActive;

            if (isActive)
            {
                // Activación del frenesí
                frenzyActivations++;
                FrenzyHistorial hist = new FrenzyHistorial
                {
                    fechaActivacion = System.DateTime.Now.ToString("HH:mm:ss"),
                    duracionMinutos = 0f,
                    oroGanado = 0,
                    pedidosServidosDuranteFrenzy = 0,
                    exitosa = false
                };
                frenzyHistory.Add(hist);

                // Mantener historial limitado (últimas 20 activaciones)
                if (frenzyHistory.Count > 20)
                {
                    frenzyHistory.RemoveAt(0);
                }
            }
            else
            {
                // Desactivación: calcular duración y oro
                if (frenzyHistory.Count > 0)
                {
                    var lastHist = frenzyHistory[frenzyHistory.Count - 1];
                    lastHist.duracionMinutos = remainingTime / 60f;
                    // El oro se calcularía en OnGoldChanged
                    lastHist.exitosa = lastHist.oroGanado > 0;
                }
            }

            // Verificar condición de desbloqueo CH06
            CheckCH06Progress();

            Debug.Log($"[Chapter06_ModoFrenesi] Modo frenesí {(isActive ? "activado" : "desactivado")}. Activaciones: {frenzyActivations}");
        }

        /// <summary>
        /// Evento cuando cambia el oro.
        /// </summary>
        /// <param name="newGold">Nuevo total de oro</param>
        private void OnGoldChanged(int newGold)
        {
            if (isFrenzyActive)
            {
                // Oro ganado durante frenesí es el doble (x2 según FrenzyManager)
                int oroFrenzyGanado = newGold - (int)(goldDuringFrenzy / 2f); // Aproximado
                if (frenzyHistory.Count > 0)
                {
                    var lastHist = frenzyHistory[frenzyHistory.Count - 1];
                    lastHist.oroGanado += oroFrenzyGanado;
                }
                goldDuringFrenzy = newGold;
            }

            CheckCH06Progress();
        }

        /// <summary>
        /// Verifica y avanza el progreso CH06.
        /// </summary>
        private void CheckCH06Progress()
        {
            // Condición: Activar modo frenesí 1 vez
            if (frenzyActivations >= 1 && !ch06Unlocked)
            {
                ch06Unlocked = true;
                Debug.Log("[Chapter06_ModoFrenesi] CH06 desbloqueado: Modo frenesí activado por primera vez");

                // Actualizar save
                var save = SaveManager.Instance?.CurrentSave;
                if (save != null)
                {
                    save.frenzyActivations = frenzyActivations;
                    save.totalFrenzyDurationMinutes = totalFrenzyDurationMinutes;
                    save.goldDuringFrenzy = goldDuringFrenzy;
                    save.ch06Unlocked = true;
                    save.frenzyHistory = frenzyHistory;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH06", "Modo Frenesí");
            }
        }

        /// <summary>
        /// Registra un pedido servido durante frenesí.
        /// </summary>
        /// <param name="customer">Cliente servido</param>
        /// <param name="recipe">Receta servida</param>
        public void RegisterFrenzyOrder(VillaDelChef.ScriptableObjects.CustomerSO customer, VillaDelChef.ScriptableObjects.RecipeSO recipe)
        {
            if (isFrenzyActive && frenzyHistory.Count > 0)
            {
                frenzyHistory[frenzyHistory.Count - 1].pedidosServidosDuranteFrenzy++;
            }
        }

        /// <summary>
        /// Obtiene el historial de frenesí.
        /// </summary>
        /// <returns>Lista de historial de frenesí</returns>
        public List<FrenzyHistorial> GetFrenzyHistory() => frenzyHistory;

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            // Activaciones de frenesí (40% del progreso)
            currentPoints += Mathf.RoundToInt(40f * frenzyActivations / 1f); // Max 40% a 1 activación

            // Duración total (30% del progreso)
            currentPoints += Mathf.RoundToInt(30f * totalFrenzyDurationMinutes / 35f); // Max 30% a 35 min (duración default)

            // Oro ganado (30% del progreso)
            currentPoints += Mathf.RoundToInt(30f * goldDuringFrenzy / 100f); // Max 30% a 100 oro (aprox.)

            return Mathf.Clamp(currentPoints, 0, 100);
        }

        /// <summary>
        /// OnDestroy - unsubscribir eventos.
        /// </summary>
        private void OnDestroy()
        {
            ChapterGameEvents.OnFrenzyModeChanged -= OnFrenzyModeChanged;
            ChapterGameEvents.OnGoldChanged -= OnGoldChanged;
        }
    }

    /// <summary>
    /// Eventos estáticos para desbloqueo de capítulos.
    /// </summary>
    public static class Chapter06Events
    {
        public static event Action OnCH06Unlocked;

        public static void TriggerCH06Unlocked()
        {
            OnCH06Unlocked?.Invoke();
        }
    }
}
