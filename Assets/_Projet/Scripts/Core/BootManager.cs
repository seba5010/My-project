using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Save;

namespace VillaDelChef.Core
{
    public class BootManager : MonoBehaviour
    {
        [Header("Scene Loading")]
        public string nextSceneName = "01_MainMenu";
        public float splashDelay = 1.0f;

        private bool isLoading;

        private void Start()
        {
            StartCoroutine(BootRoutine());
        }

        private IEnumerator BootRoutine()
        {
            if (isLoading) yield break;
            isLoading = true;

            // Ensure normal time scale so WaitForSecondsRealtime/menu animations never stall
            Time.timeScale = 1f;

            // Ensure SaveManager is created and loaded
            if (SaveManager.Instance == null)
            {
                var smGO = new GameObject("SaveManager");
                smGO.AddComponent<SaveManager>();
            }

            // Target frame rate for smooth mobile gameplay (respect saved preference if present)
            int savedFps = SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null
                ? SaveManager.Instance.CurrentSave.targetFrameRate
                : 60;
            Application.targetFrameRate = (savedFps == 30 || savedFps == 60) ? savedFps : 60;
            Input.multiTouchEnabled = true;

            yield return new WaitForSecondsRealtime(splashDelay);

            // Video de apertura: elenco y cocina base (se salta con un toque).
            yield return OpeningIntroPlayer.PlayIfAvailable();

            string targetScene = ResolveNextSceneName();
            if (string.IsNullOrEmpty(targetScene))
            {
                isLoading = false;
                yield break;
            }

            // Transition to Main Menu
            SceneManager.LoadScene(targetScene);
        }

        private string ResolveNextSceneName()
        {
            if (!string.IsNullOrEmpty(nextSceneName) && SceneAvailability.CanLoad(nextSceneName))
                return nextSceneName;

            const string fallbackMenu = "01_MainMenu";
            if (!string.Equals(nextSceneName, fallbackMenu, System.StringComparison.OrdinalIgnoreCase) &&
                SceneAvailability.CanLoad(fallbackMenu))
            {
                Debug.LogWarning($"[BootManager] Scene '{nextSceneName}' is unavailable. Falling back to '{fallbackMenu}'.", this);
                return fallbackMenu;
            }

            Debug.LogError($"[BootManager] Scene '{nextSceneName}' is unavailable. Check Build Settings.", this);
            ShowMissingSceneNotice(nextSceneName);
            return null;
        }

        private void ShowMissingSceneNotice(string sceneName)
        {
            var canvasGO = new GameObject("BootErrorCanvas", typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            var canvas = canvasGO.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 6000;
            var scaler = canvasGO.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var panelGO = new GameObject("Notice", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            panelGO.transform.SetParent(canvasGO.transform, false);
            var rt = panelGO.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(640f, 180f);
            panelGO.GetComponent<UnityEngine.UI.Image>().color = new Color(0.14f, 0.09f, 0.06f, 0.95f);

            var textGO = new GameObject("Message", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            textGO.transform.SetParent(panelGO.transform, false);
            var trt = textGO.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = new Vector2(20f, 20f);
            trt.offsetMax = new Vector2(-20f, -20f);
            var txt = textGO.GetComponent<UnityEngine.UI.Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.fontSize = 20;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.text = $"No se pudo cargar la escena '{sceneName}'.\nVerifica que esté incluida en Build Settings.";
        }
    }
}
