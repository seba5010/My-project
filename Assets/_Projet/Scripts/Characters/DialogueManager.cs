using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Characters
{
    /// <summary>
    /// Gestor centralizado de diálogo para Villa del Chef.
    /// Integra la atitud narrativa del jugador (Pragmatico / Curioso / Acogedor)
    /// con los modificadores de diálogo por personaje y nivel de relación (0-10)
    /// de los comerciantes y personajes del elenco social.
    ///
    /// Fase 1 del sistema de Narrativa de Comerciantes (Character_Narrative_Vitacora.md).
    /// </summary>
    [AddComponentMenu("Villa del Chef/Dialogue Manager")]
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        [Header("Configuración")]
        [Tooltip("Si es true, se imprime en consola cada línea de diálogo procesada.")]
        public bool debugLogging = false;

        /// <summary>
        /// Caché de CharacterSO de comerciantes cargados desde Resources.
        /// </summary>
        private static readonly Dictionary<string, CharacterSO> MerchantSOCache = new Dictionary<string, CharacterSO>();

        /// <summary>
        /// Evita re-aplicar la actitud guardada sobre una elección explícita del jugador.
        /// </summary>
        private static bool attitudeRestoredFromSave = false;

        public static void VaciarCache() => MerchantSOCache.Clear();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
            MerchantSOCache.Clear();
            attitudeRestoredFromSave = false;
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        private void LateUpdate()
        {
            EnsureAttitudeRestoredFromSave();
        }

        /// <summary>
        /// Restaura la actitud narrativa guardada en PlayerController una vez que ambos
        /// gestores existen. QuestManager carga la actitud del guardado; PlayerController
        /// es la fuente de verdad del filtro de diálogo. Una elección explícita del
        /// jugador (SetPlayerAttitude) nunca es sobreescrita.
        /// </summary>
        private void EnsureAttitudeRestoredFromSave()
        {
            if (attitudeRestoredFromSave) return;
            if (PlayerController.Instance == null || QuestManager.Instance == null) return;

            PlayerController.Instance.playerAttitude = QuestManager.Instance.playerAttitude;
            attitudeRestoredFromSave = true;

            if (debugLogging)
            {
                Debug.Log($"[DialogueManager] Actitud restaurada desde guardado: {QuestManager.Instance.playerAttitude}");
            }
        }

        /// <summary>
        /// Obtiene el diálogo final para un personaje, aplicando:
        /// 1. Modificadores de diálogo del CharacterSO (pesos de actitud)
        /// 2. Saludos/despedidas por nivel de relación (si es comerciante)
        /// 3. Filtro de actitud del jugador desde PlayerController
        /// </summary>
        /// <param name="character">CharacterSO del personaje que habla.</param>
        /// <param name="baseDialogue">Diálogo base sin modificar.</param>
        /// <param name="relationshipLevel">Nivel de relación actual (0-10). Opcional.</param>
        /// <returns>Diálogo final con actitud y relación aplicadas.</returns>
        public string GetDialogueForCharacter(CharacterSO character, string baseDialogue, int relationshipLevel = 0)
        {
            if (character == null)
            {
                if (debugLogging) Debug.LogWarning("[DialogueManager] Character es null, retornando diálogo base.");
                return baseDialogue;
            }

            if (string.IsNullOrEmpty(baseDialogue))
            {
                return baseDialogue;
            }

            string dialogue = baseDialogue;

            // 1. Fase 5 (localización): si el personaje tiene una línea autoral para la
            // actitud actual del jugador, esa línea reemplaza el saludo base.
            // 2. Saludos/despedidas por nivel de relación (3/5/8) se aplican encima.
            if (character.dialogueModifiers != null)
            {
                string attitudeLine = character.dialogueModifiers.GetAttitudeLine(GetPlayerAttitude());
                if (!string.IsNullOrEmpty(attitudeLine))
                {
                    dialogue = attitudeLine;
                }

                dialogue = ApplyRelationshipFlavor(dialogue, character.dialogueModifiers, relationshipLevel);
            }

            if (debugLogging)
            {
                Debug.Log($"[DialogueManager] Personaje: {character.displayName} | Relación: {relationshipLevel} | Actitud: {(PlayerController.Instance is var playerControllerRef && playerControllerRef != null ? playerControllerRef.playerAttitude : (NarrativeAttitude?)null)} | Diálogo: {dialogue}");
            }

            return dialogue;
        }

        /// <summary>
        /// Obtiene el diálogo final usando PlayerController.GetCharacterDialogue (que ya incluye
        /// modificadores de personaje + actitud del jugador).
        /// Útil para integración directa con UI de diálogo.
        /// </summary>
        public string GetCharacterDialogue(CharacterSO character, string baseDialogue)
        {
            if (PlayerController.Instance != null)
            {
                return PlayerController.Instance.GetCharacterDialogue(character, baseDialogue);
            }
            return baseDialogue;
        }

        /// <summary>
        /// Aplica saludos o despedidas personalizadas según el nivel de relación.
        /// </summary>
        private string ApplyRelationshipFlavor(string dialogue, CharacterDialogueModifiers modifiers, int relationshipLevel)
        {
            if (modifiers == null) return dialogue;

            // Nivel 8+: despedida personalizada
            if (relationshipLevel >= 8 && !string.IsNullOrEmpty(modifiers.farewellAtLevel8))
            {
                dialogue = dialogue + " " + modifiers.farewellAtLevel8;
            }
            // Nivel 5+: saludo personalizado al inicio
            else if (relationshipLevel >= 5 && !string.IsNullOrEmpty(modifiers.greetingAtLevel5))
            {
                dialogue = modifiers.greetingAtLevel5 + " " + dialogue;
            }
            // Nivel 3+: frase adicional al final
            else if (relationshipLevel >= 3 && !string.IsNullOrEmpty(modifiers.greetingAtLevel3))
            {
                dialogue = dialogue + " " + modifiers.greetingAtLevel3;
            }

            return dialogue;
        }

        /// <summary>
        /// Obtiene una línea de diálogo de comerciante específica para una misión,
        /// aplicando la actitud del jugador y el nivel de relación con ese comerciante.
        /// </summary>
        /// <param name="merchantID">ID del comerciante (ej: "Elena", "Bruno", etc.).</param>
        /// <param name="baseDialogue">Diálogo base de la misión.</param>
        /// <param name="relationshipLevel">Nivel de relación actual (0-10).</param>
        /// <returns>Diálogo final procesado.</returns>
        public string GetMerchantDialogue(string merchantID, string baseDialogue, int relationshipLevel = 0)
        {
            if (string.IsNullOrEmpty(merchantID))
            {
                return baseDialogue;
            }

            // Intentar cargar el CharacterSO del comerciante desde Resources (con caché)
            string cacheKey = merchantID.ToLowerInvariant();
            if (!MerchantSOCache.TryGetValue(cacheKey, out CharacterSO merchantSO) || merchantSO == null)
            {
                merchantSO = Resources.Load<CharacterSO>($"Characters/{merchantID}");
                if (merchantSO == null)
                {
                    merchantSO = Resources.Load<CharacterSO>($"Characters/{cacheKey}");
                }
                if (merchantSO != null)
                {
                    MerchantSOCache[cacheKey] = merchantSO;
                }
            }

            if (merchantSO != null && merchantSO.isMerchant)
            {
                return GetDialogueForCharacter(merchantSO, baseDialogue, relationshipLevel);
            }

            // Si no se encuentra el CharacterSO, conservar el diálogo base.
            return baseDialogue;
        }

        /// <summary>
        /// Verifica si la actitud del jugador cumple el requisito mínimo para iniciar una misión de comerciante.
        /// </summary>
        /// <param name="requiredAttitude">Actitud requerida por la misión.</param>
        /// <returns>True si el jugador cumple el requisito.</returns>
        public bool CanStartQuestWithAttitude(NarrativeAttitude requiredAttitude)
        {
            if (PlayerController.Instance == null) return true;
            return PlayerController.Instance.playerAttitude == requiredAttitude;
        }

        /// <summary>
        /// Obtiene el nivel de relación actual con un comerciante desde QuestManager.
        /// </summary>
        public int GetRelationshipWithMerchant(string merchantID)
        {
            if (QuestManager.Instance != null && QuestManager.Instance.merchantRelationships != null)
            {
                if (QuestManager.Instance.merchantRelationships.TryGetValue(merchantID, out int level))
                {
                    return level;
                }
            }
            return 0;
        }

        /// <summary>
        /// Obtiene el capítulo actual de historia de un comerciante desde QuestManager.
        /// </summary>
        public int GetStoryChapterForMerchant(string merchantID)
        {
            if (QuestManager.Instance != null && QuestManager.Instance.merchantStoryChapters != null)
            {
                if (QuestManager.Instance.merchantStoryChapters.TryGetValue(merchantID, out int chapter))
                {
                    return chapter;
                }
            }
            return 0;
        }

        /// <summary>
        /// Notifica que una misión de comerciante se ha iniciado.
        /// </summary>
        public void OnMerchantMissionStarted(string merchantID, string missionID)
        {
            GameEvents.TriggerMerchantMissionStarted(merchantID, missionID);

            if (QuestManager.Instance != null)
            {
                QuestManager.Instance.StartMerchantMission(merchantID, missionID);
            }

            if (debugLogging)
            {
                Debug.Log($"[DialogueManager] Misión de comerciante iniciada: {merchantID} - {missionID}");
            }
        }

        /// <summary>
        /// Notifica que una misión de comerciante se ha completado.
        /// </summary>
        public void OnMerchantMissionCompleted(string merchantID, string missionID)
        {
            GameEvents.TriggerMerchantMissionCompleted(merchantID, missionID);

            if (debugLogging)
            {
                Debug.Log($"[DialogueManager] Misión de comerciante completada: {merchantID} - {missionID}");
            }
        }

        /// <summary>
        /// Avanza el capítulo de historia de un personaje y dispara el evento correspondiente.
        /// </summary>
        public void AdvanceCharacterStory(string characterID, int newChapter)
        {
            GameEvents.TriggerCharacterStoryProgressed(characterID, newChapter);

            if (debugLogging)
            {
                Debug.Log($"[DialogueManager] Historia avanzada: {characterID} → Capítulo {newChapter}");
            }
        }

        /// <summary>
        /// Cambia la actitud narrativa del jugador y persiste el cambio.
        /// </summary>
        public void SetPlayerAttitude(NarrativeAttitude newAttitude)
        {
            // Una elección explícita del jugador manda sobre la restauración automática.
            attitudeRestoredFromSave = true;

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.playerAttitude = newAttitude;
            }

            if (QuestManager.Instance != null)
            {
                QuestManager.Instance.playerAttitude = newAttitude;
                QuestManager.Instance.SaveMerchantRelationships();
            }

            if (debugLogging)
            {
                Debug.Log($"[DialogueManager] Actitud del jugador cambiada a: {newAttitude}");
            }
        }

        /// <summary>
        /// Obtiene la actitud narrativa actual del jugador.
        /// </summary>
        public NarrativeAttitude GetPlayerAttitude()
        {
            if (PlayerController.Instance != null)
            {
                return PlayerController.Instance.playerAttitude;
            }
            return NarrativeAttitude.Pragmatico;
        }
    }
}
