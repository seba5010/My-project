using UnityEngine;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Shared visualizer components for urban elements in Vicuña
    /// </summary>
    public class UrbanVisualizers : MonoBehaviour
    {
    }

    /// <summary>
    /// Unified visualizer for colonial houses in Vicuña
    /// </summary>
    public class HouseVisualizer : MonoBehaviour
    {
        public StreetSanMartinSO.HouseConfig sanMartinConfig;
        public StreetGabrielaMistralSO.HouseConfig mistralConfig;
        
        private void Awake()
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
            
            sr.sortingOrder = 7;
            sr.color = Color.white;
            
            Sprite[] sprites = null;
            int rotation = 0;
            
            if (sanMartinConfig != null && sanMartinConfig.houseSprites != null && sanMartinConfig.houseSprites.Length > 0)
            {
                sprites = sanMartinConfig.houseSprites;
                rotation = sanMartinConfig.rotation;
            }
            else if (mistralConfig != null && mistralConfig.houseSprites != null && mistralConfig.houseSprites.Length > 0)
            {
                sprites = mistralConfig.houseSprites;
                rotation = mistralConfig.rotation;
            }
            
            if (sprites != null && sprites.Length > 0 && sprites[0] != null)
            {
                ApplyRotation(sr, sprites, rotation);
            }
            
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col == null) col = gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(3f, 2f);
        }
        
        private void ApplyRotation(SpriteRenderer sr, Sprite[] sprites, int rotation)
        {
            if (sprites.Length >= 3)
            {
                switch (rotation)
                {
                    case 0:
                        sr.sprite = sprites[0];
                        sr.flipX = false;
                        break;
                    case 90:
                        sr.sprite = sprites[2];
                        sr.flipX = false;
                        break;
                    case 180:
                        sr.sprite = sprites[1];
                        sr.flipX = false;
                        break;
                    case 270:
                        sr.sprite = sprites[2];
                        sr.flipX = true;
                        break;
                    default:
                        sr.sprite = sprites[0];
                        break;
                }
            }
            else
            {
                sr.sprite = sprites[0];
            }
        }
    }

    /// <summary>
    /// Unified visualizer for commercial storefronts
    /// </summary>
    public class StorefrontVisualizer : MonoBehaviour
    {
        public StreetSanMartinSO.StorefrontConfig sanMartinConfig;
        public StreetGabrielaMistralSO.StorefrontConfig mistralConfig;
        
        private void Awake()
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
            
            sr.sortingOrder = 8;
            sr.color = Color.white;
            
            Sprite s = sanMartinConfig != null ? sanMartinConfig.storeSprite : (mistralConfig != null ? mistralConfig.storeSprite : null);
            if (s != null)
            {
                sr.sprite = s;
            }
            
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col == null) col = gameObject.AddComponent<BoxCollider2D>();
            col.size = new Vector2(2.5f, 2f);
        }
    }

    /// <summary>
    /// Unified visualizer for bougainvillea planters
    /// </summary>
    public class PlanterVisualizer : MonoBehaviour
    {
        public StreetGabrielaMistralSO.BougainvilleaPlanters planterConfig;
        
        private void Awake()
        {
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr == null) sr = gameObject.AddComponent<SpriteRenderer>();
            
            sr.sortingOrder = 5;
            sr.color = Color.white;
            
            if (planterConfig != null && planterConfig.planterSprite != null)
            {
                sr.sprite = planterConfig.planterSprite;
            }
            else
            {
                sr.sprite = Resources.Load<Sprite>("Decorations/decor_planter_bougainvillea");
            }
            
            CircleCollider2D col = GetComponent<CircleCollider2D>();
            if (col == null) col = gameObject.AddComponent<CircleCollider2D>();
            col.radius = 0.5f;
        }
    }
}
