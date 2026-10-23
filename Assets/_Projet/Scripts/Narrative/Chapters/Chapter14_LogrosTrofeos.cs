using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Implementación de VDC-ATR-014: CH14: Sistema de Logros y Trofeos.
    /// Este capítulo define el sistema de logros y trofeos que el jugador puede desbloquear
    /// completando diversas tareas y hitos a lo largo de la campaña.
    /// </summary>
    public class Chapter14_LogrosTrofeos : MonoBehaviour
    {
        [Header("Configuración CH14")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Progreso: Total de logros desbloqueados")]
        public int totalLogrosDesbloqueados = 0;

        [Tooltip("Configuración: Número total de logros disponibles")]
        public int totalLogrosDisponibles = 30;

        [Tooltip("Lista de definiciones de logros")]
        public List<LogroDefinicion> definicionesLogros = new List<LogroDefinicion>();

        [Tooltip("Estado: ¿CH14 desbloqueado?")]
        public bool ch14Unlocked = false;

        [Tooltip("Progreso: Porcentaje de completado general")]
        public float progresoGeneral = 0f;

        [Serializable]
        public class LogroDefinicion
        {
            [Tooltip("Nombre del logro")]
            public string nombreLogro;

            [Tooltip("Descripción del logro")]
            public string descripcionLogro;

            [Tooltip("Tipo de logro")]
            public TipoLogro tipoLogro;

            [Tooltip("Progreso actual (0-100)")]
            public int progresoActual = 0;

            [Tooltip("Progreso requerido (0-100)")]
            public int progresoRequerido = 100;

            [Tooltip("¿Logro desbloqueado?")]
            public bool desbloqueado = false;

            [Tooltip("Recompensa por desbloquear")]
            public int recompensaOro = 0;

            [Tooltip("Recompensa por desbloquear (XP)")]
            public int recompensaXP = 0;

            public enum TipoLogro
            {
                ServirPlatos,
                CocinarRecetas,
                AtenderClientes,
                DineroGanado,
                Niveles,
                Misiones,
                Reseñas,
                Ingredientes
            }
        }

        /// <summary>
        /// Inicializa el capítulo 14.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = SaveManager.Instance?.CurrentSave;
            if (save != null)
            {
                totalLogrosDesbloqueados = save.totalLogrosDesbloqueados >= 0 ? save.totalLogrosDesbloqueados : 0;
                definicionesLogros = save.definicionesLogros ?? new List<LogroDefinicion>();
                ch14Unlocked = save.ch14Unlocked;
                progresoGeneral = save.progresoGeneral >= 0f ? save.progresoGeneral : 0f;
            }

            // Si no hay definiciones, inicializar logros por defecto
            if (definicionesLogros.Count == 0)
            {
                InicializarLogrosPorDefecto();
            }

            Debug.Log("[Chapter14_LogrosTrofeos] Capítulo 14 inicializado");
        }

        /// <summary>
        /// Inicializa los logros por defecto.
        /// </summary>
        private void InicializarLogrosPorDefecto()
        {
            // Logros de cocina
            definicionesLogros.Add(new LogroDefinicion
            {
                nombreLogro = "Cocinero Novato",
                descripcionLogro = "Servir 10 platos",
                tipoLogro = LogroDefinicion.TipoLogro.ServirPlatos,
                progresoRequerido = 10,
                recompensaOro = 50,
                recompensaXP = 25
            });

            definicionesLogros.Add(new LogroDefinicion
            {
                nombreLogro = "Cocinero Experto",
                descripcionLogro = "Servir 50 platos",
                tipoLogro = LogroDefinicion.TipoLogro.ServirPlatos,
                progresoRequerido = 50,
                recompensaOro = 200,
                recompensaXP = 100
            });

            definicionesLogros.Add(new LogroDefinicion
            {
                nombreLogro = "Maestro Chef",
                descripcionLogro = "Servir 100 platos",
                tipoLogro = LogroDefinicion.TipoLogro.ServirPlatos,
                progresoRequerido = 100,
                recompensaOro = 500,
                recompensaXP = 250
            });

            // Logros de recetas
            definicionesLogros.Add(new LogroDefinicion
            {
                nombreLogro = "Repartidor de Sabores",
                descripcionLogro = "Cocinar 5 recetas diferentes",
                tipoLogro = LogroDefinicion.TipoLogro.CocinarRecetas,
                progresoRequerido = 5,
                recompensaOro = 75,
                recompensaXP = 35
            });

            definicionesLogros.Add(new LogroDefinicion
            {
                nombreLogro = "Gourmet",
                descripcionLogro = "Cocinar 20 recetas diferentes",
                tipoLogro = LogroDefinicion.TipoLogro.CocinarRecetas,
                progresoRequerido = 20,
                recompensaOro = 300,
                recompensaXP = 150
            });

            // Logros de clientes
            definicionesLogros.Add(new LogroDefinicion
            {
                nombreLogro = "Amable Anfitrión",
                descripcionLogro = "Atender 20 clientes",
                tipoLogro = LogroDefinicion.TipoLogro.AtenderClientes,
                progresoRequerido = 20,
                recompensaOro = 100,
                recompensaXP = 50
            });

            definicionesLogros.Add(new LogroDefinicion
            {
                nombreLogro = "Emprendedor",
                descripcionLogro = "Atender 100 clientes",
                tipoLogro = LogroDefinicion.TipoLogro.AtenderClientes,
                progresoRequerido = 100,
                recompensaOro = 500,
                recompensaXP = 250
            });

            // Logros de dinero
            definicionesLogros.Add(new LogroDefinicion
            {
                nombreLogro = "Principiante Empresario",
                descripcionLogro = "Ganar 1,000 oro",
                tipoLogro = LogroDefinicion.TipoLogro.DineroGanado,
                progresoRequerido = 1000,
                recompensaOro = 0, // Ya es la meta
                recompensaXP = 100
            });

            definicionesLogros.Add(new LogroDefinicion
            {
                nombreLogro = "Millonario",
                descripcionLogro = "Ganar 10,000 oro",
                tipoLogro = LogroDefinicion.TipoLogro.DineroGanado,
                progresoRequerido = 10000,
                recompensaOro = 0, // Ya es la meta
                recompensaXP = 500
            });

            // Logros de niveles
            definicionesLogros.Add(new LogroDefinicion
            {
                nombreLogro = "Nivel 5",
                descripcionLogro = "Alcanzar el nivel 5",
                tipoLogro = LogroDefinicion.TipoLogro.Niveles,
                progresoRequerido = 5,
                recompensaOro = 100,
                recompensaXP = 50
            });

            definicionesLogros.Add(new LogroDefinicion
            {
                nombreLogro = "Nivel 25",
                descripcionLogro = "Alcanzar el nivel 25",
                tipoLogro = LogroDefinicion.TipoLogro.Niveles,
                progresoRequerido = 25,
                recompensaOro = 500,
                recompensaXP = 250
            });

            // Logros de misiones
            definicionesLogros.Add(new LogroDefinicion
            {
                nombreLogro = "Principiante",
                descripcionLogro = "Completar 5 misiones",
                tipoLogro = LogroDefinicion.TipoLogro.Misiones,
                progresoRequerido = 5,
                recompensaOro = 150,
                recompensaXP = 75
            });

            definicionesLogros.Add(new LogroDefinicion
            {
                nombreLogro = "Campeón",
                descripcionLogro = "Completar 15 misiones",
                tipoLogro = LogroDefinicion.TipoLogro.Misiones,
                progresoRequerido = 15,
                recompensaOro = 500,
                recompensaXP = 250
            });

            // Logros de reseñas
            definicionesLogros.Add(new LogroDefinicion
            {
                nombreLogro = "Critico Amable",
                descripcionLogro = "Recibir 5 reseñas positivas",
                tipoLogro = LogroDefinicion.TipoLogro.Reseñas,
                progresoRequerido = 5,
                recompensaOro = 75,
                recompensaXP = 35
            });

            definicionesLogros.Add(new LogroDefinicion
            {
                nombreLogro = "Influencer",
                descripcionLogro = "Recibir 20 reseñas positivas",
                tipoLogro = LogroDefinicion.TipoLogro.Reseñas,
                progresoRequerido = 20,
                recompensaOro = 300,
                recompensaXP = 150
            });

            // Logros de ingredientes
            definicionesLogros.Add(new LogroDefinicion
            {
                nombreLogro = "Abastecedor",
                descripcionLogro = "Comprar 10 ingredientes diferentes",
                tipoLogro = LogroDefinicion.TipoLogro.Ingredientes,
                progresoRequerido = 10,
                recompensaOro = 100,
                recompensaXP = 50
            });

            definicionesLogros.Add(new LogroDefinicion
            {
                nombreLogro = "Gourmet Max",
                descripcionLogro = "Comprar 30 ingredientes diferentes",
                tipoLogro = LogroDefinicion.TipoLogro.Ingredientes,
                progresoRequerido = 30,
                recompensaOro = 500,
                recompensaXP = 250
            });
        }

        /// <summary>
        /// Actualiza el progreso de un logro.
        /// </summary>
        /// <param name="nombreLogro">Nombre del logro a actualizar</param>
        /// <param name="cantidad">Cantidad a incrementar</param>
        public void ActualizarProgresoLogro(string nombreLogro, int cantidad)
        {
            foreach (var logro in definicionesLogros)
            {
                if (logro.nombreLogro == nombreLogro)
                {
                    logro.progresoActual += cantidad;
                    logro.progresoActual = Mathf.Clamp(logro.progresoActual, 0, logro.progresoRequerido);

                    // Verificar si se desbloqueó
                    if (logro.progresoActual >= logro.progresoRequerido && !logro.desbloqueado)
                    {
                        logro.desbloqueado = true;
                        totalLogrosDesbloqueados++;
                        Debug.Log($"[Chapter14_LogrosTrofeos] Logro desbloqueado: {logro.nombreLogro}");

                        // Actualizar save
                        var save = SaveManager.Instance?.CurrentSave;
                        if (save != null)
                        {
                            save.totalLogrosDesbloqueados = totalLogrosDesbloqueados;
                            save.definicionesLogros = definicionesLogros;
                            save.ch14Unlocked = true;
                        }

                        // Disparar evento
                        ChapterUnlockedEvents.Trigger("CH14", "Logro Desbloqueado: " + logro.nombreLogro);
                    }

                    CheckCH14Progress();
                    return;
                }
            }
        }

        /// <summary>
        /// Verifica y avanza el progreso CH14.
        /// </summary>
        private void CheckCH14Progress()
        {
            // Condición: Desbloquear 15 logros
            if (totalLogrosDesbloqueados >= 15 && !ch14Unlocked)
            {
                ch14Unlocked = true;
                Debug.Log("[Chapter14_LogrosTrofeos] CH14 desbloqueado: 15 logros desbloqueados");

                // Actualizar save
                var save = SaveManager.Instance?.CurrentSave;
                if (save != null)
                {
                    save.totalLogrosDesbloqueados = totalLogrosDesbloqueados;
                    save.definicionesLogros = definicionesLogros;
                    save.ch14Unlocked = true;
                    save.progresoGeneral = CalcularProgresoGeneral();
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH14", "Logros y Trofeos");
            }
        }

        /// <summary>
        /// Calcula el progreso general.
        /// </summary>
        /// <returns>Progreso general 0-1</returns>
        private float CalcularProgresoGeneral()
        {
            int logrosDesbloqueados = 0;
            foreach (var logro in definicionesLogros)
            {
                if (logro.desbloqueado) logrosDesbloqueados++;
            }
            return (float)logrosDesbloqueados / definicionesLogros.Count;
        }

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            // Logros desbloqueados (60% del progreso)
            currentPoints += Mathf.RoundToInt(60f * totalLogrosDesbloqueados / totalLogrosDisponibles); // Max 60% a 30 logros

            // Progreso general (40% del progreso)
            currentPoints += Mathf.RoundToInt(40f * Mathf.RoundToInt(progresoGeneral * 100f)); // Max 40% a 100%

            return Mathf.Clamp(currentPoints, 0, 100);
        }

        /// <summary>
        /// OnDestroy - cleanup.
        /// </summary>
        private void OnDestroy()
        {
            // Cleanup if needed
        }
    }
}
