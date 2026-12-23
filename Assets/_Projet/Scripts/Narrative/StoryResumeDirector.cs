using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Save;
using VillaDelChef.Progression;

namespace VillaDelChef.Narrative
{
    /// <summary>
    /// Director de historia reanudable (VDC-ATR-002: P0).
    /// Gestiona el reanudamiento de la narrativa cuando el jugador carga una partida guardada,
    /// asegurando que el estado narrativo sea consistente y que las páginas del cuaderno
    /// reflejen el progreso real.
    /// </summary>
    [CreateAssetMenu(fileName = "NewStoryResumeDirector", menuName = "Villa del Chef/Narrative/StoryResumeDirector")]
    public class StoryResumeDirector : ScriptableObject
    {
        [Header("Story State")]
        [Tooltip("Versión actual del director de historia")]
        public int directorVersion = 1;

        [Tooltip("Estado de la historia antes del último guardado")]
        public StoryState previousState = StoryState.Idle;

        [Tooltip("Página del cuaderno narrativo más recientemente vista")]
        public string lastNotebookPage = "";

        [Tooltip("Capítulo histórico al momento del guardado")]
        public string savedChapter = "CH01";

        [Tooltip("Objetivos completados al momento del guardado")]
        public List<string> completedObjectives = new List<string>();

        [Tooltip("Personajes y merchants con progreso activo")]
        public List<string> activeMerchants = new List<string>();

        /// <summary>
        /// Estados posibles de la historia.
        /// </summary>
        public enum StoryState
        {
            Idle,
            InCampaign,
            BetweenChapters,
            FrenzyMode,
            BetweenSessions,
            Completed
        }

        [Serializable]
        public class ResumeData
        {
            public string savedChapter;
            public int savedChapterProgress; // 0-100
            public string lastNotebookPage;
            public StoryState previousState;
            public List<string> completedObjectives;
            public List<string> activeMerchants;
            public float savedTime; // Time.time cuando se guardó
            public int gameDay; // Día del juego cuando se guardó
        }

        /// <summary>
        /// Guarda el estado actual de la historia para reanudación.
        /// </summary>
        /// <returns>Datos de reanudación serializables</returns>
        public ResumeData CaptureResumeState()
        {
            var save = (SaveManager.Instance is var saveManagerRef && saveManagerRef != null ? saveManagerRef.CurrentSave : null);
            if (save == null)
            {
                Debug.LogWarning("[StoryResumeDirector] No hay save manager disponible");
                return new ResumeData();
            }

            int currentGameDay = save.currentDay > 0 ? save.currentDay : 1;

            var resume = new ResumeData
            {
                savedChapter = savedChapter,
                savedChapterProgress = CalculateChapterProgress(),
                lastNotebookPage = lastNotebookPage,
                previousState = previousState,
                completedObjectives = new List<string>(completedObjectives),
                activeMerchants = new List<string>(activeMerchants),
                savedTime = Time.time,
                gameDay = currentGameDay
            };

            Debug.Log($"[StoryResumeDirector] Estado capturado: Capítulo {savedChapter}, Día {currentGameDay}");
            return resume;
        }

        /// <summary>
        /// Reanuda la historia desde un estado capturado.
        /// </summary>
        /// <param name="resume">Datos de reanudación capturados</param>
        public void ResumeFrom(ResumeData resume)
        {
            if (resume == null) return;

            savedChapter = resume.savedChapter;
            lastNotebookPage = resume.lastNotebookPage;
            previousState = resume.previousState;
            completedObjectives = resume.completedObjectives;
            activeMerchants = resume.activeMerchants;

            // Actualizar progreso del capítulo actual
            if (!string.IsNullOrEmpty(savedChapter))
            {
                AdvanceToChapter(savedChapter, resume.savedChapterProgress);
            }

            Debug.Log($"[StoryResumeDirector] Historia reanudada: {savedChapter}, progreso {resume.savedChapterProgress}%");
            Debug.Log($"[StoryResumeDirector] Estado anterior: {previousState}, Página cuaderno: {lastNotebookPage}");
        }

        /// <summary>
        /// Calcula el progreso del capítulo actual.
        /// </summary>
        /// <returns>Progreso en porcentaje (0-100)</returns>
        private int CalculateChapterProgress()
        {
            if (string.IsNullOrEmpty(savedChapter)) return 0;

            // Buscar el capítulo en el contrato activo (si existe)
            var contract = FindAnyObjectByType<CampaignContract>();
            if (contract == null) return 0;

            var chapter = contract.chapters.Find(c => c.chapterID == savedChapter);
            if (chapter == null) return 0;

            int completed = 0;
            foreach (var objective in chapter.objectives)
            {
                if (objective.IsCompleted) completed++;
            }

            if (chapter.objectives.Count == 0) return 0;
            return Mathf.RoundToInt((float)completed / chapter.objectives.Count * 100);
        }

        /// <summary>
        /// Avanza al capítulo especificado con el progreso guardado.
        /// </summary>
        /// <param name="chapterID">ID del capítulo destino</param>
        /// <param name="progress">Progreso guardado (0-100)</param>
        public void AdvanceToChapter(string chapterID, int progress)
        {
            if (string.IsNullOrEmpty(chapterID)) return;

            savedChapter = chapterID;

            // Buscar el contrato activo (si existe)
            var contract = FindAnyObjectByType<CampaignContract>();
            if (contract == null) return;

            var chapter = contract.chapters.Find(c => c.chapterID == chapterID);
            if (chapter == null) return;

            // Marcar objetivos completados según el progreso
            int targetCompleted = Mathf.RoundToInt(chapter.objectives.Count * progress / 100f);
            for (int i = 0; i < Mathf.Min(targetCompleted, chapter.objectives.Count); i++)
            {
                chapter.objectives[i].Current = chapter.objectives[i].target;
            }

            Debug.Log($"[StoryResumeDirector] Avanzado a capítulo {chapterID} con progreso {progress}%");
        }
    }
}