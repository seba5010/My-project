using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.Progression;
using VillaDelChef.Managers;
using VillaDelChef.Customers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Inventory;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Implementación de CH12: Campaña Completa y Fin de Juego.
    /// Este capítulo define el sistema de conclusión de campaña,
    /// reporte final, y condiciones para considerar la campaña como completada.
    /// </summary>
    public class Chapter12_CampanaCompleta : MonoBehaviour
    {
        [Header("Configuración CH12")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Estado: ¿Campaña global completada?")]
        public bool campañaGlobalCompletada = false;

        [Tooltip("Progreso: Capítulos desbloqueados de 12 totales")]
        public int capitulosDesbloqueados = 0;

        [Tooltip("Progreso: Estrellas finales obtenidas")]
        public int estrellasFinales = 0;

        [Tooltip("Progreso: Puntuación final total")]
        public int puntuacionFinalTotal = 0;

        [Tooltip("Historial de finales posibles")]
        public List<string> finalesPosibles = new List<string>();

        [Tooltip("Configuración: Capítulos totales en la campaña")]
        public int totalCapítulosCampaña = 12;

        [Tooltip("Configuración: Estrellas máximas posibles")]
        public int estrellasMaximas = 5;

        /// <summary>
        /// Inicializa el capítulo 12.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = SaveManager.Instance?.CurrentSave;
            if (save != null)
            {
                campañaGlobalCompletada = save.campañaGlobalCompletada ?? false;
                capitulosDesbloqueados = save.capitulosDesbloqueados ?? 0;
                estrellasFinales = save.estrellasFinales ?? 0;
                puntuacionFinalTotal = save.puntuacionFinalTotal ?? 0;
                finalesPosibles = save.finalesPosibles ?? new List<string>();
            }

            // Sincronizar con otros capítulos
            SincronizarCapitulosDesbloqueados();

            // Suscribir a desbloqueos de capítulos
            ChapterUnlockedEvents.OnChapterUnlocked += HandleChapterUnlocked;

            Debug.Log("[Chapter12_CampanaCompleta] Capítulo 12 inicializado");
        }

        private void HandleChapterUnlocked(string chapterId, string chapterName)
        {
            MarcarCapituloDesbloqueado(chapterId);
            CalcularPuntuacionFinal();
        }

        /// <summary>
        /// Sincroniza el número de capítulos desbloqueados con los otros scripts.
        /// </summary>
        private void SincronizarCapitulosDesbloqueados()
        {
            // Esto se conectaría con Chapter03Events, Chapter04Events, etc.
            // Para simplificar, contamos desde el estado actual
            capitulosDesbloqueados = 0; // Se actualizará dinámicamente
            
            // Verificar cada capítulo
            // En producción, cada capítulo dispararía su evento OnChapterUnlocked
        }

        /// <summary>
        /// Marca un capítulo como desbloqueado.
        /// </summary>
        /// <param name="nombreCapítulo">Nombre del capítulo</param>
        public void MarcarCapituloDesbloqueado(string nombreCapítulo)
        {
            // Extraer número del nombre (ej. "CH03" → 3)
            int numero = ExtraerNumeroCapitulo(nombreCapítulo);
            if (numero > 0 && numero <= totalCapítulosCampaña)
            {
                // Verificar si ya estaba contado
                bool yaContado = false;
                // En una implementación completa, verificaríamos la lista existente
                
                capitulosDesbloqueados = Mathf.Min(capitulosDesbloqueados + 1, totalCapítulosCampaña);
                Debug.Log($"[Chapter12_CampanaCompleta] Capítulo {nombreCapítulo} desbloqueado. Total: {capitulosDesbloqueados}/{totalCapítulosCampaña}");
            }
        }

        /// <summary>
        /// Extrae el número de capítulo de su nombre.
        /// </summary>
        /// <param name="nombreCapítulo">Nombre del capítulo (ej. "CH03")</param>
        /// <returns>Número de capítulo</returns>
        private int ExtraerNumeroCapitulo(string nombreCapítulo)
        {
            if (string.IsNullOrEmpty(nombreCapítulo)) return 0;
            
            // Buscar dígitos en el nombre
            foreach (char c in nombreCapítulo)
            {
                if (char.IsDigit(c))
                {
                    return int.Parse(c.ToString());
                }
            }
            return 0;
        }

        /// <summary>
        /// Calcula la puntuación final total basada en todos los capítulos.
        /// </summary>
        /// <returns>Puntuación final</returns>
        public void CalcularPuntuacionFinal()
        {
            int puntuacion = 0;

            // Factor 1: Porcentaje de capítulos desbloqueados (40 puntos max)
            float porcentajeCapitulos = (float)capitulosDesbloqueados / totalCapítulosCampaña;
            puntuacion += Mathf.RoundToInt(40f * porcentajeCapitulos);

            // Factor 2: Estrellas finales (30 puntos max)
            puntuacion += Mathf.RoundToInt(30f * estrellasFinales / estrellasMaximas);

            // Factor 3: Calificación de reputación (30 puntos max) conectada dinámicamente
            float reputacionEstrellas = 3f;
            var ch07 = FindObjectOfType<Chapter07_ReputacionResenas>();
            if (ch07 != null)
            {
                reputacionEstrellas = ch07.calificacionPromedio;
            }
            else
            {
                var save = SaveManager.Instance?.CurrentSave;
                if (save != null && save.calificacionPromedio.HasValue)
                {
                    reputacionEstrellas = save.calificacionPromedio.Value;
                }
            }
            puntuacion += Mathf.RoundToInt(30f * Mathf.Clamp(reputacionEstrellas, 1f, 5f) / 5f);

            puntuacionFinalTotal = puntuacion;
            Debug.Log($"[Chapter12_CampanaCompleta] Puntuación final calculada: {puntuacionFinalTotal} (Reputación: {reputacionEstrellas}★)");
        }

        /// <summary>
        /// Verifica si la campaña global está completada.
        /// </summary>
        /// <returns>True si la campaña global está completada</returns>
        public bool IsCampañaGlobalCompletada() => campañaGlobalCompletada;

        /// <summary>
        /// Obtiene el número de capítulos desbloqueados.
        /// </summary>
        /// <returns>Capítulos desbloqueados</returns>
        public int GetCapitulosDesbloqueados() => capitulosDesbloqueados;

        /// <summary>
        /// Obtiene las estrellas finales obtenidas.
        /// </summary>
        /// <returns>Estrellas finales</returns>
        public int GetEstrellasFinales() => estrellasFinales;

        /// <summary>
        /// Obtiene la puntuación final total.
        /// </summary>
        /// <returns>Puntuación final</returns>
        public int GetPuntuacionFinalTotal() => puntuacionFinalTotal;

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int totalPoints = 100;
            int currentPoints = 0;

            // Capítulos desbloqueados (40% del progreso)
            currentPoints += Mathf.RoundToInt(40f * capitulosDesbloqueados / totalCapítulosCampaña); // Max 40% a 12 capítulos

            // Estrellas finales (30% del progreso)
            currentPoints += Mathf.RoundToInt(30f * estrellasFinales / estrellasMaximas); // Max 30% a 5 estrellas

            // Puntuación final (30% del progreso)
            currentPoints += Mathf.RoundToInt(30f * puntuacionFinalTotal / (40 + 30 + 30)); // Max 30% a puntuación total 100

            return Mathf.Clamp(currentPoints, 0, 100);
        }

        /// <summary>
        /// OnDestroy - cleanup.
        /// </summary>
        private void OnDestroy()
        {
            ChapterUnlockedEvents.OnChapterUnlocked -= HandleChapterUnlocked;
        }
    }

    /// <summary>
    /// Eventos estáticos para desbloqueo de capítulos.
    /// </summary>
    public static class Chapter12Events
    {
        public static event Action OnCH12Unlocked;

        public static void TriggerCH12Unlocked()
        {
            OnCH12Unlocked?.Invoke();
        }
    }
}
