using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.Progression;
using VillaDelChef.Narrative;

namespace VillaDelChef.Narrative
{
    public enum ChapterState
    {
        Bloqueado,
        Desbloqueado,
        EnProgreso,
        Completado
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

        [Tooltip("Estado canónico CH01: Bloqueado / Desbloqueado / EnProgreso / Completado")]
        public ChapterState ch01State = ChapterState.Desbloqueado;

        [Tooltip("Estado canónico CH02: Bloqueado / Desbloqueado / EnProgreso / Completado")]
        public ChapterState ch02State = ChapterState.Bloqueado;

        /// <summary>
        /// Inicializa los capítulos 1 y 2.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save si existe
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                ch01ServicesServed = save.ch01ServicesServed >= 0 ? save.ch01ServicesServed : 0;
                ch01CoinsEarned = save.ch01CoinsEarned >= 0 ? save.ch01CoinsEarned : 0;
                ch02RecipesCooked = save.ch02RecipesCooked >= 0 ? save.ch02RecipesCooked : 0;
                ch02ClientsServed = save.ch02ClientsServed >= 0 ? save.ch02ClientsServed : 0;
                ch01State = save.ch01Completed
                    ? ChapterState.Completado
                    : ch01ServicesServed > 0 ? ChapterState.EnProgreso : ChapterState.Desbloqueado;

                // Reanudar CH02 sin repetir desbloqueo: si ya estaba desbloqueado y cumplía
                // el criterio canónico de primer plato, se restaura como completado.
                bool ch02CompletedByLegacyCriteria = save.ch02Unlocked && save.ch01Completed && ch02RecipesCooked >= 1;
                if (ch02CompletedByLegacyCriteria)
                    ch02State = ChapterState.Completado;
                else if (save.ch02Unlocked)
                    ch02State = (ch02RecipesCooked > 0 || ch02ClientsServed > 0) ? ChapterState.EnProgreso : ChapterState.Desbloqueado;
                else if (save.ch01Completed)
                    ch02State = ChapterState.Desbloqueado;
                else
                    ch02State = ChapterState.Bloqueado;
            }

            // Registrar eventos para tracking
            ChapterGameEvents.OnCustomerServed += OnCustomerServed;
            ChapterGameEvents.OnRecipeCooked += OnRecipeCooked;

            Debug.Log("[Chapter01_02_PrimerFuego] Capítulos 1 y 2 inicializados");
        }

        /// <summary>
        /// Evento cuando un cliente es servido.
        /// </summary>
        /// <param name="customer">Cliente servido</param>
        private void OnCustomerServed(VillaDelChef.ScriptableObjects.CustomerSO customer)
        {
            switch (ch01State)
            {
                case ChapterState.Completado:
                    // CH01 ya completado, contar clientes servidos en CH02
                    ch02ClientsServed++;
                    CheckCH02Progress();
                    break;
                case ChapterState.EnProgreso:
                case ChapterState.Desbloqueado:
                    // CH01 en progreso o desbloqueado, servir cliente cuenta para CH01
                    ch01ServicesServed++;
                    CheckCH01Progress();
                    break;
                case ChapterState.Bloqueado:
                    // CH01 bloqueado, no debería ocurrir en condiciones normales
                    break;
            }
        }

        /// <summary>
        /// Evento cuando se cocina una receta.
        /// Mantiene el contador de recetas cocinadas en CH02 para estadísticas.
        /// CH02 se desbloquea automáticamente al completar CH01 (via UnlockCH02).
        /// </summary>
        /// <param name="recipe">Receta cocinada</param>
        private void OnRecipeCooked(VillaDelChef.ScriptableObjects.RecipeSO recipe)
        {
            if (ch01State != ChapterState.Completado) return;

            if (ch02State == ChapterState.Bloqueado)
                UnlockCH02(false);

            if (ch02State == ChapterState.Desbloqueado || ch02State == ChapterState.EnProgreso)
            {
                ch02RecipesCooked++;
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.ch02RecipesCooked = ch02RecipesCooked;
                    save.ch02ClientsServed = ch02ClientsServed;
                    save.ch02Unlocked = true;
                }
                CheckCH02Progress();
            }
        }


        /// <summary>
        /// Verifica y avanza el progreso CH01.
        /// </summary>
        private void CheckCH01Progress()
        {
            // CH01: Servir primer cliente (objetivo objetivo 1)
            if (ch01ServicesServed >= 1 && ch01State != ChapterState.Completado)
            {
                ch01State = ChapterState.Completado;
                Debug.Log("[Chapter01_02_PrimerFuego] CH01 completado: Primer cliente servido");

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.ch01Completed = true;
                    save.ch01ServicesServed = ch01ServicesServed;
                }

                // Desbloquear CH02
                UnlockCH02();
            }
            else if (ch01ServicesServed >= 1 && ch01State == ChapterState.Desbloqueado)
            {
                ch01State = ChapterState.Completado;
                Debug.Log("[Chapter01_02_PrimerFuego] CH01 completado desde Desbloqueado");
            }
        }

        /// <summary>
        /// Verifica y avanza el progreso CH02.
        /// </summary>
        private void CheckCH02Progress()
        {
            if (ch01State != ChapterState.Completado) return;

            // Reanudar/normalizar: si el estado viene de un save antiguo ya desbloqueado
            // y con receta cocinada, no se reemite la recompensa de desbloqueo.
            if (ch02State == ChapterState.Completado) return;

            bool completedByLegacyCriteria = ch02RecipesCooked >= 1;
            if (ch02State == ChapterState.Bloqueado && completedByLegacyCriteria)
            {
                ch02State = ChapterState.Completado;
                return;
            }

            // CH02: Cocinar primera receta
            if (completedByLegacyCriteria && (ch02State == ChapterState.Desbloqueado || ch02State == ChapterState.EnProgreso))
            {
                ch02State = ChapterState.Completado;
                Debug.Log("[Chapter01_02_PrimerFuego] CH02 completado: Primer fuego alcanzado");

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.ch02Unlocked = true;
                    save.ch02RecipesCooked = ch02RecipesCooked;
                    save.ch02ClientsServed = ch02ClientsServed;
                }

                // Disparar evento de desbloqueo (mismo bus que CH03+)
                ChapterUnlockedEvents.Trigger("CH02", "Primer Fuego");
            }
        }

        /// <summary>
        /// Desbloquea el capítulo 2.
        /// </summary>
        private void UnlockCH02(bool resetProgress = true)
        {
            if (ch02State == ChapterState.Completado) return;

            ch02State = ChapterState.Desbloqueado;
            if (resetProgress)
            {
                ch02RecipesCooked = 0;
                ch02ClientsServed = 0;
            }

            Debug.Log("[Chapter01_02_PrimerFuego] CH02 desbloqueado automáticamente después de CH01");

            // Inicializar progreso CH02
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                save.ch02Unlocked = true;
                if (resetProgress)
                {
                    save.ch02RecipesCooked = ch02RecipesCooked;
                    save.ch02ClientsServed = ch02ClientsServed;
                }
            }
        }

        /// <summary>
        /// Verifica si la transición CH01→CH02 está completa.
        /// </summary>
        /// <returns>True si ambos capítulos están en estado avanzado</returns>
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

            return completed;
        }

        /// <summary>
        /// OnDestroy - unsubscribir eventos.
        /// </summary>
        private void OnDestroy()
        {
            ChapterGameEvents.OnCustomerServed -= OnCustomerServed;
            ChapterGameEvents.OnRecipeCooked -= OnRecipeCooked;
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
