using UnityEngine;

namespace VillaDelChef.UI
{
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaFitter : MonoBehaviour
    {
        private RectTransform rectTransform;
        private Rect lastSafeArea = new Rect(0, 0, 0, 0);
        private Vector2Int lastScreenSize = new Vector2Int(0, 0);
        private ScreenOrientation lastOrientation = ScreenOrientation.AutoRotation;

        private void Awake()
        {
            rectTransform = GetComponent<RectTransform>();
            ApplySafeArea();
        }

        private void OnEnable()
        {
            ApplySafeArea();
        }

        private void Update()
        {
            if (lastSafeArea != Screen.safeArea || lastScreenSize.x != Screen.width || lastScreenSize.y != Screen.height || lastOrientation != Screen.orientation)
            {
                ApplySafeArea();
            }
        }

        private void ApplySafeArea()
        {
            ApplySafeArea(Screen.safeArea, Screen.width, Screen.height);
        }

        /// <summary>
        /// Aplica un rectángulo de área segura para una resolución de pantalla dada.
        /// Permite simular resoluciones y muescas en pruebas sin depender de Screen.*.
        /// </summary>
        public void ApplySafeArea(Rect safeArea, int screenWidth, int screenHeight)
        {
            if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
            if (rectTransform == null) return;
            // En batchmode o antes del primer frame la pantalla puede no tener tamaño:
            // dividir por cero produciría anclas NaN. Se conserva el último estado válido.
            if (screenWidth <= 0 || screenHeight <= 0) return;

            lastSafeArea = safeArea;
            lastScreenSize = new Vector2Int(screenWidth, screenHeight);
            lastOrientation = Screen.orientation;

            // Convert safe area coordinates to normalized anchors
            Vector2 anchorMin = safeArea.position;
            Vector2 anchorMax = safeArea.position + safeArea.size;

            anchorMin.x = Mathf.Clamp01(anchorMin.x / screenWidth);
            anchorMin.y = Mathf.Clamp01(anchorMin.y / screenHeight);
            anchorMax.x = Mathf.Clamp01(anchorMax.x / screenWidth);
            anchorMax.y = Mathf.Clamp01(anchorMax.y / screenHeight);

            rectTransform.anchorMin = anchorMin;
            rectTransform.anchorMax = anchorMax;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
        }
    }
}
