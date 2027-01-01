using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Secuencia de obra al comprar una expansión (partida del dueño 2026-12-24): banda
    /// inferior con el maestro constructor, golpes de martillo y barra de avance. No bloquea
    /// el juego ni toca la lógica de desbloqueo (la sala ya quedó abierta por ExpansionManager).
    /// El retrato del constructor se carga de Resources/Characters/npc_constructor cuando su
    /// arte exista; mientras tanto la banda se muestra sin retrato (nunca un cuadro vacío).
    /// </summary>
    public sealed class ExpansionConstructionSequence : MonoBehaviour
    {
        public const string BuilderPortraitPath = "Characters/npc_constructor_portrait";
        public const float DurationSeconds = 4.5f;

        private static ExpansionConstructionSequence current;
        public static bool IsPlaying => current != null;

        private Text titleText;
        private Image progressFill;
        private CanvasGroup group;

        public static void Play(ExpansionSO exp)
        {
            if (exp == null || !Application.isPlaying) return;
            if (current != null) Destroy(current.gameObject);
            var go = new GameObject("ExpansionConstructionSequence");
            current = go.AddComponent<ExpansionConstructionSequence>();
            current.Build(string.IsNullOrEmpty(exp.displayName) ? "la expansión" : exp.displayName);
            current.StartCoroutine(current.Run(string.IsNullOrEmpty(exp.displayName) ? "la expansión" : exp.displayName));
        }

        private void OnDestroy()
        {
            if (current == this) current = null;
        }

        private void Build(string expansionName)
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 860; // sobre el teléfono (850), bajo los modales críticos
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            group = gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
            group.alpha = 0f;

            var band = new GameObject("Band", typeof(RectTransform), typeof(Image));
            band.transform.SetParent(transform, false);
            var brt = (RectTransform)band.transform;
            brt.anchorMin = new Vector2(0.5f, 0f);
            brt.anchorMax = new Vector2(0.5f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0f, 110f);
            brt.sizeDelta = new Vector2(760f, 132f);
            var bimg = band.GetComponent<Image>();
            bimg.raycastTarget = false;
            Sprite parchment = Resources.Load<Sprite>("UI/Panels/ui_parchment_9slice");
            if (parchment != null) { bimg.sprite = parchment; bimg.type = Image.Type.Sliced; bimg.color = Color.white; }
            else bimg.color = new Color(0.98f, 0.93f, 0.82f, 0.97f);

            float textLeft = 24f;
            Sprite portrait = Resources.Load<Sprite>(BuilderPortraitPath);
            if (portrait != null)
            {
                var p = new GameObject("BuilderPortrait", typeof(RectTransform), typeof(Image));
                p.transform.SetParent(band.transform, false);
                var prt = (RectTransform)p.transform;
                prt.anchorMin = prt.anchorMax = new Vector2(0f, 0.5f);
                prt.pivot = new Vector2(0f, 0.5f);
                prt.anchoredPosition = new Vector2(16f, 0f);
                prt.sizeDelta = new Vector2(104f, 104f);
                var pimg = p.GetComponent<Image>();
                pimg.sprite = portrait;
                pimg.preserveAspect = true;
                pimg.raycastTarget = false;
                textLeft = 132f;
            }

            titleText = CreateText(band.transform, "Title", $"Maestro constructor: ¡manos a la obra en {expansionName}!", 24,
                new Vector2(textLeft, -18f), new Vector2(-24f, -62f));
            CreateText(band.transform, "Subtitle", "Martillos, polvo y buen ánimo… la sala nueva ya casi está.", 18,
                new Vector2(textLeft, -62f), new Vector2(-24f, -96f));

            var barBg = new GameObject("ProgressBg", typeof(RectTransform), typeof(Image));
            barBg.transform.SetParent(band.transform, false);
            var bgRt = (RectTransform)barBg.transform;
            bgRt.anchorMin = new Vector2(0f, 0f);
            bgRt.anchorMax = new Vector2(1f, 0f);
            bgRt.pivot = new Vector2(0.5f, 0f);
            bgRt.offsetMin = new Vector2(textLeft, 14f);
            bgRt.offsetMax = new Vector2(-24f, 30f);
            var bgImg = barBg.GetComponent<Image>();
            bgImg.color = new Color(0.36f, 0.24f, 0.14f, 0.85f);
            bgImg.raycastTarget = false;

            var fill = new GameObject("ProgressFill", typeof(RectTransform), typeof(Image));
            fill.transform.SetParent(barBg.transform, false);
            var frt = (RectTransform)fill.transform;
            frt.anchorMin = Vector2.zero;
            frt.anchorMax = Vector2.one;
            frt.offsetMin = new Vector2(2f, 2f);
            frt.offsetMax = new Vector2(-2f, -2f);
            progressFill = fill.GetComponent<Image>();
            progressFill.color = new Color(0.95f, 0.66f, 0.20f, 1f);
            progressFill.sprite = VillaDelChef.UI.Casino.CasinoUICommon.Liso; // sin sprite, Filled se ve siempre lleno
            progressFill.type = Image.Type.Filled;
            progressFill.fillMethod = Image.FillMethod.Horizontal;
            progressFill.fillAmount = 0f;
            progressFill.raycastTarget = false;
        }

        private static Text CreateText(Transform parent, string name, string content, int size, Vector2 offsetMinTopLeft, Vector2 offsetMaxBottomRight)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.offsetMin = new Vector2(offsetMinTopLeft.x, offsetMaxBottomRight.y);
            rt.offsetMax = new Vector2(offsetMaxBottomRight.x, offsetMinTopLeft.y);
            var text = go.GetComponent<Text>();
            text.text = content;
            text.raycastTarget = false;
            text.alignment = TextAnchor.MiddleLeft;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            UIFontHelper.ApplyCozyStyle(text, size, new Color(0.20f, 0.12f, 0.08f), false);
            return text;
        }

        private IEnumerator Run(string expansionName)
        {
            float t = 0f;
            float nextHammer = 0.15f;
            while (t < DurationSeconds)
            {
                t += Time.unscaledDeltaTime;
                group.alpha = Mathf.Clamp01(Mathf.Min(t / 0.25f, (DurationSeconds - t) / 0.35f + 0.0001f));
                if (progressFill != null) progressFill.fillAmount = Mathf.Clamp01(t / (DurationSeconds - 0.6f));
                if (t >= nextHammer && t < DurationSeconds - 0.6f)
                {
                    nextHammer += 0.55f;
                    var audio = AudioManager.ExistingInstance;
                    if (audio != null) audio.PlayTouchPop(0.55f, Random.Range(0.75f, 0.95f));
                }
                if (titleText != null && t >= DurationSeconds - 0.6f)
                    titleText.text = $"¡{expansionName} lista! Ya puedes entrar.";
                yield return null;
            }
            var a = AudioManager.ExistingInstance;
            if (a != null) a.PlayLevelUp();
            Destroy(gameObject);
        }
    }
}
