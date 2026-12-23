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
    /// Implementación de CH11: Progresión y Desbloqueo Final.
    /// Este capítulo define el sistema de progresión general del jugador,
    /// incluyendo niveles, experiencia, y condiciones de desbloqueo
    /// para el contenido final de la campaña.
    /// </summary>
    public class Chapter11_ProgresionFinal : MonoBehaviour
    {
        [Header("Configuración CH11")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Nivel actual del jugador")]
        public int nivelActual = 1;

        [Tooltip("Puntos de experiencia actual")]
        public int experienciaActual = 0;

        [Tooltip("Experiencia necesaria para siguiente nivel")]
        public int experienciaSiguienteNivel = 100;

        [Tooltip("Progreso: Niveles completados en total")]
        public int totalNivelesCompletados = 0;

        [Tooltip("Progreso: Platos totales preparados en la campaña")]
        public int totalPlatosCampaña = 0;

        [Tooltip("Estado: ¿Campaña completada?")]
        public bool campañaCompletada = false;

        [Tooltip("Historial de hitos desbloqueados")]
        public List<string> hitosDesbloqueados = new List<string>();

        [Tooltip("Configuración: Máximo nivel de la campaña")]
        public int nivelMaximoCampaña = 50;

        [Tooltip("Configuración: Bonificación de experiencia por nivel")]
        public int bonificacionExperienciaNivel = 50;

        /// <summary>
        /// Inicializa el capítulo 11.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                nivelActual = save.nivelActual >= 0 ? save.nivelActual : 1;
                experienciaActual = save.experienciaActual >= 0 ? save.experienciaActual : 0;
                experienciaSiguienteNivel = save.experienciaSiguienteNivel >= 0 ? save.experienciaSiguienteNivel : 100;
                totalNivelesCompletados = save.totalNivelesCompletados >= 0 ? save.totalNivelesCompletados : 0;
                totalPlatosCampaña = save.totalPlatosCampaña >= 0 ? save.totalPlatosCampaña : 0;
                campañaCompletada = save.campañaCompletada;
                hitosDesbloqueados = save.hitosDesbloqueados ?? new List<string>();
            }

            // Registrar eventos
            ChapterGameEvents.OnExperienceGained += OnExperienceGained;
            ChapterGameEvents.OnLevelUp += OnLevelUp;

            Debug.Log("[Chapter11_ProgresionFinal] Capítulo 11 inicializado");
        }

        /// <summary>
        /// Evento cuando se gana experiencia.
        /// </summary>
        /// <param name="cantidad">Cantidad de experiencia ganada</param>
        private void OnExperienceGained(int cantidad)
        {
            experienciaActual += cantidad;
            CheckSubirNivel();
        }

        /// <summary>
        /// Verifica y sube de nivel si es posible.
        /// </summary>
        private void CheckSubirNivel()
        {
            while (experienciaActual >= experienciaSiguienteNivel && nivelActual < nivelMaximoCampaña)
            {
                SubirDeNivel();
            }
        }

        /// <summary>
        /// Sube de nivel al jugador.
        /// </summary>
        private void SubirDeNivel()
        {
            nivelActual++;
            experienciaActual -= experienciaSiguienteNivel;
            experienciaSiguienteNivel = CalcularExperienciaSiguiente(nivelActual);
            totalNivelesCompletados++;

            // Aplicar bonificaciones
            AplicarBonificacionesNivel();

            // Registrar hito
            string hito = $"Nivel {nivelActual}";
            if (!hitosDesbloqueados.Contains(hito))
            {
                hitosDesbloqueados.Add(hito);
            }

            Debug.Log($"[Chapter11_ProgresionFinal] Subido al nivel {nivelActual}!");

            // Actualizar save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                save.nivelActual = nivelActual;
                save.experienciaActual = experienciaActual;
                save.experienciaSiguienteNivel = experienciaSiguienteNivel;
                save.totalNivelesCompletados = totalNivelesCompletados;
                save.hitosDesbloqueados = hitosDesbloqueados;
            }

            // Verificar condición de desbloqueo CH11
            CheckCH11Progress();
        }

        /// <summary>
        /// Calcula la experiencia necesaria para el siguiente nivel.
        /// </summary>
        /// <param name="nivelActual">Nivel actual</param>
        /// <returns>Experiencia necesaria</returns>
        private int CalcularExperienciaSiguiente(int nivelActual)
        {
            // Fórmula: 100 + (nivel - 1) * 15
            return 100 + (nivelActual - 1) * 15;
        }

        /// <summary>
        /// Aplica bonificaciones al subir de nivel.
        /// </summary>
        private void AplicarBonificacionesNivel()
        {
            // Ejemplo: desbloquear nueva receta, mejorar ingresos, etc.
            Debug.Log($"[Chapter11_ProgresionFinal] Bonificaciones aplicadas en nivel {nivelActual}");
        }

        /// <summary>
        /// Evento cuando sube de nivel.
        /// </summary>
        private void OnLevelUp(int nuevoNivel)
        {
            Debug.Log($"[Chapter11_ProgresionFinal] Nivel up: {nuevoNivel}");
        }

        /// <summary>
        /// Evento cuando se prepara un plato.
        /// </summary>
        /// <param name="recipe">Receta preparada</param>
        /// <param name="cantidad">Cantidad preparada</param>
        public void OnPlatoPreparado(VillaDelChef.ScriptableObjects.RecipeSO recipe, int cantidad)
        {
            if (recipe == null) return;

            totalPlatosCampaña += cantidad;

            // Actualizar save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                save.totalPlatosCampaña = totalPlatosCampaña;
            }

            CheckCH11Progress();
        }

        /// <summary>
        /// Verifica y avanza el progreso CH11.
        /// </summary>
        private void CheckCH11Progress()
        {
            // Condición: Alcanzar nivel 25
            if (nivelActual >= 25 && !campañaCompletada)
            {
                campañaCompletada = true;
                Debug.Log("[Chapter11_ProgresionFinal] Campaña marcada como completada al alcanzar nivel 25");

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.campañaCompletada = true;
                    save.totalNivelesCompletados = totalNivelesCompletados;
                    save.hitosDesbloqueados = hitosDesbloqueados;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH11", "Progresión Final");
            }
        }

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            // Nivel actual (40% del progreso)
            if (nivelMaximoCampaña > 0)
            {
                currentPoints += Mathf.RoundToInt(40f * nivelActual / nivelMaximoCampaña); // Max 40% a nivel 50
            }

            // Experiencia actual (30% del progreso)
            if (experienciaSiguienteNivel > 0)
            {
                currentPoints += Mathf.RoundToInt(30f * experienciaActual / experienciaSiguienteNivel); // Max 30% a exp siguiente nivel
            }

            // Platos de campaña (30% del progreso)
            currentPoints += Mathf.RoundToInt(30f * totalPlatosCampaña / 500f); // Aproximado: max 30% a 500 platos

            return Mathf.Clamp(currentPoints, 0, 100);
        }

        /// <summary>
        /// OnDestroy - unsubscribir eventos.
        /// </summary>
        private void OnDestroy()
        {
            ChapterGameEvents.OnExperienceGained -= OnExperienceGained;
            ChapterGameEvents.OnLevelUp -= OnLevelUp;
        }
    }

    /// <summary>
    /// Eventos estáticos para desbloqueo de capítulos.
    /// </summary>
    public static class Chapter11Events
    {
        public static event Action OnCH11Unlocked;

        public static void TriggerCH11Unlocked()
        {
            OnCH11Unlocked?.Invoke();
        }
    }
}
