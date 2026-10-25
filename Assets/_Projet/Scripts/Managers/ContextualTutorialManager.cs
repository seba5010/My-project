using UnityEngine;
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

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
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

        private void HandleCookingStarted(Component station, ScriptableObjects.RecipeSO recipe)
        {
            TriggerExperimentTutorial();
        }

        private void HandleDishDelivered(Component counter, ScriptableObjects.RecipeSO dish)
        {
            TriggerMasteryTutorial();
        }

        private void HandleLevelUp(int newLevel)
        {
            TriggerLevelTutorial();
        }

        public void TriggerExperimentTutorial()
        {
            if (PlayerPrefs.GetInt(KeyExperiment, 0) == 1) return;
            PlayerPrefs.SetInt(KeyExperiment, 1);
            PlayerPrefs.Save();

            ShowTutorialBanner("🧪 EXPERIMENTACIÓN",
                "Puedes usar el botón 'Experimentar' en hornos, freidoras, parrillas y mesones para descubrir recetas secretas combinando ingredientes.");
        }

        public void TriggerDiscoveryTutorial()
        {
            if (PlayerPrefs.GetInt(KeyDiscovery, 0) == 1) return;
            PlayerPrefs.SetInt(KeyDiscovery, 1);
            PlayerPrefs.Save();

            ShowTutorialBanner("📜 DESCUBRIMIENTO",
                "¡Has interactuado con una pista! Explora Vicuña, conversa con vecinos e inspecciona objetos para recolectar hojas de recetas antiguas.");
        }

        public void TriggerMasteryTutorial()
        {
            if (PlayerPrefs.GetInt(KeyMastery, 0) == 1) return;
            PlayerPrefs.SetInt(KeyMastery, 1);
            PlayerPrefs.Save();

            ShowTutorialBanner("⭐ MAESTRÍA CULINARIA",
                "Cada plato cocinado y servido exitosamente otorga experiencia de maestría. Al dominar una receta cocinarás más rápido y ganarás más monedas.");
        }

        public void TriggerLevelTutorial()
        {
            if (PlayerPrefs.GetInt(KeyLevel, 0) == 1) return;
            PlayerPrefs.SetInt(KeyLevel, 1);
            PlayerPrefs.Save();

            ShowTutorialBanner("📈 NIVELES Y PROGRESIÓN",
                "Subir de nivel desbloquea nuevas recetas en el recetario, equipamiento para el restaurante y opciones comerciales en los puestos de la villa.");
        }

        public void TriggerChefMatiasTutorial()
        {
            if (PlayerPrefs.GetInt(KeyChefMatias, 0) == 1) return;
            PlayerPrefs.SetInt(KeyChefMatias, 1);
            PlayerPrefs.Save();

            ShowTutorialBanner("👨‍🍳 CHEF MATÍAS",
                "Chef Matías visita la plaza de Vicuña con un catálogo rotativo de recetas regionales del Valle de Elqui que cambia cada 7 días del juego.");
        }

        private void ShowTutorialBanner(string title, string message)
        {
            Debug.Log($"[ContextualTutorial] {title}: {message}");
            FloatingTextManager.Instance?.Show($"{title}\n{message}", Vector3.zero, Color.yellow);
        }
    }
}
