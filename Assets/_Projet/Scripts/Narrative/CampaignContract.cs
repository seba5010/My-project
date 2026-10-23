using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.Progression;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Contrato canónico de campaña para Villa del Chef.
    /// Define la estructura narrativa estructurada (CH01-CH12) con objetivos,
    /// condiciones de desbloqueo y recompensas asociadas.
    /// Este contrato es la columna vertebral de VDC-ATR-001 y sustenta las
    /// propuestas ATR posteriores (VDC-ATR-002 en adelante).
    /// </summary>
    [CreateAssetMenu(fileName = "NewCampaignContract", menuName = "Villa del Chef/Narrative/CampaignContract")]
    public class CampaignContract : ScriptableObject
    {
        /// <summary>
        /// Estado actual de la campaña en la partida guardada.
        /// </summary>
        public enum CampaignState
        {
            NotStarted,
            InProgress,
            Completed,
            Sandbox
        }

        [Header("Campaign Identity")]
        [Tooltip("Identificador único de esta configuración de campaña")]
        public string contractID = "VDC_Campaign_Default";

        [Tooltip("Nombre visible de la campaña en UI")]
        public string campaignName = "Historia de la Villa";

        [Tooltip("Versión del contrato para compatibilidad de save")]
        [SerializeField] private int contractVersion = 1;
        public int ContractVersion => contractVersion;

        [Header("Campaign State")]
        [Tooltip("Estado actual de la campaña")]
        public CampaignState currentState = CampaignState.NotStarted;

        /// <summary>
        /// Capítulos históricos (CH01-CH12) definidos en el contrato canónico.
        /// Cada capítulo tiene objetivos, condiciones y recompensas.
        /// </summary>
        [Tooltip("Lista ordenada de capítulos históricos de la campaña")]
        [SerializeField] public List<ChapterContract> chapters = new List<ChapterContract>();

        /// <summary>
        /// Obtiene el capítulo actual activo.
        /// </summary>
        public ChapterContract CurrentChapter
        {
            get
            {
                foreach (var chapter in chapters)
                {
                    if (chapter.IsActive(currentState)) return chapter;
                }
                return chapters.Count > 0 ? chapters[0] : null;
            }
        }

        /// <summary>
        /// Obtiene todos los capítulos desbloqueados.
        /// </summary>
        public List<ChapterContract> UnlockedChapters
        {
            get { return chapters.FindAll(c => c.IsUnlocked(currentState)); }
        }

        /// <summary>
        /// Obtiene el siguiente capítulo por desbloquear.
        /// </summary>
        public ChapterContract NextChapterToUnlock
        {
            get
            {
                foreach (var chapter in chapters)
                {
                    if (!chapter.IsUnlocked(currentState) && chapter.IsAvailable(currentState))
                        return chapter;
                }
                return null;
            }
        }

        /// <summary>
        /// Inicializa el contrato con los 12 capítulos canónicos.
        /// </summary>
        public void InitializeDefaultContract()
        {
            if (chapters.Count > 0) return; // Ya inicializado

            chapters = new List<ChapterContract>
            {
                // CH01: Primeros pasos en la villa
                new ChapterContract
                {
                    chapterID = "CH01",
                    chapterName = "Primeros Pasos en la Villa",
                    description = "Bienvenida al restaurante, tutorial básico",
                    objectives = new List<ObjectiveContract>
                    {
                        new ObjectiveContract { objectiveID = "OBJ_01", description = "Servir primer cliente", target = 1, current = 0 },
                        new ObjectiveContract { objectiveID = "OBJ_02", description = "Ganar primeras 50 monedas", target = 50, current = 0 }
                    },
                    unlockCondition = "Tutorial completado",
                    reward = "Desbloqueo de cocina básica",
                    isMandatory = true
                },

                // CH02: Primer fuego
                new ChapterContract
                {
                    chapterID = "CH02",
                    chapterName = "Primer Fuego",
                    description = "Primer plato cocinado desde cero",
                    objectives = new List<ObjectiveContract>
                    {
                        new ObjectiveContract { objectiveID = "OBJ_03", description = "Cocinar primera receta", target = 1, current = 0 },
                        new ObjectiveContract { objectiveID = "OBJ_04", description = "Servir 5 clientes", target = 5, current = 0 }
                    },
                    unlockCondition = "CH01 completado",
                    reward = "Nueva receta desbloqueada",
                    isMandatory = true
                },

                // CH03: Ingrediente faltante
                new ChapterContract
                {
                    chapterID = "CH03",
                    chapterName = "Ingrediente Faltante",
                    description = "Gestión de inventario y proveedores",
                    objectives = new List<ObjectiveContract>
                    {
                        new ObjectiveContract { objectiveID = "OBJ_05", description = "Comprar ingredientes a 3 proveedores distintos", target = 3, current = 0 },
                        new ObjectiveContract { objectiveID = "OBJ_06", description = "Mantener inventario completo", target = 1, current = 0 }
                    },
                    unlockCondition = "CH02 completado",
                    reward = "Acceso a proveedores adicionales",
                    isMandatory = true
                },

                // CH04: Helper Friend
                new ChapterContract
                {
                    chapterID = "CH04",
                    chapterName = "Helper Friend",
                    description = "Contratación y gestión de ayudante",
                    objectives = new List<ObjectiveContract>
                    {
                        new ObjectiveContract { objectiveID = "OBJ_07", description = "Contratar primer ayudante", target = 1, current = 0 },
                        new ObjectiveContract { objectiveID = "OBJ_08", description = "Ayudante sirve 10 pedidos", target = 10, current = 0 }
                    },
                    unlockCondition = "Nivel 3 desbloqueado",
                    reward = "Ayudante con habilidades especiales",
                    isMandatory = false
                },

                // CH05-06: Memoria y Frenesí
                new ChapterContract
                {
                    chapterID = "CH05",
                    chapterName = "Memoria de Servicios",
                    description = "Registro y memoria de servicios prestados",
                    objectives = new List<ObjectiveContract>
                    {
                        new ObjectiveContract { objectiveID = "OBJ_09", description = "Servir 50 platos en total", target = 50, current = 0 },
                        new ObjectiveContract { objectiveID = "OBJ_10", description = "Registrar 5 recetas maestría 5★", target = 5, current = 0 }
                    },
                    unlockCondition = "Nivel 5 desbloqueado",
                    reward = "Sistema de memoria de recetas",
                    isMandatory = false
                },
                new ChapterContract
                {
                    chapterID = "CH06",
                    chapterName = "Modo Frenesí",
                    description = "Activación y gestión del modo frenesí culinario",
                    objectives = new List<ObjectiveContract>
                    {
                        new ObjectiveContract { objectiveID = "OBJ_11", description = "Activar modo frenesí", target = 1, current = 0 },
                        new ObjectiveContract { objectiveID = "OBJ_12", description = "Duración total de frenesí: 35 minutos", target = 35, current = 0 }
                    },
                    unlockCondition = "Nivel 5 desbloqueado",
                    reward = "Multiplicadores x2 oro y velocidad",
                    isMandatory = false
                },

                // CH07-08: Local y Valle
                new ChapterContract
                {
                    chapterID = "CH07",
                    chapterName = "Local y Entorno",
                    description = "Desarrollo del entorno de Vicuña",
                    objectives = new List<ObjectiveContract>
                    {
                        new ObjectiveContract { objectiveID = "OBJ_13", description = "Construir 5 elementos de entorno", target = 5, current = 0 },
                        new ObjectiveContract { objectiveID = "OBJ_14", description = "Colocar mobiliario en plaza", target = 10, current = 0 }
                    },
                    unlockCondition = "Nivel 7 desbloqueado",
                    reward = "Nuevas decoraciones y ambientación",
                    isMandatory = false
                },
                new ChapterContract
                {
                    chapterID = "CH08",
                    chapterName = "Valle del Elqui",
                    description = "Elementos específicos del valle",
                    objectives = new List<ObjectiveContract>
                    {
                        new ObjectiveContract { objectiveID = "OBJ_15", description = "Recoger ingredientes del valle", target = 10, current = 0 },
                        new ObjectiveContract { objectiveID = "OBJ_16", description = "Eventos ambientales activados", target = 5, current = 0 }
                    },
                    unlockCondition = "CH07 completado",
                    reward = "Contenido temático del valle",
                    isMandatory = false
                },

                // CH09-10: Fiesta y Maestría
                new ChapterContract
                {
                    chapterID = "CH09",
                    chapterName = "Fiesta de la Villa",
                    description = "Eventos sociales y celebraciones",
                    objectives = new List<ObjectiveContract>
                    {
                        new ObjectiveContract { objectiveID = "OBJ_17", description = "Organizar 1 evento de fiesta", target = 1, current = 0 },
                        new ObjectiveContract { objectiveID = "OBJ_18", description = "Clientes satisfechos en evento", target = 20, current = 0 }
                    },
                    unlockCondition = "Nivel 9 desbloqueado",
                    reward = "Elementos de fiesta y decoraciones",
                    isMandatory = false
                },
                new ChapterContract
                {
                    chapterID = "CH10",
                    chapterName = "Maestría Culinaria",
                    description = "Sistema de maestría y progreso",
                    objectives = new List<ObjectiveContract>
                    {
                        new ObjectiveContract { objectiveID = "OBJ_19", description = "Alcanzar maestría 5★ en 10 recetas", target = 10, current = 0 },
                        new ObjectiveContract { objectiveID = "OBJ_20", description = "Desbloquear receta estrella dorada", target = 1, current = 0 }
                    },
                    unlockCondition = "Nivel 10 desbloqueado",
                    reward = "Recetas exclusivas estrella dorada",
                    isMandatory = false
                },

                // CH11: Elección de Crecimiento
                new ChapterContract
                {
                    chapterID = "CH11",
                    chapterName = "Elección de Crecimiento",
                    description = "Ramas de desarrollo del restaurante",
                    objectives = new List<ObjectiveContract>
                    {
                        new ObjectiveContract { objectiveID = "OBJ_21", description = "Desbloquear expansión de construcción", target = 1, current = 0 },
                        new ObjectiveContract { objectiveID = "OBJ_22", description = "Contratar segundo ayudante", target = 1, current = 0 }
                    },
                    unlockCondition = "Nivel 11 desbloqueado",
                    reward = "Nuevas opciones de crecimiento",
                    isMandatory = false
                },
                new ChapterContract
                {
                    chapterID = "CH12",
                    chapterName = "Final y Sandbox",
                    description = "Estado final de campaña y modo sandbox",
                    objectives = new List<ObjectiveContract>
                    {
                        new ObjectiveContract { objectiveID = "OBJ_23", description = "Alcanzar nivel máximo", target = 50, current = 0 },
                        new ObjectiveContract { objectiveID = "OBJ_24", description = "Activar modo sandbox", target = 1, current = 0 }
                    },
                    unlockCondition = "Nivel 12 desbloqueado",
                    reward = "Acceso completo modo sandbox",
                    isMandatory = true
                }
            };

            Debug.Log($"[CampaignContract] Contrato canónico inicializado con {chapters.Count} capítulos (CH01-CH12)");
        }

        /// <summary>
        /// Actualiza el estado actual de la campaña.
        /// </summary>
        /// <param name="newState">Nuevo estado de la campaña</param>
        public void SetCurrentState(CampaignState newState)
        {
            currentState = newState;
            foreach (var chapter in chapters)
            {
                chapter.OnStateChanged(currentState);
            }
            Debug.Log($"[CampaignContract] Estado de campaña actualizado a: {currentState}");
            // Persistir en todos los cambios de estado, no solo en Completed (P0-01)
            CampaignContractManager.Instance?.PersistCampaignState();
        }

        /// <summary>
        /// Obtiene el progreso general de la campaña.
        /// </summary>
        public float GetOverallProgress()
        {
            if (chapters.Count == 0) return 0f;

            int totalObjectives = 0;
            int completedObjectives = 0;

            foreach (var chapter in chapters)
            {
                totalObjectives += chapter.objectives.Count;
                foreach (var objective in chapter.objectives)
                {
                    if (objective.IsCompleted) completedObjectives++;
                }
            }

            return (float)completedObjectives / totalObjectives;
        }

        /// <summary>
        /// Verifica si la campaña está completa.
        /// </summary>
        public bool IsCampaignComplete()
        {
            foreach (var chapter in chapters)
            {
                if (!chapter.IsCompleted) return false;
            }
            return true;
        }

        [Serializable]
        public class ChapterContract
        {
            [Tooltip("ID único del capítulo (CH01-CH12)")]
            public string chapterID;

            [Tooltip("Nombre visible del capítulo")]
            public string chapterName;

            [Tooltip("Descripción detallada")]
            public string description;

            [Tooltip("Lista de objetivos del capítulo")]
            [SerializeField] public List<ObjectiveContract> objectives = new List<ObjectiveContract>();

            [Tooltip("Condición de desbloqueo del capítulo")]
            public string unlockCondition;

            [Tooltip("Recompensa por completar el capítulo")]
            public string reward;

            [Tooltip("¿Es capítulo obligatorio para la campaña principal?")]
            public bool isMandatory;

            /// <summary>
            /// Verifica si el capítulo está desbloqueado según el estado actual.
            /// </summary>
            public bool IsUnlocked(CampaignState state)
            {
                // Lógica simplificada: capítulos desbloqueados progresivamente
                int stateOrdinal = (int)state;
                if (chapterID == "CH01") return stateOrdinal >= 0;
                if (chapterID == "CH02") return stateOrdinal >= 1;
                if (chapterID == "CH03") return stateOrdinal >= 2;
                if (chapterID == "CH04") return stateOrdinal >= 3;
                if (chapterID == "CH05" || chapterID == "CH06") return stateOrdinal >= 4;
                if (chapterID == "CH07" || chapterID == "CH08") return stateOrdinal >= 6;
                if (chapterID == "CH09" || chapterID == "CH10") return stateOrdinal >= 8;
                if (chapterID == "CH11") return stateOrdinal >= 10;
                if (chapterID == "CH12") return stateOrdinal >= 11;
                return false;
            }

            /// <summary>
            /// Verifica si el capítulo está disponible para desbloqueo.
            /// </summary>
            public bool IsAvailable(CampaignState state)
            {
                return !IsUnlocked(state);
            }

            /// <summary>
            /// Verifica si todos los objetivos del capítulo están completados.
            /// </summary>
            public bool IsCompleted
            {
                get
                {
                    foreach (var objective in objectives)
                    {
                        if (!objective.IsCompleted) return false;
                    }
                    return objectives.Count > 0 ? true : false;
                }
            }

            /// <summary>
            /// Obtiene el progreso del capítulo.
            /// </summary>
            public float ChapterProgress
            {
                get
                {
                    if (objectives.Count == 0) return 0f;
                    int completed = 0;
                    foreach (var objective in objectives)
                    {
                        if (objective.IsCompleted) completed++;
                    }
                    return (float)completed / objectives.Count;
                }
            }

            /// <summary>
            /// Verifica si el capítulo está activo según el estado actual.
            /// </summary>
            public bool IsActive(CampaignState state)
            {
                return IsUnlocked(state) && !IsCompleted;
            }

            /// <summary>
            /// Se llama cuando cambia el estado de la campaña.
            /// </summary>
            /// <param name="newState">Nuevo estado</param>
            public virtual void OnStateChanged(CampaignState newState)
            {
                // Sobreescribir en subclasses o usar en eventos
            }
        }

        [Serializable]
        public class ObjectiveContract
        {
            [Tooltip("ID único del objetivo")]
            public string objectiveID;

            [Tooltip("Descripción del objetivo")]
            public string description;

            [Tooltip("Objetivo a alcanzar (cantidad)")]
            public int target;

            [Tooltip("Progreso actual acumulado")]
            public int current;

            /// <summary>
            /// Progreso actual del objetivo.
            /// </summary>
            public int Current
            {
                get => current;
                set
                {
                    current = Mathf.Clamp(value, 0, target);
                    Debug.Log($"[CampaignContract] Objetivo {objectiveID}: {current}/{target}");
                }
            }

            /// <summary>
            /// Verifica si el objetivo está completado.
            /// </summary>
            public bool IsCompleted => current >= target;

            /// <summary>
            /// Añade progreso al objetivo.
            /// </summary>
            /// <param name="amount">Cantidad a incrementar</param>
            public void AddProgress(int amount = 1)
            {
                Current += amount;
                OnProgressUpdated();
            }

            /// <summary>
            /// Se llama cuando se actualiza el progreso.
            /// </summary>
            public virtual void OnProgressUpdated()
            {
                // Eventos o llamadas a UI pueden suscribirse aquí
            }
        }
    }

    /// <summary>
    /// Gestor singleton del contrato de campaña.
    /// Asegura que haya un contrato activo en la escena y maneja transiciones.
    /// </summary>
    public class CampaignContractManager : MonoBehaviour
    {
        public static CampaignContractManager Instance { get; private set; }

        [Tooltip("Referencia al contrato de campaña activo")]
        public CampaignContract activeContract;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);

                // Si no hay contrato asignado, intentar cargar uno por defecto
                if (activeContract == null)
                {
                    activeContract = Resources.Load<CampaignContract>("CampaignContracts/Default");
                    if (activeContract == null)
                    {
                        activeContract = Resources.Load<CampaignContract>("CampaignContract");
                    }
                }

                // Inicializar si está vacío
                if (activeContract != null && activeContract.chapters.Count == 0)
                {
                    activeContract.InitializeDefaultContract();
                }
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void Start()
        {
            if (activeContract != null)
            {
                // Cargar estado persistente desde SaveManager si existe
                if (SaveManager.Instance?.CurrentSave != null && !string.IsNullOrEmpty(SaveManager.Instance.CurrentSave.campaignState))
                {
                    if (Enum.TryParse<CampaignContract.CampaignState>(SaveManager.Instance.CurrentSave.campaignState, out var savedState))
                    {
                        activeContract.SetCurrentState(savedState);
                    }
                }
                Debug.Log($"[CampaignContractManager] Contrato activo: {activeContract.campaignName} (Estado: {activeContract.currentState})");
                Debug.Log($"[CampaignContractManager] Capítulos: {activeContract.chapters.Count}");
            }
        }

        /// <summary>
        /// Avanzar al siguiente capítulo desbloqueable.
        /// </summary>
        public void AdvanceToNextChapter()
        {
            if (activeContract == null) return;

            var next = activeContract.NextChapterToUnlock;
            if (next != null)
            {
                Debug.Log($"[CampaignContractManager] Avanzando a capítulo: {next.chapterName}");
                // Aquí se podría disparar un evento o UI para notificar el avance
            }
            else if (activeContract.IsCampaignComplete())
            {
                activeContract.SetCurrentState(CampaignContract.CampaignState.Completed);
                PersistCampaignState();
                Debug.Log("[CampaignContractManager] ¡Campaña completada!");
            }
        }

        public void PersistCampaignState()
        {
            if (activeContract == null) return;
            var save = SaveManager.Instance?.CurrentSave;
            if (save == null) return;
            save.campaignState = activeContract.currentState.ToString();
            SaveManager.Instance.MarkDirty();
        }

        /// <summary>
        /// Mapea el acto de una historia narrativa (vdc_story_###) al capítulo canónico CH01-CH12.
        /// Acto I-VIII → capítulos según la progresión de campaña.
        /// </summary>
        public static string GetChapterIdForAct(string act)
        {
            switch (act)
            {
                case "I": return "CH01";
                case "II": return "CH03";
                case "III": return "CH05";
                case "IV": return "CH06";
                case "V": return "CH07";
                case "VI": return "CH09";
                case "VII": return "CH10";
                case "VIII": return "CH11";
                default: return "CH01";
            }
        }

        /// <summary>
        /// Verifica si el capítulo asociado a una historia está desbloqueado.
        /// Si no hay contrato activo, devuelve true (modo sandbox permisivo).
        /// </summary>
        public bool IsChapterUnlocked(string chapterId)
        {
            if (activeContract == null) return true;
            var chapter = activeContract.chapters.Find(c => c.chapterID == chapterId);
            if (chapter == null) return false;
            return chapter.IsUnlocked(activeContract.currentState);
        }

        /// <summary>
        /// Registra el avance de una historia narrativa completada.
        /// Busca el objetivo asociado en el capítulo y suma progreso al primer objetivo pendiente.
        /// </summary>
        public void OnStoryCompleted(string storyId)
        {
            if (activeContract == null) return;

            string chapterId = GetChapterIdForAct(GetActFromStoryId(storyId));
            var chapter = activeContract.chapters.Find(c => c.chapterID == chapterId);
            if (chapter == null) return;

            foreach (var objective in chapter.objectives)
            {
                if (!objective.IsCompleted)
                {
                    objective.AddProgress(1);
                    Core.ChapterEvents.TriggerChapterProgress(chapterId, Mathf.RoundToInt(chapter.ChapterProgress * 100f));
                    break;
                }
            }
        }

        /// <summary>
        /// Extrae el acto (I-VIII) a partir del ID de historia vdc_story_###.
        /// Distribución oficial: 5 historias por acto.
        /// </summary>
        private static string GetActFromStoryId(string storyId)
        {
            if (string.IsNullOrEmpty(storyId)) return "I";
            int storyNumber = 0;
            for (int i = 0; i < storyId.Length; i++)
            {
                if (char.IsDigit(storyId[i]))
                {
                    storyNumber = int.Parse(storyId[i].ToString());
                    break;
                }
            }
            if (storyNumber >= 1 && storyNumber <= 5) return "I";
            if (storyNumber >= 6 && storyNumber <= 10) return "II";
            if (storyNumber >= 11 && storyNumber <= 15) return "III";
            if (storyNumber >= 16 && storyNumber <= 20) return "IV";
            if (storyNumber >= 21 && storyNumber <= 25) return "V";
            if (storyNumber >= 26 && storyNumber <= 30) return "VI";
            if (storyNumber >= 31 && storyNumber <= 35) return "VII";
            return "VIII";
        }
    }
}