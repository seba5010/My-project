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

        private float timer = 0f;
        private Color initialColor = Color.white;
        private bool isFromPool = false;

        public void Setup(string text, Color color)
        {
            duration = Mathf.Clamp(duration, 0.4f, 1.2f);
            if (textComponent == null) textComponent = GetComponentInChildren<Text>();
            if (textComponent != null)
            {
                UIFontHelper.ApplyCozyStyle(textComponent, 0, color, true);
                textComponent.text = text;
                textComponent.color = color;
                initialColor = color;
                textComponent.raycastTarget = false;
            }
            timer = 0f;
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
            float dt = Time.unscaledDeltaTime;
            transform.position += Vector3.up * moveSpeed * dt;
            timer += dt;

            if (textComponent != null)
            {
                float progress = duration > 0.001f ? timer / duration : 1f;
                float alpha = Mathf.Lerp(1f, 0f, progress);
                textComponent.color = new Color(initialColor.r, initialColor.g, initialColor.b, alpha);
            }

            if (timer >= duration)
            {
                DespawnNow();
            }
        }
    }
}

