using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Implementación de VDC-ATR-016: CH16: Sistema de Mini-juegos Opcionales.
    /// Este capítulo define el sistema de mini-juegos opcionales que el jugador puede
    /// activar para obtener recompensas adicionales, calidad de comida mejorada o
    /// bonificaciones temporales.
    /// </summary>
    public class Chapter16_MiniJuegosOpcionales : MonoBehaviour
    {
        [Header("Configuración CH16")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Progreso: Total de mini-juegos jugados")]
        public int totalMiniJuegosJugados = 0;

        [Tooltip("Progreso: Mini-juegos ganados")]
        public int totalMiniJuegosGanados = 0;

        [Tooltip("Configuración: Mini-juegos disponibles")]
        public List<DefinicionMiniJuego> miniJuegosDisponibles = new List<DefinicionMiniJuego>();

        [Tooltip("Estado: ¿CH16 desbloqueado?")]
        public bool ch16Unlocked = false;

        [Tooltip("Configuración: Número total de mini-juegos meta")]
        public int totalMiniJuegosMeta = 10;

        [Serializable]
        public class DefinicionMiniJuego
        {
            [Tooltip("Nombre del mini-juego")]
            public string nombreMiniJuego;

            [Tooltip("Descripción del mini-juego")]
            public string descripcionMiniJuego;

            [Tooltip("Tipo de mini-juego")]
            public TipoMiniJuego tipoMiniJuego;

            [Tooltip("¿Desbloqueado?")]
            public bool desbloqueado = false;

            [Tooltip("Puntuación actual")]
            public int puntuacionActual = 0;

            [Tooltip("Puntuación requerida para ganar")]
            public int puntuacionRequerida = 3;

            [Tooltip("Recompensa por ganar (oro)")]
            public int recompensaOro = 50;

            [Tooltip("Recompensa por ganar (XP)")]
            public int recompensaXP = 25;

            public enum TipoMiniJuego
            {
                Timing,
                Memoria,
                Puzzle,
                CocinaRapida
            }
        }

        /// <summary>
        /// Inicializa el capítulo 16.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                totalMiniJuegosJugados = save.totalMiniJuegosJugados >= 0 ? save.totalMiniJuegosJugados : 0;
                totalMiniJuegosGanados = save.totalMiniJuegosGanados >= 0 ? save.totalMiniJuegosGanados : 0;
                miniJuegosDisponibles = save.miniJuegosDisponibles ?? new List<DefinicionMiniJuego>();
                ch16Unlocked = save.ch16Unlocked;
            }

            // Si no hay mini-juegos, inicializar por defecto
            if (miniJuegosDisponibles.Count == 0)
            {
                InicializarMiniJuegosPorDefecto();
            }

            Debug.Log("[Chapter16_MiniJuegosOpcionales] Capítulo 16 inicializado");
        }

        /// <summary>
        /// Inicializa los mini-juegos por defecto.
        /// </summary>
        private void InicializarMiniJuegosPorDefecto()
        {
            // Mini-juego de timing
            miniJuegosDisponibles.Add(new DefinicionMiniJuego
            {
                nombreMiniJuego = "Timing de Fuego",
                descripcionMiniJuego = "Detener el temporizador en la zona verde",
                tipoMiniJuego = DefinicionMiniJuego.TipoMiniJuego.Timing,
                puntuacionRequerida = 3,
                recompensaOro = 50,
                recompensaXP = 25
            });

            // Mini-juego de memoria
            miniJuegosDisponibles.Add(new DefinicionMiniJuego
            {
                nombreMiniJuego = "Memoria de Ingredientes",
                descripcionMiniJuego = "Recuerda la secuencia de ingredientes",
                tipoMiniJuego = DefinicionMiniJuego.TipoMiniJuego.Memoria,
                puntuacionRequerida = 3,
                recompensaOro = 75,
                recompensaXP = 35
            });

            // Mini-juego de puzzle
            miniJuegosDisponibles.Add(new DefinicionMiniJuego
            {
                nombreMiniJuego = "Puzzle de Platos",
                descripcionMiniJuego = "Completa el puzzle de la receta",
                tipoMiniJuego = DefinicionMiniJuego.TipoMiniJuego.Puzzle,
                puntuacionRequerida = 3,
                recompensaOro = 100,
                recompensaXP = 50
            });

            // Mini-juego de cocina rápida
            miniJuegosDisponibles.Add(new DefinicionMiniJuego
            {
                nombreMiniJuego = "Cocina Rápida",
                descripcionMiniJuego = "Prepara el plato antes de que se queme",
                tipoMiniJuego = DefinicionMiniJuego.TipoMiniJuego.CocinaRapida,
                puntuacionRequerida = 3,
                recompensaOro = 125,
                recompensaXP = 60
            });
        }

        /// <summary>
        /// Juega un mini-juego por su nombre.
        /// </summary>
        /// <param name="nombreMiniJuego">Nombre del mini-juego</param>
        /// <returns>True si se ganó el mini-juego</returns>
        public bool JugarMiniJuego(string nombreMiniJuego)
        {
            foreach (var juego in miniJuegosDisponibles)
            {
                if (juego.nombreMiniJuego == nombreMiniJuego)
                {
                    // Simular juego - en implementación real habría lógica específica
                    bool gano = UnityEngine.Random.value > 0.5f; // Placeholder

                    if (gano)
                    {
                        totalMiniJuegosJugados++;
                        totalMiniJuegosGanados++;
                        juego.desbloqueado = true;
                        juego.puntuacionActual = juego.puntuacionRequerida;

                        Debug.Log($"[Chapter16_MiniJuegosOpcionales] Ganaste: {nombreMiniJuego}");

                        // Actualizar save
                        var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                        if (save != null)
                        {
                            save.totalMiniJuegosJugados = totalMiniJuegosJugados;
                            save.totalMiniJuegosGanados = totalMiniJuegosGanados;
                            save.miniJuegosDisponibles = miniJuegosDisponibles;
                            save.ch16Unlocked = ch16Unlocked;
                        }

                        CheckCH16Progress();
                        return true;
                    }
                    else
                    {
                        totalMiniJuegosJugados++;
                        Debug.Log($"[Chapter16_MiniJuegosOpcionales] Perdiste: {nombreMiniJuego}");
                        CheckCH16Progress();
                        return false;
                    }
                }
            }

            Debug.LogWarning($"[Chapter16_MiniJuegosOpcionales] Mini-juego no encontrado: {nombreMiniJuego}");
            return false;
        }

        /// <summary>
        /// Ejecuta un Quick Time Event (QTE) táctil para cocina de alta calidad.
        /// Si se acierta en la ventana de tiempo/precisión óptima, otorga calidad "Estrella Dorada".
        /// </summary>
        /// <param name="precisionTactil">Precisión del gesto táctil (0.0f a 1.0f)</param>
        /// <returns>True si obtiene Estrella Dorada</returns>
        public bool EjecutarQTECocinaTactil(float precisionTactil)
        {
            totalMiniJuegosJugados++;
            bool estrellaDorada = precisionTactil >= 0.85f;
            if (estrellaDorada)
            {
                totalMiniJuegosGanados++;
                Debug.Log("[Chapter16_MiniJuegosOpcionales] ¡QTE Perfecto! Calidad Estrella Dorada obtenida.");
            }
            else
            {
                Debug.Log("[Chapter16_MiniJuegosOpcionales] QTE completado con calidad estándar.");
            }

            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                save.totalMiniJuegosJugados = totalMiniJuegosJugados;
                save.totalMiniJuegosGanados = totalMiniJuegosGanados;
            }

            CheckCH16Progress();
            return estrellaDorada;
        }

        /// <summary>
        /// Verifica y avanza el progreso CH16.
        /// </summary>
        private void CheckCH16Progress()
        {
            // Condición: Jugar 10 mini-juegos
            if (totalMiniJuegosGanados >= totalMiniJuegosMeta && !ch16Unlocked)
            {
                ch16Unlocked = true;
                Debug.Log("[Chapter16_MiniJuegosOpcionales] CH16 desbloqueado: 10 mini-juegos ganados");

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.totalMiniJuegosJugados = totalMiniJuegosJugados;
                    save.totalMiniJuegosGanados = totalMiniJuegosGanados;
                    save.miniJuegosDisponibles = miniJuegosDisponibles;
                    save.ch16Unlocked = true;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH16", "Mini-juegos Opcionales");
            }
        }

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            if (totalMiniJuegosMeta > 0)
            {
                // Mini-juegos ganados (60% del progreso)
                currentPoints += Mathf.RoundToInt(60f * totalMiniJuegosGanados / totalMiniJuegosMeta); // Max 60% a 10 mini-juegos

                // Mini-juegos jugados (25% del progreso)
                currentPoints += Mathf.RoundToInt(25f * totalMiniJuegosJugados / (totalMiniJuegosMeta * 2)); // Max 25% a 20 jugados
            }

            // Tasa de éxito (15% del progreso)
            float tasaExito = totalMiniJuegosJugados > 0 ? (float)totalMiniJuegosGanados / totalMiniJuegosJugados : 0f;
            currentPoints += Mathf.RoundToInt(15f * tasaExito); // Max 15% a 100% de éxito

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
