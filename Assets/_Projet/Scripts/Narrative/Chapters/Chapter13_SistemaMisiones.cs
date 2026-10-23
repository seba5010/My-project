using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.Progression;
using VillaDelChef.Managers;
using VillaDelChef.Customers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Implementación de VDC-ATR-013: CH13: Sistema de Misiones y Questlines.
    /// Este capítulo define el sistema de misiones principales y secundarias,
    /// con seguimiento de progreso, recompensas y condiciones de completado.
    /// </summary>
    public class Chapter13_SistemaMisiones : MonoBehaviour
    {
        [Header("Configuración CH13")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Progreso: Total de misiones completadas")]
        public int totalMisionesCompletadas = 0;

        [Tooltip("Progreso: Total de misiones activas")]
        public int totalMisionesActivas = 0;

        [Tooltip("Lista de ScriptableObjects de misiones")]
        public List<MissionSO> listaMisiones = new List<MissionSO>();

        [Tooltip("Estado: ¿CH13 desbloqueado?")]
        public bool ch13Unlocked = false;

        [Tooltip("Configuración: Número total de misiones en la campaña")]
        public int totalMisionesCampaña = 20;

        [Tooltip("Configuración: Progreso mínimo para siguiente misión")]
        public int progresoSiguienteMision = 3;

        /// <summary>
        /// Inicializa el capítulo 13.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = SaveManager.Instance?.CurrentSave;
            if (save != null)
            {
                totalMisionesCompletadas = save.totalMisionesCompletadas >= 0 ? save.totalMisionesCompletadas : 0;
                totalMisionesActivas = save.totalMisionesActivas >= 0 ? save.totalMisionesActivas : 0;
                listaMisiones = save.listaMisiones ?? new List<MissionSO>();
                ch13Unlocked = save.ch13Unlocked;
            }

            // Registrar eventos
            ChapterGameEvents.OnMissionStarted += OnMissionStarted;
            ChapterGameEvents.OnMissionCompleted += OnMissionCompleted;

            Debug.Log("[Chapter13_SistemaMisiones] Capítulo 13 inicializado");
        }

        /// <summary>
        /// Evento cuando se inicia una misión.
        /// </summary>
        /// <param name="mission">Misión iniciada</param>
        private void OnMissionStarted(MissionSO mission)
        {
            if (mission == null) return;

            totalMisionesActivas++;
            CheckCH13Progress();
        }

        /// <summary>
        /// Evento cuando se completa una misión.
        /// </summary>
        /// <param name="mission">Misión completada</param>
        /// <param name="reward">Recompensa obtenida</param>
        private void OnMissionCompleted(MissionSO mission, int reward)
        {
            if (mission == null) return;

            totalMisionesActivas--;
            totalMisionesCompletadas++;

            // Agregar recompensa al save
            var save = SaveManager.Instance?.CurrentSave;
            if (save != null)
            {
                save.totalMisionesCompletadas = totalMisionesCompletadas;
                save.totalMisionesActivas = totalMisionesActivas;
            }

            CheckCH13Progress();
        }

        /// <summary>
        /// Verifica y avanza el progreso CH13.
        /// </summary>
        private void CheckCH13Progress()
        {
            // Condición: Completar 10 misiones
            if (totalMisionesCompletadas >= 10 && !ch13Unlocked)
            {
                ch13Unlocked = true;
                Debug.Log("[Chapter13_SistemaMisiones] CH13 desbloqueado: 10 misiones completadas");

                // Actualizar save
                var save = SaveManager.Instance?.CurrentSave;
                if (save != null)
                {
                    save.totalMisionesCompletadas = totalMisionesCompletadas;
                    save.totalMisionesActivas = totalMisionesActivas;
                    save.ch13Unlocked = true;
                    save.listaMisiones = listaMisiones;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH13", "Sistema de Misiones");
            }
        }

        /// <summary>
        /// Agrega una misión a la lista.
        /// </summary>
        /// <param name="mission">Misión a agregar</param>
        public void AgregarMision(MissionSO mission)
        {
            if (mission != null && !listaMisiones.Contains(mission))
            {
                listaMisiones.Add(mission);
            }
        }

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            // Misiones completadas (50% del progreso)
            currentPoints += Mathf.RoundToInt(50f * totalMisionesCompletadas / totalMisionesCampaña); // Max 50% a 20 misiones

            // Misiones activas (25% del progreso)
            currentPoints += Mathf.RoundToInt(25f * totalMisionesActivas / 5f); // Max 25% a 5 misiones activas

            // Progreso promedio (25% del progreso)
            float progresoPromedio = 0f;
            if (listaMisiones.Count > 0)
            {
                int completadas = 0;
                foreach (var m in listaMisiones)
                {
                    if (m != null && m.completada) completadas++;
                }
                progresoPromedio = (float)completadas / listaMisiones.Count;
            }
            currentPoints += Mathf.RoundToInt(25f * progresoPromedio); // Max 25% a 100% completadas

            return Mathf.Clamp(currentPoints, 0, 100);
        }

        /// <summary>
        /// OnDestroy - unsubscribir eventos.
        /// </summary>
        private void OnDestroy()
        {
            ChapterGameEvents.OnMissionStarted -= OnMissionStarted;
            ChapterGameEvents.OnMissionCompleted -= OnMissionCompleted;
        }
    }

    /// <summary>
    /// Datos de misión ScriptableObject.
    /// </summary>
    [CreateAssetMenu(fileName = "NewMission", menuName =  "VillaDelChef/Missions/New Mission")]
    public class MissionSO : ScriptableObject
    {
        [Tooltip("Nombre de la misión")]
        public string nombreMision;

        [Tooltip("Descripción de la misión")]
        public string descripcionMision;

        [Tooltip("Objetivo principal de la misión")]
        public string objetivoPrincipal;

        [Tooltip("Progreso actual (0-100)")]
        public int progresoActual = 0;

        [Tooltip("¿Misión completada?")]
        public bool completada = false;

        [Tooltip("Recompensa por completar")]
        public int recompensaOro = 100;

        [Tooltip("Recompensa por completar (XP)")]
        public int recompensaXP = 50;

        [Tooltip("Tiempo límite en minutos (0 = sin límite)")]
        public int tiempoLimiteMinutos = 0;

        /// <summary>
        /// Verifica si la misión puede ser completada.
        /// </summary>
        /// <returns>True si la misión está completada</returns>
        public bool PuedeCompletarse() => progresoActual >= 100 && !completada;

        /// <summary>
        /// Registra progreso en la misión.
        ///
}
}
