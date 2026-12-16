using UnityEngine;
using VillaDelChef.Interaction;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.NPC
{
    /// <summary>
    /// Puerta de salida del restaurante (Entrance_DoubleDoors en 02_Restaurant) hacia 05_Vicuna.
    /// Bloquea la salida mientras el tutorial no esté completado, mostrando aviso en español (R1 / R37).
    /// </summary>
    [DisallowMultipleComponent]
    public class RestaurantExitDoorTrigger : MonoBehaviour, IInteractable
    {
        public const string TutorialBlockedMessage = "Termina el tutorial para salir a Vicuña";

        [Header("City Spawn")]
        [Tooltip("Posición en 05_Vicuna frente a RestaurantDoor si no existe una posición exterior previa.")]
        public Vector3 defaultCitySpawn = new Vector3(0f, -1.25f, 0f);

        [Header("Feedback & Anti-Reentry")]
        [Min(0f)] public float entryGraceSeconds = 0.6f;
        [Min(0.2f)] public float blockedToastCooldown = 1.5f;

        private float enabledAtTime;
        private float lastBlockedToastTime = -10f;

        public string InteractionPrompt => IsExitAllowedByTutorial()
            ? "Salir a Vicuña\n[Tocar]"
            : TutorialBlockedMessage;

        public bool CanInteract => !ShopTransitionManager.IsTransitioning;

        private void OnEnable()
        {
            enabledAtTime = Time.unscaledTime;
        }

        /// <summary>
        /// Evalúa si el jugador puede salir a 05_Vicuna según el estado del tutorial.
        /// Saves existentes con tutorialCompleted = true salen libremente.
        /// </summary>
        public static bool IsExitAllowedByTutorial()
        {
            TutorialManager tm = TutorialManager.Instance;
            if (tm != null)
            {
                return !tm.isTutorialActive || tm.currentStep == TutorialStep.Completed;
            }

            SaveData save = SaveManager.Instance != null ? SaveManager.Instance.CurrentSave : null;
            if (save != null)
            {
                return save.tutorialCompleted;
            }

            return PlayerPrefs.GetInt("VillaDelChef_TutorialCompleted", 0) == 1;
        }

        public void Interact()
        {
            TryExitToVicuna(out _);
        }

        private void OnTriggerEnter2D(Collider2D collision)
        {
            if (collision == null || !collision.CompareTag("Player")) return;
            if (Time.unscaledTime - enabledAtTime < entryGraceSeconds) return;
            TryExitToVicuna(out _);
        }

        /// <summary>
        /// Intenta salir hacia 05_Vicuna. Si el tutorial sigue activo, bloquea la salida y muestra aviso.
        /// </summary>
        public bool TryExitToVicuna(out string blockedReason)
        {
            blockedReason = string.Empty;

            if (ShopTransitionManager.IsTransitioning)
            {
                return false;
            }

            if (!IsExitAllowedByTutorial())
            {
                blockedReason = TutorialBlockedMessage;
                ShowBlockedFeedback();
                return false;
            }

            Vector3 targetCityPos = ShopTransitionManager.TryGetSavedExteriorPosition(out Vector3 savedCityPos)
                ? savedCityPos
                : defaultCitySpawn;

            // D20: Guardar estado completo del restaurante (cocina, mesas, cultivos, reloj) antes de descargar 02_Restaurant
            // y devolver clientes activos al pool para evitar fantasmas en 05_Vicuna.
            SaveManager.ExistingInstance?.SaveGame();
            CustomerManager.Instance?.ReleaseAllActiveCustomersToPool();

            return ShopTransitionManager.ExitRestaurantToVicuna(targetCityPos);
        }

        private void ShowBlockedFeedback()
        {
            if (Time.unscaledTime - lastBlockedToastTime < blockedToastCooldown) return;
            lastBlockedToastTime = Time.unscaledTime;

            if (FloatingTextManager.Instance != null)
            {
                FloatingTextManager.Instance.Show(
                    TutorialBlockedMessage,
                    transform.position + Vector3.down * 0.8f,
                    new Color(1f, 0.85f, 0.35f));
            }
            AudioManager.Instance?.PlayButtonClick();
        }
    }
}
