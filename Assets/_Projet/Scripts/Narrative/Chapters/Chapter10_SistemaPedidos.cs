using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.Progression;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Customers;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Implementación de CH10: Sistema de Pedidos y Colas.
    /// Este capítulo define el sistema de gestión de pedidos de clientes,
    /// colas de espera, y procesamiento de órdenes en el restaurante.
    /// </summary>
    public class Chapter10_SistemaPedidos : MonoBehaviour
    {
        [Header("Configuración CH10")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Progreso: Total de pedidos procesados")]
        public int totalPedidosProcesados = 0;

        [Tooltip("Progreso: Pedidos en cola actual")]
        public int pedidosEnColaActual = 0;

        [Tooltip("Progreso: Tiempo máximo de espera (minutos)")]
        public float tiempoMaximoEspera = 30f;

        [Tooltip("Historial de pedidos")]
        public List<HistorialPedido> historialPedidos = new List<HistorialPedido>();

        [Serializable]
        public class HistorialPedido
        {
            public string fechaHora;
            public string clienteID;
            public string recetaID;
            public int tiempoEspera; // minutos
            public bool completadoExitoso;
            public int propinaRecibida;
        }

        [Tooltip("Configuración: Tamaño máximo de cola")]
        public int tamanioMaximoCola = 10;

        [Tooltip("Estado: ¿CH10 desbloqueado?")]
        public bool ch10Unlocked = false;

        [Tooltip("Configuración: Tiempo de procesamiento base (segundos)")]
        public float tiempoProcesamientoBase = 60f;

        /// <summary>
        /// Inicializa el capítulo 10.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                totalPedidosProcesados = save.totalPedidosProcesados >= 0 ? save.totalPedidosProcesados : 0;
                pedidosEnColaActual = save.pedidosEnColaActual >= 0 ? save.pedidosEnColaActual : 0;
                tiempoMaximoEspera = save.tiempoMaximoEspera >= 0f ? save.tiempoMaximoEspera : 30f;
                ch10Unlocked = save.ch10Unlocked;
                historialPedidos = save.historialPedidos ?? new List<HistorialPedido>();
            }

            // Registrar eventos
            ChapterGameEvents.OnOrderStarted += OnOrderStarted;
            ChapterGameEvents.OnOrderCompletedWithResult += OnOrderCompleted;

            Debug.Log("[Chapter10_SistemaPedidos] Capítulo 10 inicializado");
        }

        /// <summary>
        /// Evento cuando un pedido es iniciado.
        /// </summary>
        /// <param name="customer">Cliente que hizo el pedido</param>
        /// <param name="recipe">Receta pedida</param>
        private void OnOrderStarted(VillaDelChef.ScriptableObjects.CustomerSO customer, VillaDelChef.ScriptableObjects.RecipeSO recipe)
        {
            if (customer == null || recipe == null) return;

            // Aumentar pedidos en cola (máximo tamaño)
            pedidosEnColaActual = Mathf.Min(pedidosEnColaActual + 1, tamanioMaximoCola);

            // Registrar en historial
            RegistrarPedido(new HistorialPedido
            {
                fechaHora = System.DateTime.Now.ToString("HH:mm:ss"),
                clienteID = customer.customerID,
                recetaID = recipe.recipeID,
                tiempoEspera = 0, // Se calculará al completar
                completadoExitoso = false
            });

            totalPedidosProcesados++;
            CheckCH10Progress();
        }

        /// <summary>
        /// Evento cuando un pedido es completado.
        /// </summary>
        /// <param name="customer">Cliente que recibió el pedido</param>
        /// <param name="recipe">Receta servida</param>
        /// <param name="success">¿Fue exitoso?</param>
        private void OnOrderCompleted(VillaDelChef.ScriptableObjects.CustomerSO customer, VillaDelChef.ScriptableObjects.RecipeSO recipe, bool success)
        {
            if (customer == null || recipe == null) return;

            // Reducir pedidos en cola
            pedidosEnColaActual = Mathf.Max(pedidosEnColaActual - 1, 0);

            // Actualizar último pedido en historial
            if (historialPedidos.Count > 0)
            {
                var lastPedido = historialPedidos[historialPedidos.Count - 1];
                lastPedido.tiempoEspera = Mathf.RoundToInt(CalcularTiempoEspera());
                lastPedido.completadoExitoso = success;

                if (success)
                {
                    lastPedido.propinaRecibida = CalcularPropina(success);
                }
            }

            CheckCH10Progress();
        }

        /// <summary>
        /// Calcula el tiempo de espera de un pedido.
        /// </summary>
        /// <returns>Tiempo en minutos</returns>
        private float CalcularTiempoEspera()
        {
            // Simulación: tiempo desde pedido hasta servicio
            return UnityEngine.Random.Range(5f, tiempoMaximoEspera);
        }

        /// <summary>
        /// Calcula la propina recibida.
        /// </summary>
        /// <param name="success">¿Fue exitoso el pedido?</param>
        /// <returns>Monto de propina</returns>
        private int CalcularPropina(bool success)
        {
            if (!success) return 0;

            // Propina base + bonificación por rapidez
            int basePropina = 20;
            int bonificacionRapidez = Mathf.RoundToInt((tiempoMaximoEspera - CalcularTiempoEspera()) / tiempoMaximoEspera * 20);

            return basePropina + bonificacionRapidez;
        }

        /// <summary>
        /// Registra un pedido en el historial.
        /// </summary>
        /// <param name="pedido">Objeto de historial de pedido</param>
        private void RegistrarPedido(HistorialPedido pedido)
        {
            historialPedidos.Add(pedido);

            // Mantener historial limitado (últimos 50 pedidos)
            if (historialPedidos.Count > 50)
            {
                historialPedidos.RemoveAt(0);
            }

            // Actualizar save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                save.totalPedidosProcesados = totalPedidosProcesados;
                save.pedidosEnColaActual = pedidosEnColaActual;
                save.tiempoMaximoEspera = tiempoMaximoEspera;
                save.ch10Unlocked = ch10Unlocked;
                save.historialPedidos = historialPedidos;
            }
        }

        /// <summary>
        /// Verifica y avanza el progreso CH10.
        /// </summary>
        private void CheckCH10Progress()
        {
            // Condición: Procesar 30 pedidos en total
            if (totalPedidosProcesados >= 30 && !ch10Unlocked)
            {
                ch10Unlocked = true;
                Debug.Log("[Chapter10_SistemaPedidos] CH10 desbloqueado: 30 pedidos procesados");

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.totalPedidosProcesados = totalPedidosProcesados;
                    save.pedidosEnColaActual = pedidosEnColaActual;
                    save.tiempoMaximoEspera = tiempoMaximoEspera;
                    save.ch10Unlocked = true;
                    save.historialPedidos = historialPedidos;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH10", "Sistema de Pedidos");
            }
        }

        /// <summary>
        /// Obtiene el historial de pedidos.
        /// </summary>
        /// <returns>Lista de historial de pedidos</returns>
        public List<HistorialPedido> GetHistorialPedidos() => historialPedidos;

        /// <summary>
        /// Obtiene el tiempo promedio de espera.
        /// </summary>
        /// <returns>Tiempo promedio en minutos</returns>
        public float GetTiempoPromedioEspera()
        {
            if (historialPedidos.Count == 0) return 0f;

            float suma = 0f;
            foreach (var pedido in historialPedidos)
            {
                suma += pedido.tiempoEspera;
            }
            return suma / historialPedidos.Count;
        }

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            // Pedidos procesados (50% del progreso)
            currentPoints += Mathf.RoundToInt(50f * totalPedidosProcesados / 30f); // Max 50% a 30 pedidos

            // Pedidos en cola (30% del progreso) - menor es mejor
            if (tamanioMaximoCola > 0)
            {
                currentPoints += Mathf.RoundToInt(30f * (1f - (float)pedidosEnColaActual / tamanioMaximoCola)); // Max 30% a 0 en cola
            }

            // Tiempo de espera (20% del progreso) - menor es mejor
            if (tiempoMaximoEspera > 0f)
            {
                float tiempoPromedio = GetTiempoPromedioEspera();
                currentPoints += Mathf.RoundToInt(20f * (1f - tiempoPromedio / tiempoMaximoEspera)); // Max 20% a 0 tiempo
            }

            return Mathf.Clamp(currentPoints, 0, 100);
        }

        /// <summary>
        /// OnDestroy - unsubscribir eventos.
        /// </summary>
        private void OnDestroy()
        {
            ChapterGameEvents.OnOrderStarted -= OnOrderStarted;
            ChapterGameEvents.OnOrderCompletedWithResult -= OnOrderCompleted;
        }
    }

    /// <summary>
    /// Eventos estáticos para desbloqueo de capítulos.
    /// </summary>
    public static class Chapter10Events
    {
        public static event Action OnCH10Unlocked;

        public static void TriggerCH10Unlocked()
        {
            OnCH10Unlocked?.Invoke();
        }
    }
}
