using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Implementación de VDC-ATR-024: CH24: Recetas Completo.
    /// Este capítulo define un sistema de recetas completo con 108 recetas auditable,
    /// configuración de estaciones, arte y precios.
    /// </summary>
    public class Chapter24_RecetasCompleto : MonoBehaviour
    {
        [Header("Configuración CH24")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Progreso: Total de recetas desbloqueadas")]
        public int totalRecetasDesbloqueadas = 0;

        [Tooltip("Diccionario de recetas por categoría")]
        [System.NonSerialized] public Dictionary<string, int> recetasPorCategoria = new Dictionary<string, int>();

        [Tooltip("Configuración: Recetas meta por categoría")]
        [System.NonSerialized] public Dictionary<string, int> recetasMetaPorCategoria = new Dictionary<string, int>();

        [Tooltip("Estado: ¿CH24 desbloqueado?")]
        public bool ch24Unlocked = false;

        [Tooltip("Historial de recetas")]
        public List<DatosReceta> historialRecetas = new List<DatosReceta>();

        [Serializable]
        public class DatosReceta
        {
            public string recetaID;
            public string nombreReceta;
            public string categoria;
            public int tiempoCoccion; // en segundos
            public int precioVenta;
            public int ingredientesRequeridos;
            public bool esEstrella; // calidad "Estrella Dorada"
        }

        [Tooltip("Configuración: Recetas meta total")]
        public int recetasMetaTotal = 108;

        /// <summary>
        /// Inicializa el capítulo 24.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                totalRecetasDesbloqueadas = save.totalRecetasDesbloqueadas >= 0 ? save.totalRecetasDesbloqueadas : 0;
                recetasPorCategoria = save.recetasPorCategoria ?? new Dictionary<string, int>();
                recetasMetaPorCategoria = save.recetasMetaPorCategoria ?? new Dictionary<string, int>();
                ch24Unlocked = save.ch24Unlocked;
                historialRecetas = save.historialRecetas ?? new List<DatosReceta>();
            }

            // Inicializar categorías meta si están vacías
            if (recetasMetaPorCategoria.Count == 0)
            {
                recetasMetaPorCategoria = new Dictionary<string, int>
                {
                    ["entrada"] = 20,
                    ["plato_fuerte"] = 40,
                    ["postre"] = 20,
                    ["bebida"] = 15,
                    ["combinado"] = 13
                };
            }

            Debug.Log("[Chapter24_RecetasCompleto] Capítulo 24 inicializado");
        }

        /// <summary>
        /// Desbloquea una receta.
        /// </summary>
        /// <param name="nombreReceta">Nombre de la receta</param>
        /// <param name="categoria">Categoría</param>
        /// <param name="tiempoCoccion">Tiempo de cocción en segundos</param>
        /// <param name="precioVenta">Precio de venta</param>
        /// <param name="ingredientesRequeridos">Número de ingredientes requeridos</param>
        public void DesbloquearReceta(string nombreReceta, string categoria, int tiempoCoccion, int precioVenta, int ingredientesRequeridos)
        {
            totalRecetasDesbloqueadas++;

            if (!recetasPorCategoria.ContainsKey(categoria))
            {
                recetasPorCategoria[categoria] = 0;
            }
            recetasPorCategoria[categoria]++;

            var receta = new DatosReceta
            {
                recetaID = $"rec_{totalRecetasDesbloqueadas}",
                nombreReceta = nombreReceta,
                categoria = categoria,
                tiempoCoccion = tiempoCoccion,
                precioVenta = precioVenta,
                ingredientesRequeridos = ingredientesRequeridos,
                esEstrella = false
            };

            historialRecetas.Add(receta);

            // Mantener historial limitado (últimas 108 recetas)
            if (historialRecetas.Count > recetasMetaTotal)
            {
                historialRecetas.RemoveAt(0);
            }

            // Actualizar save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                save.totalRecetasDesbloqueadas = totalRecetasDesbloqueadas;
                save.recetasPorCategoria = recetasPorCategoria;
                save.recetasMetaPorCategoria = recetasMetaPorCategoria;
                save.ch24Unlocked = ch24Unlocked;
                save.historialRecetas = historialRecetas;
            }

            CheckCH24Progress();
        }

        /// <summary>
        /// Desbloquea recetas festivas estacionales según la estación activa (CH15).
        /// </summary>
        /// <param name="estacion">Nombre de la estación actual</param>
        public void DesbloquearRecetasEstacionales(string estacion)
        {
            switch (estacion?.ToLowerInvariant())
            {
                case "primavera":
                    DesbloquearReceta("rec_ensalada_flores_elqui", "entrada", 15, 250, 3);
                    break;
                case "verano":
                    DesbloquearReceta("rec_mote_huesillos_verano", "postre", 20, 350, 3);
                    break;
                case "otoño":
                    DesbloquearReceta("rec_pastel_choclo_cosecha", "plato_fuerte", 45, 600, 5);
                    break;
                case "invierno":
                    DesbloquearReceta("rec_cazuela_pollo_invierno", "plato_fuerte", 50, 700, 6);
                    break;
            }
        }

        /// <summary>
        /// Marca una receta como "Estrella Dorada".
        /// </summary>
        /// <param name="nombreReceta">Nombre de la receta</param>
        public void MarcarRecetaEstrella(string nombreReceta)
        {
            foreach (var receta in historialRecetas)
            {
                if (receta.nombreReceta == nombreReceta)
                {
                    receta.esEstrella = true;
                    break;
                }
            }

            // Actualizar save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                save.historialRecetas = historialRecetas;
            }
        }

        /// <summary>
        /// Verifica y avanza el progreso CH24.
        /// </summary>
        private void CheckCH24Progress()
        {
            // Condición: Desbloquear 108 recetas
            if (totalRecetasDesbloqueadas >= recetasMetaTotal && !ch24Unlocked)
            {
                ch24Unlocked = true;
                Debug.Log("[Chapter24_RecetasCompleto] CH24 desbloqueado: 108 recetas completadas");

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.totalRecetasDesbloqueadas = totalRecetasDesbloqueadas;
                    save.recetasPorCategoria = recetasPorCategoria;
                    save.recetasMetaPorCategoria = recetasMetaPorCategoria;
                    save.ch24Unlocked = true;
                    save.historialRecetas = historialRecetas;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH24", "Recetas Completo");
            }
        }

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            if (recetasMetaTotal > 0)
            {
                // Recetas desbloqueadas (50% del progreso)
                currentPoints += Mathf.RoundToInt(50f * totalRecetasDesbloqueadas / recetasMetaTotal); // Max 50% a meta

                // Distribución por categoría (30% del progreso)
                int totalRecetasCategoria = 0;
                if (recetasPorCategoria != null)
                {
                    foreach (var kvp in recetasPorCategoria)
                    {
                        totalRecetasCategoria += kvp.Value;
                    }
                }
                currentPoints += Mathf.RoundToInt(30f * totalRecetasCategoria / recetasMetaTotal); // Max 30% a distribución

                // Configuración (20% del progreso)
                if (historialRecetas != null)
                {
                    currentPoints += Mathf.RoundToInt(20f * historialRecetas.Count / recetasMetaTotal); // Max 20% a 108 recetas
                }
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
