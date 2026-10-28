#if UNITY_EDITOR
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_UI_EXTERNAL_MENUS")]
    public sealed class ExteriorUIMenusEditModeTests
    {
        private const string Root = "Assets/_Projet/Art/UI/MenusExternos";

        [Test]
        public void T1_ModularPackage_ContainsExpected383PngAssets()
        {
            string[] textures = AssetDatabase.FindAssets("t:Texture2D", new[] { Root });
            Assert.AreEqual(383, textures.Length, "El paquete modular debe conservar exactamente 383 PNG de interfaz.");
        }

        [TestCase("02_Botones_9Slice/boton_accion_normal_normal_9slice.png", 24f)]
        [TestCase("03_Ventanas_Paneles_9Slice/ventana_cocina_9slice.png", 24f)]
        [TestCase("04_HUD_Comandas/barra_paciencia_pista_9slice.png", 12f)]
        [TestCase("05_Cocina_Experimentos/encabezado_estacion_horno_9slice.png", 20f)]
        public void T2_ImportedSprites_RespectPixelArtAndSliceContract(string relativePath, float expectedBorder)
        {
            string path = Root + "/" + relativePath;
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            Assert.IsNotNull(importer, path);
            Assert.AreEqual(TextureImporterType.Sprite, importer.textureType);
            Assert.AreEqual(SpriteImportMode.Single, importer.spriteImportMode);
            Assert.AreEqual(16f, importer.spritePixelsPerUnit);
            Assert.AreEqual(FilterMode.Point, importer.filterMode);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, importer.textureCompression);
            Assert.IsFalse(importer.mipmapEnabled);
            Assert.AreEqual(TextureWrapMode.Clamp, importer.wrapMode);
            Assert.AreEqual(new Vector4(expectedBorder, expectedBorder, expectedBorder, expectedBorder), importer.spriteBorder);
        }

        [Test]
        public void T3_RuntimeTheme_ReferencesExternalHudAndKitchenAssets()
        {
            ExteriorUITheme.Reload();
            ExteriorUITheme theme = ExteriorUITheme.Current;
            Assert.IsNotNull(theme, "Debe existir Resources/UI/ExteriorUITheme.asset.");
            Assert.IsNotNull(theme.hudPanel);
            Assert.IsNotNull(theme.orderNormal);
            Assert.IsNotNull(theme.kitchenWindow);
            Assert.IsNotNull(theme.experimentWindow);
            Assert.IsNotNull(theme.actionButton.normal);
            Assert.IsNotNull(theme.successButton.normal);
            StringAssert.StartsWith(Root, AssetDatabase.GetAssetPath(theme.kitchenWindow));
        }

        [Test]
        public void T4_ButtonTheme_PreservesCallbackAndUsesDarkText()
        {
            ExteriorUITheme theme = ExteriorUITheme.Current;
            Assert.IsNotNull(theme);
            GameObject root = new GameObject("ExteriorUIButtonTest", typeof(RectTransform), typeof(Image), typeof(Button));
            GameObject labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(root.transform, false);
            Text label = labelObject.GetComponent<Text>();
            label.color = Color.white;
            Button button = root.GetComponent<Button>();
            bool invoked = false;
            button.onClick.AddListener(() => invoked = true);
            try
            {
                theme.ApplyButton(button, ExteriorUIButtonStyle.Action);
                button.onClick.Invoke();
                Assert.IsTrue(invoked, "Aplicar el tema no debe reemplazar la funcionalidad del botón.");
                Assert.AreEqual(Selectable.Transition.SpriteSwap, button.transition);
                Assert.AreEqual(ExteriorUITheme.Ink, label.color);
                Assert.AreEqual(theme.actionButton.normal, root.GetComponent<Image>().sprite);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void T5_ExternalMenuIntegration_DoesNotReferencePhoneArt()
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string[] files =
            {
                "Assets/_Projet/Scripts/UI/CookStationUI.cs",
                "Assets/_Projet/Scripts/Discovery/RecipeExperimentUI.cs",
                "Assets/_Projet/Scripts/UI/OrderBoardInitializer.cs",
                "Assets/_Projet/Scripts/UI/ExteriorUITheme.cs",
                "Assets/_Projet/Editor/ExteriorUIThemeBuilder.cs"
            };
            foreach (string relativePath in files)
            {
                string source = File.ReadAllText(Path.Combine(projectRoot, relativePath));
                StringAssert.DoesNotContain("UI/Phone/", source, relativePath);
            }
        }
    }
}
#endif
