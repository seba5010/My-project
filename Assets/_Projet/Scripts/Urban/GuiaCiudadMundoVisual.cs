using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.UI;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Presentacion en mundo y HUD de la guia urbana:
    /// - Flecha chica junto al jugador apuntando al proximo cruce (debajo del jugador/objetos).
    /// - Hasta 15 puntos suaves en la vereda por los proximos pasos.
    /// - Pastilla chica arriba a la izquierda (bajo la barra superior, sin chocar con QuestHUDTrackerUI)
    ///   con destino, cuadras faltantes y boton X para cancelar.
    /// - Aviso corto "Llegaste a ..." al completar.
    /// </summary>
    public sealed class GuiaCiudadMundoVisual : MonoBehaviour
    {
        public static GuiaCiudadMundoVisual Instance { get; private set; }

        private const int MaxStepDots = 15;
        private const int MinFontSize = 14;

        private Sprite _arrowSprite;
        private Sprite _dotSprite;
        private Sprite _pillBgSprite;

        private GameObject _worldRoot;
        private SpriteRenderer _arrowRenderer;
        private readonly List<SpriteRenderer> _dotRenderers = new List<SpriteRenderer>(MaxStepDots);

        private Canvas _hudCanvas;
        private RectTransform _pillRect;
        private Text _pillText;
        private Button _cancelBtn;

        private RectTransform _arrivalToastRect;
        private Text _arrivalToastText;
        private float _arrivalToastRemaining;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInstall()
        {
            EnsureInstalled();
        }

        public static GuiaCiudadMundoVisual EnsureInstalled()
        {
            if (Instance != null) return Instance;
            var existing = FindAnyObjectByType<GuiaCiudadMundoVisual>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Instance = existing;
                return existing;
            }

            var go = new GameObject("[GuiaCiudadMundoVisual]");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<GuiaCiudadMundoVisual>();
            return Instance;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);

            BuildSprites();
            BuildWorldVisuals();
            BuildHudVisuals();

            GuiaCiudad.OnGuiaActualizada += HandleGuiaActualizada;
            GuiaCiudad.OnDestinoAlcanzado += HandleDestinoAlcanzado;
        }

        private void OnDestroy()
        {
            GuiaCiudad.OnGuiaActualizada -= HandleGuiaActualizada;
            GuiaCiudad.OnDestinoAlcanzado -= HandleDestinoAlcanzado;
            if (Instance == this) Instance = null;
        }

        private void HandleGuiaActualizada()
        {
            RefreshVisuals();
        }

        private void HandleDestinoAlcanzado(GuiaCiudad.DestinoCiudad destino)
        {
            if (destino == null) return;
            string msg = $"Llegaste a {destino.Nombre}";
            if (HUDController.Instance != null)
            {
                HUDController.Instance.ShowNotification(msg, 3f);
            }
            else if (_arrivalToastRect != null && _arrivalToastText != null)
            {
                _arrivalToastText.text = msg;
                _arrivalToastRect.gameObject.SetActive(true);
                _arrivalToastRemaining = 3f;
            }
            RefreshVisuals();
        }

        private void Update()
        {
            if (_arrivalToastRemaining > 0f)
            {
                _arrivalToastRemaining -= Time.unscaledDeltaTime;
                if (_arrivalToastRemaining <= 0f && _arrivalToastRect != null)
                    _arrivalToastRect.gameObject.SetActive(false);
            }

            if (!GuiaCiudad.GuiaActiva)
            {
                HideWorldVisuals();
                if (_pillRect != null && _pillRect.gameObject.activeSelf)
                    _pillRect.gameObject.SetActive(false);
                return;
            }

            PlayerController player = PlayerController.Instance;
            if (player == null)
                player = FindAnyObjectByType<PlayerController>();

            if (player != null)
            {
                string sceneName = SceneManager.GetActiveScene().name;
                GuiaCiudad.ActualizarProgreso(player.transform.position, sceneName);
            }

            RefreshVisuals();
        }

        private void RefreshVisuals()
        {
            if (!GuiaCiudad.GuiaActiva || GuiaCiudad.DestinoActual == null)
            {
                HideWorldVisuals();
                if (_pillRect != null) _pillRect.gameObject.SetActive(false);
                return;
            }

            bool phoneOpen = PhoneUIController.Instance != null && PhoneUIController.Instance.IsOpenForTests;
            PlayerController player = PlayerController.Instance;
            if (player == null) player = FindAnyObjectByType<PlayerController>();

            Vector2 playerPos = player != null ? (Vector2)player.transform.position : new Vector2(56f, -5.6f);
            string sceneName = SceneManager.GetActiveScene().name;

            // 1. Pastilla superior (visible cuando hay guia activa y no tapa la barra superior ni QuestHUDTrackerUI)
            if (_pillRect != null)
            {
                _pillRect.gameObject.SetActive(!phoneOpen);
                if (!phoneOpen && _pillText != null)
                {
                    float dist = GuiaCiudad.EsEscenaInterior(sceneName)
                        ? Vector2.Distance(playerPos, GuiaCiudad.ObtenerPuertaSalidaInterior(sceneName))
                        : GuiaCiudad.CalcularDistanciaRestante(playerPos);
                    int cuadras = GuiaCiudad.CalcularCuadras(dist);
                    string distStr = GuiaCiudad.EsEscenaInterior(sceneName)
                        ? "Sal a la calle"
                        : GuiaCiudad.FormatearCuadras(cuadras);
                    string shortName = GuiaCiudad.NombreCorto(GuiaCiudad.DestinoActual.Nombre);
                    if (string.IsNullOrEmpty(shortName)) shortName = GuiaCiudad.DestinoActual.Nombre;
                    _pillText.text = $"{shortName} · {distStr}";
                }
                UpdatePillTopOffset();
            }

            // 2. Flecha y huellas en el mundo (solo al cerrar el telefono)
            if (phoneOpen || player == null)
            {
                HideWorldVisuals();
                return;
            }

            if (_worldRoot != null && !_worldRoot.activeSelf)
                _worldRoot.SetActive(true);

            Vector2 nextTarget = GuiaCiudad.ObtenerProximoCruce(playerPos, sceneName);
            Vector2 dir = nextTarget - playerPos;
            if (_arrowRenderer != null)
            {
                if (dir.sqrMagnitude > 0.04f)
                {
                    Vector2 dirNorm = dir.normalized;
                    _arrowRenderer.enabled = true;
                    _arrowRenderer.transform.position = new Vector3(
                        playerPos.x + dirNorm.x * 1.15f,
                        playerPos.y - 0.15f + dirNorm.y * 0.85f,
                        0f);
                    float angle = Mathf.Atan2(dirNorm.y, dirNorm.x) * Mathf.Rad2Deg - 90f;
                    _arrowRenderer.transform.rotation = Quaternion.Euler(0f, 0f, angle);
                }
                else
                {
                    _arrowRenderer.enabled = false;
                }
            }

            List<Vector2> stepDots = GuiaCiudad.ObtenerPuntosPasos(playerPos, sceneName, MaxStepDots, 1.6f);
            for (int i = 0; i < _dotRenderers.Count; i++)
            {
                SpriteRenderer sr = _dotRenderers[i];
                if (sr == null) continue;
                if (i < stepDots.Count)
                {
                    sr.enabled = true;
                    sr.transform.position = new Vector3(stepDots[i].x, stepDots[i].y, 0f);
                    float alpha = Mathf.Lerp(0.78f, 0.28f, i / (float)Mathf.Max(1, MaxStepDots - 1));
                    sr.color = new Color(1f, 0.86f, 0.36f, alpha);
                }
                else
                {
                    sr.enabled = false;
                }
            }
        }

        private void HideWorldVisuals()
        {
            if (_arrowRenderer != null) _arrowRenderer.enabled = false;
            for (int i = 0; i < _dotRenderers.Count; i++)
            {
                if (_dotRenderers[i] != null) _dotRenderers[i].enabled = false;
            }
            if (_worldRoot != null && _worldRoot.activeSelf)
                _worldRoot.SetActive(false);
        }

        private void UpdatePillTopOffset()
        {
            if (_pillRect == null || _hudCanvas == null) return;
            float scale = Mathf.Max(0.01f, _hudCanvas.scaleFactor);
            float headerUnits = RestaurantHUDPresentation.HeaderPixels / scale;
            float topY = -(Mathf.Max(88f, headerUnits + 10f));
            _pillRect.anchoredPosition = new Vector2(16f, topY);
        }

        private void BuildSprites()
        {
            // Flecha chica nitida 16x16
            var arrowTex = new Texture2D(16, 16, TextureFormat.RGBA32, false)
            {
                name = "GuiaArrowSpriteTex",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            Color clear = new Color(0f, 0f, 0f, 0f);
            Color fill = new Color(1f, 0.86f, 0.25f, 0.94f);
            Color edge = new Color(0.28f, 0.16f, 0.05f, 0.95f);
            for (int y = 0; y < 16; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    int dx = Mathf.Abs(x - 7);
                    bool inHead = y >= 7 && dx <= (14 - y);
                    bool inShaft = y >= 2 && y < 7 && dx <= 2;
                    if (!inHead && !inShaft)
                    {
                        arrowTex.SetPixel(x, y, clear);
                        continue;
                    }
                    bool isBorder = (y == 2 && inShaft) || (y == 14) ||
                                    (inHead && dx == (14 - y)) || (inShaft && dx == 2 && y < 7);
                    arrowTex.SetPixel(x, y, isBorder ? edge : fill);
                }
            }
            arrowTex.Apply(false, true);
            _arrowSprite = Sprite.Create(arrowTex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 24f);

            // Punto suave 12x12 para vereda
            var dotTex = new Texture2D(12, 12, TextureFormat.RGBA32, false)
            {
                name = "GuiaDotSpriteTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < 12; y++)
            {
                for (int x = 0; x < 12; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(6f, 6f));
                    float a = Mathf.Clamp01(1f - (d / 5.2f));
                    dotTex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
                }
            }
            dotTex.Apply(false, true);
            _dotSprite = Sprite.Create(dotTex, new Rect(0, 0, 12, 12), new Vector2(0.5f, 0.5f), 32f);

            // Fondo 9-slice simple para la pastilla HUD
            var bgTex = new Texture2D(16, 16, TextureFormat.RGBA32, false)
            {
                name = "GuiaPillBgTex",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                    bgTex.SetPixel(x, y, Color.white);
            bgTex.Apply(false, true);
            _pillBgSprite = Sprite.Create(bgTex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
        }

        private void BuildWorldVisuals()
        {
            _worldRoot = new GameObject("GuiaWorldOverlay");
            _worldRoot.transform.SetParent(transform, false);

            var arrowGo = new GameObject("GuiaPlayerArrow");
            arrowGo.transform.SetParent(_worldRoot.transform, false);
            _arrowRenderer = arrowGo.AddComponent<SpriteRenderer>();
            _arrowRenderer.sprite = _arrowSprite;
            _arrowRenderer.sortingOrder = -2; // Debajo de jugador y muebles, sobre vereda
            _arrowRenderer.enabled = false;

            for (int i = 0; i < MaxStepDots; i++)
            {
                var dotGo = new GameObject($"GuiaStepDot_{i:00}");
                dotGo.transform.SetParent(_worldRoot.transform, false);
                var sr = dotGo.AddComponent<SpriteRenderer>();
                sr.sprite = _dotSprite;
                sr.sortingOrder = -3;
                sr.enabled = false;
                _dotRenderers.Add(sr);
            }
            _worldRoot.SetActive(false);
        }

        private void BuildHudVisuals()
        {
            var canvasGo = new GameObject("GuiaHudCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            _hudCanvas = canvasGo.GetComponent<Canvas>();
            _hudCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _hudCanvas.sortingOrder = 110;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // Tarjeta crema/madera arriba a la izquierda (bajo TopBar, lejos de QuestHUDTrackerUI en la derecha)
            var pillGo = new GameObject("GuiaTopPill", typeof(RectTransform), typeof(Image));
            pillGo.transform.SetParent(canvasGo.transform, false);
            _pillRect = pillGo.GetComponent<RectTransform>();
            _pillRect.anchorMin = new Vector2(0f, 1f);
            _pillRect.anchorMax = new Vector2(0f, 1f);
            _pillRect.pivot = new Vector2(0f, 1f);
            _pillRect.sizeDelta = new Vector2(380f, 56f);
            _pillRect.anchoredPosition = new Vector2(16f, -94f);

            Image pillImg = pillGo.GetComponent<Image>();
            Sprite cardSprite = Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice")
                ?? Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice");
            pillImg.sprite = cardSprite != null ? cardSprite : _pillBgSprite;
            pillImg.type = Image.Type.Sliced;
            pillImg.pixelsPerUnitMultiplier = 2f;
            pillImg.color = cardSprite != null
                ? new Color(0.98f, 0.95f, 0.86f, 0.97f)
                : new Color(0.96f, 0.92f, 0.82f, 0.97f);
            pillImg.raycastTarget = false;

            var textGo = new GameObject("DestinoLabel", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(_pillRect, false);
            var textRt = textGo.GetComponent<RectTransform>();
            textRt.anchorMin = Vector2.zero;
            textRt.anchorMax = Vector2.one;
            textRt.offsetMin = new Vector2(14f, 6f);
            textRt.offsetMax = new Vector2(-58f, -6f);

            _pillText = textGo.GetComponent<Text>();
            _pillText.font = UIFontHelper.GetCozyFont();
            _pillText.fontSize = 16;
            _pillText.fontStyle = FontStyle.Bold;
            _pillText.color = new Color(0.18f, 0.12f, 0.08f, 1f);
            _pillText.alignment = TextAnchor.MiddleLeft;
            _pillText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _pillText.verticalOverflow = VerticalWrapMode.Truncate;
            _pillText.resizeTextForBestFit = true;
            _pillText.resizeTextMinSize = 16;
            _pillText.resizeTextMaxSize = 18;
            _pillText.raycastTarget = false;

            var cancelGo = new GameObject("CancelarGuiaBtn", typeof(RectTransform), typeof(Image), typeof(Button));
            cancelGo.transform.SetParent(_pillRect, false);
            var cancelRt = cancelGo.GetComponent<RectTransform>();
            cancelRt.anchorMin = new Vector2(1f, 0.5f);
            cancelRt.anchorMax = new Vector2(1f, 0.5f);
            cancelRt.pivot = new Vector2(1f, 0.5f);
            cancelRt.anchoredPosition = new Vector2(-6f, 0f);
            float btnSize = MobileTouchControlsUI.IsMobilePlatform() ? 48f : 44f;
            cancelRt.sizeDelta = new Vector2(btnSize, btnSize);

            Image cancelImg = cancelGo.GetComponent<Image>();
            Sprite dangerSp = Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice")
                ?? Resources.Load<Sprite>("UI/Buttons/ui_btn_kitchen_danger");
            cancelImg.sprite = dangerSp != null ? dangerSp : _pillBgSprite;
            cancelImg.type = Image.Type.Sliced;
            cancelImg.color = new Color(0.84f, 0.24f, 0.18f, 0.96f);
            cancelImg.raycastTarget = true;

            _cancelBtn = cancelGo.GetComponent<Button>();
            _cancelBtn.targetGraphic = cancelImg;
            _cancelBtn.onClick.AddListener(GuiaCiudad.CancelarGuia);

            var xTextGo = new GameObject("X", typeof(RectTransform), typeof(Text));
            xTextGo.transform.SetParent(cancelRt, false);
            var xRt = xTextGo.GetComponent<RectTransform>();
            xRt.anchorMin = Vector2.zero;
            xRt.anchorMax = Vector2.one;
            xRt.offsetMin = Vector2.zero;
            xRt.offsetMax = Vector2.zero;
            Text xTxt = xTextGo.GetComponent<Text>();
            xTxt.font = UIFontHelper.GetCozyFont();
            xTxt.text = "X";
            xTxt.fontSize = 16;
            xTxt.fontStyle = FontStyle.Bold;
            xTxt.color = Color.white;
            xTxt.alignment = TextAnchor.MiddleCenter;
            xTxt.raycastTarget = false;

            pillGo.SetActive(false);

            // Toast de respaldo para aviso de llegada si no hay HUDController en escena
            var toastGo = new GameObject("GuiaArrivalToast", typeof(RectTransform), typeof(Image));
            toastGo.transform.SetParent(canvasGo.transform, false);
            _arrivalToastRect = toastGo.GetComponent<RectTransform>();
            _arrivalToastRect.anchorMin = new Vector2(0.5f, 1f);
            _arrivalToastRect.anchorMax = new Vector2(0.5f, 1f);
            _arrivalToastRect.pivot = new Vector2(0.5f, 1f);
            _arrivalToastRect.anchoredPosition = new Vector2(0f, -96f);
            _arrivalToastRect.sizeDelta = new Vector2(360f, 48f);

            Image tImg = toastGo.GetComponent<Image>();
            tImg.sprite = _pillBgSprite;
            tImg.color = new Color(0.10f, 0.44f, 0.24f, 0.96f);
            tImg.raycastTarget = false;

            var ttGo = new GameObject("ToastLabel", typeof(RectTransform), typeof(Text));
            ttGo.transform.SetParent(_arrivalToastRect, false);
            var ttRt = ttGo.GetComponent<RectTransform>();
            ttRt.anchorMin = Vector2.zero;
            ttRt.anchorMax = Vector2.one;
            ttRt.offsetMin = new Vector2(12f, 4f);
            ttRt.offsetMax = new Vector2(-12f, -4f);
            _arrivalToastText = ttGo.GetComponent<Text>();
            _arrivalToastText.font = UIFontHelper.GetCozyFont();
            _arrivalToastText.fontSize = 16;
            _arrivalToastText.fontStyle = FontStyle.Bold;
            _arrivalToastText.color = Color.white;
            _arrivalToastText.alignment = TextAnchor.MiddleCenter;
            _arrivalToastText.raycastTarget = false;
            toastGo.SetActive(false);
        }
    }
}
