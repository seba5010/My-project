#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.UI;
using VillaDelChef.URBAN;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// HUD_251: Limpieza de HUD en escenas de ciudad, avisos legibles 9-slice en HUDController,
    /// mapa sin cartel de vista previa dentro de la ciudad y teléfono sin marcas ajenas.
    /// No utiliza la partida guardada real y restaura todo en TearDown.
    /// </summary>
    [Category("VDC_HUD_251")]
    public sealed class CiudadHudLimpioEditModeTests
    {
        private readonly List<Object> _created = new List<Object>();
        private readonly List<Scene> _openedScenes = new List<Scene>();
        private bool _previousSimulateMobile;
        private bool _hadTextScale;
        private float _previousTextScale;
        private CityAccessConfig _cityConfig;

        [SetUp]
        public void SetUp()
        {
            _previousSimulateMobile = MobileTouchControlsUI.simulateMobileInEditor;
            MobileTouchControlsUI.simulateMobileInEditor = false;
            _hadTextScale = PlayerPrefs.HasKey(UIFontHelper.TextScalePrefsKey);
            _previousTextScale = PlayerPrefs.GetFloat(UIFontHelper.TextScalePrefsKey, UIFontHelper.NormalTextScale);
            PlayerPrefs.DeleteKey(UIFontHelper.TextScalePrefsKey);
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("CiudadHudLimpio");
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                GuiaCiudad.CancelarGuia();
                CityAccessConfig.ClearOverrideForTests();

                if (_cityConfig != null)
                {
                    Object.DestroyImmediate(_cityConfig);
                    _cityConfig = null;
                }

                SetStaticMember(typeof(TableOrderNotesUI), "Instance", null);
                SetStaticMember(typeof(QuestHUDTrackerUI), "Instance", null);
                SetStaticMember(typeof(HUDController), "Instance", null);
                SetStaticMember(typeof(PhoneUIController), "active", null);

                for (int i = _created.Count - 1; i >= 0; i--)
                {
                    if (_created[i] != null) Object.DestroyImmediate(_created[i]);
                }
                _created.Clear();

                GameObject phoneCanvas = GameObject.Find("PhoneCanvas_Root");
                if (phoneCanvas != null) Object.DestroyImmediate(phoneCanvas);

                for (int i = _openedScenes.Count - 1; i >= 0; i--)
                {
                    Scene s = _openedScenes[i];
                    if (s.IsValid() && s.isLoaded)
                        EditorSceneManager.CloseScene(s, true);
                }
                _openedScenes.Clear();
            }
            finally
            {
                MobileTouchControlsUI.simulateMobileInEditor = _previousSimulateMobile;
                if (_hadTextScale) PlayerPrefs.SetFloat(UIFontHelper.TextScalePrefsKey, _previousTextScale);
                else PlayerPrefs.DeleteKey(UIFontHelper.TextScalePrefsKey);
                PlayerPrefs.Save();
            }
        }

        private GameObject TrackGO(string name, params Type[] components)
        {
            var go = new GameObject(name, components);
            _created.Add(go);
            return go;
        }

        private Scene OpenCiudadBaseAsActive()
        {
            Scene city = EditorSceneManager.OpenScene("Assets/_Projet/Scenes/Ciudad/Ciudad_Base.unity", OpenSceneMode.Additive);
            _openedScenes.Add(city);
            SceneManager.SetActiveScene(city);
            return city;
        }

        private Scene OpenEmptyNonCitySceneAsActive()
        {
            Scene nonCity = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            _openedScenes.Add(nonCity);
            SceneManager.SetActiveScene(nonCity);
            return nonCity;
        }

        [Test]
        public void TarjetaPedidosYObjetivo_DebeMostrarse_PorNombreEscena()
        {
            Assert.IsFalse(TableOrderNotesUI.DebeMostrarse("05_Vicuna"));
            Assert.IsFalse(TableOrderNotesUI.DebeMostrarse(CiudadSecciones.EscenaBase));
            Assert.IsTrue(TableOrderNotesUI.DebeMostrarse("02_Restaurant"));

            Assert.IsFalse(QuestHUDTrackerUI.DebeMostrarse("05_Vicuna"));
            Assert.IsFalse(QuestHUDTrackerUI.DebeMostrarse(CiudadSecciones.EscenaBase));
            Assert.IsTrue(QuestHUDTrackerUI.DebeMostrarse("02_Restaurant"));
        }

        [Test]
        public void TarjetaPedidos_SeOcultaEnCiudadConCanvasGroup_SinPerderPedidos_YReapareceEnRestaurante()
        {
            OpenCiudadBaseAsActive();

            GameObject canvasGo = TrackGO("NotesCanvas", typeof(RectTransform), typeof(Canvas));
            GameObject notesGo = TrackGO("TableOrderNotesUI", typeof(RectTransform));
            notesGo.transform.SetParent(canvasGo.transform, false);
            var notes = notesGo.AddComponent<TableOrderNotesUI>();
            notes.EnsureLayout();

            Assert.IsNotNull(notes.canvasGroup);
            Assert.AreEqual(0f, notes.canvasGroup.alpha, 0.001f, "En ciudad la tarjeta de comandas debe tener alpha 0.");
            Assert.IsFalse(notes.canvasGroup.blocksRaycasts, "En ciudad no debe bloquear raycasts.");
            Assert.IsFalse(notes.canvasGroup.interactable, "En ciudad no debe ser interactuable.");
            Assert.IsTrue(notes.gameObject.activeSelf, "No debe destruirse ni desactivarse el GameObject.");
            Assert.IsNotNull(notes.notesContainer, "El contenedor de pedidos debe conservarse intacto.");

            // Al volver a una escena no-ciudad, reaparece igual que antes
            OpenEmptyNonCitySceneAsActive();
            notes.ActualizarVisibilidadPorEscena();
            Assert.AreEqual(1f, notes.canvasGroup.alpha, 0.001f, "Al volver al restaurante debe reaparecer con alpha 1.");
            Assert.IsTrue(notes.canvasGroup.blocksRaycasts, "Al volver al restaurante debe recuperar raycasts.");
        }

        [Test]
        public void TarjetaObjetivo_SeOcultaEnCiudad_YOcultaConGuiaActivaEnRestaurante()
        {
            OpenCiudadBaseAsActive();

            GameObject canvasGo = TrackGO("TrackerCanvas", typeof(RectTransform), typeof(Canvas));
            GameObject trackerGo = TrackGO("QuestHUDTrackerUI", typeof(RectTransform));
            trackerGo.transform.SetParent(canvasGo.transform, false);
            var tracker = trackerGo.AddComponent<QuestHUDTrackerUI>();
            tracker.RefreshDisplay();

            Assert.IsFalse(tracker.IsVisible, "En ciudad la tarjeta de objetivo del restaurante debe ocultarse.");
            Assert.IsNotNull(tracker.trackerCanvasGroup);
            Assert.AreEqual(0f, tracker.trackerCanvasGroup.alpha, 0.001f);
            Assert.IsFalse(tracker.trackerCanvasGroup.blocksRaycasts);

            // En escena no-ciudad con guia activa tampoco se duplica el cartel
            OpenEmptyNonCitySceneAsActive();
            GuiaCiudad.AsegurarInicializado();
            Assert.IsTrue(GuiaCiudad.ActivarGuia("VIC-021", new Vector2(56f, -5.6f)));
            Assert.IsTrue(GuiaCiudad.GuiaActiva);

            tracker.RefreshDisplay();
            Assert.IsFalse(tracker.IsVisible, "Con GuiaCiudad.GuiaActiva no debe duplicarse la tarjeta de objetivo.");

            // Al cancelar la guia (y sin tutorial activo) vuelve a mostrarse
            GuiaCiudad.CancelarGuia();
            if (!TutorialManager.IsTutorialInProgress)
            {
                tracker.RefreshDisplay();
                Assert.IsTrue(tracker.IsVisible, "Sin guia activa y fuera de ciudad debe mostrarse.");
            }
        }

        [TestCase(false, 20)]
        [TestCase(true, 18)]
        public void HUDController_AvisoLargo_NoSeCorta_LetraMin18_Fondo9Slice_NoTapaTopBar(bool isMobile, int expectedMinFont)
        {
            MobileTouchControlsUI.simulateMobileInEditor = isMobile;

            GameObject canvasGo = TrackGO("HudNoticeCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();
            canvasRt.sizeDelta = new Vector2(1920f, 1080f);

            GameObject hudGo = TrackGO("HUD", typeof(RectTransform));
            hudGo.transform.SetParent(canvasRt, false);
            RectTransform hudRt = hudGo.GetComponent<RectTransform>();
            hudRt.anchorMin = Vector2.zero;
            hudRt.anchorMax = Vector2.one;
            hudRt.offsetMin = Vector2.zero;
            hudRt.offsetMax = Vector2.zero;

            HUDController hud = hudGo.AddComponent<HUDController>();
            hud.ApplyNotificationPlacement(98f);

            const string longNotice = "Llegaste a Plaza Gabriela Mistral frente a la Parroquia San Vicente de Paul";
            hud.ShowNotification(longNotice, 4.5f);

            Assert.IsTrue(hud.IsNotificationVisible);
            Assert.AreEqual(longNotice, hud.LastNotificationMessage);

            RectTransform bannerRect = typeof(HUDController).GetField("notificationRect", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(hud) as RectTransform;
            Text bannerText = typeof(HUDController).GetField("notificationText", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(hud) as Text;
            Assert.IsNotNull(bannerRect);
            Assert.IsNotNull(bannerText);

            Assert.GreaterOrEqual(bannerText.fontSize, 18, "La letra del aviso debe ser >= 18.");
            Assert.GreaterOrEqual(bannerText.fontSize, expectedMinFont);
            Assert.AreEqual(HorizontalWrapMode.Wrap, bannerText.horizontalOverflow);
            Assert.AreEqual(VerticalWrapMode.Overflow, bannerText.verticalOverflow);
            Assert.AreEqual(longNotice, bannerText.text);

            Assert.GreaterOrEqual(bannerRect.sizeDelta.x, 390f, "El ancho minimo del aviso es 390.");
            Assert.LessOrEqual(bannerRect.sizeDelta.x, 560f, "El ancho maximo del aviso es 560.");
            Assert.GreaterOrEqual(bannerRect.sizeDelta.y, 68f);
            Assert.LessOrEqual(bannerRect.anchoredPosition.y, -98f, "El aviso no puede tapar la barra superior.");

            Image bg = bannerRect.GetComponent<Image>();
            Assert.IsNotNull(bg);
            Assert.IsFalse(bg.raycastTarget);
            if (bg.sprite != null)
                Assert.AreEqual(Image.Type.Sliced, bg.type, "El fondo del aviso debe usar 9-slice.");

            Transform border = bannerRect.Find("GoldBorder");
            Assert.IsNotNull(border, "El aviso debe tener borde dorado (GoldBorder).");
            Image borderImg = border.GetComponent<Image>();
            Assert.IsNotNull(borderImg);
            Assert.IsFalse(borderImg.raycastTarget);
        }

        [Test]
        public void PhoneUIController_NoCargaMarcasAjenas_Y_UsaIconRetroRadio()
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            Assert.IsNull(typeof(PhoneUIController).GetField("spotifyLogo", flags), "spotifyLogo debe haberse eliminado.");
            Assert.IsNull(typeof(PhoneUIController).GetField("youtubeLogo", flags), "youtubeLogo debe haberse eliminado.");

            GameObject phoneGo = TrackGO("Phone_IconTest");
            var phone = phoneGo.AddComponent<PhoneUIController>();
            MethodInfo loadResources = typeof(PhoneUIController).GetMethod("LoadResources", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(loadResources);
            loadResources.Invoke(phone, null);

            Sprite expectedRadio = Resources.Load<Sprite>("UI/Phone/icon_retro_radio");
            Sprite loadedIconMusic = typeof(PhoneUIController).GetField("iconMusic", flags)?.GetValue(phone) as Sprite;
            Assert.AreSame(expectedRadio, loadedIconMusic, "iconMusic debe cargarse desde UI/Phone/icon_retro_radio.");
        }

        [Test]
        public void PhoneMapa_EnCiudad_NuncaMuestraVistaPrevia()
        {
            _cityConfig = ScriptableObject.CreateInstance<CityAccessConfig>();
            _cityConfig.mode = CityAccessMode.Bloqueada;
            CityAccessConfig.SetOverrideForTests(_cityConfig);

            OpenCiudadBaseAsActive();

            GameObject phoneGo = TrackGO("Phone_CityMapTest");
            var phone = phoneGo.AddComponent<PhoneUIController>();
            phone.ShowMapa();

            GameObject canvasRoot = GameObject.Find("PhoneCanvas_Root");
            Assert.IsNotNull(canvasRoot);
            foreach (Text t in canvasRoot.GetComponentsInChildren<Text>(true))
            {
                if (t == null || string.IsNullOrEmpty(t.text)) continue;
                StringAssert.DoesNotContain("Vista previa", t.text, "Dentro de la ciudad nunca debe salir Vista previa.");
                StringAssert.DoesNotContain("La ciudad se abrirá más adelante", t.text, "Dentro de la ciudad nunca debe salir el aviso de apertura futura.");
            }
        }

        private static void SetStaticMember(Type type, string memberName, object value)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            PropertyInfo prop = type.GetProperty(memberName, flags);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }
            FieldInfo field = type.GetField(memberName, flags);
            if (field != null)
            {
                field.SetValue(null, value);
            }
        }
    }
}
#endif
