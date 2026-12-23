using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Implementación de VDC-ATR-020: CH20: Sistema de Construcción Mejorado.
    /// Este capítulo define un sistema de construcción más robusto con validación
    /// de ocupación, rotación inteligente y gestión de recursos en tiempo real.
    /// </summary>
    public class Chapter20_ConstruccionMejorada : MonoBehaviour
    {
        [Header("Configuración CH20")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Progreso: Total de muebles colocados exitosamente")]
        public int totalMueblesColocados = 0;

        [Tooltip("Progreso: Intentos de colocación fallidos")]
        public int totalColocacionesFallidas = 0;

        [Tooltip("Diccionario de ocupación por tipo de mobiliario")]
        [System.NonSerialized] public Dictionary<string, bool> ocupacionGrilla = new Dictionary<string, bool>();

        [Tooltip("Configuración: Tamaño de la grilla")]
        public int tamañoGrilla = 10;

        [Tooltip("Estado: ¿CH20 desbloqueado?")]
        public bool ch20Unlocked = false;

        [Tooltip("Historial de colocaciones")]
        public List<HistorialColocacion> historialColocaciones = new List<HistorialColocacion>();

        [Serializable]
        public class HistorialColocacion
        {
            public string elementoID;
            public string nombreElemento;
            public Vector2 posicionGrilla;
            public int rotacion;
            public bool exitoso;
            public float tiempoColocacion;
        }

        /// <summary>
        /// Inicializa el capítulo 20.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                totalMueblesColocados = save.totalMueblesColocados >= 0 ? save.totalMueblesColocados : 0;
                totalColocacionesFallidas = save.totalColocacionesFallidas >= 0 ? save.totalColocacionesFallidas : 0;
                ocupacionGrilla = save.ocupacionGrilla ?? new Dictionary<string, bool>();
                historialColocaciones = save.historialColocaciones ?? new List<HistorialColocacion>();
                ch20Unlocked = save.ch20Unlocked;
            }

            // Inicializar ocupación de grilla si está vacía
            if (ocupacionGrilla.Count == 0)
            {
                InicializarOcupacionGrilla();
            }

            Debug.Log("[Chapter20_ConstruccionMejorada] Capítulo 20 inicializado");
        }

        /// <summary>
        /// Inicializa la ocupación de la grilla.
        /// </summary>
        private void InicializarOcupacionGrilla()
        {
            for (int i = 0; i < tamañoGrilla * tamañoGrilla; i++)
            {
                ocupacionGrilla[$"celda_{i}"] = false;
            }
        }

        /// <summary>
        /// Intenta colocar un mueble en la grilla.
        /// </summary>
        /// <param name="nombreElemento">Nombre del elemento</param>
        /// <param name="posicionGrilla">Posición en la grilla (x, y)</param>
        /// <param name="rotacion">Rotación (0, 90, 180, 270)</param>
        /// <returns>True si se colocó exitosamente</returns>
        public bool ColocarMueble(string nombreElemento, Vector2 posicionGrilla, int rotacion)
        {
            string claveGrilla = $"celda_{(int)(posicionGrilla.x * tamañoGrilla + posicionGrilla.y)}";

            // Verificar si la celda ya está ocupada
            if (ocupacionGrilla.ContainsKey(claveGrilla) && ocupacionGrilla[claveGrilla])
            {
                totalColocacionesFallidas++;
                Debug.LogWarning($"[Chapter20_ConstruccionMejorada] Celda ocupada: {claveGrilla}");
                return false;
            }

            // Marcar celda como ocupada
            ocupacionGrilla[claveGrilla] = true;
            totalMueblesColocados++;

            var historial = new HistorialColocacion
            {
                elementoID = nombreElemento,
                nombreElemento = nombreElemento,
                posicionGrilla = posicionGrilla,
                rotacion = rotacion,
                exitoso = true,
                tiempoColocacion = Time.time
            };

            historialColocaciones.Add(historial);

            // Mantener historial limitado (últimos 50 colocaciones)
            if (historialColocaciones.Count > 50)
            {
                historialColocaciones.RemoveAt(0);
            }

            // Actualizar save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                save.totalMueblesColocados = totalMueblesColocados;
                save.totalColocacionesFallidas = totalColocacionesFallidas;
                save.ocupacionGrilla = ocupacionGrilla;
                save.historialColocaciones = historialColocaciones;
                save.ch20Unlocked = ch20Unlocked;
            }

            CheckCH20Progress();
            return true;
        }

        /// <summary>
        /// Verifica y avanza el progreso CH20.
        /// </summary>
        private void CheckCH20Progress()
        {
            // Condición: Colocar 15 muebles exitosamente
            if (totalMueblesColocados >= 15 && !ch20Unlocked)
            {
                ch20Unlocked = true;
                Debug.Log("[Chapter20_ConstruccionMejorada] CH20 desbloqueado: 15 muebles colocados");

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.totalMueblesColocados = totalMueblesColocados;
                    save.totalColocacionesFallidas = totalColocacionesFallidas;
                    save.ocupacionGrilla = ocupacionGrilla;
                    save.historialColocaciones = historialColocaciones;
                    save.ch20Unlocked = true;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH20", "Construcción Mejorada");
            }
        }

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            // Muebles colocados (70% del progreso)
            currentPoints += Mathf.RoundToInt(70f * totalMueblesColocados / 15f); // Max 70% a 15 muebles

            // Historial (30% del progreso)
            if (historialColocaciones != null)
            {
                currentPoints += Mathf.RoundToInt(30f * historialColocaciones.Count / 50f); // Max 30% a 50 colocaciones
            }

            return Mathf.Clamp(currentPoints, 0, 100);
        }
    }
}
