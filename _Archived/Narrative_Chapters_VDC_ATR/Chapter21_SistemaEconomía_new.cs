using System;
using UnityEngine;
using VillaDelChef.Save;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// ImplementaciÃ³n de VDC-ATR-021: CH21: Sistema EconÃ³mico CLP.
    /// Este capÃ­tulo define un sistema econÃ³mico simplificado usando solo Pesos Chilenos (CLP).
    /// Sin gemas ni divisas extranjeras, solo moneda local.
    /// </summary>
    public class Chapter21_SistemaEconomÃ­a : MonoBehaviour
    {
        [Header("ConfiguraciÃ³n CH21")]
        [Tooltip("Referencia al contrato de campaÃ±a")]
        public CampaignContract campaignContract;

        [Tooltip("Progreso: Ingresos totales en CLP")]
        public int ingresosTotalesCLP = 0;

        [Tooltip("Progreso: Gastos totales en CLP")]
        public int gastosTotalesCLP = 0;

        [Tooltip("Progreso: Ingresos diarios promedio en CLP")]
        public float ingresosDiariosPromedioCLP = 0f;

        [Tooltip("ConfiguraciÃ³n: Impuesto sobre ventas (%)")]
        public float impuestoVentas = 0.18f; // 18% IVA chileno

        [Tooltip("Estado: Â¿CH21 desbloqueado?")]
        public bool ch21Unlocked = false;

        [Tooltip("Historial de transacciones en CLP")]
        public List<HistorialTransaccionCLP> historialTransacciones = new List<HistorialTransaccionCLP>();

        [Serializable]
        public class HistorialTransaccionCLP
        {
            public string fechaTransaccion;
            public string tipoTransaccion; // "venta", "compra", "impuesto"
            public int cantidadCLP;
            public string descripcion;
        }

        [Tooltip("ConfiguraciÃ³n: Meta de ingresos en CLP para desbloqueo CH21")]
        public int metaIngresosCLP = 50000; // 50,000 CLP meta

        /// <summary>
        /// Inicializa el capÃ­tulo 21.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = SaveManager.Instance?.CurrentSave;
            if (save != null)
            {
                ingresosTotalesCLP = save.ingresosTotalesCLP ?? 0;
                gastosTotalesCLP = save.gastosTotalesCLP ?? 0;
                ingresosDiariosPromedioCLP = save.ingresosDiariosPromedioCLP ?? 0f;
                ch21Unlocked = save.ch21Unlocked ?? false;
                historialTransacciones = save.historialTransacciones ?? new List<HistorialTransaccionCLP>();
            }

            Debug.Log("[Chapter21_SistemaEconomÃ­a] CapÃ­tulo 21 inicializado");
        }

        /// <summary>
        /// Agrega una transacciÃ³n en CLP.
        /// </summary>
        /// <param cantidadCLP">Cantidad en pesos chilenos</param>
        /// <param tipo">Tipo de transacciÃ³n</param>
        /// <param descripcion">DescripciÃ³n</param>
        public void AgregarTransaccionCLP(int cantidadCLP, string tipo, string descripcion)
        {
            ingresosTotalesCLP += cantidadCLP;
            gastosTotalesCLP += Mathf.Max(0, -cantidadCLP); // gastos negativos

            var transaccion = new HistorialTransaccionCLP
            {
                fechaTransaccion = System.DateTime.Now.ToString("HH:mm:ss"),
                tipoTransaccion = tipo,
                cantidadCLP = cantidadCLP,
                descripcion = descripcion
            };

            historialTransacciones.Add(transaccion);

            // Mantener historial limitado (Ãºltimas 50 transacciones)
            if (historialTransacciones.Count > 50)
            {
                historialTransacciones.RemoveAt(0);
            }

            // Calcular impuesto (18% IVA chileno)
            int impuestoCLP = Mathf.RoundToInt(cantidadCLP * impuestoVentas);
            ingresosDiariosPromedioCLP = (ingresosDiariosPromedioCLP * 0.99f) + (cantidadCLP * 0.01f);

            Debug.Log($"[Chapter21_SistemaEconomÃ­a] CLP: +{cantidadCLP}, IVA: {impuestoCLP} CLP");

            // Actualizar save
            var save = SaveManager.Instance?.CurrentSave;
            if (save != null)
            {
                save.ingresosTotalesCLP = ingresosTotalesCLP;
                save.gastosTotalesCLP = gastosTotalesCLP;
                save.ingresosDiariosPromedioCLP = ingresosDiariosPromedioCLP;
                save.ch21Unlocked = ch21Unlocked;
                save.historialTransacciones = historialTransacciones;
            }

            CheckCH21Progress();
        }

        /// <summary>
        /// Verifica y avanza el progreso CH21.
        /// </summary>
        private void CheckCH21Progress()
        {
            // CondiciÃ³n: Ganar 5,000 oro
            if (oroTotalGanado >= metaOro && !ch21Unlocked)
            {
                ch21Unlocked = true;
                Debug.Log("[Chapter21_SistemaEconomÃ­a] CH21 desbloqueado: 5,000 oro ganados");

                // Actualizar save
                var save = SaveManager.Instance?.CurrentSave;
                if (save != null)
                {
                    save.oroTotalGanado = oroTotalGanado;
                    save.ingresosTotalesCLP = ingresosTotalesCLP;
                    save.gastosTotalesCLP = gastosTotalesCLP;
                    save.ingresosDiariosPromedioCLP = ingresosDiariosPromedioCLP;
                    save.ch21Unlocked = ch21Unlocked;
                    save.historialTransacciones = historialTransacciones;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH21", "Sistema EconÃ³mico CLP");
            }
        }

        /// <summary>
        /// Obtiene el progreso del capÃ­tulo (0-100).
        /// </summary>
        /// <return>Progreso porcentual</return>
        public int GetProgress()
        {
            int totalPoints = 100;
            int currentPoints = 0;

            // Ingresos totales en CLP (50% del progreso)
            currentPoints += Mathf.RoundToInt(50f * ingresosTotalesCLP / metaIngresosCLP); // Max 50% a meta

            // Gastos totales en CLP (30% del progreso)
            currentPoints += Mathf.RoundToInt(30f * gastosTotalesCLP / metaIngresosCLP); // Max 30% a meta

            // Ingresos diarios promedio en CLP (20% del progreso)
            currentPoints += Mathf.RoundToInt(20f * ingresosDiariosPromedioCLP / 100f); // Max 20% a 100 ingresos/dÃ­a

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
