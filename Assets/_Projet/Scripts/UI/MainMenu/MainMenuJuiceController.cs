using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.UI.MainMenu
{
    /// <summary>
    /// Controlador maestro de ambientación, dinamismo y estilo visual "Cozy & Juicy" para el Menú Principal.
    /// Elimina la apariencia cuadrada y básica mediante:
    /// 1. Paneles de madera rústica 9-slice con esquinas redondeadas, biseles tallados y remaches dorados.
    /// 2. Pergamino interior 9-slice cálido con bordes envejecidos y suaves curvas.
    /// 3. Botones táctiles tipo "Pill" redondeados con gradiente artesanal, bisel 3D superior e inferior, y microiconos.
    /// 4. Eslabones de cadena de hierro forjado que suspenden el cartel de botones bajo la placa de título.
    /// 5. Placa de título rústica "VILLA DEL CHEF" con destello dorado suave periódico.
    /// 6. Física pendular (idle sway) que balancea el letrero de madera como en una taberna campestre.
    /// 7. Partículas atmosféricas de hojas otoñales con balanceo senoidal y chispas doradas junto a la fuente.
    /// 8. Respiración orgánica de la ilustración de fondo y profundidad de paralaje según cursor/toque.
    /// 9. Estilo coherente y no cuadrado aplicado también a Opciones, Créditos y Confirmación.
    /// </summary>
    public class MainMenuJuiceController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private RectTransform menuPanel;
        [SerializeField] private RectTransform backgroundTransform;
        [SerializeField] private Canvas targetCanvas;

        [Header("Atmospheric Particles (Leaves & Sunbeams)")]
        [SerializeField] private bool enableAtmosphericParticles = true;
        [SerializeField] private int leafParticleCount = 12;
        [SerializeField] private int sparkleParticleCount = 8;

        [Header("Wooden Sign Physics (Sway)")]
        [SerializeField] private bool enableSignSway = true;
        [SerializeField] private float swayAngleMax = 1.15f;
        [SerializeField] private float swayFrequency = 1.4f;

        [Header("Background Living Breathing & Parallax")]
        [SerializeField] private bool enableBackgroundBreathing = true;
        [SerializeField] private float breathingScaleMax = 1.018f;
        [SerializeField] private float breathingFrequency = 0.25f; // Ciclo lento de 4s
        [SerializeField] private float parallaxStrength = 8.0f;

        // Sprites 9-slice redondeados
        private Sprite woodPanelSprite;
        private Sprite parchmentSprite;
        private Sprite btnPrimarySprite;
        private Sprite btnSecondarySprite;
        private Sprite btnDangerSprite;
        private Sprite btnSuccessSprite;

        private RectTransform particleContainer;
        private List<LeafParticle> activeLeaves = new List<LeafParticle>();
        private List<SparkleParticle> activeSparkles = new List<SparkleParticle>();
        private GameObject titleBannerObj;
        private Vector3 initialBackgroundScale = Vector3.one;
        private Vector2 initialBackgroundPos = Vector2.zero;

        private void Start()
        {
            FindReferencesIfMissing();
            EnsureBackgroundMusic();

            // 1. Cargar o generar texturas pixel art redondeadas para eliminar lo cuadrado
            LoadCozySprites();

            // 2. Estilizar paneles, pergaminos y botones
            ApplyCozyStyling();

            // 3. Crear cabecera rústica y cadenas de suspensión
            SetupTitleHeader();
            SetupIronChains();

            // 4. Configurar microinteracciones elásticas y brillo de botones
            SetupButtonJuice();

            // 5. Configurar partículas atmosféricas
            SetupAtmosphericParticles();

            // 6. Configurar aviso inicial "Toca para comenzar"
            SetupStartPromptVisuals();

            if (backgroundTransform != null)
            {
                initialBackgroundScale = backgroundTransform.localScale;
                initialBackgroundPos = backgroundTransform.anchoredPosition;
            }

            // Configurar pivot superior en el cartel para balanceo pendular natural sin alterar la posición visual
            if (menuPanel != null)
            {
                Vector2 size = menuPanel.rect.size;
                Vector2 oldPivot = menuPanel.pivot;
                Vector2 newPivot = new Vector2(0.5f, 1.0f);
                Vector2 deltaPivot = newPivot - oldPivot;
                menuPanel.pivot = newPivot;
                menuPanel.anchoredPosition += new Vector2(deltaPivot.x * size.x, deltaPivot.y * size.y);
            }
        }

        private void FindReferencesIfMissing()
        {
            if (targetCanvas == null)
            {
                targetCanvas = GetComponentInParent<Canvas>();
                if (targetCanvas == null)
                {
#if UNITY_2023_1_OR_NEWER
                    targetCanvas = FindAnyObjectByType<Canvas>();
#else
                    targetCanvas = FindObjectOfType<Canvas>();
#endif
                }
            }

            if (menuPanel == null)
            {
                var panelGO = GameObject.Find("MainMenuPanel");
                if (panelGO != null) menuPanel = panelGO.GetComponent<RectTransform>();
            }

            if (backgroundTransform == null)
            {
                var bgGO = GameObject.Find("VillaBackground");
                if (bgGO != null) backgroundTransform = bgGO.GetComponent<RectTransform>();
            }
        }

        private void EnsureBackgroundMusic()
        {
            if (AudioManager.Instance != null)
            {
                AudioManager.Instance.EnsureMusicPlaying();
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;

            // 1. Balanceo pendular rústico del cartel de madera
            if (enableSignSway && menuPanel != null && menuPanel.gameObject.activeInHierarchy)
            {
                float angle = Mathf.Sin(Time.unscaledTime * swayFrequency) * swayAngleMax;
                menuPanel.localRotation = Quaternion.Euler(0f, 0f, angle);
            }

            // 2. Respiración suave y paralaje de cámara en la ilustración
            if (enableBackgroundBreathing && backgroundTransform != null)
            {
                float tBreath = (Mathf.Sin(Time.unscaledTime * (breathingFrequency * Mathf.PI * 2f)) + 1f) * 0.5f;
                float s = Mathf.Lerp(1.0f, breathingScaleMax, tBreath);
                backgroundTransform.localScale = initialBackgroundScale * s;

                // Paralaje suave siguiendo la posición del cursor/touch
                Vector2 normMouse = new Vector2(
                    (Input.mousePosition.x / Mathf.Max(Screen.width, 1f)) - 0.5f,
                    (Input.mousePosition.y / Mathf.Max(Screen.height, 1f)) - 0.5f
                );
                Vector2 targetPos = initialBackgroundPos + normMouse * parallaxStrength;
                targetPos.y = initialBackgroundPos.y; // el fondo va pegado arriba: sin paralaje vertical
                backgroundTransform.anchoredPosition = Vector2.Lerp(backgroundTransform.anchoredPosition, targetPos, dt * 2.5f);
            }

            // 3. Actualizar partículas de hojas y chispas
            if (enableAtmosphericParticles)
            {
                UpdateParticles(dt);
            }
        }

        #region Cozy 9-Sliced Sprites Loading & Fallbacks

        private readonly List<Sprite> generatedSprites = new List<Sprite>();

        private Sprite RememberGenerated(Sprite sprite)
        {
            generatedSprites.Add(sprite);
            return sprite;
        }

        private void OnDestroy()
        {
            foreach (var sprite in generatedSprites)
            {
                if (sprite == null) continue;
                var texture = sprite.texture;
                if (Application.isPlaying) { Destroy(sprite); Destroy(texture); }
                else { DestroyImmediate(sprite); DestroyImmediate(texture); }
            }
            generatedSprites.Clear();
        }

        private void LoadCozySprites()
        {
            // Intentar cargar desde Resources (generados en Assets/_Projet/Resources/UI/)
            woodPanelSprite = (Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice") is var spriteRef && spriteRef != null ? spriteRef : CreateWoodPanelSprite());
            parchmentSprite = (Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice") is var spriteRef2 && spriteRef2 != null ? spriteRef2 : CreateParchmentSprite());

            // Botón primario: Miel caramelo dorado (Play/Continue)
            btnPrimarySprite = (Resources.Load<Sprite>("UI/Buttons/ui_button_primary_9slice") is var spriteRef3 && spriteRef3 != null ? spriteRef3 : CreateButtonSprite(
                new Color(0.92f, 0.57f, 0.18f),
                new Color(0.74f, 0.37f, 0.08f),
                new Color(1.00f, 0.84f, 0.51f),
                new Color(0.43f, 0.16f, 0.02f),
                new Color(0.19f, 0.08f, 0.02f)));

            // Botón secundario: Madera de nogal cálida (Opciones/Créditos)
            btnSecondarySprite = (Resources.Load<Sprite>("UI/Buttons/ui_button_secondary_9slice") is var spriteRef4 && spriteRef4 != null ? spriteRef4 : CreateButtonSprite(
                new Color(0.41f, 0.27f, 0.16f),
                new Color(0.31f, 0.19f, 0.10f),
                new Color(0.59f, 0.41f, 0.27f),
                new Color(0.16f, 0.09f, 0.04f),
                new Color(0.14f, 0.07f, 0.03f)));

            // Botón peligro: Terracota tostado (Salir/Cancelar)
            btnDangerSprite = (Resources.Load<Sprite>("UI/Buttons/ui_button_danger_9slice") is var spriteRef5 && spriteRef5 != null ? spriteRef5 : CreateButtonSprite(
                new Color(0.70f, 0.24f, 0.20f),
                new Color(0.53f, 0.15f, 0.11f),
                new Color(0.88f, 0.45f, 0.39f),
                new Color(0.29f, 0.07f, 0.05f),
                new Color(0.18f, 0.05f, 0.04f)));

            // Botón éxito: Verde hierba de campo (Confirmar/Guardar)
            btnSuccessSprite = (Resources.Load<Sprite>("UI/Buttons/ui_button_success_9slice") is var spriteRef6 && spriteRef6 != null ? spriteRef6 : CreateButtonSprite(
                new Color(0.33f, 0.58f, 0.24f),
                new Color(0.23f, 0.44f, 0.15f),
                new Color(0.54f, 0.78f, 0.41f),
                new Color(0.12f, 0.25f, 0.07f),
                new Color(0.09f, 0.18f, 0.05f)));
        }

        private Sprite CreateWoodPanelSprite()
        {
            int w = 48, h = 48, r = 7;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color cBorder = new Color(0.17f, 0.09f, 0.04f, 1f);     // #2B160A Dark carved border
            Color cWoodLight = new Color(0.44f, 0.28f, 0.15f, 1f);  // #704826 Bevel top
            Color cWoodFace = new Color(0.33f, 0.20f, 0.10f, 1f);   // #54321A Wood face
            Color cWoodDark = new Color(0.19f, 0.11f, 0.05f, 1f);   // #301C0E Wood shadow
            Color cRivet = new Color(0.83f, 0.63f, 0.09f, 1f);     // #D4A017 Golden rivet
            Color cRivetHi = new Color(1.00f, 0.90f, 0.55f, 1f);
            Color cRivetSh = new Color(0.27f, 0.16f, 0.04f, 1f);

            Color[] pixels = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    // Esquinas redondeadas
                    if ((x < r && y < r && (r - x) * (r - x) + (r - y) * (r - y) > r * r) ||
                        (x >= w - r && y < r && (x - (w - 1 - r)) * (x - (w - 1 - r)) + (r - y) * (r - y) > r * r) ||
                        (x < r && y >= h - r && (r - x) * (r - x) + (y - (h - 1 - r)) * (y - (h - 1 - r)) > r * r) ||
                        (x >= w - r && y >= h - r && (x - (w - 1 - r)) * (x - (w - 1 - r)) + (y - (h - 1 - r)) * (y - (h - 1 - r)) > r * r))
                    {
                        pixels[y * w + x] = Color.clear;
                        continue;
                    }

                    if (x <= 1 || x >= w - 2 || y <= 1 || y >= h - 2)
                    {
                        pixels[y * w + x] = cBorder;
                        continue;
                    }

                    if (y >= h - 3 || x <= 2)
                    {
                        pixels[y * w + x] = cWoodLight;
                        continue;
                    }

                    if (y <= 2 || x >= w - 3)
                    {
                        pixels[y * w + x] = cWoodDark;
                        continue;
                    }

                    Color c = cWoodFace;
                    if (y == 14 || y == 24 || y == 34) c = Color.Lerp(cWoodFace, cWoodDark, 0.35f);
                    else if (y == 15 || y == 25 || y == 35) c = Color.Lerp(cWoodFace, cWoodLight, 0.30f);

                    pixels[y * w + x] = c;
                }
            }

            // Remaches dorados en las 4 esquinas
            int[][] rivets = new int[][] {
                new int[] { 7, 7 },
                new int[] { w - 8, 7 },
                new int[] { 7, h - 8 },
                new int[] { w - 8, h - 8 }
            };
            foreach (var rPos in rivets)
            {
                int rx = rPos[0];
                int ry = rPos[1];
                for (int dy = -2; dy <= 2; dy++)
                {
                    for (int dx = -2; dx <= 2; dx++)
                    {
                        int distSq = dx * dx + dy * dy;
                        if (distSq <= 4)
                        {
                            int px = rx + dx;
                            int py = ry + dy;
                            if (distSq == 4) pixels[py * w + px] = cRivetSh;
                            else if (dx == -1 && dy == 1) pixels[py * w + px] = cRivetHi;
                            else pixels[py * w + px] = cRivet;
                        }
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RememberGenerated(Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect, new Vector4(14, 14, 14, 14)));
        }

        private Sprite CreateParchmentSprite()
        {
            int w = 48, h = 48, r = 6;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color cBorder = new Color(0.71f, 0.59f, 0.41f, 1f);     // #B49669 Bordes envejecidos
            Color cParchLight = new Color(1.00f, 0.98f, 0.93f, 1f); // #FFFAEC Luz pergamino
            Color cParchFace = new Color(0.97f, 0.93f, 0.82f, 1f);  // #F8EED2 Base pergamino
            Color cParchDark = new Color(0.89f, 0.82f, 0.67f, 1f);  // #E2D2AC Sombra interior

            Color[] pixels = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if ((x < r && y < r && (r - x) * (r - x) + (r - y) * (r - y) > r * r) ||
                        (x >= w - r && y < r && (x - (w - 1 - r)) * (x - (w - 1 - r)) + (r - y) * (r - y) > r * r) ||
                        (x < r && y >= h - r && (r - x) * (r - x) + (y - (h - 1 - r)) * (y - (h - 1 - r)) > r * r) ||
                        (x >= w - r && y >= h - r && (x - (w - 1 - r)) * (x - (w - 1 - r)) + (y - (h - 1 - r)) * (y - (h - 1 - r)) > r * r))
                    {
                        pixels[y * w + x] = Color.clear;
                        continue;
                    }

                    if (x <= 1 || x >= w - 2 || y <= 1 || y >= h - 2)
                    {
                        pixels[y * w + x] = cBorder;
                        continue;
                    }

                    if (y >= h - 3 || x <= 2)
                    {
                        pixels[y * w + x] = cParchLight;
                        continue;
                    }

                    if (y <= 2 || x >= w - 3)
                    {
                        pixels[y * w + x] = cParchDark;
                        continue;
                    }

                    pixels[y * w + x] = cParchFace;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RememberGenerated(Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12)));
        }

        private Sprite CreateButtonSprite(Color colTop, Color colBot, Color colHi, Color colSh, Color colBorder)
        {
            int w = 40, h = 40, r = 8;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;

            Color[] pixels = new Color[w * h];

            for (int y = 0; y < h; y++)
            {
                float t = Mathf.Clamp01((float)(y - 2) / Mathf.Max(1, h - 4));
                Color gradColor = Color.Lerp(colBot, colTop, t); // y=0 es el fondo inferior en Unity

                for (int x = 0; x < w; x++)
                {
                    // Curvas de botón píldora
                    if ((x < r && y < r && (r - x) * (r - x) + (r - y) * (r - y) > r * r) ||
                        (x >= w - r && y < r && (x - (w - 1 - r)) * (x - (w - 1 - r)) + (r - y) * (r - y) > r * r) ||
                        (x < r && y >= h - r && (r - x) * (r - x) + (y - (h - 1 - r)) * (y - (h - 1 - r)) > r * r) ||
                        (x >= w - r && y >= h - r && (x - (w - 1 - r)) * (x - (w - 1 - r)) + (y - (h - 1 - r)) * (y - (h - 1 - r)) > r * r))
                    {
                        pixels[y * w + x] = Color.clear;
                        continue;
                    }

                    if (x <= 1 || x >= w - 2 || y <= 1 || y >= h - 2)
                    {
                        pixels[y * w + x] = colBorder;
                        continue;
                    }

                    // Bisel superior iluminado
                    if (y >= h - 3)
                    {
                        pixels[y * w + x] = colHi;
                        continue;
                    }

                    // Bisel inferior sombreado para efecto relieve 3D
                    if (y <= 2)
                    {
                        pixels[y * w + x] = colSh;
                        continue;
                    }

                    pixels[y * w + x] = gradColor;
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            return RememberGenerated(Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f, 0, SpriteMeshType.FullRect, new Vector4(12, 12, 12, 12)));
        }

        #endregion

        #region Cozy Visual Styling (Anti-Cuadrado)

        private void ApplyCozyStyling()
        {
            if (menuPanel != null)
            {
                // 1. Panel de madera exterior
                var panelImg = menuPanel.GetComponent<Image>();
                if (panelImg != null && woodPanelSprite != null)
                {
                    panelImg.sprite = woodPanelSprite;
                    panelImg.type = Image.Type.Sliced;
                    panelImg.color = Color.white;
                }

                // 2. Pergamino interior
                Transform innerTrans = menuPanel.Find("InnerParchment");
                if (innerTrans != null)
                {
                    var innerRt = innerTrans.GetComponent<RectTransform>();
                    if (innerRt != null)
                    {
                        innerRt.offsetMin = new Vector2(16f, 16f);
                        innerRt.offsetMax = new Vector2(-16f, -16f);
                    }
                    var innerImg = innerTrans.GetComponent<Image>();
                    if (innerImg != null && parchmentSprite != null)
                    {
                        innerImg.sprite = parchmentSprite;
                        innerImg.type = Image.Type.Sliced;
                        innerImg.color = Color.white;
                    }
                }

                // 3. Botones individuales con bordes redondeados y microiconos
                var buttons = menuPanel.GetComponentsInChildren<Button>(true);
                foreach (var btn in buttons)
                {
                    if (btn == null) continue;
                    string bName = btn.name;

                    if (bName.Contains("Continue"))
                    {
                        StyleButton(btn, btnPrimarySprite, "▶  CONTINUAR", 21);
                    }
                    else if (bName.Contains("Play"))
                    {
                        StyleButton(btn, btnPrimarySprite, "★  NUEVA PARTIDA", 20);
                    }
                    else if (bName.Contains("Options"))
                    {
                        StyleButton(btn, btnSecondarySprite, "⚙  OPCIONES", 19);
                    }
                    else if (bName.Contains("Credits"))
                    {
                        StyleButton(btn, btnSecondarySprite, "📜  CRÉDITOS", 19);
                    }
                    else if (bName.Contains("Quit"))
                    {
                        StyleButton(btn, btnDangerSprite, "🚪  SALIR", 18);
                    }
                }
            }

            // 4. Estilizar subpaneles (Opciones, Créditos, Confirmación)
            StyleSubpanels();
        }

        private void StyleButton(Button btn, Sprite sprite, string newLabel, int fontSize)
        {
            var img = btn.GetComponent<Image>();
            if (img != null && sprite != null)
            {
                img.sprite = sprite;
                img.type = Image.Type.Sliced;
                img.color = Color.white;
            }

            var txt = btn.GetComponentInChildren<Text>();
            if (txt != null)
            {
                if (!string.IsNullOrEmpty(newLabel))
                {
                    txt.text = newLabel;
                }
                txt.fontSize = fontSize;
                txt.fontStyle = FontStyle.Bold;
                txt.alignment = TextAnchor.MiddleCenter;
                var rt = txt.rectTransform;
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(8f, 2f);
                rt.offsetMax = new Vector2(-8f, -2f);

                if (sprite == btnPrimarySprite)
                {
                    txt.color = new Color(0.18f, 0.09f, 0.03f); // #2E1708 Marrón oscuro sobre dorado
                    var shadow = txt.GetComponent<Shadow>();
                    if (shadow == null) shadow = txt.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = new Color(1.0f, 0.90f, 0.70f, 0.85f); // Resplandor dorado claro
                    shadow.effectDistance = new Vector2(1f, -1f);
                }
                else
                {
                    txt.color = new Color(1.0f, 0.97f, 0.92f); // Crema suave para botones oscuros (nogal/peligro)
                    var shadow = txt.GetComponent<Shadow>();
                    if (shadow == null) shadow = txt.gameObject.AddComponent<Shadow>();
                    shadow.effectColor = new Color(0.14f, 0.07f, 0.03f, 0.90f); // Sombra profunda tallada
                    shadow.effectDistance = new Vector2(1.5f, -1.5f);
                }
            }
        }

        private void StyleSubpanels()
        {
            string[] subpanelNames = new string[] { "OptionsPanel", "CreditsPanel", "ConfirmNewGamePanel" };
            foreach (var name in subpanelNames)
            {
                var panelGO = GameObject.Find(name);
                if (panelGO == null && targetCanvas != null)
                {
                    var tr = targetCanvas.transform.Find(name);
                    if (tr != null) panelGO = tr.gameObject;
                }

                if (panelGO != null)
                {
                    var panelImg = panelGO.GetComponent<Image>();
                    if (panelImg != null && woodPanelSprite != null)
                    {
                        panelImg.sprite = woodPanelSprite;
                        panelImg.type = Image.Type.Sliced;
                        panelImg.color = Color.white;
                    }

                    var innerTr = panelGO.transform.Find("InnerParchment");
                    if (innerTr != null)
                    {
                        var inRt = innerTr.GetComponent<RectTransform>();
                        if (inRt != null)
                        {
                            inRt.offsetMin = new Vector2(16f, 16f);
                            inRt.offsetMax = new Vector2(-16f, -16f);
                        }
                        var inImg = innerTr.GetComponent<Image>();
                        if (inImg != null && parchmentSprite != null)
                        {
                            inImg.sprite = parchmentSprite;
                            inImg.type = Image.Type.Sliced;
                            inImg.color = Color.white;
                        }
                    }

                    var subButtons = panelGO.GetComponentsInChildren<Button>(true);
                    foreach (var b in subButtons)
                    {
                        if (b == null) continue;
                        if (b.name.Contains("Close") || b.name.Contains("Cancel"))
                        {
                            StyleButton(b, btnSecondarySprite, null, 17);
                        }
                        else if (b.name.Contains("Confirm"))
                        {
                            StyleButton(b, btnDangerSprite, null, 17);
                        }
                    }
                }
            }
        }

        private void SetupIronChains()
        {
            if (menuPanel == null) return;

            CreateSingleIronChain(menuPanel, -140f);
            CreateSingleIronChain(menuPanel, 140f);
        }

        private void CreateSingleIronChain(RectTransform parent, float posX)
        {
            var chainObj = new GameObject("IronChain_" + (posX < 0 ? "Left" : "Right"), typeof(RectTransform), typeof(Image));
            chainObj.transform.SetParent(parent, false);
            var rt = chainObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(posX, 12f);
            rt.sizeDelta = new Vector2(12f, 26f);

            var img = chainObj.GetComponent<Image>();
            img.color = new Color(0.24f, 0.24f, 0.26f, 0.95f);

            var innerLink = new GameObject("InnerHole", typeof(RectTransform), typeof(Image));
            innerLink.transform.SetParent(chainObj.transform, false);
            var inRt = innerLink.GetComponent<RectTransform>();
            inRt.anchorMin = new Vector2(0.5f, 0.5f);
            inRt.anchorMax = new Vector2(0.5f, 0.5f);
            inRt.sizeDelta = new Vector2(4f, 16f);
            var inImg = innerLink.GetComponent<Image>();
            inImg.color = new Color(0.10f, 0.10f, 0.12f, 0.95f);
        }

        private void SetupStartPromptVisuals()
        {
            var promptGO = GameObject.Find("StartPrompt");
            if (promptGO == null && targetCanvas != null)
            {
                var tr = targetCanvas.transform.Find("StartPrompt");
                if (tr != null) promptGO = tr.gameObject;
            }

            if (promptGO == null && targetCanvas != null)
            {
                // Create the StartPrompt GameObject if it doesn't exist
                promptGO = new GameObject("StartPrompt", typeof(RectTransform));
                promptGO.transform.SetParent(targetCanvas.transform, false);
                var rt = promptGO.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0.5f, 0f);
                rt.anchorMax = new Vector2(0.5f, 0f);
                rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0f, 85f); // Proper position, not -380
                rt.sizeDelta = new Vector2(500f, 80f);
            }

            if (promptGO != null)
            {
                // Ensure the promptGO has a Button component with Image for raycasting
                var button = promptGO.GetComponent<Button>();
                if (button == null)
                {
                    button = promptGO.AddComponent<Button>();
                }
                // Ensure there's an Image component for raycasting
                var img = promptGO.GetComponent<Image>();
                if (img == null)
                {
                    img = promptGO.AddComponent<Image>();
                }
                img.color = new Color(1f, 1f, 1f, 0.001f); // Nearly transparent but still catches rays
                img.raycastTarget = true;
                button.targetGraphic = img;

                // Desactivar cualquier texto flotante huérfano para evitar letras duplicadas encima del cartel
                var oldContainer = promptGO.transform.Find("PromptTextContainer");
                if (oldContainer != null) oldContainer.gameObject.SetActive(false);

                var directPrompt = promptGO.transform.Find("PromptText");
                if (directPrompt != null && directPrompt.parent == promptGO.transform) directPrompt.gameObject.SetActive(false);

                if (promptGO.transform.Find("CozyPromptBanner") == null)
                {
                    var bannerObj = new GameObject("CozyPromptBanner", typeof(RectTransform), typeof(Image));
                    bannerObj.transform.SetParent(promptGO.transform, false);
                    var rt = bannerObj.GetComponent<RectTransform>();
                    rt.anchorMin = new Vector2(0.5f, 0f);
                    rt.anchorMax = new Vector2(0.5f, 0f);
                    rt.pivot = new Vector2(0.5f, 0.5f);
                    // Entero sobre el borde y encima del aviso pintado en el fondo.
                    rt.anchoredPosition = new Vector2(0f, 82f);
                    rt.sizeDelta = new Vector2(500f, 72f);

                    var bannerImg = bannerObj.GetComponent<Image>();
                    bannerImg.sprite = woodPanelSprite;
                    bannerImg.type = Image.Type.Sliced;
                    bannerImg.color = Color.white;
                    bannerImg.raycastTarget = false;

                    var txtObj = new GameObject("PromptText", typeof(RectTransform), typeof(Text), typeof(Outline), typeof(Shadow));
                    txtObj.transform.SetParent(bannerObj.transform, false);
                    var txtRt = txtObj.GetComponent<RectTransform>();
                    txtRt.anchorMin = Vector2.zero;
                    txtRt.anchorMax = Vector2.one;
                    txtRt.offsetMin = Vector2.zero;
                    txtRt.offsetMax = Vector2.zero;

                    var txt = txtObj.GetComponent<Text>();
                    txt.font = UIFontHelper.GetCozyFont();
                    txt.fontSize = 28;
                    txt.fontStyle = FontStyle.Bold;
                    txt.alignment = TextAnchor.MiddleCenter;
                    txt.text = "✦  TOCA PARA COMENZAR  ✦";
                    txt.color = new Color(1.0f, 0.94f, 0.78f);
                    txt.raycastTarget = false;

                    var outline = txtObj.GetComponent<Outline>();
                    outline.effectColor = new Color(0.18f, 0.08f, 0.03f, 0.95f);
                    outline.effectDistance = new Vector2(1.5f, -1.5f);

                    var shadow = txtObj.GetComponent<Shadow>();
                    shadow.effectColor = new Color(0.08f, 0.04f, 0.01f, 0.85f);
                    shadow.effectDistance = new Vector2(2f, -2f);
                }

                // Sync with MainMenuVisualController if present
#if UNITY_2023_1_OR_NEWER
                var visualController = UnityEngine.Object.FindAnyObjectByType<MainMenuVisualController>();
#else
                var visualController = UnityEngine.Object.FindObjectOfType<MainMenuVisualController>();
#endif
                if (visualController != null)
                {
                    var fieldRoot = typeof(MainMenuVisualController).GetField("startPromptRoot", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                    var fieldButton = typeof(MainMenuVisualController).GetField("startPromptButton", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                    var fieldCanvasGroup = typeof(MainMenuVisualController).GetField("startPromptCanvasGroup", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
                    
                    if (fieldRoot != null) fieldRoot.SetValue(visualController, promptGO);
                    if (fieldButton != null) fieldButton.SetValue(visualController, promptGO.GetComponent<Button>());
                    if (fieldCanvasGroup != null) 
                    {
                        var cg = promptGO.GetComponent<CanvasGroup>();
                        if (cg == null) cg = promptGO.AddComponent<CanvasGroup>();
                        fieldCanvasGroup.SetValue(visualController, cg);
                    }
                }
            }
        }

        #endregion

        #region Title Header & Golden Shimmer

        private void SetupTitleHeader()
        {
            if (menuPanel == null) return;

            titleBannerObj = new GameObject("TitleHeader_CozySign", typeof(RectTransform));
            titleBannerObj.transform.SetParent(menuPanel, false);
            var rt = titleBannerObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(0f, 65f); // Colgado justo encima del panel de botones
            rt.sizeDelta = new Vector2(460f, 96f);

            // Fondo del cartel de madera del título con remaches y bordes redondeados
            var bgImg = titleBannerObj.AddComponent<Image>();
            if (woodPanelSprite != null)
            {
                bgImg.sprite = woodPanelSprite;
                bgImg.type = Image.Type.Sliced;
                bgImg.color = Color.white;
            }
            else
            {
                bgImg.color = UIDesignTheme.ColorWoodDark;
            }

            // Marco interior pergamino con bordes redondeados
            var innerObj = new GameObject("InnerFrame", typeof(RectTransform), typeof(Image));
            innerObj.transform.SetParent(titleBannerObj.transform, false);
            var innerRt = innerObj.GetComponent<RectTransform>();
            innerRt.anchorMin = Vector2.zero;
            innerRt.anchorMax = Vector2.one;
            innerRt.offsetMin = new Vector2(6f, 6f);
            innerRt.offsetMax = new Vector2(-6f, -6f);
            var innerImg = innerObj.GetComponent<Image>();
            if (parchmentSprite != null)
            {
                innerImg.sprite = parchmentSprite;
                innerImg.type = Image.Type.Sliced;
                innerImg.color = Color.white;
            }
            else
            {
                innerImg.color = UIDesignTheme.ColorWoodBase;
            }

            Font cozyFont = UIFontHelper.GetCozyFont();

            // Texto: VILLA DEL CHEF
            var titleTxtObj = new GameObject("TitleText", typeof(RectTransform), typeof(Text));
            titleTxtObj.transform.SetParent(innerObj.transform, false);
            var titleTxtRt = titleTxtObj.GetComponent<RectTransform>();
            titleTxtRt.anchorMin = new Vector2(0f, 0.35f);
            titleTxtRt.anchorMax = new Vector2(1f, 1f);
            titleTxtRt.offsetMin = Vector2.zero;
            titleTxtRt.offsetMax = Vector2.zero;

            var titleTxt = titleTxtObj.GetComponent<Text>();
            titleTxt.font = cozyFont;
            titleTxt.fontSize = 32;
            titleTxt.fontStyle = FontStyle.Bold;
            titleTxt.alignment = TextAnchor.MiddleCenter;
            titleTxt.text = "VILLA DEL CHEF";
            titleTxt.color = new Color(0.24f, 0.12f, 0.05f); // Tono caoba oscuro tallado sobre pergamino

            var shadow = titleTxtObj.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.95f, 0.90f, 0.78f, 0.85f);
            shadow.effectDistance = new Vector2(1f, -1f);

            // Subtítulo: ~ Sabor, Campo & Tradición ~
            var subTxtObj = new GameObject("SubtitleText", typeof(RectTransform), typeof(Text));
            subTxtObj.transform.SetParent(innerObj.transform, false);
            var subTxtRt = subTxtObj.GetComponent<RectTransform>();
            subTxtRt.anchorMin = new Vector2(0f, 0f);
            subTxtRt.anchorMax = new Vector2(1f, 0.38f);
            subTxtRt.offsetMin = Vector2.zero;
            subTxtRt.offsetMax = Vector2.zero;

            var subTxt = subTxtObj.GetComponent<Text>();
            subTxt.font = cozyFont;
            subTxt.fontSize = 15;
            subTxt.fontStyle = FontStyle.Italic;
            subTxt.alignment = TextAnchor.MiddleCenter;
            subTxt.text = "★ Sabor, Campo & Tradición ★";
            subTxt.color = new Color(0.65f, 0.38f, 0.12f); // Acento avellana cálido

            StartCoroutine(TitleGleamRoutine(titleTxt));
        }

        private IEnumerator TitleGleamRoutine(Text titleText)
        {
            if (titleText == null) yield break;

            Color baseColor = new Color(0.24f, 0.12f, 0.05f);
            Color gleamColor = new Color(0.85f, 0.45f, 0.10f); // Destello caramelo dorado

            while (true)
            {
                yield return new WaitForSecondsRealtime(4.5f);

                float duration = 0.8f;
                float elapsed = 0f;

                while (elapsed < duration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float t = Mathf.Sin(Mathf.Clamp01(elapsed / duration) * Mathf.PI);
                    titleText.color = Color.Lerp(baseColor, gleamColor, t);
                    yield return null;
                }

                titleText.color = baseColor;
            }
        }

        #endregion

        #region Button Juice & Micro-Interactions

        private void SetupButtonJuice()
        {
            if (menuPanel == null) return;

            var buttons = menuPanel.GetComponentsInChildren<Button>(true);
            bool canContinue = SaveManager.Instance != null && SaveManager.Instance.CanContinueGame();

            foreach (var btn in buttons)
            {
                if (btn == null) continue;
                var juicy = btn.GetComponent<JuicyButton>();
                if (juicy == null) juicy = btn.gameObject.AddComponent<JuicyButton>();

                if (btn.name.Contains("Continue"))
                {
                    if (canContinue)
                    {
                        juicy.SetPulseGlow(true, new Color(1.0f, 0.85f, 0.30f));
                    }
                }
                else if (btn.name.Contains("Play") && !canContinue)
                {
                    juicy.SetPulseGlow(true, UIDesignTheme.ColorAccentWarm);
                }
            }
        }

        #endregion

        #region Atmospheric Particles (Floating Leaves & Sunbeam Sparkles)

        private void SetupAtmosphericParticles()
        {
            if (!enableAtmosphericParticles || targetCanvas == null) return;

            var contObj = new GameObject("AtmosphericParticles_Container", typeof(RectTransform));
            contObj.transform.SetParent(targetCanvas.transform, false);
            particleContainer = contObj.GetComponent<RectTransform>();
            particleContainer.anchorMin = Vector2.zero;
            particleContainer.anchorMax = Vector2.one;
            particleContainer.offsetMin = Vector2.zero;
            particleContainer.offsetMax = Vector2.zero;

            contObj.transform.SetSiblingIndex(1);

            Color[] leafColors = new Color[]
            {
                new Color(0.85f, 0.42f, 0.12f, 0.85f), // Naranja cálido
                new Color(0.92f, 0.65f, 0.18f, 0.85f), // Amarillo dorado
                new Color(0.75f, 0.28f, 0.15f, 0.85f), // Rojizo otoñal
                new Color(0.55f, 0.70f, 0.25f, 0.75f)  // Verde suave
            };

            for (int i = 0; i < leafParticleCount; i++)
            {
                var leafObj = new GameObject($"Leaf_{i}", typeof(RectTransform), typeof(Image));
                leafObj.transform.SetParent(particleContainer, false);
                var rt = leafObj.GetComponent<RectTransform>();
                rt.sizeDelta = new Vector2(Random.Range(8f, 13f), Random.Range(6f, 10f));

                var img = leafObj.GetComponent<Image>();
                img.color = leafColors[Random.Range(0, leafColors.Length)];
                img.raycastTarget = false;

                var p = new LeafParticle
                {
                    rt = rt,
                    image = img,
                    speedY = Random.Range(20f, 42f),
                    speedX = Random.Range(10f, 26f),
                    wobbleSpeed = Random.Range(1.8f, 3.5f),
                    wobbleAmount = Random.Range(14f, 30f),
                    rotationSpeed = Random.Range(-45f, 45f),
                    wobbleOffset = Random.Range(0f, Mathf.PI * 2f)
                };

                ResetLeaf(p, true);
                activeLeaves.Add(p);
            }

            for (int i = 0; i < sparkleParticleCount; i++)
            {
                var spkObj = new GameObject($"Sparkle_{i}", typeof(RectTransform), typeof(Image));
                spkObj.transform.SetParent(particleContainer, false);
                var rt = spkObj.GetComponent<RectTransform>();
                float sz = Random.Range(3f, 6f);
                rt.sizeDelta = new Vector2(sz, sz);

                var img = spkObj.GetComponent<Image>();
                img.color = new Color(1.0f, 0.95f, 0.65f, 0.0f);
                img.raycastTarget = false;

                var s = new SparkleParticle
                {
                    rt = rt,
                    image = img,
                    speedY = Random.Range(8f, 18f),
                    pulseSpeed = Random.Range(1.5f, 3.0f),
                    pulseOffset = Random.Range(0f, Mathf.PI * 2f)
                };

                ResetSparkle(s, true);
                activeSparkles.Add(s);
            }
        }

        private void UpdateParticles(float dt)
        {
            float halfWidth = 960f;
            float halfHeight = 540f;

            for (int i = 0; i < activeLeaves.Count; i++)
            {
                var leaf = activeLeaves[i];
                if (leaf.rt == null) continue;

                Vector2 pos = leaf.rt.anchoredPosition;
                pos.y -= leaf.speedY * dt;
                float wobble = Mathf.Sin(Time.unscaledTime * leaf.wobbleSpeed + leaf.wobbleOffset) * leaf.wobbleAmount * dt;
                pos.x += (leaf.speedX * dt) + wobble;

                leaf.rt.anchoredPosition = pos;
                leaf.rt.Rotate(0f, 0f, leaf.rotationSpeed * dt);

                if (pos.y < -halfHeight - 40f || pos.x > halfWidth + 40f)
                {
                    ResetLeaf(leaf, false);
                }
            }

            for (int i = 0; i < activeSparkles.Count; i++)
            {
                var s = activeSparkles[i];
                if (s.rt == null) continue;

                Vector2 pos = s.rt.anchoredPosition;
                pos.y += s.speedY * dt;
                s.rt.anchoredPosition = pos;

                float alpha = (Mathf.Sin(Time.unscaledTime * s.pulseSpeed + s.pulseOffset) + 1f) * 0.40f;
                Color c = s.image.color;
                c.a = alpha;
                s.image.color = c;

                if (pos.y > halfHeight + 20f)
                {
                    ResetSparkle(s, false);
                }
            }
        }

        private void ResetLeaf(LeafParticle leaf, bool initialRandomY)
        {
            float halfWidth = 960f;
            float halfHeight = 540f;

            float x = Random.Range(-halfWidth - 100f, halfWidth * 0.5f);
            float y = initialRandomY ? Random.Range(-halfHeight, halfHeight) : (halfHeight + Random.Range(20f, 80f));
            leaf.rt.anchoredPosition = new Vector2(x, y);
            leaf.rt.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        }

        private void ResetSparkle(SparkleParticle s, bool initialRandomY)
        {
            float halfWidth = 450f;
            float halfHeight = 450f;

            float x = Random.Range(-halfWidth, halfWidth);
            float y = initialRandomY ? Random.Range(-halfHeight, halfHeight) : (-halfHeight - Random.Range(10f, 40f));
            s.rt.anchoredPosition = new Vector2(x, y);
        }

        #endregion

        private class LeafParticle
        {
            public RectTransform rt;
            public Image image;
            public float speedY;
            public float speedX;
            public float wobbleSpeed;
            public float wobbleAmount;
            public float rotationSpeed;
            public float wobbleOffset;
        }

        private class SparkleParticle
        {
            public RectTransform rt;
            public Image image;
            public float speedY;
            public float pulseSpeed;
            public float pulseOffset;
        }
    }
}
