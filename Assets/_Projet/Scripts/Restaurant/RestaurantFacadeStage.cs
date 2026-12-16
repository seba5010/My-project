using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// Controla la fachada exterior del restaurante del jugador en la ciudad de Vicuña (05_Vicuna).
    /// Elige el sprite según la cantidad de expansiones compradas (etapas 0..3):
    /// carga <c>Resources/Decorations/restaurant_facade_stage0..3</c>; si todavía no existen
    /// los PNG de arte (Codex), usa temporalmente <c>facade_casona_colonial_vicuna</c>
    /// (R1 / R37).
    /// </summary>
    [DisallowMultipleComponent]
    public class RestaurantFacadeStage : MonoBehaviour
    {
        public const string StageResourcePrefix = "Decorations/restaurant_facade_stage";
        public const string FallbackSpriteName = "facade_casona_colonial_vicuna";
        public const string FallbackArtAssetPath = "Assets/_Projet/Art/Exterior/Facades/facade_casona_colonial_vicuna.png";

        [Header("Visual")]
        public SpriteRenderer targetRenderer;
        [Tooltip("Respaldo temporal mientras Codex entrega restaurant_facade_stage0..3.png.")]
        public Sprite fallbackSprite;

        public int CurrentStage { get; private set; }
        public bool UsingFallbackSprite { get; private set; }

        private void Awake()
        {
            if (targetRenderer == null)
            {
                targetRenderer = GetComponent<SpriteRenderer>();
            }
        }

        private void OnEnable()
        {
            GameEvents.OnExpansionUnlocked += HandleExpansionUnlocked;
            RefreshVisual();
        }

        private void OnDisable()
        {
            GameEvents.OnExpansionUnlocked -= HandleExpansionUnlocked;
        }

        private void Start()
        {
            RefreshVisual();
        }

        private void HandleExpansionUnlocked(ExpansionSO expansion)
        {
            RefreshVisual();
        }

        public static int ComputeStage(int unlockedExpansionsCount)
        {
            return Mathf.Clamp(unlockedExpansionsCount, 0, 3);
        }

        public static int GetUnlockedExpansionCount()
        {
            if (SaveManager.Instance != null &&
                SaveManager.Instance.CurrentSave != null &&
                SaveManager.Instance.CurrentSave.unlockedExpansions != null)
            {
                return SaveManager.Instance.CurrentSave.unlockedExpansions.Count;
            }

            if (ExpansionManager.Instance != null)
            {
                int count = 0;
                var all = ExpansionManager.Instance.GetAllExpansions();
                if (all != null)
                {
                    for (int i = 0; i < all.Count; i++)
                    {
                        if (all[i] != null && ExpansionManager.Instance.IsExpansionUnlocked(all[i].expansionID))
                        {
                            count++;
                        }
                    }
                }
                return count;
            }

            return 0;
        }

        public void RefreshVisual()
        {
            RefreshVisualForCount(GetUnlockedExpansionCount());
        }

        public void RefreshVisualForCount(int unlockedExpansionsCount)
        {
            if (targetRenderer == null)
            {
                targetRenderer = GetComponent<SpriteRenderer>();
                if (targetRenderer == null) return;
            }

            CurrentStage = ComputeStage(unlockedExpansionsCount);
            Sprite stageSprite = Resources.Load<Sprite>($"{StageResourcePrefix}{CurrentStage}");

            if (stageSprite != null)
            {
                targetRenderer.sprite = stageSprite;
                UsingFallbackSprite = false;
                return;
            }

            Sprite fallback = ResolveFallbackSprite();
            if (fallback != null)
            {
                targetRenderer.sprite = fallback;
            }
            UsingFallbackSprite = true;
        }

        private Sprite ResolveFallbackSprite()
        {
            if (fallbackSprite != null) return fallbackSprite;

            Sprite loaded = Resources.Load<Sprite>($"Decorations/{FallbackSpriteName}")
                         ?? Resources.Load<Sprite>($"Exterior/Facades/{FallbackSpriteName}")
                         ?? Resources.Load<Sprite>(FallbackSpriteName);
#if UNITY_EDITOR
            if (loaded == null)
            {
                loaded = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(FallbackArtAssetPath);
            }
#endif
            if (loaded != null) fallbackSprite = loaded;
            return loaded;
        }
    }
}
