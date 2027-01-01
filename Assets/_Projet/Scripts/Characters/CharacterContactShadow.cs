using UnityEngine;

namespace VillaDelChef.Characters
{
    /// <summary>
    /// Sombra de contacto compartida por jugador, clientes y ayudantes. Se genera en
    /// runtime para que todos los personajes mantengan el mismo anclaje visual al suelo.
    /// </summary>
    public sealed class CharacterContactShadow : MonoBehaviour
    {
        private const string ShadowName = "ContactShadow";
        private static Sprite cachedShadowSprite;

        public SpriteRenderer ShadowRenderer { get; private set; }

        public static CharacterContactShadow Ensure(GameObject owner, SpriteRenderer characterRenderer)
        {
            if (owner == null) return null;
            CharacterContactShadow component = owner.GetComponent<CharacterContactShadow>();
            if (component == null) component = owner.AddComponent<CharacterContactShadow>();
            component.Build(characterRenderer);
            return component;
        }

        private void Awake()
        {
            Build(GetComponentInChildren<SpriteRenderer>());
        }

        private void Build(SpriteRenderer characterRenderer)
        {
            Transform child = transform.Find(ShadowName);
            if (child == null)
            {
                GameObject shadow = new GameObject(ShadowName);
                shadow.transform.SetParent(transform, false);
                child = shadow.transform;
            }

            child.localPosition = new Vector3(0f, -0.31f, 0f);
            child.localRotation = Quaternion.identity;
            child.localScale = Vector3.one;

            ShadowRenderer = child.GetComponent<SpriteRenderer>();
            if (ShadowRenderer == null) ShadowRenderer = child.gameObject.AddComponent<SpriteRenderer>();
            ShadowRenderer.sprite = GetOrCreateShadowSprite();
            ShadowRenderer.color = new Color(0.10f, 0.07f, 0.05f, 0.42f);
            ShadowRenderer.sortingLayerID = characterRenderer != null ? characterRenderer.sortingLayerID : 0;
            ShadowRenderer.sortingOrder = characterRenderer != null ? characterRenderer.sortingOrder - 1 : -1;
        }

        private static Sprite GetOrCreateShadowSprite()
        {
            if (cachedShadowSprite != null) return cachedShadowSprite;

            const int width = 32;
            const int height = 16;
            Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "character_contact_shadow_runtime",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };

            Vector2 center = new Vector2((width - 1) * 0.5f, (height - 1) * 0.5f);
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    float nx = (x - center.x) / (width * 0.48f);
                    float ny = (y - center.y) / (height * 0.42f);
                    float distance = Mathf.Sqrt(nx * nx + ny * ny);
                    float alpha = Mathf.SmoothStep(1f, 0f, Mathf.Clamp01(distance));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            texture.Apply(false, true);
            cachedShadowSprite = Sprite.Create(texture, new Rect(0, 0, width, height), new Vector2(0.5f, 0.5f), 32f);
            cachedShadowSprite.name = "character_contact_shadow_runtime";
            return cachedShadowSprite;
        }
    }
}
