using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.Progression;
using VillaDelChef.Narrative;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Estados canónicos de progresión de capítulo.
    /// </summary>
    public enum ChapterState
    {
        Bloqueado = 0,      // No disponible aún (prerrequisitos no cumplidos)
        Desbloqueado = 1,   // Disponible para jugar, pero no iniciado
        EnProgreso = 2,     // Objetivo activo, en curso
        Completado = 3      // Objetivo cumplido y recompensa reclamada
    }

    /// <summary>
    /// Implementación concreta de CH01-CH02: Primer Fuego.
    /// Estos capítulos definen los primeros pasos del jugador en Villa del Chef,
    /// desde el tutorial inicial hasta el primer plato cocinado desde cero.
    /// </summary>
    public class Chapter01_02_PrimerFuego : MonoBehaviour
    {
        [Header("CH01: Primeros Pasos en la Villa")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Progreso CH01: Servicios completados")]
        public int ch01ServicesServed = 0;

        [Tooltip("Progreso CH01: Monedas ganadas")]
        public int ch01CoinsEarned = 0;

        [Header("CH02: Primer Fuego")]
        [Tooltip("Progreso CH02: Recetas cocinadas")]
        public int ch02RecipesCooked = 0;

        [Tooltip("Progreso CH02: Clientes servidos")]
        public int ch02ClientsServed = 0;

        /// <summary>
        /// Estado canónico CH01: Bloqueado / Desbloqueado / EnProgreso / Completado
        /// </summary>
        public ChapterState ch01State = ChapterState.Desbloqueado;

        /// <summary>
        /// Estado canónico CH02: Bloqueado / Desbloqueado / EnProgreso / Completado
        /// </summary>
        public ChapterState ch02State = ChapterState.Bloqueado;

        /// <summary>
        /// Inicializa los capítulos 1 y 2.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save si existe
            var save = SaveManager.Instance?.CurrentSave;
            if (save != null)
            {
                ch01ServicesServed = save.ch01ServicesServed ?? 0;
                ch01CoinsEarned = save.ch01CoinsEarned ?? 0;
                ch02RecipesCooked = save.ch02RecipesCooked ?? 0;
                ch02ClientsServed = save.ch02ClientsServed ?? 0;
                
                // Migrar desde bool legacy a ChapterState
                bool ch01CompletedLegacy = save.ch01Completed ?? false;
                bool ch02UnlockedLegacy = save.ch02Unlocked ?? false;
                
                if (ch01CompletedLegacy)
                    ch01State = ChapterState.Completado;
                else if (ch01ServicesServed > 0)
                    ch01State = ChapterState.EnProgreso;
                else
                    ch01State = ChapterState.Desbloqueado;
                
                if (ch02UnlockedLegacy)
                {
                    if (ch02RecipesCooked > 0 || ch02ClientsServed > 0)
                        ch02State = ch02RecipesCooked >= 1 ? ChapterState.Completado : ChapterState.EnProgreso;
                    else
                        ch02State = ChapterState.Desbloqueado;
                }
                else
                {
                    ch02State = ChapterState.Bloqueado;
                }
            }
            else
            {
                // Estado por defecto: CH01 desbloqueado, CH02 bloqueado
                ch01State = ChapterState.Desbloqueado;
                ch02State = ChapterState.Bloqueado;
            }

            // Registrar eventos para tracking
            GameEvents.OnCustomerServed += OnCustomerServed;
            GameEvents.OnRecipeCooked += OnRecipeCooked;

            Debug.Log($"[Chapter01_02_PrimerFuego] Capítulos 1 y 2 inicializados - CH01: {ch01State}, CH02: {ch02State}");
        }

        /// <summary>
        /// Evento cuando un cliente es servido.
        /// </summary>
        /// <param name="customer">Cliente servido</param>
        private void OnCustomerServed(VillaDelChef.Customers.CustomerSO customer)
        {
            if (ch01State == ChapterState.EnProgreso)
            {
                ch01ServicesServed++;
                CheckCH01Progress();
            }
            else if (ch01State == ChapterState.Completado && ch02State != ChapterState.Completado)
            {
                ch02ClientsServed++;
                CheckCH02Progress();
            }
        }

        /// <summary>
        /// Evento cuando se cocina una receta.
        /// </summary>
        /// <param name="recipe">Receta cocinada</param>
        private void OnRecipeCooked(VillaDelChef.Recipes.RecipeSO recipe)
        {
            if (ch01State == ChapterState.Completado && ch02State == ChapterState.EnProgreso)
            {
                ch02RecipesCooked++;
                CheckCH02Progress();
            }
        }

        /// <summary>
        /// Verifica y avanza el progreso CH01.
        /// </summary>
        private void CheckCH01Progress()
        {
            // CH01: Servir primer cliente (objetivo 1)
            if (ch01ServicesServed >= 1 && ch01State != ChapterState.Completado)
            {
                ch01State = ChapterState.Completado;
                Debug.Log("[Chapter01_02_PrimerFuego] CH01 completado: Primer cliente servido");

                // Actualizar save
                var save = SaveManager.Instance?.CurrentSave;
                if (save != null)
                {
                    save.ch01Completed = true;
                    save.ch01ServicesServed = ch01ServicesServed;
                }

                // Desbloquear CH02 y ponerlo en EnProgreso
                UnlockCH02();
            }
            else if (ch01ServicesServed > 0 && ch01State == ChapterState.Desbloqueado)
            {
                ch01State = ChapterState.EnProgreso;
                Debug.Log("[Chapter01_02_PrimerFuego] CH01 en progreso");
            }
        }

        /// <summary>
        /// Verifica y avanza el progreso CH02.
        /// </summary>
        private void CheckCH02Progress()
        {
            // CH02: Cocinar primera receta
            if (ch02RecipesCooked >= 1 && ch02State != ChapterState.Completado)
            {
                // Verificar que CH01 esté completado
                if (ch01State == ChapterState.Completado)
                {
                    ch02State = ChapterState.Completado;
                    Debug.Log("[Chapter01_02_PrimerFuego] CH02 completado: Primer fuego alcanzado");

                    // Actualizar save
                    var save = SaveManager.Instance?.CurrentSave;
                    if (save != null)
                    {
                        save.ch02Unlocked = true;
                        save.ch02RecipesCooked = ch02RecipesCooked;
                        save.ch02ClientsServed = ch02ClientsServed;
                    }

                    // Disparar evento de desbloqueo
                    GameEvents.OnChapterUnlocked?.Invoke("CH02", "Primer Fuego");
                }
            }
            else if (ch02State == ChapterState.Desbloqueado && (ch02RecipesCooked > 0 || ch02ClientsServed > 0))
            {
                ch02State = ChapterState.EnProgreso;
                Debug.Log("[Chapter01_02_PrimerFuego] CH02 en progreso");
            }
        }

        /// <summary>
        /// Desbloquea el capítulo 2 y lo pone en EnProgreso.
        /// </summary>
        private void UnlockCH02()
        {
            ch02State = ChapterState.EnProgreso;
            ch02RecipesCooked = 0;
            ch02ClientsServed = 0;

            Debug.Log("[Chapter01_02_PrimerFuego] CH02 desbloqueado y en progreso automáticamente después de CH01");

            // Inicializar progreso CH02
            var save = SaveManager.Instance?.CurrentSave;
            if (save != null)
            {
                save.ch02Unlocked = true;
            }
        }

        /// <summary>
        /// Verifica si la transición CH01→CH02 está completa.
        /// </summary>
        /// <returns>True si ambos capítulos están en estado Completado</returns>
        public bool IsTransitionComplete()
        {
            return ch01State == ChapterState.Completado && ch02State == ChapterState.Completado;
        }

        /// <summary>
        /// Obtiene el progreso combinado CH01+CH02.
        /// </summary>
        /// <returns>Progreso total (0-100)</returns>
        public int GetCombinedProgress()
        {
            int completed = 0;

            if (ch01State == ChapterState.Completado) completed += 50;
            else if (ch01State == ChapterState.EnProgreso) completed += 25;

            if (ch02State == ChapterState.Completado) completed += 50;
            else if (ch02State == ChapterState.EnProgreso) completed += 25;
            else if (ch02State == ChapterState.Desbloqueado) completed += 10;

            return Mathf.Clamp(completed, 0, 100);
        }

        /// <summary>
        /// OnDestroy - unsubscribir eventos.
        /// </summary>
        private void OnDestroy()
        {
            GameEvents.OnCustomerServed -= OnCustomerServed;
            GameEvents.OnRecipeCooked -= OnRecipeCooked;
        }
    }

    /// <summary>
    /// Evento estático para desbloqueo de capítulos.
    /// Permite que otros scripts suscribirse sin referencia directa.
    /// </summary>
    public static class ChapterUnlockedEvents
    {
        public static event Action<string, string> OnChapterUnlocked;

        /// <summary>
        /// Dispara el evento de desbloqueo de capítulo.
        /// </summary>
        /// <param name="chapterID">ID del capítulo desbloqueado</param>
        /// <param name="chapterName">Nombre descriptivo</param>
        public static void Trigger(string chapterID, string chapterName)
        {
            OnChapterUnlocked?.Invoke(chapterID, chapterName);
        }
    }
}