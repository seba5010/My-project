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
        private const string KeyMiracleButton = "VillaDelChef_Tip_MiracleButton";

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

        private const float MinBannerCooldownSeconds = 60f;
        private readonly Queue<PendingBanner> pendingBanners = new Queue<PendingBanner>();
        private readonly HashSet<string> pendingKeys = new HashSet<string>();
        private float lastBannerShownUnscaledTime = float.NegativeInfinity;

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
            if (pendingBanners.Count > 0 && CanShowContextualBanner() &&
                Time.unscaledTime - lastBannerShownUnscaledTime >= MinBannerCooldownSeconds)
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
            bool onCooldown = Time.unscaledTime - lastBannerShownUnscaledTime < MinBannerCooldownSeconds;
            if (!CanShowContextualBanner() || onCooldown)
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
            TryShowOrQueueBanner(KeyExperiment, "EXPERIMENTACIÓN",
                "Usa 'Experimentar' en estaciones para descubrir recetas secretas.");
        }

        public void TriggerDiscoveryTutorial()
        {
            bool cityAccessAllowed = CityAccessConfig.IsCityAccessAllowed(out _);
            string message = GetDiscoveryMessage(cityAccessAllowed);
            TryShowOrQueueBanner(KeyDiscovery, "DESCUBRIMIENTO", message);
        }

        /// <summary>Mensaje del banner de descubrimiento, sensible al bloqueo de la ciudad.</summary>
        public static string GetDiscoveryMessage(bool cityAccessAllowed)
        {
            if (!cityAccessAllowed)
            {
                return "Revisa tu recetario y la tienda del teléfono para seguir avanzando.";
            }
            return "Explora Vicuña y habla con vecinos para hallar recetas antiguas.";
        }

        public void TriggerMasteryTutorial()
        {
            TryShowOrQueueBanner(KeyMastery, "MAESTRÍA CULINARIA",
                "Servir platos sube tu maestría para cocinar más rápido y ganar más.");
        }

        public void TriggerLevelTutorial()
        {
            TryShowOrQueueBanner(KeyLevel, "NIVELES Y PROGRESIÓN",
                "Al subir de nivel desbloqueas nuevas recetas y equipo para tu local.");
        }

        public void TriggerChefMatiasTutorial()
        {
            if (!CityAccessConfig.IsCityAccessAllowed(out _)) return;
            TryShowOrQueueBanner(KeyChefMatias, "CHEF MATÍAS",
                "Chef Matías visita la plaza con recetas regionales cada 7 días.");
        }

        public void TriggerMiracleButtonTutorial()
        {
            TryShowOrQueueBanner(KeyMiracleButton, "MILAGRO",
                "Toca aquí para usar tu milagro. Lo cambias en el teléfono, en Milagros.");
        }

        private void ShowTutorialBanner(string title, string message)
        {
            lastBannerShownUnscaledTime = Time.unscaledTime;
            Debug.Log($"[ContextualTutorial] {title}: {message}");
            if (FloatingTextManager.Instance is var floatingTextManagerRef && floatingTextManagerRef != null) floatingTextManagerRef.Show($"{title}\n{message}", Vector3.zero, Color.yellow);
        }
    }
}
