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
using VillaDelChef.UI;
using VillaDelChef.URBAN;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_CIUDAD_HUD")]
    public sealed class CiudadHudEditModeTests
    {
        private readonly List<GameObject> _created = new List<GameObject>();
        private Scene _tempScene;

        [SetUp]
        public void SetUp()
        {
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("CiudadHud");
        }

        [TearDown]
        public void TearDown()
        {
            GuiaCiudad.CancelarGuia();
            for (int i = _created.Count - 1; i >= 0; i--)
            {
                if (_created[i] != null)
                    Object.DestroyImmediate(_created[i]);
            }
            _created.Clear();

            if (_tempScene.IsValid() && _tempScene.isLoaded)
                EditorSceneManager.CloseScene(_tempScene, true);
        }

        private T Track<T>(GameObject go) where T : Component
        {
            _created.Add(go);
            return go.AddComponent<T>();
        }

        [Test]
        public void VentanasSinPanelOCerradas_NoCreanBotonCierreNiImageNull_R27()
        {
            var canvasGo = new GameObject("TestCanvas", typeof(Canvas));
            _created.Add(canvasGo);

            void AssertNoLooseCloseBtn(Component ui)
            {
                foreach (Transform t in ui.GetComponentsInChildren<Transform>(true))
                {
                    if (t != null && t.name == "CloseBtn")
                        Assert.IsFalse(t.gameObject.activeInHierarchy, $"{ui.GetType().Name} dejo CloseBtn visible sin panel.");
                }
                foreach (Image img in ui.GetComponentsInChildren<Image>(true))
                {
                    if (img != null && img.enabled && img.gameObject.activeInHierarchy)
                        Assert.IsNotNull(img.sprite, $"R27: {ui.GetType().Name} dejo Image '{img.name}' visible con sprite null.");
                }
            }

            var craftingGo = new GameObject("Crafting_NoPanel", typeof(RectTransform));
            craftingGo.transform.SetParent(canvasGo.transform, false);
            var crafting = Track<CraftingUI>(craftingGo);
            crafting.EnsureLayoutIntegrity();
            AssertNoLooseCloseBtn(crafting);

            var expansionGo = new GameObject("Expansion_NoPanel", typeof(RectTransform));
            expansionGo.transform.SetParent(canvasGo.transform, false);
            var expansion = Track<ExpansionUI>(expansionGo);
            expansion.EnsureLayoutIntegrity();
            AssertNoLooseCloseBtn(expansion);

            var invGo = new GameObject("Inventory_NoPanel", typeof(RectTransform));
            invGo.transform.SetParent(canvasGo.transform, false);
            var inv = Track<InventoryUI>(invGo);
            inv.EnsureLayoutIntegrity();
            AssertNoLooseCloseBtn(inv);

            var marketGo = new GameObject("Market_NoPanel", typeof(RectTransform));
            marketGo.transform.SetParent(canvasGo.transform, false);
            var market = Track<MarketUI>(marketGo);
            market.EnsureLayoutIntegrity();
            AssertNoLooseCloseBtn(market);

            var questGo = new GameObject("Quest_NoPanel", typeof(RectTransform));
            questGo.transform.SetParent(canvasGo.transform, false);
            var quest = Track<QuestUI>(questGo);
            quest.EnsureLayoutIntegrity();
            AssertNoLooseCloseBtn(quest);

            var vendorGo = new GameObject("Vendor_NoPanel", typeof(RectTransform));
            vendorGo.transform.SetParent(canvasGo.transform, false);
            var vendor = Track<VendorUI>(vendorGo);
            vendor.EnsureLayoutIntegrity();
            AssertNoLooseCloseBtn(vendor);

            var cropGo = new GameObject("Crop_Closed", typeof(RectTransform));
            cropGo.transform.SetParent(canvasGo.transform, false);
            var crop = Track<CropSelectionUI>(cropGo);
            crop.EnsureLayoutIntegrity();
            crop.Close();
            AssertNoLooseCloseBtn(crop);
        }

        [Test]
        public void HudCiudad_BarraSuperiorSinDuplicar_YSinBotonesDeRestaurante()
        {
            _tempScene = EditorSceneManager.OpenScene("Assets/_Projet/Scenes/Ciudad/Ciudad_Base.unity", OpenSceneMode.Additive);
            SceneManager.SetActiveScene(_tempScene);
            Assert.IsTrue(RestaurantBootstrap.IsCityScene(), "Ciudad_Base debe ser reconocida como escena de ciudad.");

            var bootGo = new GameObject("TestBootstrap");
            _created.Add(bootGo);
            var boot = bootGo.AddComponent<RestaurantBootstrap>();

            MethodInfo ensureHud = typeof(RestaurantBootstrap).GetMethod("EnsureHUDIfMissing", BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(ensureHud);
            ensureHud.Invoke(boot, null);
            ensureHud.Invoke(boot, null); // Segunda llamada no debe duplicar

            HUDController[] huds = Object.FindObjectsByType<HUDController>(FindObjectsInactive.Include);
            Assert.AreEqual(1, huds.Length, "No debe duplicarse HUDController en Ciudad_Base.");
            HUDController hud = huds[0];
            _created.Add(hud.GetComponentInParent<Canvas>().gameObject);

            Assert.IsNotNull(hud.levelText);
            Assert.IsNotNull(hud.coinsText);
            Assert.IsNotNull(hud.reputationText);

            Assert.IsTrue(hud.openCloseButton == null || !hud.openCloseButton.gameObject.activeSelf, "ABIERTO no debe verse en ciudad.");
            Assert.IsTrue(hud.staffButton == null || !hud.staffButton.gameObject.activeSelf, "PERSONAL no debe verse en ciudad.");
            Assert.IsTrue(hud.masteryButton == null || !hud.masteryButton.gameObject.activeSelf, "MAESTRIA no debe verse en ciudad.");

            Assert.IsTrue(PauseMenuUI.TieneAtajoRestaurante(CiudadSecciones.EscenaBase), "Ciudad_Base debe tener pausa y atajo al restaurante.");
        }

        [Test]
        public void LetreroGuia_TarjetaLegible_SinDireccion_YCierre44Px()
        {
            string corto = GuiaCiudad.NombreCorto("Banco Patito Chacabuco 384");
            Assert.AreEqual("Banco Patito", corto);

            var go = new GameObject("TestGuiaVisual");
            _created.Add(go);
            var visual = go.AddComponent<GuiaCiudadMundoVisual>();

            MethodInfo buildSprites = typeof(GuiaCiudadMundoVisual).GetMethod("BuildSprites", BindingFlags.Instance | BindingFlags.NonPublic);
            MethodInfo buildHud = typeof(GuiaCiudadMundoVisual).GetMethod("BuildHudVisuals", BindingFlags.Instance | BindingFlags.NonPublic);
            buildSprites?.Invoke(visual, null);
            buildHud?.Invoke(visual, null);

            RectTransform pillRt = typeof(GuiaCiudadMundoVisual).GetField("_pillRect", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(visual) as RectTransform;
            Text pillText = typeof(GuiaCiudadMundoVisual).GetField("_pillText", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(visual) as Text;
            Button cancelBtn = typeof(GuiaCiudadMundoVisual).GetField("_cancelBtn", BindingFlags.Instance | BindingFlags.NonPublic)?.GetValue(visual) as Button;

            Assert.IsNotNull(pillRt);
            Assert.IsNotNull(pillText);
            Assert.IsNotNull(cancelBtn);

            Image pillImg = pillRt.GetComponent<Image>();
            Assert.IsNotNull(pillImg.sprite, "R27: la tarjeta de guia debe tener sprite.");
            Assert.AreEqual(Image.Type.Sliced, pillImg.type, "La tarjeta de guia debe usar Image.Type.Sliced.");
            Assert.GreaterOrEqual(pillText.fontSize, 16, "La letra del letrero de guia debe ser >= 16.");

            RectTransform cancelRt = cancelBtn.GetComponent<RectTransform>();
            Assert.GreaterOrEqual(cancelRt.sizeDelta.x, 44f, "Boton de cerrar debe medir >= 44 px.");
            Assert.GreaterOrEqual(cancelRt.sizeDelta.y, 44f, "Boton de cerrar debe medir >= 44 px.");
            Image cancelImg = cancelBtn.GetComponent<Image>();
            Assert.IsNotNull(cancelImg.sprite, "R27: el boton de cerrar debe tener sprite.");
        }

        [Test]
        public void TutorialUI_NuncaSeMuestraEnCiudad()
        {
            _tempScene = EditorSceneManager.OpenScene("Assets/_Projet/Scenes/Ciudad/Ciudad_Base.unity", OpenSceneMode.Additive);
            SceneManager.SetActiveScene(_tempScene);

            var canvasGo = new GameObject("TutCanvas", typeof(Canvas));
            _created.Add(canvasGo);
            var tutGo = new GameObject("TutorialBanner_Test", typeof(RectTransform));
            tutGo.transform.SetParent(canvasGo.transform, false);
            var tut = Track<TutorialUI>(tutGo);
            tut.EnsureVisualHierarchy();
            tut.RefreshTutorialPresentation();

            Assert.IsFalse(TutorialUI.IsPanelShowing, "TutorialUI nunca debe mostrarse en Ciudad_Base.");
        }
    }
}
#endif
