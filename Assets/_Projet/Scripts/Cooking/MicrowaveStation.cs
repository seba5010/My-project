using System.Collections;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Interaction;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Cooking
{
    /// <summary>
    /// Estación de Microondas Digital para Villa del Chef.
    /// Permite descongelar ingredientes rápidamente (1-2s) y recalentar platillos fríos o congelados
    /// del refrigerador, devolviéndoles su temperatura óptima, volutas de vapor humeante y 100% de valor.
    /// </summary>
    public class MicrowaveStation : GridObject, IInteractable
    {
        public string InteractionPrompt => isOperating ? "Microondas Funcionando..." : "Usar Microondas (Calentar / Descongelar)";
        public bool CanInteract => !isOperating;

        [Header("Configuración de Estación")]
        public StationSO stationData;
        public SpriteRenderer stationRenderer;
        public Transform foodSpawnPoint;

        [Header("Efectos Audiovisuales")]
        public GameObject runningFX;
        public Color runningGlowColor = new Color(1f, 0.85f, 0.4f, 1f);

        [Header("Estado de Operación")]
        public bool isOperating = false;
        public float operationProgress = 0f;

        private void Awake()
        {
            if (stationRenderer == null)
            {
                stationRenderer = GetComponent<SpriteRenderer>();
            }
        }

        public void Interact()
        {
            OnInteract();
        }

        public void OnInteract()
        {
            if (isOperating)
            {
                FloatingTextManager.Instance?.Show("♨️ Microondas en marcha...", transform.position + Vector3.up * 0.8f, Color.yellow);
                return;
            }

            if (MicrowaveUI.Instance != null)
            {
                MicrowaveUI.Instance.OpenForMicrowave(this);
            }
            else if (PreservationUI.Instance != null)
            {
                PreservationUI.Instance.OpenTab(PreservationTab.Congelador);
            }
        }

        /// <summary>
        /// Inicia un ciclo de calentamiento de platillo frío.
        /// </summary>
        public void StartReheatingRoutine(Save.StoredPreparedDishEntry dishEntry, System.Action onComplete = null)
        {
            if (isOperating) return;
            StartCoroutine(ReheatingProcess(dishEntry, onComplete));
        }

        private IEnumerator ReheatingProcess(Save.StoredPreparedDishEntry dishEntry, System.Action onComplete)
        {
            isOperating = true;
            if (runningFX != null) runningFX.SetActive(true);

            RecipeSO recipe = Resources.Load<RecipeSO>($"Recipes/{dishEntry.recipeID}");
            string dishName = recipe != null ? recipe.recipeName : "Platillo";

            FloatingTextManager.Instance?.Show($"♨️ Calentando {dishName}...", transform.position + Vector3.up * 0.9f, new Color(1f, 0.7f, 0.2f));

            float duration = 2.2f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                operationProgress = elapsed / duration;
                yield return null;
            }

            isOperating = false;
            operationProgress = 0f;
            if (runningFX != null) runningFX.SetActive(false);

            // Campanada / Sonido de Ding de microondas
            AudioManager.Instance?.PlayDishReady();

            // Reconstituye el plato con vapor y frescura máxima
            if (PreservationManager.Instance != null)
            {
                Transform targetSpawn = foodSpawnPoint != null ? foodSpawnPoint : transform;
                PreservationManager.Instance.ReheatStoredDish(dishEntry, targetSpawn);
            }

            onComplete?.Invoke();
        }

        /// <summary>
        /// Inicia un ciclo de descongelamiento rápido de ingrediente.
        /// </summary>
        public void StartDefrostRoutine(string frozenIngredientID, System.Action onComplete = null)
        {
            if (isOperating) return;
            StartCoroutine(DefrostProcess(frozenIngredientID, onComplete));
        }

        private IEnumerator DefrostProcess(string frozenIngredientID, System.Action onComplete)
        {
            isOperating = true;
            if (runningFX != null) runningFX.SetActive(true);

            FloatingTextManager.Instance?.Show("⚡ Descongelando ingrediente...", transform.position + Vector3.up * 0.9f, new Color(0.3f, 0.85f, 1f));

            float duration = 1.4f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                operationProgress = elapsed / duration;
                yield return null;
            }

            isOperating = false;
            operationProgress = 0f;
            if (runningFX != null) runningFX.SetActive(false);

            AudioManager.Instance?.PlayCooking();

            if (PreservationManager.Instance != null)
            {
                PreservationManager.Instance.QuickDefrostInMicrowave(frozenIngredientID, 1);
            }

            onComplete?.Invoke();
        }
    }
}
