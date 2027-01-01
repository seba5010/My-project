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

        private const float AltoMuro = 4.75f;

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
            int saveCount = 0;
            if (SaveManager.Instance != null &&
                SaveManager.Instance.CurrentSave != null &&
                SaveManager.Instance.CurrentSave.unlockedExpansions != null)
            {
                saveCount = SaveManager.Instance.CurrentSave.unlockedExpansions.Count;
            }

            int runtimeCount = 0;
            if (ExpansionManager.Instance != null)
            {
                var all = ExpansionManager.Instance.GetAllExpansions();
                if (all != null)
                {
                    for (int i = 0; i < all.Count; i++)
                    {
                        if (all[i] != null && ExpansionManager.Instance.IsExpansionUnlocked(all[i].expansionID))
                        {
                            runtimeCount++;
                        }
                    }
                }
            }

            // El SaveData sólo se sincroniza al guardar: justo después de una compra el estado
            // vivo de ExpansionManager va un paso adelante. Como las expansiones nunca se
            // revierten, el máximo de ambas fuentes es siempre el recuento real.
            return Mathf.Max(saveCount, runtimeCount);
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
            AjustarMuro();
            Sprite stageSprite = Resources.Load<Sprite>($"{StageResourcePrefix}{CurrentStage}");

            if (stageSprite != null)
            {
                targetRenderer.sprite = stageSprite;
                UsingFallbackSprite = false;
                AjustarHora(stageSprite);
                return;
            }

            Sprite fallback = ResolveFallbackSprite();
            if (fallback != null)
            {
                targetRenderer.sprite = fallback;
            }
            UsingFallbackSprite = true;
        }

        /// <summary>Mañana, tarde y noche de la etapa actual; sin esto la fachada quedaba de día en plena noche.</summary>
        private void AjustarHora(Sprite dia)
        {
            URBAN.WindowLightController luces = targetRenderer.GetComponent<URBAN.WindowLightController>();
            if (luces == null)
            {
                if (!Application.isPlaying) return;
                luces = targetRenderer.gameObject.AddComponent<URBAN.WindowLightController>();
            }
            string ruta = $"{StageResourcePrefix}{CurrentStage}";
            Sprite noche = Resources.Load<Sprite>(ruta + "_night_lit");
            luces.CambiarFachada(dia, Resources.Load<Sprite>(ruta + "_dawn"),
                Resources.Load<Sprite>(ruta + "_sunset"), noche, noche);
        }

        /// <summary>
        /// El muro sólido sigue al dibujo. Las alas dejan libre un paso a cada lado para llegar a la puerta del sur.
        /// </summary>
        private void AjustarMuro()
        {
            BoxCollider2D muro = GetComponent<BoxCollider2D>();
            if (muro == null || targetRenderer == null || targetRenderer.transform == transform) return;

            float izquierda = CurrentStage >= 1 ? -3f : -2.5f;
            float derecha = CurrentStage >= 2 ? 3f : 2.5f;
            float pie = targetRenderer.transform.localPosition.y;
            muro.isTrigger = false;
            muro.size = new Vector2(derecha - izquierda, AltoMuro);
            muro.offset = new Vector2((izquierda + derecha) * 0.5f, pie + AltoMuro * 0.5f);
        }

        private Sprite ResolveFallbackSprite()
        {
            if (fallbackSprite != null) return fallbackSprite;

            Sprite loaded = (Resources.Load<Sprite>($"Decorations/{FallbackSpriteName}") is var spriteRef && spriteRef != null ? spriteRef
                         : (Resources.Load<Sprite>($"Exterior/Facades/{FallbackSpriteName}") is var spriteRef2 && spriteRef2 != null ? spriteRef2
                         : Resources.Load<Sprite>(FallbackSpriteName)));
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
