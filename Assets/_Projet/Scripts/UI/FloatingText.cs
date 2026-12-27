using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;

namespace VillaDelChef.UI
{
    public class FloatingText : MonoBehaviour, IPoolable
    {
        public Text textComponent;
        public float moveSpeed = 1.2f;
        public float duration = 1.2f;
        /// <summary>Mitad del tamaño en el mundo, para no encimar textos ni cortarlos en el borde.</summary>
        public Vector2 HalfSize { get; private set; } = new Vector2(0.8f, 0.225f);

        private const int LongTextLength = 14;
        private const float ShortScale = 0.032f, LongScale = 0.02f;
        private const float LongWrapPixels = 330f, CharPixels = 11.5f, LinePixels = 25f;

        private float timer = 0f;
        private Color initialColor = Color.white;
        private bool isFromPool = false;

        public void Setup(string text, Color color)
        {
            bool isLong = IsLong(text);
            // Un número se lee de un vistazo; una frase necesita un poco más.
            duration = isLong ? 2f : Mathf.Clamp(duration, 0.4f, 1.2f);
            HalfSize = MeasureHalf(text);
            transform.localScale = Vector3.one * (isLong ? LongScale : ShortScale);
            if (textComponent == null) textComponent = GetComponentInChildren<Text>();
            if (textComponent != null)
            {
                UIFontHelper.ApplyCozyStyle(textComponent, 0, color, true);
                textComponent.text = text;
                textComponent.color = color;
                initialColor = color;
                textComponent.raycastTarget = false;
                textComponent.horizontalOverflow = isLong ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
                textComponent.rectTransform.sizeDelta = isLong
                    ? new Vector2(LongWrapPixels, LinePixels * Lines(text)) : new Vector2(3f, 1f);
            }
            timer = 0f;
        }

        /// <summary>Lo que le queda por subir a este texto.</summary>
        public float RemainingRise => moveSpeed * Mathf.Max(0f, duration - timer);

        /// <summary>Cuánto sube antes de borrarse.</summary>
        public static float RiseFor(string text) => 0.8f * (IsLong(text) ? 2f : 1f);

        private static bool IsLong(string text) => text != null && text.Length > LongTextLength;
        private static int Lines(string text) => Mathf.CeilToInt(text.Length * CharPixels / LongWrapPixels);

        /// <summary>Medio ancho y medio alto aproximados, conocidos antes de crear el objeto.</summary>
        public static Vector2 MeasureHalf(string text)
        {
            if (!IsLong(text)) return new Vector2(0.8f, 0.225f);
            return new Vector2(Mathf.Min(LongWrapPixels, text.Length * CharPixels), LinePixels * Lines(text)) * (LongScale * 0.5f);
        }

        public void OnSpawnFromPool()
        {
            isFromPool = true;
            timer = 0f;
            if (textComponent != null)
            {
                textComponent.color = initialColor;
            }
        }

        public void OnReturnToPool()
        {
            timer = 0f;
            if (textComponent != null)
            {
                textComponent.text = "";
            }
            if (FloatingTextManager.Instance != null)
            {
                FloatingTextManager.Instance.NotifyReturned(this);
            }
        }

        public void DespawnNow()
        {
            if (isFromPool && ObjectPoolManager.Instance != null)
            {
                ObjectPoolManager.Instance.Despawn("FloatingText", gameObject);
            }
            else if (FloatingTextManager.Instance != null)
            {
                FloatingTextManager.Instance.ReturnToLocalPool(this);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void Update()
        {
            if (PauseMenuUI.IsPaused || Time.timeScale <= 0.001f) return;

            float dt = Time.unscaledDeltaTime;
            transform.position += Vector3.up * moveSpeed * dt;
            timer += dt;

            if (textComponent != null)
            {
                float progress = duration > 0.001f ? timer / duration : 1f;
                float alpha = Mathf.InverseLerp(1f, 0.55f, progress); // nítido la primera mitad
                textComponent.color = new Color(initialColor.r, initialColor.g, initialColor.b, alpha);
            }

            if (timer >= duration)
            {
                DespawnNow();
            }
        }
    }
}

