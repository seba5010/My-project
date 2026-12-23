using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.Customers;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Implementación de VDC-ATR-022: CH22: Sistema de Clientes Avanzado.
    /// Este capítulo define un sistema de gestión de clientes más sofisticado con
    /// tipos de personalidad, patrones de comportamiento y métricas de satisfacción detalladas.
    /// </summary>
    public class Chapter22_SistemaClientesAvanzado : MonoBehaviour
    {
        [Header("Configuración CH22")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Progreso: Total de clientes atendidos")]
        public int totalClientesAtendidos = 0;

        [Tooltip("Progreso: Clientes por tipo de personalidad")]
        [System.NonSerialized] public Dictionary<string, int> clientesPorPersonalidad = new Dictionary<string, int>();

        [Tooltip("Configuración: Tipos de personalidad disponibles")]
        public List<string> tiposPersonalidad = new List<string>();

        [Tooltip("Estado: ¿CH22 desbloqueado?")]
        public bool ch22Unlocked = false;

        [Tooltip("Historial de clientes")]
        public List<HistorialCliente> historialClientes = new List<HistorialCliente>();

        [Serializable]
        public class HistorialCliente
        {
            public string clienteID;
            public string personalidad;
            public string recetaPedida;
            public float tiempoEspera;
            public int satisfaccion;
            public int propina;
            public bool regreso;
        }

        [Tooltip("Configuración: Clientes meta para desbloqueo")]
        public int clientesMeta = 100;

        /// <summary>
        /// Inicializa el capítulo 22.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                totalClientesAtendidos = save.totalClientesAtendidos >= 0 ? save.totalClientesAtendidos : 0;
                clientesPorPersonalidad = save.clientesPorPersonalidad ?? new Dictionary<string, int>();
                historialClientes = save.historialClientes ?? new List<HistorialCliente>();
                ch22Unlocked = save.ch22Unlocked;
                tiposPersonalidad = save.tiposPersonalidad ?? new List<string>();
            }

            // Inicializar tipos de personalidad si están vacíos
            if (tiposPersonalidad.Count == 0)
            {
                tiposPersonalidad = new List<string>
                {
                    "Impaciente",
                    "Normal",
                    "Exigente",
                    "VIP",
                    "Frecuente"
                };
            }

            Debug.Log("[Chapter22_SistemaClientesAvanzado] Capítulo 22 inicializado");
        }

        /// <summary>
        /// Registra un cliente atendido.
        /// </summary>
        /// <param name="nombreID">ID del cliente</param>
        /// <param name="personalidad">Tipo de personalidad</param>
        /// <param name="satisfaccion">Nivel de satisfacción (1-5)</param>
        /// <param name="propina">Monto de propina</param>
        public void RegistrarClienteAtendido(string nombreID, string personalidad, int satisfaccion, int propina)
        {
            totalClientesAtendidos++;

            if (!clientesPorPersonalidad.ContainsKey(personalidad))
            {
                clientesPorPersonalidad[personalidad] = 0;
            }
            clientesPorPersonalidad[personalidad]++;

            var historial = new HistorialCliente
            {
                clienteID = nombreID,
                personalidad = personalidad,
                satisfaccion = satisfaccion,
                propina = propina,
                tiempoEspera = Time.time,
                recetaPedida = "receta_" + UnityEngine.Random.Range(1, 100),
                regreso = UnityEngine.Random.value > 0.8f // 20% de probabilidad de regresar
            };

            historialClientes.Add(historial);

            // Mantener historial limitado (últimos 100 clientes)
            if (historialClientes.Count > 100)
            {
                historialClientes.RemoveAt(0);
            }

            // Actualizar save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                save.totalClientesAtendidos = totalClientesAtendidos;
                save.clientesPorPersonalidad = clientesPorPersonalidad;
                save.historialClientes = historialClientes;
                save.ch22Unlocked = ch22Unlocked;
            }

            CheckCH22Progress();
        }

        /// <summary>
        /// Sincroniza la atención con el servicio de clientes habituales (RegularCustomerService).
        /// </summary>
        public void SincronizarConClienteHabitual(string clienteID, string recipeID, int satisfaccion)
        {
            var regularService = FindAnyObjectByType<VillaDelChef.Customers.RegularCustomerService>();
            if (regularService != null)
            {
                var perfil = regularService.GetOrCreateProfile(clienteID);
                if (perfil != null)
                {
                    long currentDay = 0;
                    var saveRef = VillaDelChef.Save.SaveManager.Instance != null ? VillaDelChef.Save.SaveManager.Instance.CurrentSave : null;
                    if (saveRef != null) currentDay = saveRef.currentDay;
                    perfil.RecordVisit(satisfaccion / 100f, currentDay, recipeID);
                }
                Debug.Log($"[Chapter22_SistemaClientesAvanzado] Visita sincronizada con RegularCustomerService: {clienteID}");
            }
        }

        /// <summary>
        /// Verifica y avanza el progreso CH22.
        /// </summary>
        private void CheckCH22Progress()
        {
            // Condición: Atender 100 clientes
            if (totalClientesAtendidos >= clientesMeta && !ch22Unlocked)
            {
                ch22Unlocked = true;
                Debug.Log("[Chapter22_SistemaClientesAvanzado] CH22 desbloqueado: 100 clientes atendidos");

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.totalClientesAtendidos = totalClientesAtendidos;
                    save.clientesPorPersonalidad = clientesPorPersonalidad;
                    save.historialClientes = historialClientes;
                    save.ch22Unlocked = true;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH22", "Sistema de Clientes Avanzado");
            }
        }

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            // Clientes atendidos (60% del progreso)
            if (clientesMeta > 0)
            {
                currentPoints += Mathf.RoundToInt(60f * totalClientesAtendidos / clientesMeta); // Max 60% a meta
            }

            // Distribución por personalidad (25% del progreso)
            if (totalClientesAtendidos > 0)
            {
                int totalPersonajes = 0;
                if (clientesPorPersonalidad != null)
                {
                    foreach (var kvp in clientesPorPersonalidad)
                    {
                        totalPersonajes += kvp.Value;
                    }
                }
                currentPoints += Mathf.RoundToInt(25f * totalPersonajes / totalClientesAtendidos); // Max 25% a distribución
            }

            // Historial (15% del progreso)
            if (historialClientes != null)
            {
                currentPoints += Mathf.RoundToInt(15f * historialClientes.Count / 100f); // Max 15% a 100 clientes
            }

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
