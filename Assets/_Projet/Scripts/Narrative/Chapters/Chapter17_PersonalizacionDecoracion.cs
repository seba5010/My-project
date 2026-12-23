using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.Progression;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Inventory;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Implementación de VDC-ATR-017: CH17: Sistema de Personalización y Decoración.
    /// Este capítulo define el sistema de personalización del restaurante y decoración,
    /// permitiendo al jugador modificar la apariencia de su establecimiento con muebles,
    /// decoraciones y elementos visuales.
    /// </summary>
    public class Chapter17_PersonalizacionDecoracion : MonoBehaviour
    {
        [Header("Configuración CH17")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Progreso: Total de elementos de decoración colocados")]
        public int totalElementosDecoracion = 0;

        [Tooltip("Progreso: Elementos por categoría (muebles, decoraciones, etc.)")]
        [System.NonSerialized] public Dictionary<string, int> elementosPorCategoria = new Dictionary<string, int>();

        [Tooltip("Configuración: Categorías de decoración")]
        public List<string> categoriasDecoracion = new List<string>();

        [Tooltip("Estado: ¿CH17 desbloqueado?")]
        public bool ch17Unlocked = false;

        [Tooltip("Configuración: Número total de elementos meta")]
        public int totalElementosMeta = 25;

        [Tooltip("Historial de elementos colocados")]
        public List<HistorialElemento> historialElementos = new List<HistorialElemento>();

        [Serializable]
        public class HistorialElemento
        {
            public string elementoID;
            public string nombreElemento;
            public string categoria;
            public string fechaColocacion;
            public Vector3 posicion;
            public Quaternion rotacion;
        }

        /// <summary>
        /// Inicializa el capítulo 17.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                totalElementosDecoracion = save.totalElementosDecoracion >= 0 ? save.totalElementosDecoracion : 0;
                elementosPorCategoria = save.elementosPorCategoria ?? new Dictionary<string, int>();
                categoriasDecoracion = save.categoriasDecoracion ?? new List<string>();
                historialElementos = save.historialElementos ?? new List<HistorialElemento>();
                ch17Unlocked = save.ch17Unlocked;
            }

            // Inicializar categorías si están vacías
            if (categoriasDecoracion.Count == 0)
            {
                CategoriasPorDefecto();
            }

            Debug.Log("[Chapter17_PersonalizacionDecoracion] Capítulo 17 inicializado");
        }

        /// <summary>
        /// Categorías por defecto.
        /// </summary>
        private void CategoriasPorDefecto()
        {
            categoriasDecoracion = new List<string>
            {
                "Mesas",
                "Sillas",
                "Iluminación",
                "Pisos",
                "Paredes",
                "Accesorios",
                "Plantas",
                "Arte"
            };
        }

        /// <summary>
        /// Coloca un elemento de decoración.
        /// </summary>
        /// <param name="nombreElemento">Nombre del elemento</param>
        /// <param name="categoria">Categoría del elemento</param>
        /// <param name="posicion">Posición en el mundo</param>
        /// <param name="rotacion">Rotación del elemento</param>
        /// <returns>True si se colocó exitosamente</returns>
        public bool ColocarElemento(string nombreElemento, string categoria, Vector3 posicion, Quaternion rotacion)
        {
            if (!elementosPorCategoria.ContainsKey(categoria))
            {
                elementosPorCategoria[categoria] = 0;
            }

            totalElementosDecoracion++;
            elementosPorCategoria[categoria]++;

            var historial = new HistorialElemento
            {
                elementoID = nombreElemento,
                nombreElemento = nombreElemento,
                categoria = categoria,
                fechaColocacion = System.DateTime.Now.ToString("dd/MM/yyyy HH:mm"),
                posicion = posicion,
                rotacion = rotacion
            };

            historialElementos.Add(historial);

            // Mantener historial limitado (últimos 50 elementos)
            if (historialElementos.Count > 50)
            {
                historialElementos.RemoveAt(0);
            }

            // Actualizar save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                save.totalElementosDecoracion = totalElementosDecoracion;
                save.elementosPorCategoria = elementosPorCategoria;
                save.categoriasDecoracion = categoriasDecoracion;
                save.historialElementos = historialElementos;
                save.ch17Unlocked = ch17Unlocked;
            }

            CheckCH17Progress();
            return true;
        }

        /// <summary>
        /// Verifica y avanza el progreso CH17.
        /// </summary>
        private void CheckCH17Progress()
        {
            // Condición: Colocar 25 elementos de decoración
            if (totalElementosDecoracion >= totalElementosMeta && !ch17Unlocked)
            {
                ch17Unlocked = true;
                Debug.Log("[Chapter17_PersonalizacionDecoracion] CH17 desbloqueado: 25 elementos de decoración colocados");

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.totalElementosDecoracion = totalElementosDecoracion;
                    save.elementosPorCategoria = elementosPorCategoria;
                    save.categoriasDecoracion = categoriasDecoracion;
                    save.historialElementos = historialElementos;
                    save.ch17Unlocked = true;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH17", "Personalización y Decoración");
            }
        }

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            if (totalElementosMeta > 0)
            {
                // Elementos colocados (60% del progreso)
                currentPoints += Mathf.RoundToInt(60f * totalElementosDecoracion / totalElementosMeta); // Max 60% a 25 elementos

                // Distribución por categorías (25% del progreso)
                int totalCategorias = 0;
                if (elementosPorCategoria != null)
                {
                    foreach (var kvp in elementosPorCategoria)
                    {
                        totalCategorias += kvp.Value;
                    }
                }
                currentPoints += Mathf.RoundToInt(25f * totalCategorias / totalElementosMeta); // Max 25% a distribución
            }

            // Historial (15% del progreso)
            if (historialElementos != null)
            {
                currentPoints += Mathf.RoundToInt(15f * historialElementos.Count / 50f); // Max 15% a 50 elementos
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
