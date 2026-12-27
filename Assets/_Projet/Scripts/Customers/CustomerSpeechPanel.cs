using System.Text;
using UnityEngine;

namespace VillaDelChef.Customers
{
    /// <summary>
    /// Globo de habla sobre la cabeza del comensal. Reparte el texto en líneas, crece con él
    /// y se queda dentro de la cámara, sin que la barra superior lo corte.
    /// </summary>
    [RequireComponent(typeof(TextMesh))]
    public sealed class CustomerSpeechPanel : MonoBehaviour
    {
        /// <summary>Nombre histórico del objeto: el reciclado de clientes lo busca así.</summary>
        public const string ObjectName = "NarrativeDialogueText";
        private const int CharsPerLine = 28;
        private const float PaddingX = 0.36f, PaddingY = 0.26f;
        /// <summary>Lo que el autor anotó como guion («Vecina: «Hola»») se muestra como lo diría el cliente.</summary>
        private static readonly System.Text.RegularExpressions.Regex Script =
            new System.Text.RegularExpressions.Regex(@"^\s*(?:Cliente|Clienta|Vecina|Vecino)\s*:\s*«(.+)»\.?\s*$");

        private static Sprite backSprite;
        private TextMesh label;
        private MeshRenderer labelRenderer;
        private SpriteRenderer back;
        private Vector2 size;

        public string Text => label != null ? label.text : string.Empty;
        public SpriteRenderer Back => back;
        public MeshRenderer LabelRenderer => labelRenderer;

        public static CustomerSpeechPanel For(GameObject bubble)
        {
            Transform found = bubble.transform.Find(ObjectName);
            GameObject go = found != null ? found.gameObject : new GameObject(ObjectName);
            if (found == null) go.transform.SetParent(bubble.transform, false);
            var panel = go.GetComponent<CustomerSpeechPanel>();
            if (panel == null) panel = go.AddComponent<CustomerSpeechPanel>();
            panel.Build();
            return panel;
        }

        private void Build()
        {
            if (back != null) return;
            label = GetComponent<TextMesh>();
            labelRenderer = GetComponent<MeshRenderer>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            labelRenderer.sharedMaterial = label.font.material;
            label.fontSize = 32;
            label.characterSize = 0.08f;
            label.alignment = TextAlignment.Center;
            label.anchor = TextAnchor.MiddleCenter;
            label.color = new Color(0.15f, 0.1f, 0.05f);
            label.richText = true;

            var panel = new GameObject("Panel");
            panel.transform.SetParent(transform, false);
            back = panel.AddComponent<SpriteRenderer>();
            back.sprite = BackSprite();
            back.drawMode = SpriteDrawMode.Sliced;
        }

        /// <summary>El corte en nueve partes necesita la malla rectangular; el importado trae la ajustada.</summary>
        private static Sprite BackSprite()
        {
            if (backSprite != null) return backSprite;
            var source = Resources.Load<Sprite>("UI/Phone/ui_chat_bubble_in_9slice");
            if (source == null) return null;
            Rect area = source.packed && source.packingMode == SpritePackingMode.Rectangle ? source.textureRect : source.rect;
            backSprite = Sprite.Create(source.texture, area, new Vector2(0.5f, 0.5f), source.pixelsPerUnit * 2f,
                0, SpriteMeshType.FullRect, source.border);
            backSprite.name = source.name + "_rect";
            backSprite.hideFlags = HideFlags.DontSave;
            return backSprite;
        }

        public void Show(string text, int sortingLayer, int order)
        {
            gameObject.SetActive(true);
            label.text = Wrap(SoloLoDicho(text), CharsPerLine);
            Sort(sortingLayer, order);

            float scale = 1f / Mathf.Max(0.0001f, Mathf.Abs(transform.parent.lossyScale.y));
            transform.localScale = new Vector3(scale, scale, 1f);
            Vector2 bounds = labelRenderer.bounds.size;
            size = new Vector2(Mathf.Max(0.8f, bounds.x + PaddingX), Mathf.Max(0.5f, bounds.y + PaddingY));
            back.size = size;
        }

        public static string SoloLoDicho(string text)
        {
            var match = Script.Match(text ?? "");
            return match.Success ? match.Groups[1].Value : text ?? "";
        }

        public void Sort(int sortingLayer, int order)
        {
            back.sortingLayerID = labelRenderer.sortingLayerID = sortingLayer;
            back.sortingOrder = order;
            labelRenderer.sortingOrder = order + 1;
        }

        /// <summary>Apoya el globo en <paramref name="feet"/> (punto del mundo sobre la cabeza) y lo mete en cámara.</summary>
        public void Place(Vector3 feet)
        {
            var centre = new Vector3(feet.x, feet.y + size.y * 0.5f, feet.z);
            Camera view = Camera.main;
            Vector2 half = size * 0.5f;
            transform.position = AvoidPanels(view, KeepInView(view, centre, half, feet), half);
            var notices = UI.FloatingTextManager.Instance;
            if (notices != null) notices.MakeRoomForSpeech(transform.position, half);
        }

        private static readonly System.Collections.Generic.List<CustomerSpeechPanel> Showing =
            new System.Collections.Generic.List<CustomerSpeechPanel>();

        private void OnEnable() => Showing.Add(this);
        private void OnDisable() => Showing.Remove(this);

