using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Core;
using VillaDelChef.UI;

namespace VillaDelChef.Managers
{
    /// <summary>
    /// Sistema de tutoriales contextuales no invasivos para la versión 1.0.
    /// Enseña progresivamente Experimentación, Descubrimiento, Maestría, Niveles y Chef Matías
    /// sin alterar los índices de TutorialStep ni reiniciar el guardado de partidas anteriores.
    /// </summary>
    public class ContextualTutorialManager : MonoBehaviour
    {
        public static ContextualTutorialManager Instance { get; private set; }

        private const string KeyExperiment = "VillaDelChef_Tip_Experiment";
        private const string KeyDiscovery = "VillaDelChef_Tip_Discovery";
        private const string KeyMastery = "VillaDelChef_Tip_Mastery";
        private const string KeyLevel = "VillaDelChef_Tip_Level";
        private const string KeyChefMatias = "VillaDelChef_Tip_ChefMatias";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (Instance != null || Object.FindAnyObjectByType<ContextualTutorialManager>() != null) return;
            var go = new GameObject("ContextualTutorialManager");
            go.AddComponent<ContextualTutorialManager>();
        }

        private struct PendingBanner
        {
            public string key;
            public string title;
            public string message;
        }

        private readonly Queue<PendingBanner> pendingBanners = new Queue<PendingBanner>();
        private readonly HashSet<string> pendingKeys = new HashSet<string>();

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (Instance == this) Instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (IsNonGameplayMenuOrIntroScene(scene.name))
            {
                pendingBanners.Clear();
                pendingKeys.Clear();
            }
        }

        public static bool IsNonGameplayMenuOrIntroScene(string sceneName)
        {
            return string.Equals(sceneName, "00_Boot", System.StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(sceneName, "01_MainMenu", System.StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(sceneName, "03_Prologue", System.StringComparison.OrdinalIgnoreCase);
        }

        private void Update()
        {
            if (pendingBanners.Count > 0 && CanShowContextualBanner())
            {
                PendingBanner next = pendingBanners.Dequeue();
                pendingKeys.Remove(next.key);

                if (PlayerPrefs.GetInt(next.key, 0) != 1)
                {
                    PlayerPrefs.SetInt(next.key, 1);
                    PlayerPrefs.Save();
                    ShowTutorialBanner(next.title, next.message);
                }
            }
        }

        public static bool CanShowContextualBanner()
        {
            if (IsNonGameplayMenuOrIntroScene(SceneManager.GetActiveScene().name)) return false;
            if (TutorialManager.Instance != null && TutorialManager.Instance.isTutorialActive) return false;
            if (TutorialUI.Instance != null && TutorialUI.Instance.panelRoot != null && TutorialUI.Instance.panelRoot.activeInHierarchy) return false;
            if (HelperIntroDialogUI.Instance != null && HelperIntroDialogUI.Instance.IsModalVisible) return false;
            if (PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput) return false;
            return true;
        }

        private void TryShowOrQueueBanner(string key, string title, string message)
        {
            if (PlayerPrefs.GetInt(key, 0) == 1) return;
            if (!CanShowContextualBanner())
            {
                if (pendingKeys.Add(key))
                {
                    pendingBanners.Enqueue(new PendingBanner
                    {
                        key = key,
                        title = title,
                        message = message
                    });
                }
                return;
            }

            PlayerPrefs.SetInt(key, 1);
            PlayerPrefs.Save();
            ShowTutorialBanner(title, message);
        }

        private void OnEnable()
        {
            GameEvents.OnCookingStarted += HandleCookingStarted;
            GameEvents.OnDishDelivered += HandleDishDelivered;
            GameEvents.OnLevelUp += HandleLevelUp;
        }

        private void OnDisable()
        {
            GameEvents.OnCookingStarted -= HandleCookingStarted;
            GameEvents.OnDishDelivered -= HandleDishDelivered;
            GameEvents.OnLevelUp -= HandleLevelUp;
        }

        private void HandleCookingStarted(object station, ScriptableObjects.RecipeSO recipe)
        {
            TriggerExperimentTutorial();
        }

        private void HandleDishDelivered(object dishInstance, object table)
        {
            TriggerMasteryTutorial();
        }

        private void HandleLevelUp(int newLevel)
        {
            TriggerLevelTutorial();
        }

        public void TriggerExperimentTutorial()
        {
            TryShowOrQueueBanner(KeyExperiment, "🧪 EXPERIMENTACIÓN",
                "Puedes usar el botón 'Experimentar' en hornos, freidoras, parrillas y mesones para descubrir recetas secretas combinando ingredientes.");
        }

        public void TriggerDiscoveryTutorial()
        {
            bool cityAccessAllowed = CityAccessConfig.IsCityAccessAllowed(out _);
            string message = GetDiscoveryMessage(cityAccessAllowed);
            TryShowOrQueueBanner(KeyDiscovery, "📜 DESCUBRIMIENTO", message);
        }

        /// <summary>
        /// Mensaje del banner de descubrimiento, sensible al bloqueo de la ciudad.
        /// Cuando la ciudad está bloqueada no se nombra a Vicuña ni se guía al jugador
        /// hacia ella; se le orienta al recetario y a la tienda del teléfono.
        /// Cuando la ciudad está permitida, el mensaje sí invita a explorar Vicuña.
        /// </summary>
        public static string GetDiscoveryMessage(bool cityAccessAllowed)
        {
            if (!cityAccessAllowed)
            {
                return "¡Has interactuado con una pista! Revisa tu recetario y la tienda del teléfono para avanzar mientras la ciudad permanece cerrada.";
            }
            return "¡Has interactuado con una pista! Explora Vicuña, conversa con los vecinos e inspecciona objetos para recolectar hojas de recetas antiguas.";
        }

        public void TriggerMasteryTutorial()
        {
            TryShowOrQueueBanner(KeyMastery, "⭐ MAESTRÍA CULINARIA",
                "Cada plato cocinado y servido exitosamente otorga experiencia de maestría. Al dominar una receta cocinarás más rápido y ganarás más monedas.");
        }

        public void TriggerLevelTutorial()
        {
            TryShowOrQueueBanner(KeyLevel, "📈 NIVELES Y PROGRESIÓN",
                "Subir de nivel desbloquea nuevas recetas en el recetario, mobiliario y equipo para tu restaurante.");
        }

        public void TriggerChefMatiasTutorial()
        {
            if (!CityAccessConfig.IsCityAccessAllowed(out _)) return;
            TryShowOrQueueBanner(KeyChefMatias, "👨‍🍳 CHEF MATÍAS",
                "Chef Matías visita la plaza de Vicuña con un catálogo rotativo de recetas regionales del Valle de Elqui que cambia cada 7 días del juego.");
        }

        private void ShowTutorialBanner(string title, string message)
        {
            Debug.Log($"[ContextualTutorial] {title}: {message}");
            if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show($"{title}\n{message}", Vector3.zero, Color.yellow);
        }
    }
}
