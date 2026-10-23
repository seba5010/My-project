using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.Progression;
using VillaDelChef.Narrative;

namespace VillaDelChef.Narrative
{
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

        [Tooltip("Estado: ¿CH01 completado?")]
        public bool ch01Completed = false;

        [Tooltip("Estado: ¿CH02 desbloqueado?")]
        public bool ch02Unlocked = false;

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
                ch01Completed = save.ch01Completed ?? false;
                ch02Unlocked = save.ch02Unlocked ?? false;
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
            if (ch01Completed)
            {
                ch02ClientsServed++;
                CheckCH02Progress();
            }
            else if (!ch01Completed)
            {
                ch01ServicesServed++;
                CheckCH01Progress();
            }
        }

        /// <summary>
        /// Evento cuando se cocina una receta.
        /// Mantiene el contador de recetas cocinadas en CH02 para estadísticas.
        /// NOTA: CH02 se desbloquea automáticamente al completar CH01 (via UnlockCH02),
        /// por lo que la condición !ch02Unlocked nunca es true aquí. El contador
        /// ch02RecipesCooked se preserva únicamente como dato estadístico.
        /// </summary>
        /// <param name="recipe">Receta cocinada</param>
        private void OnRecipeCooked(VillaDelChef.ScriptableObjects.RecipeSO recipe)
        {
            if (ch01Completed)
            {
                ch02RecipesCooked++;
                // ch02Unlocked ya fue establecido por UnlockCH02() al completar CH01.
                // No se llama a CheckCH02Progress() aquí para evitar lógica redundante.
            }
        }


        /// <summary>
        /// Verifica y avanza el progreso CH01.
        /// </summary>
        private void CheckCH01Progress()
        {
            // CH01: Servir primer cliente (objetivo objetivo 1)
            if (ch01ServicesServed >= 1 && !ch01Completed)
            {
                ch01Completed = true;
                Debug.Log("[Chapter01_02_PrimerFuego] CH01 completado: Primer cliente servido");

                // Actualizar save
                var save = SaveManager.Instance?.CurrentSave;
                if (save != null)
                {
                    save.ch01Completed = true;
                    save.ch01ServicesServed = ch01ServicesServed;
                }

                // Desbloquear CH02
                UnlockCH02();
            }
        }

        /// <summary>
        /// Verifica y avanza el progreso CH02.
        /// </summary>
        private void CheckCH02Progress()
        {
            // CH02: Cocinar primera receta
            if (ch02RecipesCooked >= 1 && !ch02Unlocked)
            {
                // Verificar que CH01 esté completado
                if (ch01Completed)
                {
                    ch02Unlocked = true;
                    Debug.Log("[Chapter01_02_PrimerFuego] CH02 desbloqueado: Primer fuego alcanzado");

                    // Actualizar save
                    var save = SaveManager.Instance?.CurrentSave;
                    if (save != null)
                    {
                        save.ch02Unlocked = true;
                        save.ch02RecipesCooked = ch02RecipesCooked;
                        save.ch02ClientsServed = ch02ClientsServed;
                    }

                    // Disparar evento de desbloqueo
                    ChapterGameEvents.TriggerChapterUnlocked("CH02", "Primer Fuego");
                }
            }
        }

        /// <summary>
        /// Desbloquea el capítulo 2.
        /// </summary>
        private void UnlockCH02()
        {
            ch02Unlocked = true;
            ch02RecipesCooked = 0;
            ch02ClientsServed = 0;

            Debug.Log("[Chapter01_02_PrimerFuego] CH02 desbloqueado automáticamente después de CH01");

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
        /// <returns>True si ambos capítulos están en estado avanzado</returns>
        public bool IsTransitionComplete()
        {
            return ch01Completed && ch02Unlocked;
        }

        /// <summary>
        /// Obtiene el progreso combinado CH01+CH02.
        /// </summary>
        /// <returns>Progreso total (0-100)</returns>
        public int GetCombinedProgress()
        {
            int total = 0;
            int completed = 0;

            if (!ch01Completed) { total += 50; completed += ch01ServicesServed >= 1 ? 50 : 0; }
            else { completed += 50; } // CH01 completo = 50%

            if (!ch02Unlocked) { total += 50; completed += ch02RecipesCooked >= 1 && ch01Completed ? 50 : 0; }
            else { completed += 50; } // CH02 desbloqueado = 50%

            return Mathf.RoundToInt((float)completed / total * 100);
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
