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
    /// Implementación de CH07: Sistema de Reputación.
    /// Este capítulo define el sistema de reputación del restaurante,
    /// basado en satisfacción del cliente, propinas y calidad del servicio.
    /// </summary>
    public class Chapter07_ReputacionResenas : MonoBehaviour
    {
        [Header("Configuración CH07")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Nivel actual de reputación (1-5 estrellas)")]
        public int reputacionEstrellas = 1;

        [Tooltip("Calificacion promedio del local (1 a 5 estrellas)")]
        public float calificacionPromedio = 3f;

        [Tooltip("Puntos de reputación acumulados")]
        public int reputacionPuntos = 0;

        [Tooltip("Progreso: Total de clientes servidos")]
        public int totalClientesServidos = 0;

        [Tooltip("Progreso: Suma total de propinas")]
        public int totalPropinas = 0;

        [Tooltip("Estado: ¿CH07 desbloqueado?")]
        public bool ch07Unlocked = false;

        [Tooltip("Historial de calificaciones por cliente")]
        public List<int> calificacionesCliente = new List<int>();

        [Tooltip("Configuración: Puntaje mínimo para siguiente estrella")]
        public int puntajeSiguienteEstrella = 100;

        [Tooltip("Configuración: Factor de propina sobre base")]
        public float factorPropina = 0.15f; // 15% sobre base

        /// <summary>
        /// Inicializa el capítulo 7.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                reputacionEstrellas = save.reputacionEstrellas >= 0 ? save.reputacionEstrellas : 1;
                reputacionPuntos = save.reputacionPuntos >= 0 ? save.reputacionPuntos : 0;
                totalClientesServidos = save.totalClientesServidos >= 0 ? save.totalClientesServidos : 0;
                totalPropinas = save.totalPropinas >= 0 ? save.totalPropinas : 0;
                ch07Unlocked = save.ch07Unlocked;
                calificacionesCliente = save.calificacionesCliente ?? new List<int>();
            }

            // Registrar eventos
            ChapterGameEvents.OnCustomerServedWithRecipe += OnCustomerServed;
            ChapterGameEvents.OnTipReceived += OnTipReceived;

            Debug.Log("[Chapter07_ReputacionResenas] Capítulo 7 inicializado");
        }

        /// <summary>
        /// Evento cuando un cliente es servido.
        /// </summary>
        /// <param name="customer">Cliente servido</param>
        /// <param name="recipe">Receta servida</param>
        private void OnCustomerServed(VillaDelChef.ScriptableObjects.CustomerSO customer, VillaDelChef.ScriptableObjects.RecipeSO recipe)
        {
            if (customer == null || recipe == null) return;

            totalClientesServidos++;

            // Calcular satisfacción y actualizar reputación
            CalcularSatisfaccionYReputacion(customer, recipe);

            // Verificar condición de desbloqueo CH07
            CheckCH07Progress();
        }

        /// <summary>
        /// Calcula satisfacción y actualiza reputación.
        /// </summary>
        /// <param name="customer">Cliente servido</param>
        /// <param name="recipe">Receta servida</param>
        private void CalcularSatisfaccionYReputacion(VillaDelChef.ScriptableObjects.CustomerSO customer, VillaDelChef.ScriptableObjects.RecipeSO recipe)
        {
            int satisfaccion = 3; // Valor base

            // Factores que afectan satisfacción
            if (recipe != null)
            {
                // Bonificación por receta completada (todos ingredientes)
                if (recipe != null && VillaDelChef.Managers.RecipeMasteryManager.Instance != null && VillaDelChef.Managers.RecipeMasteryManager.Instance.IsRecipeMastered(recipe.recipeID)) satisfaccion += 1;
                
                // Bonificación por tiempo rápido (simulado)
                satisfaccion += 1;
            }

            // Propina basada en satisfacción
            int propina = Mathf.RoundToInt((recipe != null ? recipe.sellPrice : (int?)null) ?? 50 * factorPropina * satisfaccion);
            totalPropinas += propina;

            // Actualizar puntos de reputación
            reputacionPuntos += satisfaccion;

            // Registrar calificación
            calificacionesCliente.Add(satisfaccion);
            if (calificacionesCliente.Count > 50) // Mantener últimos 50
            {
                calificacionesCliente.RemoveAt(0);
            }

            // Actualizar estrellas cada 100 puntos
            int nuevasEstrellas = Mathf.FloorToInt(reputacionPuntos / puntajeSiguienteEstrella);
            if (nuevasEstrellas > reputacionEstrellas)
            {
                reputacionEstrellas = nuevasEstrellas;
                Debug.Log($"[Chapter07_ReputacionResenas] Nueva estrella de reputación: {reputacionEstrellas}★");
            }

            // Actualizar save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                save.reputacionEstrellas = reputacionEstrellas;
                save.reputacionPuntos = reputacionPuntos;
                save.totalClientesServidos = totalClientesServidos;
                save.totalPropinas = totalPropinas;
                save.ch07Unlocked = ch07Unlocked;
                save.calificacionesCliente = calificacionesCliente;
            }
        }

        /// <summary>
        /// Evento cuando se recibe una propina.
        /// </summary>
        /// <param name="amount">Monto de la propina</param>
        private void OnTipReceived(int amount)
        {
            totalPropinas += amount;
            CheckCH07Progress();
        }

        /// <summary>
        /// Verifica y avanza el progreso CH07.
        /// </summary>
        private void CheckCH07Progress()
        {
            // Condición: Alcanzar 3 estrellas de reputación
            if (reputacionEstrellas >= 3 && !ch07Unlocked)
            {
                ch07Unlocked = true;
                Debug.Log("[Chapter07_ReputacionResenas] CH07 desbloqueado: 3★ reputación alcanzada");

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.reputacionEstrellas = reputacionEstrellas;
                    save.reputacionPuntos = reputacionPuntos;
                    save.totalClientesServidos = totalClientesServidos;
                    save.totalPropinas = totalPropinas;
                    save.ch07Unlocked = true;
                    save.calificacionesCliente = calificacionesCliente;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH07", "Reputación");
            }
        }

        /// <summary>
        /// Registra una calificación de cliente.
        /// </summary>
        /// <param name="calificacion">Puntuación 1-5</param>
        public void RegistrarCalificacion(int calificacion)
        {
            calificacionesCliente.Add(calificacion);
            if (calificacionesCliente.Count > 50)
            {
                calificacionesCliente.RemoveAt(0);
            }
            CheckCH07Progress();
        }

        /// <summary>
        /// Obtiene el promedio de calificaciones.
        /// </summary>
        /// <returns>Promedio 1-5</returns>
        public float GetPromedioCalificaciones()
        {
            if (calificacionesCliente.Count == 0) return 3f;
            int sum = 0;
            foreach (int cal in calificacionesCliente) sum += cal;
            return (float)sum / calificacionesCliente.Count;
        }

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            // Estrellas de reputación (40% del progreso)
            currentPoints += Mathf.RoundToInt(40f * reputacionEstrellas / 3f); // Max 40% a 3 estrellas

            // Clientes servidos (30% del progreso)
            currentPoints += Mathf.RoundToInt(30f * totalClientesServidos / 100f); // Max 30% a 100 clientes

            // Propinas totales (30% del progreso)
            currentPoints += Mathf.RoundToInt(30f * totalPropinas / 500f); // Max 30% a 500 propinas

            return Mathf.Clamp(currentPoints, 0, 100);
        }

        /// <summary>
        /// OnDestroy - unsubscribir eventos.
        /// </summary>
        private void OnDestroy()
        {
            ChapterGameEvents.OnCustomerServedWithRecipe -= OnCustomerServed;
            ChapterGameEvents.OnTipReceived -= OnTipReceived;
        }
    }

    /// <summary>
    /// Eventos estáticos para desbloqueo de capítulos.
    /// </summary>
    public static class Chapter07Events
    {
        public static event Action OnCH07Unlocked;

        public static void TriggerCH07Unlocked()
        {
            OnCH07Unlocked?.Invoke();
        }
    }
}
