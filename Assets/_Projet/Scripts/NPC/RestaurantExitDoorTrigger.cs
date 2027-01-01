using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Interaction;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.NPC
{
    /// <summary>
    /// Puerta de salida del restaurante (Entrance_DoubleDoors en 02_Restaurant) hacia 05_Vicuna.
    /// Bloquea la salida mientras el tutorial no esté completado y, además, mientras
    /// <see cref="CityAccessConfig"/> mantenga la ciudad cerrada (lanzamiento solo restaurante).
    /// Muestra avisos en español (R1 / R37).
    /// </summary>
    [DisallowMultipleComponent]
    public class RestaurantExitDoorTrigger : MonoBehaviour, IInteractable
    {
        public const string TutorialBlockedMessage = "Termina el tutorial para salir a Vicuña";

        [Header("City Spawn")]
        [Tooltip("Posición en 05_Vicuna frente a RestaurantDoor si no existe una posición exterior previa.")]
        public Vector3 defaultCitySpawn = new Vector3(56f, -13.4f, 0f);

        [Header("Feedback & Anti-Reentry")]
        [Min(0f)] public float entryGraceSeconds = 0.6f;
        [Min(0.2f)] public float blockedToastCooldown = 1.5f;

        private float enabledAtTime;
        private float lastBlockedToastTime = -10f;

        public string InteractionPrompt
        {
            get
            {
                if (!IsCityAccessAllowed(out string blockedReason))
                    return blockedReason;

                return "Salir a Vicuña\n[Tocar]";
            }
        }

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

        /// <summary>
        /// Evalúa el acceso completo a 05_Vicuna: primero el tutorial (comportamiento original)
        /// y luego la configuración de lanzamiento <see cref="CityAccessConfig"/>.
        /// Con la ciudad cerrada, <paramref name="blockedReason"/> lleva el aviso «Próximamente».
        /// </summary>
        public static bool IsCityAccessAllowed(out string blockedReason)
        {
            if (!IsExitAllowedByTutorial())
            {
                blockedReason = TutorialBlockedMessage;
                return false;
            }

            if (!CityAccessConfig.IsCityAccessAllowed(out blockedReason))
            {
                return false;
            }

            // Solo cierra la puerta de salida: quien ya está en la ciudad puede volver o entrar a los locales.
            if (!VillaDelChef.Network.Contenido.ContenidoRemoto.CiudadActiva)
            {
                blockedReason = VillaDelChef.Network.Contenido.ContenidoRemoto.MensajeCiudadCerrada;
                return false;
            }

            blockedReason = string.Empty;
            return true;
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
        /// Intenta salir hacia 05_Vicuna. Si el tutorial sigue activo o la ciudad está cerrada
        /// por configuración, bloquea la salida y muestra el aviso correspondiente.
        /// </summary>
        public bool TryExitToVicuna(out string blockedReason)
        {
            blockedReason = string.Empty;

            if (ShopTransitionManager.IsTransitioning)
            {
                return false;
            }

            if (!IsCityAccessAllowed(out blockedReason))
            {
                ShowBlockedFeedback(blockedReason);
                return false;
            }

            // Comprobar antes de guardar y de retirar a los clientes del comedor.
            if (!SceneAvailability.CanLoad(ShopTransitionManager.EscenaCiudadParaCargar()))
            {
                blockedReason = "Próximamente";
                ShowBlockedFeedback(blockedReason);
                return false;
            }

            // Se sale siempre por la puerta: la última posición guardada puede ser cualquier calle de la ciudad.
            Vector3 targetCityPos = defaultCitySpawn;

            // D20: Guardar estado completo del restaurante (cocina, mesas, cultivos, reloj) antes de descargar 02_Restaurant
            // y devolver clientes activos al pool para evitar fantasmas en 05_Vicuna.
            Economy.RestaurantPayments.CobrarMesasServidas(); // quien ya recibió su comida paga antes de guardar
            var save = SaveManager.ExistingInstance; if (save != null) save.SaveGame();
            var customer = CustomerManager.Instance; if (customer != null) customer.ReleaseAllActiveCustomersToPool();

            return ShopTransitionManager.ExitRestaurantToVicuna(targetCityPos);
        }

        private void ShowBlockedFeedback(string message)
        {
            if (Time.unscaledTime - lastBlockedToastTime < blockedToastCooldown) return;
            lastBlockedToastTime = Time.unscaledTime;

            if (FloatingTextManager.Instance != null)
            {
                FloatingTextManager.Instance.Show(
                    message,
                    transform.position + Vector3.down * 0.8f,
                    new Color(1f, 0.85f, 0.35f));
            }
            else
            {
                ShopTransitionManager.ShowAccessWarning(message);
            }
            var audio = AudioManager.Instance; if (audio != null) audio.PlayButtonClick();
        }
    }
}