        /// <summary>¿Algo de ese tamaño, que sube <paramref name="rise"/>, pasaría por encima de lo que dice un cliente?</summary>
        public static bool CoversSpeech(Vector3 centre, Vector2 half, float rise)
        {
            foreach (var panel in Showing)
            {
                Vector3 at = panel.transform.position;
                if (Mathf.Abs(at.x - centre.x) < half.x + panel.size.x * 0.5f &&
                    centre.y + rise + half.y > at.y - panel.size.y * 0.5f &&
                    centre.y - half.y < at.y + panel.size.y * 0.5f) return true;
            }
            return false;
        }

        /// <summary>Corre a la izquierda lo que quedaría detrás del objetivo o de las comandas, y a la derecha de la boleta.</summary>
        public static Vector3 AvoidPanels(Camera view, Vector3 centre, Vector2 half)
        {
            if (view == null || !view.orthographic) return centre;
            if (UI.ReceiptPaperUI.TryGetActiveScreenRect(out Rect receiptArea))
            {
                Rect receiptWorld = ToWorld(view, receiptArea);
                bool covered = centre.x + half.x > receiptWorld.xMin && centre.x - half.x < receiptWorld.xMax &&
                    centre.y + half.y > receiptWorld.yMin && centre.y - half.y < receiptWorld.yMax;
                if (covered) centre.x = receiptWorld.xMax + half.x + 0.14f;
            }
            var goal = UI.QuestHUDTrackerUI.Instance;
            if (goal != null && UI.TableOrderNotesUI.TryGetScreenRect(goal.trackerCard, float.MaxValue, out Rect goalArea))
                centre = StepAside(centre, half, ToWorld(view, goalArea));
            var notes = UI.TableOrderNotesUI.Instance;
            if (notes != null && notes.TryGetScreenRect(out Rect notesArea))
                centre = StepAside(centre, half, ToWorld(view, notesArea));
            if (UI.TutorialUI.IsPanelShowing && UI.TutorialUI.Instance != null && UI.TutorialUI.Instance.panelRoot != null)
            {
                var tutRT = UI.TutorialUI.Instance.panelRoot.GetComponent<RectTransform>();
                if (UI.TableOrderNotesUI.TryGetScreenRect(tutRT, float.MaxValue, out Rect tutArea))
                {
                    Rect tutWorld = ToWorld(view, tutArea);
                    bool covered = centre.x + half.x > tutWorld.xMin && centre.x - half.x < tutWorld.xMax &&
                        centre.y + half.y > tutWorld.yMin && centre.y - half.y < tutWorld.yMax;
                    if (covered)
                    {
                        if (tutWorld.center.y >= view.transform.position.y)
                            centre.y = tutWorld.yMin - half.y - 0.14f;
                        else
                            centre.y = tutWorld.yMax + half.y + 0.14f;
                    }
                }
            }
            return centre;
        }

        private static Rect ToWorld(Camera view, Rect pixels)
        {
            Vector3 low = view.ScreenToWorldPoint(new Vector3(pixels.xMin, pixels.yMin));
            Vector3 high = view.ScreenToWorldPoint(new Vector3(pixels.xMax, pixels.yMax));
            return Rect.MinMaxRect(low.x, low.y, high.x, high.y);
        }

        /// <summary>
        /// Si un panel de la derecha taparía el globo, lo corre a la izquierda hasta dejarlo legible.
        /// Sin contacto con el panel no se mueve.
        /// </summary>
        public static Vector3 StepAside(Vector3 centre, Vector2 half, Rect panel)
        {
            bool covered = centre.x + half.x > panel.xMin && centre.x - half.x < panel.xMax &&
                centre.y + half.y > panel.yMin && centre.y - half.y < panel.yMax;
            if (covered) centre.x = panel.xMin - half.x - 0.1f;
            return centre;
        }

        /// <summary>Solo corrige lo que ya se ve: un comensal fuera de cámara no aparece pegado al borde.</summary>
        public static Vector3 KeepInView(Camera camera, Vector3 centre, Vector2 half, Vector3 anchor)
        {
            if (camera == null || !camera.orthographic) return centre;
            float halfHeight = camera.orthographicSize, halfWidth = halfHeight * camera.aspect;
            Vector3 eye = camera.transform.position;
            if (Mathf.Abs(anchor.x - eye.x) > halfWidth || Mathf.Abs(anchor.y - eye.y) > halfHeight) return centre;
            float roomX = Mathf.Max(0f, halfWidth - half.x - 0.1f);
            // La barra superior mide píxeles fijos: en pantallas bajas ocupa más parte de la cámara.
            float hud = Mathf.Clamp(UI.RestaurantHUDPresentation.HeaderPixels / Mathf.Max(1f, camera.pixelHeight), 0.085f, 0.3f);
            float top = eye.y + halfHeight * (1f - 2f * hud) - half.y - 0.05f;
            float bottom = eye.y - halfHeight + half.y + 0.1f;
            centre.x = Mathf.Clamp(centre.x, eye.x - roomX, eye.x + roomX);
            centre.y = Mathf.Max(bottom, Mathf.Min(centre.y, top));
            return centre;
        }

        public static string Wrap(string text, int width)
        {
            var result = new StringBuilder();
            foreach (string paragraph in text.Trim().Split('\n'))
            {
                int column = 0;
                foreach (string word in paragraph.Split(new[] { ' ', '\r' }, System.StringSplitOptions.RemoveEmptyEntries))
                {
                    if (column > 0 && column + 1 + word.Length > width) { result.Append('\n'); column = 0; }
                    else if (column > 0) { result.Append(' '); column++; }
                    result.Append(word);
                    column += word.Length;
                }
                result.Append('\n');
            }
            return result.ToString().TrimEnd('\n');
        }
    }
}
