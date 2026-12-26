using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Customers;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor
{
    /// <summary>Fallos vistos en las capturas del juego compilado el 2026-12-24.</summary>
    public class DetallesVisualesEditModeTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private readonly List<GameObject> created = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (var go in created) if (go != null) Object.DestroyImmediate(go);
            created.Clear();
        }

        private GameObject Track(string name, params System.Type[] types)
        {
            var go = new GameObject(name, types);
            created.Add(go);
            return go;
        }

        private static IEnumerator Say(CustomerController customer, string text, float seconds) =>
            (IEnumerator)typeof(CustomerController).GetMethod("ShowNarrativeDialogue", Private).Invoke(customer, new object[] { text, seconds });

        [Test]
        public void Dialogo_SiempreSeVe_TambienLaSegundaVez()
        {
            var customer = Track("QA_Cliente", typeof(SpriteRenderer), typeof(CustomerController)).GetComponent<CustomerController>();
            customer.GetComponent<SpriteRenderer>().sortingOrder = 90; // sentado al fondo de la sala
            customer.RefreshOrderBubblePresentation();
            var cloud = customer.orderBubble.transform.Find("BubbleBG").GetComponent<SpriteRenderer>();

            foreach (string phrase in new[] { "Qué rico huele la cocina, chef, me recuerda a mi abuela.", "Gracias." })
            {
                var talk = Say(customer, phrase, -1f);
                var longTalk = Say(customer, phrase, 100f);
                Assert.True(longTalk.MoveNext());
                var speech = customer.orderBubble.GetComponentInChildren<CustomerSpeechPanel>(false);
                Assert.NotNull(speech, "El globo debe estar encendido mientras habla");
                Assert.AreEqual(phrase, speech.Text.Replace('\n', ' '));
                Assert.Greater(speech.LabelRenderer.sortingOrder, speech.Back.sortingOrder);
                Assert.Greater(speech.Back.sortingOrder, cloud.sortingOrder, "El texto quedaba dibujado detrás de su propia nube");
                Assert.AreEqual(0f, cloud.color.a, "La nube del pedido no se ve vacía detrás del texto");
                Assert.GreaterOrEqual(speech.Back.size.x, speech.LabelRenderer.bounds.size.x);

                Assert.False(talk.MoveNext());
                Assert.False(speech.gameObject.activeSelf);
                Assert.AreEqual(1f, cloud.color.a);
                Assert.False(longTalk.MoveNext(), "Una frase reemplazada no vuelve a tocar el globo");
            }
        }

        [Test]
        public void NubeDelQueDecide_NoQuedaVacia()
        {
            var customer = Track("QA_Cliente", typeof(SpriteRenderer), typeof(CustomerController)).GetComponent<CustomerController>();
            customer.currentState = CustomerState.DecidingOrder;
            customer.RefreshOrderBubblePresentation();
            Assert.AreEqual("¿Qué\npido?", customer.recipeNameText.text);
            Assert.True(customer.recipeNameText.gameObject.activeSelf);
        }

        [Test]
        public void Lineas_CortanEnPalabras()
        {
            string text = CustomerSpeechPanel.Wrap("Hoy vine con hambre, así que tráigame lo mejor de la casa", 20);
            foreach (string line in text.Split('\n')) Assert.LessOrEqual(line.Length, 20);
            Assert.AreEqual("Hoy vine con hambre, así que tráigame lo mejor de la casa", text.Replace('\n', ' '));
        }

        [Test]
        public void GloboDelCliente_MuestraSoloLoQueDice()
        {
            Assert.AreEqual("¿Tienen algo fresquito?", CustomerSpeechPanel.SoloLoDicho("Vecina: «¿Tienen algo fresquito?»."));
            Assert.AreEqual("Hola, vengo apurado: atiéndanme.", CustomerSpeechPanel.SoloLoDicho("Hola, vengo apurado: atiéndanme."));
            Assert.AreEqual("", CustomerSpeechPanel.SoloLoDicho(null));
        }

        [Test]
        public void TextoFlotanteLargo_EsMasChicoYQuedaEnCamara()
        {
            var scene = EditorSceneManager.NewPreviewScene();
            try
            {
                var camera = Track("QA_Camara", typeof(Camera)).GetComponent<Camera>();
                UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(camera.gameObject, scene);
                camera.orthographic = true;
                camera.orthographicSize = 5f;
                camera.aspect = 16f / 9f;
                camera.transform.position = new Vector3(40f, 20f, -10f);

                Vector2 half = FloatingText.MeasureHalf("¡Completo Italiano listo! Toca para recoger");
                Assert.Less(half.x * 2f, 7f, "Una frase no puede ocupar la pantalla de lado a lado");
                Vector3 edge = new Vector3(48.5f, 24.8f, 0f);
                Vector3 kept = CustomerSpeechPanel.KeepInView(camera, edge, half, edge);
                Assert.LessOrEqual(kept.x + half.x, 40f + 5f * camera.aspect);
                Assert.Less(kept.y + half.y, 24.5f, "La barra superior no debe cortarlo");
                Vector3 outside = new Vector3(80f, 20f, 0f);
                Assert.AreEqual(outside, CustomerSpeechPanel.KeepInView(camera, outside, half, outside));

                var text = Track("QA_Texto", typeof(RectTransform), typeof(Text), typeof(FloatingText)).GetComponent<FloatingText>();
                text.Setup("+$500", Color.white);
                float shortScale = text.transform.localScale.x;
                text.Setup("¡Completo Italiano listo! Toca para recoger", Color.white);
                Assert.Less(text.transform.localScale.x, shortScale);
                Assert.AreEqual(HorizontalWrapMode.Wrap, text.GetComponent<Text>().horizontalOverflow);
                text.Setup("+$500", Color.white);
                Assert.AreEqual(shortScale, text.transform.localScale.x);
                Assert.LessOrEqual(text.duration, 1.2f);
            }
            finally { EditorSceneManager.ClosePreviewScene(scene); }
        }

        [Test]
        public void GloboDelComensal_NoQuedaDebajoDeLasComandas()
        {
            var panel = Rect.MinMaxRect(6f, 2f, 8.5f, 4f);
            var half = new Vector2(1.5f, 0.4f);
            Vector3 moved = CustomerSpeechPanel.StepAside(new Vector3(6.5f, 2.2f, 0f), half, panel);
            Assert.Less(moved.x + half.x, panel.xMin);
            Assert.AreEqual(2.2f, moved.y);
            var free = new Vector3(0f, 2.2f, 0f);
            Assert.AreEqual(free, CustomerSpeechPanel.StepAside(free, half, panel));
            var below = new Vector3(6.5f, 0f, 0f);
            Assert.AreEqual(below, CustomerSpeechPanel.StepAside(below, half, panel));
        }

        [Test]
        public void Construir_TieneUnSoloBotonDeAlmacen()
        {
            var panel = Track("QA_Construir", typeof(RectTransform));
            var ui = Track("QA_BuildUI", typeof(BuildUI)).GetComponent<BuildUI>();
            ui.panelRoot = panel;
            ui.catalogItems = new List<FurnitureSO> { ScriptableObject.CreateInstance<FurnitureSO>() };
            var rotate = new GameObject("Rotar", typeof(RectTransform), typeof(Image), typeof(Button));
            rotate.transform.SetParent(panel.transform, false);
            ui.rotateButton = rotate.GetComponent<Button>();
            typeof(BuildUI).GetMethod("Start", Private).Invoke(ui, null);
            int count = 0;
            foreach (var text in panel.GetComponentsInChildren<Text>(true))
                if (text.text.Contains("ALMACÉN")) count++;
            Assert.AreEqual(1, count);
        }

        [Test]
        public void AvisoDeNivel_SeRetiraSolo_PeroNoEnPausa()
        {
            var modal = Track("QA_Nivel", typeof(RectTransform), typeof(Image), typeof(LevelUpModalUI)).GetComponent<LevelUpModalUI>();
            modal.panelRoot = modal.gameObject;
            var instance = typeof(PauseMenuUI).GetField("instance", BindingFlags.Static | BindingFlags.NonPublic);
            object before = instance.GetValue(null);
            var pause = Track("QA_Pausa", typeof(PauseMenuUI)).GetComponent<PauseMenuUI>();
            var paused = typeof(PauseMenuUI).GetField("isPaused", Private);
            var shown = typeof(LevelUpModalUI).GetField("shownSeconds", Private);
            var tick = typeof(LevelUpModalUI).GetMethod("LateUpdate", Private);
            try
            {
                modal.HandleLevelUp(2);
                shown.SetValue(modal, 100f);
                instance.SetValue(null, pause);
                paused.SetValue(pause, true);
                tick.Invoke(modal, null);
                Assert.True(modal.gameObject.activeSelf);
                paused.SetValue(pause, false);
                tick.Invoke(modal, null);
                Assert.False(modal.gameObject.activeSelf);
                modal.HandleLevelUp(3);
                Assert.AreEqual(0f, shown.GetValue(modal), "Cada nivel nuevo reinicia la cuenta");
            }
            finally { instance.SetValue(null, before); }
        }

        [Test]
        public void InvitacionDelAyudante_UsaSiluetaRecortada()
        {
            var root = Track("QA_Invitacion", typeof(RectTransform), typeof(Image), typeof(HelperIntroDialogUI));
            var dialog = root.GetComponent<HelperIntroDialogUI>();
            typeof(HelperIntroDialogUI).GetField("candidateSilhouetteImage", Private).SetValue(dialog, root.GetComponent<Image>());
            foreach (var character in Resources.LoadAll<CharacterSO>("Characters"))
            {
                if (character == null || !character.selectableAsHelper) continue;
                typeof(HelperIntroDialogUI).GetMethod("ApplySilhouetteVisual", Private).Invoke(dialog, new object[] { character });
                Sprite sprite = dialog.CandidateSilhouetteImage.sprite;
                Assert.NotNull(sprite, character.characterID);
                StringAssert.Contains("movimientos", sprite.texture.name, $"{character.characterID}: la lámina de vista previa tiene fondo opaco");
            }
        }
    }
}
