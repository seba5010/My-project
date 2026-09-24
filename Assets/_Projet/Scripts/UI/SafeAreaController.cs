using UnityEngine;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Controlador de Safe Area para dispositivos móviles (Fase 7.UI).
    /// Ajusta las anclas del RectTransform para mantener elementos interactivos
    /// fuera de notches, islas dinámicas y barras del sistema operativo,
    /// permitiendo que los fondos (fondos de Villa) continúen en pantalla completa.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class SafeAreaController : MonoBehaviour
    {
        [Header("Axis Constraints")]
        public bool applyLeft = true;
        public bool applyRight = true;
        public bool applyTop = true;
        public bool applyBottom = true;

        private RectTransform targetRectTransform;
        private Rect lastSafeArea = new Rect(0, 0, 0, 0);
        private Vector2Int lastScreenSize = new Vector2Int(0, 0);
        private ScreenOrientation lastOrientation = ScreenOrientation.AutoRotation;

        private void Awake()
        {
            targetRectTransform = GetComponent<RectTransform>();
            ApplySafeArea();
        }

        private void Update()
        {
            if (lastSafeArea != Screen.safeArea || 
                lastScreenSize.x != Screen.width || 
                lastScreenSize.y != Screen.height || 
                lastOrientation != Screen.orientation)
            {
                ApplySafeArea();
            }
        }

        public void ApplySafeArea()
        {
            if (targetRectTransform == null) targetRectTransform = GetComponent<RectTransform>();
            if (targetRectTransform == null) return;

            Rect safeArea = Screen.safeArea;
            lastSafeArea = safeArea;
            lastScreenSize = new Vector2Int(Screen.width, Screen.height);
            lastOrientation = Screen.orientation;

            if (Screen.width <= 0 || Screen.height <= 0) return;

            Vector2 anchorMin = safeArea.position;
            Vector2 anchorMax = safeArea.position + safeArea.size;

            anchorMin.x = applyLeft ? (anchorMin.x / Screen.width) : 0f;
            anchorMin.y = applyBottom ? (anchorMin.y / Screen.height) : 0f;
            anchorMax.x = applyRight ? (anchorMax.x / Screen.width) : 1f;
            anchorMax.y = applyTop ? (anchorMax.y / Screen.height) : 1f;

            targetRectTransform.anchorMin = anchorMin;
            targetRectTransform.anchorMax = anchorMax;
            targetRectTransform.offsetMin = Vector2.zero;
            targetRectTransform.offsetMax = Vector2.zero;
        }
    }
}
