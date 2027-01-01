using System;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Managers;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Cartel de Don Mateo para los tutoriales del nivel 5, con las mismas piezas de TutorialUI
    /// (madera, pergamino, retrato y botones). Lienzo propio para quedar sobre el teléfono y las salas.
    /// </summary>
    public class TutorialNivel5UI : MonoBehaviour
    {
        public Action AlSeguir;
        public Action AlSaltar;
        public Button nextButton;
        public Button skipButton;
        public Text instructionText;

        private RectTransform panel;
        private Text progressText;
        private Text nextText;

        public bool Visible => gameObject.activeSelf;

        public static TutorialNivel5UI Crear(Transform padre)
        {
            var go = new GameObject("TutorialNivel5_Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(padre, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 940; // sobre teléfono (850) y aviso de nivel; bajo la escuela de pelea (950)
            var escala = go.GetComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1920f, 1080f);
            escala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var ui = go.AddComponent<TutorialNivel5UI>();
            ui.Armar();
            return ui;
        }

        private void Armar()
        {
            panel = Imagen("Panel", transform, "UI/Panels/ui_wood_panel_9slice", new Vector2(1040f, 270f));
            var pergamino = Imagen("InnerParchment", panel, "UI/Panels/ui_parchment_9slice", Vector2.zero);
            pergamino.anchorMin = Vector2.zero;
            pergamino.anchorMax = Vector2.one;
            pergamino.offsetMin = new Vector2(10f, 10f);
            pergamino.offsetMax = new Vector2(-10f, -10f);

            var retrato = Imagen("Avatar", panel, "UI/chef_mentor_portrait", new Vector2(120f, 120f));
            var cara = retrato.GetComponent<Image>();
            if (cara.sprite == null) cara.sprite = Resources.Load<Sprite>("Characters/Player/chef_mentor_portrait");
            cara.enabled = cara.sprite != null;
            cara.type = Image.Type.Simple;
            cara.preserveAspect = true;
            retrato.anchoredPosition = new Vector2(-420f, 20f);

            var nombre = Texto("SpeakerName", new Vector2(-70f, 90f), new Vector2(540f, 40f), 26, TextAnchor.MiddleLeft);
            nombre.text = TutorialManager.MentorName;
            progressText = Texto("Progreso", new Vector2(400f, 90f), new Vector2(160f, 40f), 22, TextAnchor.MiddleRight);
            instructionText = Texto("Instruction", new Vector2(70f, 20f), new Vector2(820f, 100f), 28, TextAnchor.MiddleLeft);
            instructionText.resizeTextForBestFit = true;
            instructionText.resizeTextMinSize = 18;
            instructionText.resizeTextMaxSize = 30;

            skipButton = Boton("SkipBtn", "UI/Buttons/ui_button_secondary_9slice", new Vector2(120f, -82f), new Vector2(200f, 70f), out Text saltar);
            saltar.text = "SALTAR";
            skipButton.onClick.AddListener(() => AlSaltar?.Invoke());
            nextButton = Boton("NextBtn", "UI/Buttons/ui_button_primary_9slice", new Vector2(355f, -82f), new Vector2(250f, 70f), out nextText);
            nextButton.onClick.AddListener(() => AlSeguir?.Invoke());
        }

        public void Pintar(string texto, string progreso, string boton, bool abajo)
        {
            instructionText.text = texto;
            progressText.text = progreso;
            nextText.text = boton;
            // Arriba deja ver el mundo; en multijugador va abajo para no tapar las pestañas.
            panel.anchorMin = panel.anchorMax = panel.pivot = new Vector2(0.5f, abajo ? 0f : 1f);
            panel.anchoredPosition = new Vector2(0f, abajo ? 24f : -140f);
        }

        public void Mostrar(bool visible)
        {
            if (gameObject.activeSelf != visible) gameObject.SetActive(visible);
        }

        private static RectTransform Imagen(string nombre, Transform padre, string recurso, Vector2 tamano)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            var img = go.GetComponent<Image>();
            img.sprite = Resources.Load<Sprite>(recurso);
            img.enabled = img.sprite != null;
            img.type = Image.Type.Sliced;
            img.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = tamano;
            return rt;
        }

        private Text Texto(string nombre, Vector2 posicion, Vector2 tamano, int letra, TextAnchor alineado)
        {
            var go = new GameObject(nombre, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(panel, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = posicion;
            rt.sizeDelta = tamano;
            var t = go.GetComponent<Text>();
            t.raycastTarget = false;
            t.alignment = alineado;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            UIFontHelper.ApplyCozyStyle(t, letra, new Color(0.18f, 0.09f, 0.04f), false);
            t.fontStyle = FontStyle.Bold;
            return t;
        }

        private Button Boton(string nombre, string recurso, Vector2 posicion, Vector2 tamano, out Text etiqueta)
        {
            var rt = Imagen(nombre, panel, recurso, tamano);
            rt.anchoredPosition = posicion;
            var img = rt.GetComponent<Image>();
            if (img.sprite == null) img.color = new Color(0.4f, 0.3f, 0.2f);
            img.enabled = true;
            img.raycastTarget = true;
            var btn = rt.gameObject.AddComponent<Button>();
            btn.targetGraphic = img;
            UIFontHelper.SetupButton(btn);
            btn.navigation = new Navigation { mode = Navigation.Mode.None };

            var go = new GameObject("Text", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(rt, false);
            var trt = (RectTransform)go.transform;
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.offsetMin = trt.offsetMax = Vector2.zero;
            etiqueta = go.GetComponent<Text>();
            etiqueta.raycastTarget = false;
            etiqueta.alignment = TextAnchor.MiddleCenter;
            UIFontHelper.ApplyCozyStyle(etiqueta, 24, Color.white, true);
            return btn;
        }
    }
}
