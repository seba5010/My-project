using System.Collections;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Interaction;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;
using VillaDelChef.Utilities;

namespace VillaDelChef.Cooking
{
    /// <summary>
    /// Estación de Microondas Digital para Villa del Chef.
    /// Incorpora animación audiovisual completa: luz interior cálida encendida con ligero parpadeo
    /// de lámpara, sonido de zumbido de magnetrón en marcha, micro-vibración operativa y campana final (Ding!).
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
        public Color runningGlowColor = new Color(1f, 0.92f, 0.45f, 0.95f);
        public AudioClip customHumSound;

        [Header("Estado de Operación")]
        public bool isOperating = false;
        public float operationProgress = 0f;

        // Componentes internos de luz, audio y juice
        private GameObject interiorLightGO;
        private SpriteRenderer interiorLightRenderer;
        private AudioSource audioSource;
        private WorldObjectJuice juice;
        private float baseLightAlpha = 0.90f;

        private void Awake()
        {
            if (stationRenderer == null)
            {
                stationRenderer = GetComponent<SpriteRenderer>();
            }

            juice = GetComponent<WorldObjectJuice>();
            if (juice == null) juice = gameObject.AddComponent<WorldObjectJuice>();
            SetupAudioSource();
            SetupInteriorLight();
        }

        private void SetupAudioSource()
        {
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.loop = true;
                audioSource.spatialBlend = 0f; // 2D cozy sound
                audioSource.volume = 0.50f;
            }

            if (customHumSound == null)
            {
                customHumSound = Resources.Load<AudioClip>("SFX/microwave_hum");
#if UNITY_EDITOR
                if (customHumSound == null)
                {
                    customHumSound = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/SFX/microwave_hum.wav");
                }
#endif
            }
        }

        private void SetupInteriorLight()
        {
            if (interiorLightGO == null)
            {
                Transform existing = transform.Find("Microwave_InteriorLight");
                if (existing != null)
                {
                    interiorLightGO = existing.gameObject;
                    interiorLightRenderer = interiorLightGO.GetComponent<SpriteRenderer>();
                }
                else
                {
                    interiorLightGO = new GameObject("Microwave_InteriorLight");
                    interiorLightGO.transform.SetParent(transform, false);
                    interiorLightGO.transform.localPosition = new Vector3(-0.08f, 0.05f, 0f);

                    interiorLightRenderer = interiorLightGO.AddComponent<SpriteRenderer>();
                    int baseOrder = (stationRenderer != null) ? stationRenderer.sortingOrder : 2;
                    interiorLightRenderer.sortingOrder = baseOrder + 2;

                    Sprite lightSprite = Resources.Load<Sprite>("Furniture/Kitchen/Stations/fx_microwave_light");
#if UNITY_EDITOR
                    if (lightSprite == null)
                    {
                        lightSprite = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Furniture/Kitchen/Stations/fx_microwave_light.png")
                                   ?? UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Furniture/Kitchen/Stations/fx_station_glow.png");
                    }
#endif
                    if (lightSprite != null)
                    {
                        interiorLightRenderer.sprite = lightSprite;
                    }
                    interiorLightRenderer.color = runningGlowColor;
                }
            }

            if (interiorLightGO != null)
            {
                interiorLightGO.SetActive(false);
            }
        }

        private void Update()
        {
            if (isOperating && interiorLightRenderer != null && interiorLightGO.activeSelf)
            {
                // Parpadeo orgánico sutil de lámpara incandescente de microondas
                float flicker = (Mathf.PerlinNoise(Time.time * 16f, 0f) - 0.5f) * 0.16f;
                float currentAlpha = Mathf.Clamp01(baseLightAlpha + flicker);
                Color c = runningGlowColor;
                c.a = currentAlpha;
                interiorLightRenderer.color = c;
            }
        }

        public void Interact()
        {
            OnInteract();
        }

        public void OnInteract()
        {
            // Micro-animación elástica al tocar el aparato
            WorldObjectJuice.PlayTouchFeedback(transform, playSound: true, punchAmount: 0.12f);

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

        private void SetOperatingState(bool active)
        {
            isOperating = active;

            // 1. Control de Luz Interior
            if (interiorLightGO != null)
            {
                interiorLightGO.SetActive(active);
            }
            if (runningFX != null)
            {
                runningFX.SetActive(active);
            }

            // 2. Control de Zumbido Sonoro
            if (audioSource != null && customHumSound != null)
            {
                if (active)
                {
                    audioSource.clip = customHumSound;
                    audioSource.volume = 0.55f;
                    audioSource.Play();
                }
                else
                {
                    audioSource.Stop();
                }
            }

            // 3. Micro-vibración del chasis mientras calienta
            if (juice != null)
            {
                juice.SetVibration(active, 0.012f, 26f);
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
            SetOperatingState(true);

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

            SetOperatingState(false);
            operationProgress = 0f;

            // Campanada / Ding nítido de microondas completado
            AudioManager.Instance?.PlayDishReady();

            // Rebotecito elástico de apertura/finalización
            if (juice != null) juice.Punch(0.14f, 0.22f);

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
            SetOperatingState(true);

            FloatingTextManager.Instance?.Show("⚡ Descongelando ingrediente...", transform.position + Vector3.up * 0.9f, new Color(0.3f, 0.85f, 1f));

            float duration = 1.4f;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                operationProgress = elapsed / duration;
                yield return null;
            }

            SetOperatingState(false);
            operationProgress = 0f;

            // Sonido de cocción/campana
            AudioManager.Instance?.PlayDishReady();

            // Rebotecito de finalización
            if (juice != null) juice.Punch(0.14f, 0.22f);

            if (PreservationManager.Instance != null)
            {
                PreservationManager.Instance.QuickDefrostInMicrowave(frozenIngredientID, 1);
            }

            onComplete?.Invoke();
        }
    }
}
