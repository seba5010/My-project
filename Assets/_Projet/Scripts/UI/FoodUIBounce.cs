using UnityEngine;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Micro-animador procedural para iconos de alimentos en la interfaz de usuario (HUD, recetas, almacén).
    /// Brinda sutil flotación (bobbing) y respiración elástica (breathing) para dar dinamismo a los platillos.
    /// </summary>
    public class FoodUIBounce : MonoBehaviour
    {
        [Header("Floating Bobbing")]
        public bool enableBob = true;
        public float bobAmplitude = 2.5f;
        public float bobFrequency = 2.2f;

        [Header("Elastic Breathing")]
        public bool enableBreathing = true;
        public float breatheScale = 0.05f;
        public float breatheFrequency = 1.8f;

        private RectTransform rectTransform;
        private Vector2 baseAnchoredPosition;
        private Vector3 baseScale;
        private float timeOffset;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            if (rectTransform != null)
            {
                baseAnchoredPosition = rectTransform.anchoredPosition;
                baseScale = rectTransform.localScale;
            }
            // Desincronizar cada elemento para que no respiren todos al unísono
            timeOffset = Random.Range(0f, 6.28f);
        }

        private void OnEnable()
        {
            if (rectTransform != null)
            {
                baseAnchoredPosition = rectTransform.anchoredPosition;
            }
        }

        private void Update()
        {
            if (rectTransform == null) return;

            float t = Time.unscaledTime + timeOffset;

            // Flotación vertical suave
            if (enableBob)
            {
                float offsetY = Mathf.Sin(t * bobFrequency) * bobAmplitude;
                rectTransform.anchoredPosition = new Vector2(baseAnchoredPosition.x, baseAnchoredPosition.y + offsetY);
            }

            // Respiración sutil de escala
            if (enableBreathing)
            {
                float scaleMod = Mathf.Sin(t * breatheFrequency) * breatheScale;
                rectTransform.localScale = new Vector3(
                    baseScale.x * (1f + scaleMod),
                    baseScale.y * (1f + scaleMod),
                    baseScale.z
                );
            }
        }

        public void TriggerPop(float popScale = 1.25f)
        {
            if (rectTransform != null)
            {
                rectTransform.localScale = baseScale * popScale;
            }
        }
    }
}
