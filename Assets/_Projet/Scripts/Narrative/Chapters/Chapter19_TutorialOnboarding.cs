using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Implementación de VDC-ATR-019: CH19: Sistema de Tutorial Onboarding Mejorado.
    /// Este capítulo define un sistema de tutorial interactivo y guiado que ayuda
    /// a nuevos jugadores a aprender las mecánicas del juego de manera progresiva.
    /// </summary>
    public class Chapter19_TutorialOnboarding : MonoBehaviour
    {
        [Header("Configuración CH19")]
        [Tooltip("Referencia al contrato de campaña")]
        public CampaignContract campaignContract;

        [Tooltip("Progreso: Total de tutoriales completados")]
        public int totalTutorialesCompletados = 0;

        [Tooltip("Estado: Tutorial actual activo")]
        public int tutorialActualIndex = 0;

        [Tooltip("Lista de pasos del tutorial actual")]
        public List<PasoTutorial> pasosTutorialActual = new List<PasoTutorial>();

        [Tooltip("Configuración: Número total de tutoriales principales")]
        public int totalTutorialesPrincipales = 10;

        [Tooltip("Estado: ¿CH19 desbloqueado?")]
        public bool ch19Unlocked = false;

        [Tooltip("Historial de tutoriales completados")]
        public List<string> historialTutoriales = new List<string>();

        [Serializable]
        public class PasoTutorial
        {
            [Tooltip("ID del paso")]
            public string pasoID;

            [Tooltip("Texto a mostrar")]
            public string textoMostrar;

            [Tooltip("Tipo de interacción")]
            public TipoInteraccion tipoInteraccion;

            [Tooltip("Elemento objetivo (null = cualquier)")]
            public string elementoObjetivo;

            [Tooltip("¿Completado?")]
            public bool completado = false;

            public enum TipoInteraccion
            {
                Click,
                Arrastre,
                Esperar,
                Ninguno
            }
        }

        /// <summary>
        /// Inicializa el capítulo 19.
        /// </summary>
        public void Initialize()
        {
            // Cargar estado desde save
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save != null)
            {
                totalTutorialesCompletados = save.totalTutorialesCompletados >= 0 ? save.totalTutorialesCompletados : 0;
                tutorialActualIndex = save.tutorialActualIndex >= 0 ? save.tutorialActualIndex : 0;
                pasosTutorialActual = save.pasosTutorialActual ?? new List<PasoTutorial>();
                historialTutoriales = save.historialTutoriales ?? new List<string>();
                ch19Unlocked = save.ch19Unlocked;
            }

            // Si no hay pasos, inicializar tutorial por defecto
            if (pasosTutorialActual.Count == 0)
            {
                InicializarTutorialPorDefecto();
            }

            Debug.Log("[Chapter19_TutorialOnboarding] Capítulo 19 inicializado");
        }

        /// <summary>
        /// Inicializa el tutorial por defecto (10 pasos).
        /// </summary>
        private void InicializarTutorialPorDefecto()
        {
            pasosTutorialActual = new List<PasoTutorial>
            {
                new PasoTutorial
                {
                    pasoID = "tut_01",
                    textoMostrar = "¡Bienvenido a Villa del Chef! Tu objetivo es servir clientes.",
                    tipoInteraccion = PasoTutorial.TipoInteraccion.Ninguno
                },
                new PasoTutorial
                {
                    pasoID = "tut_02",
                    textoMostrar = "Arrastra ingredientes desde el inventario a la estación de cocina.",
                    tipoInteraccion = PasoTutorial.TipoInteraccion.Arrastre
                },
                new PasoTutorial
                {
                    pasoID = "tut_03",
                    textoMostrar = "Cocina el plato siguiendo la receta.",
                    tipoInteraccion = PasoTutorial.TipoInteraccion.Ninguno
                },
                new PasoTutorial
                {
                    pasoID = "tut_04",
                    textoMostrar = "Sirve el plato al cliente esperando.",
                    tipoInteraccion = PasoTutorial.TipoInteraccion.Click
                },
                new PasoTutorial
                {
                    pasoID = "tut_05",
                    textoMostrar = "Recibe la propina del cliente satisfecho.",
                    tipoInteraccion = PasoTutorial.TipoInteraccion.Click
                },
                new PasoTutorial
                {
                    pasoID = "tut_06",
                    textoMostrar = "Limpia la mesa después de que el cliente se vaya.",
                    tipoInteraccion = PasoTutorial.TipoInteraccion.Click
                },
                new PasoTutorial
                {
                    pasoID = "tut_07",
                    textoMostrar = "Gestiona tu oro y gemas ganados.",
                    tipoInteraccion = PasoTutorial.TipoInteraccion.Ninguno
                },
                new PasoTutorial
                {
                    pasoID = "tut_08",
                    textoMostrar = "Sube de nivel para desbloquear nuevas recetas.",
                    tipoInteraccion = PasoTutorial.TipoInteraccion.Ninguno
                },
                new PasoTutorial
                {
                    pasoID = "tut_09",
                    textoMostrar = "Completa misiones para obtener recompensas especiales.",
                    tipoInteraccion = PasoTutorial.TipoInteraccion.Ninguno
                },
                new PasoTutorial
                {
                    pasoID = "tut_10",
                    textoMostrar = "¡Explora y diviértete creando tu restaurante ideal!",
                    tipoInteraccion = PasoTutorial.TipoInteraccion.Ninguno
                }
            };
        }

        /// <summary>
        /// Marca un paso como completado.
        /// </summary>
        /// <param name="nombrePaso">ID del paso a completar</param>
        public void MarcarPasoCompletado(string nombrePaso)
        {
            var paso = pasosTutorialActual.Find(p => p.pasoID == nombrePaso);
            if (paso != null && !paso.completado)
            {
                paso.completado = true;
                totalTutorialesCompletados++;

                // Agregar al historial
                if (!historialTutoriales.Contains(nombrePaso))
                {
                    historialTutoriales.Add(nombrePaso);
                }

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.totalTutorialesCompletados = totalTutorialesCompletados;
                    save.tutorialActualIndex = tutorialActualIndex;
                    save.pasosTutorialActual = pasosTutorialActual;
                    save.historialTutoriales = historialTutoriales;
                    save.ch19Unlocked = ch19Unlocked;
                }

                CheckCH19Progress();
                Debug.Log($"[Chapter19_TutorialOnboarding] Paso completado: {nombrePaso}");
            }
        }

        /// <summary>
        /// Avanza al siguiente paso del tutorial.
        /// </summary>
        public void AvanzarSiguientePaso()
        {
            // Encontrar el siguiente paso incompleto
            for (int i = tutorialActualIndex; i < pasosTutorialActual.Count; i++)
            {
                if (!pasosTutorialActual[i].completado)
                {
                    tutorialActualIndex = i;
                    return;
                }
            }

            // Todos los pasos completados
            tutorialActualIndex = pasosTutorialActual.Count;
            CheckCH19Progress();
        }

        /// <summary>
        /// Verifica y avanza el progreso CH19.
        /// </summary>
        private void CheckCH19Progress()
        {
            // Condición: Completar 5 tutoriales
            if (totalTutorialesCompletados >= 5 && !ch19Unlocked)
            {
                ch19Unlocked = true;
                Debug.Log("[Chapter19_TutorialOnboarding] CH19 desbloqueado: 5 tutoriales completados");

                // Actualizar save
                var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
                if (save != null)
                {
                    save.totalTutorialesCompletados = totalTutorialesCompletados;
                    save.tutorialActualIndex = tutorialActualIndex;
                    save.pasosTutorialActual = pasosTutorialActual;
                    save.historialTutoriales = historialTutoriales;
                    save.ch19Unlocked = true;
                }

                // Disparar evento
                ChapterUnlockedEvents.Trigger("CH19", "Tutorial Onboarding");
            }
        }

        /// <summary>
        /// Obtiene el progreso del capítulo (0-100).
        /// </summary>
        /// <returns>Progreso porcentual</returns>
        public int GetProgress()
        {
            int currentPoints = 0;

            // Tutoriales completados (50% del progreso)
            if (totalTutorialesPrincipales > 0)
            {
                currentPoints += Mathf.RoundToInt(50f * totalTutorialesCompletados / totalTutorialesPrincipales); // Max 50% a 10 tutoriales
            }

            // Paso actual (30% del progreso)
            if (pasosTutorialActual != null && pasosTutorialActual.Count > 0)
            {
                float progresoActual = (float)totalTutorialesCompletados / pasosTutorialActual.Count;
                currentPoints += Mathf.RoundToInt(30f * progresoActual); // Max 30% a 100% completados
            }

            // Historial (20% del progreso)
            if (totalTutorialesPrincipales > 0 && historialTutoriales != null)
            {
                currentPoints += Mathf.RoundToInt(20f * historialTutoriales.Count / totalTutorialesPrincipales); // Max 20% a 10 tutoriales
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
