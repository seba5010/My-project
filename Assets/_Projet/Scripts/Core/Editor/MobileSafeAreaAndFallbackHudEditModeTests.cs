#if UNITY_EDITOR
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Cobertura EditMode de los fixes móviles L4-12 (F1/F2):
    /// - F1: los controles táctiles deben quedar dentro del contenedor SafeAreaFitter.
    /// - F2: los botones fallback del HUD deben tener >= 44 px de alto.
    /// </summary>
    [TestFixture]
    [Category("VDC_L4_12_MOBILE")]
    public class MobileSafeAreaAndFallbackHudEditModeTests
    {
        private readonly List<GameObject> spawned = new List<GameObject>();
        private bool previousSimulateMobile;

        [SetUp]
        public void SetUp()
        {
            previousSimulateMobile = MobileTouchControlsUI.simulateMobileInEditor;
            MobileTouchControlsUI.simulateMobileInEditor = false;
            spawned.Clear();
            DeleteTouchPrefs();
        }

        [TearDown]
        public void TearDown()
        {
            MobileTouchControlsUI.simulateMobileInEditor = previousSimulateMobile;
            SetStaticProperty(typeof(MobileTouchControlsUI), "Instance", null);

            for (int i = 0; i < spawned.Count; i++)
            {
                if (spawned[i] != null) Object.DestroyImmediate(spawned[i]);
            }
            spawned.Clear();
            DeleteTouchPrefs();
        }

        [Test]
        public void F1_EnsureInstalled_ParentsControlsInsideSafeAreaContainer()
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;

            GameObject canvasGo = Track(new GameObject("Canvas", typeof(RectTransform), typeof(Canvas)));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            GameObject safeGo = Track(new GameObject("SafeAreaContainer", typeof(RectTransform), typeof(SafeAreaFitter)));
            safeGo.transform.SetParent(canvasGo.transform, false);

            MobileTouchControlsUI controls = MobileTouchControlsUI.EnsureInstalled(canvas);

            Assert.IsNotNull(controls, "En móvil simulado deben instalarse los controles táctiles.");
            Assert.AreSame(safeGo.transform, controls.transform.parent,
                "F1: los controles táctiles deben quedar dentro del SafeAreaContainer.");
            Assert.IsNull(controls.GetComponent<SafeAreaFitter>(),
                "F1: no debe duplicar SafeAreaFitter cuando ya existe contenedor seguro.");

            RectTransform rect = controls.GetComponent<RectTransform>();
            Assert.AreEqual(Vector2.zero, rect.anchorMin);
            Assert.AreEqual(Vector2.one, rect.anchorMax);
            Assert.AreEqual(Vector2.zero, rect.offsetMin);
            Assert.AreEqual(Vector2.zero, rect.offsetMax);
        }

        [Test]
        public void F1_EnsureInstalled_WithoutSafeAreaContainer_AddsSafeAreaFitterToRoot()
        {
            MobileTouchControlsUI.simulateMobileInEditor = true;

            GameObject canvasGo = Track(new GameObject("Canvas", typeof(RectTransform), typeof(Canvas)));
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;

            MobileTouchControlsUI controls = MobileTouchControlsUI.EnsureInstalled(canvas);

            Assert.IsNotNull(controls, "En móvil simulado deben instalarse los controles táctiles.");
            Assert.AreSame(canvasGo.transform, controls.transform.parent,
                "Sin SafeAreaContainer, el root se instala bajo el canvas.");
            Assert.IsNotNull(controls.GetComponent<SafeAreaFitter>(),
                "F1: sin contenedor seguro, el root debe auto-ajustarse con SafeAreaFitter.");
        }

        [Test]
        public void F2_FallbackHudButtons_AreAtLeast44PxHigh()
        {
            GameObject canvasGo = Track(new GameObject("Canvas", typeof(RectTransform), typeof(Canvas)));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            GameObject hudGo = Track(new GameObject("HUD", typeof(RectTransform)));
            hudGo.transform.SetParent(canvasGo.transform, false);
            HUDController hud = hudGo.AddComponent<HUDController>();

            InvokePrivateMethod(hud, "CreateFallbackOpenCloseButton");
            InvokePrivateMethod(hud, "CreateFallbackStaffButton");
            InvokePrivateMethod(hud, "CreateFallbackMasteryButton");

            AssertButtonMinHeight(canvasGo.transform, "Btn_OpenCloseRestaurant", 44f);
            AssertButtonMinHeight(canvasGo.transform, "Btn_StaffMenu", 44f);
            AssertButtonMinHeight(canvasGo.transform, "Btn_RecipeMastery", 44f);
        }

        private static void AssertButtonMinHeight(Transform parent, string name, float minHeight)
        {
            Transform button = parent.Find(name);
            Assert.IsNotNull(button, $"Debe existir el botón fallback '{name}'.");
            RectTransform rect = button as RectTransform;
            Assert.IsNotNull(rect, $"'{name}' debe tener RectTransform.");
            Assert.GreaterOrEqual(rect.sizeDelta.y, minHeight,
                $"F2: '{name}' debe tener al menos {minHeight}px de alto.");
        }

        private GameObject Track(GameObject go)
        {
            spawned.Add(go);
            return go;
        }

        private static object InvokePrivateMethod(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"Método '{methodName}' no encontrado en {target.GetType().Name}.");
            return method.Invoke(target, args);
        }

        private static void SetStaticProperty(System.Type type, string propertyName, object value)
        {
            PropertyInfo property = type.GetProperty(propertyName,
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (property != null && property.CanWrite)
            {
                property.SetValue(null, value);
                return;
            }

            FieldInfo field = type.GetField(propertyName,
                BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(null, value);
        }

        private static void DeleteTouchPrefs()
        {
            PlayerPrefs.DeleteKey("TouchPad_Opacity");
            PlayerPrefs.DeleteKey("TouchPad_PosX");
            PlayerPrefs.DeleteKey("TouchPad_PosY");
            PlayerPrefs.DeleteKey("TouchPad_IsFloating");
        }
    }
}
#endif
