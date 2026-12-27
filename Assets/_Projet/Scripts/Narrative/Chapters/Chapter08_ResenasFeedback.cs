using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.Progression;
using VillaDelChef.Managers;
using VillaDelChef.Customers;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Implementación de CH08: Reseñas y Feedback.
    /// Este capítulo define el sistema de recolección y gestión de reseñas
    /// de clientes, permitiendo al jugador mejorar su restaurante basado
    /// en feedback cualitativo y cuantitativo.
    /// </summary>
    public class Chapter08_ResenasFeedback : MonoBehaviour
    {
        [Header("Configuración CH08")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Progreso: Total de reseñas recolectadas")]
        public int totalReseñas = 0;

        [Tooltip("Progreso: Reseñas positivas (4-5 estrellas)")]
        public int reseñasPositivas = 0;

        [Tooltip("Progreso: Reseñas neutrales (3 estrellas)")]
        public int reseñasNeutrales = 0;

        [Tooltip("Progreso: Reseñas negativas (1-2 estrellas)")]
        public int reseñasNegativas = 0;

        [Tooltip("Calificación promedio actual")]
        public float calificacionPromedio = 3f;

        [Tooltip("Historial de reseñas")]
        public List<ReseñaHistorial> historialReseñas = new List<ReseñaHistorial>();

        [Serializable]
        public class ReseñaHistorial
        {
            public string fecha;
            public string clienteID;
            public int calificacion; // 1-5
            public string comentario; // Texto breve del feedback
            public bool mencionóMejoras; // ¿Sugirió mejoras específicas?
        }

        [Tooltip("Configuración: Meta de reseñas para desbloqueo CH08")]
        public int metaReseñas = 20;

        [Tooltip("Configuración: Porcentaje mínimo de reseñas positivas")]
        public float metaPorcentajePositivas = 0.7f; // 70%

        [Tooltip("Estado: ¿CH08 desbloqueado?")]
        public bool ch08Unlocked = false;

        /// <summary>
        /// Inicializa el capítulo 8.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                totalReseñas = save.totalReseñas >= 0 ? save.totalReseñas : 0;
                reseñasPositivas = save.reseñasPositivas >= 0 ? save.reseñasPositivas : 0;
                reseñasNeutrales = save.reseñasNeutrales >= 0 ? save.reseñasNeutrales : 0;
                reseñasNegativas = save.reseñasNegativas >= 0 ? save.reseñasNegativas : 0;
                calificacionPromedio = save.calificacionPromedio >= 0f ? save.calificacionPromedio : 3f;
                historialReseñas = save.historialReseñas ?? new List<ReseñaHistorial>();
                ch08Unlocked = save.ch08Unlocked;
            }

            // Registrar eventos
            ChapterGameEvents.OnCustomerServedWithRecipe += OnCustomerServedForReview;
            ChapterGameEvents.OnReviewSubmitted += OnReviewSubmitted;

            Debug.Log("[Chapter08_ResenasFeedback] Capítulo 8 inicializado");
        }

        /// <summary>
        /// Evento cuando un cliente es servido (para recolectar reseña).
        /// </summary>
        /// <param name="customer">Cliente servido</param>
        /// <param name="recipe">Receta servida</param>
        private void OnCustomerServedForReview(VillaDelChef.ScriptableObjects.CustomerSO customer, VillaDelChef.ScriptableObjects.RecipeSO recipe)
        {
            if (customer == null || recipe == null) return;

            // Generar reseña automática basada en factores
            GenerarReseñaAutomatica(customer, recipe);
        }

        /// <summary>
        /// Genera una reseña automática basada en la calidad del servicio.
        /// </summary>
        /// <param name="customer">Cliente servido</param>
        /// <param name="recipe">Receta servida</param>
        private void GenerarReseñaAutomatica(VillaDelChef.ScriptableObjects.CustomerSO customer, VillaDelChef.ScriptableObjects.RecipeSO recipe)
        {
            int calificacion = 3; // Base neutral
            string comentario = "";
            bool mencionóMejoras = false;

            // Factores que mejoran calificación
            if (recipe != null)
            {
                // Receta completa = mejor calificación
                if (recipe != null && VillaDelChef.Managers.RecipeMasteryManager.Instance != null && VillaDelChef.Managers.RecipeMasteryManager.Instance.IsRecipeMastered(recipe.recipeID)) { calificacion++; comentario += "Buena receta! "; }
                
                // Ingredientes frescos (simulado)
                calificacion += recipe.requiredIngredients != null && recipe.requiredIngredients.Count >= 3 ? 1 : 0;
            }

            // Factores del cliente (personalidad)
            if (customer != null)
            {
                // Clientes exigentes dan calificaciones más variables
                // Simulación: a veces +1 o -1
                int variacion = UnityEngine.Random.Range(-1, 2);
                calificacion = Mathf.Clamp(calificacion + variacion, 1, 5);
            }

            // Determinar tipo de reseña
            if (calificacion >= 4)
            {
                reseñasPositivas++;
                comentario += "¡Excelente servicio! Recomendado.";
            }
            else if (calificacion == 3)
            {
                reseñasNeutrales++;
                comentario += "Fue aceptable.";
            }
            else
            {
                reseñasNegativas++;
                mencionóMejoras = true; // Reseñas negativas suelen sugerir mejoras
                comentario += "Necesita mejorar.";
            }

            totalReseñas++;

            // Crear historial
            var reseña = new ReseñaHistorial
            {
                fecha = System.DateTime.Now.ToString("HH:mm"),
                clienteID = (customer != null ? customer.customerID : null) ?? "desconocido",
                calificacion = calificacion,
                comentario = comentario,
                mencionóMejoras = mencionóMejoras
            };

            historialReseñas.Add(reseña);

            // Mantener historial limitado (últimas 100 reseñas)
            if (historialReseñas.Count > 100)
            {
                historialReseñas.RemoveAt(0);
            }

            // Actualizar calificación promedio
            ActualizarCalificacionPromedio();

            // Verificar condición de desbloqueo CH08
            CheckCH08Progress();
        }

        /// <summary>
        /// Actualiza la calificación promedio.
        /// </summary>
        private void ActualizarCalificacionPromedio()
        {
            if (historialReseñas.Count == 0)
            {
                calificacionPromedio = 3f;
                return;
            }

            int suma = 0;
            foreach (var reseña in historialReseñas)
            {
                suma += reseña.calificacion;
            }
            calificacionPromedio = (float)suma / historialReseñas.Count;
        }

        /// <summary>
        /// Evento cuando se sube una reseña (manual o automática).
        /// </summary>
        /// <param name="review">Objeto de reseña</param>
        private void OnReviewSubmitted(ReseñaHistorial review)
        {
            if (historialReseñas.Contains(review)) return;

            historialReseñas.Add(review);
            totalReseñas++;
            ActualizarCalificacionPromedio();

            // Actualizar conteos
            switch (review.calificacion)
            {
                case >= 4: reseñasPositivas++; break;
                case 3: reseñasNeutrales++; break;
                case <= 2: reseñasNegativas++; break;
            }

            CheckCH08Progress();
        }

        /// <summary>
        /// Verifica y avanza el progreso CH08.
        /// </summary>
        private void CheckCH08Progress()
        {
            // Condición 1: Recolectar 20 reseñas
            if (totalReseñas >= metaReseñas && reseñasPositivas >= Mathf.RoundToInt(metaReseñas * metaPorcentajePositivas) && !ch08Unlocked)
            {
                ch08Unlocked = true;
                Debug.Log("[Chapter08_ResenasFeedback] CH08 desbloqueado: 20 reseñas con 70% positivas");

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.totalReseñas = totalReseñas;
                    save.reseñasPositivas = reseñasPositivas;
                    save.reseñasNeutrales = reseñasNeutrales;
                    save.reseñasNegativas = reseñasNegativas;
                    save.calificacionPromedio = calificacionPromedio;
                    save.historialReseñas = historialReseñas;
                    save.ch08Unlocked = true;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH08", "Reseñas y Feedback");
            }
        }

        /// <summary>
        /// Registra una reseña manual.
        /// </summary>
        /// <param name="calibracion">Calificación 1-5</param>
        /// <param name="comentario">Comentario del cliente</param>
        /// <param name="clienteID">ID del cliente</param>
        public void RegistrarReseñaManual(int calificacion, string comentario, string clienteID)
        {
            var reseña = new ReseñaHistorial
            {
                fecha = System.DateTime.Now.ToString("HH:mm"),
                clienteID = clienteID,
                calificacion = calificacion,
                comentario = comentario,
                mencionóMejoras = calificacion <= 2
            };

            OnReviewSubmitted(reseña);
        }

        /// <summary>
        /// Obtiene el historial de reseñas.
        /// </summary>
        /// <returns>Lista de reseñas históricas</returns>
        public List<ReseñaHistorial> GetHistorialReseñas() => historialReseñas;

        /// <summary>
        /// Obtiene el porcentaje de reseñas positivas.
        /// </summary>
        /// <returns>Porcentaje 0-1</returns>
        public float GetPorcentajeReseñasPositivas()
        {
            if (totalReseñas == 0) return 0f;
            return (float)reseñasPositivas / totalReseñas;
        }

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            // Total de reseñas (40% del progreso)
            if (metaReseñas > 0)
            {
                currentPoints += Mathf.RoundToInt(40f * totalReseñas / metaReseñas); // Max 40% a 20 reseñas
            }

            // Reseñas positivas (30% del progreso)
            currentPoints += Mathf.RoundToInt(30f * GetPorcentajeReseñasPositivas()); // Max 30% a 100% positivas

            // Calificación promedio (30% del progreso)
            if (totalReseñas > 0)
                currentPoints += Mathf.RoundToInt(30f * calificacionPromedio / 5f); // Max 30% a 5 estrellas (sin reseñas no suma)

            return Mathf.Clamp(currentPoints, 0, 100);
        }

        /// <summary>
        /// OnDestroy - unsubscribir eventos.
        /// </summary>
        private void OnDestroy()
        {
            ChapterGameEvents.OnCustomerServedWithRecipe -= OnCustomerServedForReview;
            ChapterGameEvents.OnReviewSubmitted -= OnReviewSubmitted;
        }
    }

    /// <summary>
    /// Eventos estáticos para desbloqueo de capítulos.
    /// </summary>
    public static class Chapter08Events
    {
        public static event Action OnCH08Unlocked;

        public static void TriggerCH08Unlocked()
        {
            OnCH08Unlocked?.Invoke();
        }
    }
}
