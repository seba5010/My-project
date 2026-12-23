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
    /// Implementación de VDC-ATR-015: CH15: Sistema de Eventos Estacionales.
    /// Este capítulo define el sistema de eventos estacionales que cambian el juego
    /// a lo largo del año, con decoraciones, ingredientes especiales y eventos únicos.
    /// </summary>
    public class Chapter15_EventosEstacionales : MonoBehaviour
    {
        [Header("Configuración CH15")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Estado: ¿Estación actual")]
        public EstaciónActual estacionActual = EstaciónActual.Primavera;

        [Tooltip("Progreso: Veces que se activó un evento estacional")]
        public int eventosEstacionalesActivados = 0;

        [Tooltip("Historial de eventos estacionales")]
        public List<EventoEstacionalHistorial> historialEventos = new List<EventoEstacionalHistorial>();

        [Tooltip("Configuración: Estaciones del año")]
        public int totalEstacionesAño = 4;

        [Tooltip("Estado: ¿CH15 desbloqueado?")]
        public bool ch15Unlocked = false;

        [Serializable]
        public class EventoEstacionalHistorial
        {
            public string fechaActivacion;
            public EstaciónActual estacion;
            public string eventoNombre;
            public bool completado;
            public int recompensaOro;
        }

        [Serializable]
        public enum EstaciónActual
        {
            Primavera,
            Verano,
            Otoño,
            Invierno
        }

        /// <summary>
        /// Inicializa el capítulo 15.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                estacionActual = save.estacionActual >= 0
                    ? (EstaciónActual)save.estacionActual
                    : EstaciónActual.Primavera;
                eventosEstacionalesActivados = save.eventosEstacionalesActivados >= 0 ? save.eventosEstacionalesActivados : 0;
                historialEventos = save.historialEventos ?? new List<EventoEstacionalHistorial>();
                ch15Unlocked = save.ch15Unlocked;
            }

            // Siempre sincroniza la estación real de Vicuña/Elqui y activa el evento
            // de forma idempotente (sin duplicar recompensas/progreso al reabrir).
            SincronizarEstacionConFechaReal();

            // Registrar eventos de cambio de tiempo
            ChapterGameEvents.OnGameTimeChanged -= OnGameTimeChanged;
            ChapterGameEvents.OnGameTimeChanged += OnGameTimeChanged;

            Debug.Log($"[Chapter15_EventosEstacionales] Capítulo 15 inicializado. Estación: {estacionActual}");
        }

        /// <summary>
        /// Sincroniza la estación con el calendario real en el hemisferio sur (Vicuña / Valle del Elqui).
        /// </summary>
        public void SincronizarEstacionConFechaReal()
        {
            var now = System.DateTime.Now;
            int month = now.Month;
            int day = now.Day;

            if ((month == 12 && day >= 21) || month == 1 || month == 2 || (month == 3 && day < 21))
                estacionActual = EstaciónActual.Verano;
            else if ((month == 3 && day >= 21) || month == 4 || month == 5 || (month == 6 && day < 21))
                estacionActual = EstaciónActual.Otoño;
            else if ((month == 6 && day >= 21) || month == 7 || month == 8 || (month == 9 && day < 21))
                estacionActual = EstaciónActual.Invierno;
            else
                estacionActual = EstaciónActual.Primavera;

            ActivarEventosEstacionales();
        }

        /// <summary>
        /// Evento cuando cambia el tiempo del juego.
        /// </summary>
        /// <param name="nuevaEstación">Nueva estación</param>
        private void OnGameTimeChanged(EstaciónActual nuevaEstación)
        {
            estacionActual = nuevaEstación;
            ActivarEventosEstacionales();

            CheckCH15Progress();
        }

        /// <summary>
        /// Activa eventos basados en la estación actual.
        /// </summary>
        private void ActivarEventosEstacionales()
        {
            // Limpiar eventos anteriores
            // (En una implementación completa, esto gestionaría decoraciones y ingredientes)

            // Activar evento según estación
            switch (estacionActual)
            {
                case EstaciónActual.Primavera:
                    ActivarEvento("Festival de Flores", 100);
                    break;
                case EstaciónActual.Verano:
                    ActivarEvento("Fiesta de Mediodía", 150);
                    break;
                case EstaciónActual.Otoño:
                    ActivarEvento("Cosecha de Otoño", 200);
                    break;
                case EstaciónActual.Invierno:
                    ActivarEvento("Festival de Invierno", 250);
                    break;
            }

            CheckCH15Progress();
        }

        /// <summary>
        /// Activa un evento estacional.
        /// </summary>
        /// <param name="eventoNombre">Nombre del evento</param>
        /// <param name="recompensaOro">Oro de recompensa</param>
        private void ActivarEvento(string eventoNombre, int recompensaOro)
        {
            if (historialEventos == null) historialEventos = new List<EventoEstacionalHistorial>();

            // Idempotente por estación: reabrir la app no debe repetir recompensa/progreso.
            for (int i = 0; i < historialEventos.Count; i++)
            {
                var existing = historialEventos[i];
                if (existing != null && existing.estacion == estacionActual)
                {
                    eventosEstacionalesActivados = Mathf.Max(eventosEstacionalesActivados, CountDistinctSeasonEvents());
                    return;
                }
            }

            var historial = new EventoEstacionalHistorial
            {
                fechaActivacion = System.DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
                estacion = estacionActual,
                eventoNombre = eventoNombre,
                completado = false,
                recompensaOro = recompensaOro
            };

            historialEventos.Add(historial);
            eventosEstacionalesActivados = CountDistinctSeasonEvents();

            // Mantener historial limitado (últimos 20 eventos)
            if (historialEventos.Count > 20)
            {
                historialEventos.RemoveAt(0);
                eventosEstacionalesActivados = CountDistinctSeasonEvents();
            }

            Debug.Log($"[Chapter15_EventosEstacionales] Evento activado: {eventoNombre} ({estacionActual})");

            // Actualizar save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                save.estacionActual = (int)estacionActual;
                save.eventosEstacionalesActivados = eventosEstacionalesActivados;
                save.historialEventos = historialEventos;
                save.ch15Unlocked = ch15Unlocked;
            }
        }

        private int CountDistinctSeasonEvents()
        {
            var seen = new HashSet<EstaciónActual>();
            for (int i = 0; i < historialEventos.Count; i++)
            {
                var evt = historialEventos[i];
                if (evt != null) seen.Add(evt.estacion);
            }
            return seen.Count;
        }

        /// <summary>
        /// Verifica y avanza el progreso CH15.
        /// </summary>
        private void CheckCH15Progress()
        {
            // Condición: Activar eventos de las 4 estaciones
            if (eventosEstacionalesActivados >= totalEstacionesAño && !ch15Unlocked)
            {
                ch15Unlocked = true;
                Debug.Log("[Chapter15_EventosEstacionales] CH15 desbloqueado: Eventos de las 4 estaciones activados");

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.estacionActual = (int)estacionActual;
                    save.eventosEstacionalesActivados = eventosEstacionalesActivados;
                    save.historialEventos = historialEventos;
                    save.ch15Unlocked = true;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH15", "Eventos Estacionales");
            }
        }

        /// <summary>
        /// Completa un evento estacional.
        /// </summary>
        /// <param name="nombreEvento">Nombre del evento a completar</param>
        public void CompletarEvento(string nombreEvento)
        {
            foreach (var evento in historialEventos)
            {
                if (evento.eventoNombre == nombreEvento && !evento.completado)
                {
                    evento.completado = true;
                    Debug.Log($"[Chapter15_EventosEstacionales] Evento completado: {nombreEvento}");
                    CheckCH15Progress();
                    return;
                }
            }
        }

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            // Eventos activados (50% del progreso)
            if (totalEstacionesAño > 0)
            {
                currentPoints += Mathf.RoundToInt(50f * eventosEstacionalesActivados / totalEstacionesAño); // Max 50% a 4 estaciones
            }

            // Procentaje de eventos completados (30% del progreso)
            int eventosCompletados = 0;
            if (historialEventos != null)
            {
                foreach (var evento in historialEventos)
                {
                    if (evento != null && evento.completado) eventosCompletados++;
                }
            }
            float porcentajeCompletados = historialEventos != null && historialEventos.Count > 0 ? (float)eventosCompletados / historialEventos.Count : 0f;
            currentPoints += Mathf.RoundToInt(30f * porcentajeCompletados); // Max 30% a 100% completados

            // Estación actual (20% del progreso)
            currentPoints += Mathf.RoundToInt(20f * (int)estacionActual / 3f); // Max 20% a Invierno (índice 3)

            return Mathf.Clamp(currentPoints, 0, 100);
        }

        /// <summary>
        /// OnDestroy - unsubscribir eventos.
        /// </summary>
        private void OnDestroy()
        {
            ChapterGameEvents.OnGameTimeChanged -= OnGameTimeChanged;
        }
    }
}
