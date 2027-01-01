#if UNITY_EDITOR
using System;
using System.Reflection;
using System.Text;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.UI;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// LANZ (solo restaurante): la app Mapa pertenece a la ciudad y no debe exponerse
    /// mientras CityAccessConfig mantenga la ciudad bloqueada.
    /// </summary>
    [Category("LANZAMIENTO")]
    public class MapaLanzamientoEditModeTests
    {
        private CityAccessConfig config;
        private GameObject phoneGo;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<CityAccessConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            CityAccessConfig.ClearOverrideForTests();

            if (config != null)
            {
                Object.DestroyImmediate(config);
                config = null;
            }

            if (phoneGo != null)
            {
                phoneGo.SetActive(false);
                Object.DestroyImmediate(phoneGo);
                phoneGo = null;
            }

            GameObject canvasRoot = GameObject.Find("PhoneCanvas_Root");
            if (canvasRoot != null)
            {
                canvasRoot.SetActive(false);
                Object.DestroyImmediate(canvasRoot);
            }
        }

        [Test]
        public void ShowMapa_WhenCityBlocked_ShowsPreviewModeWithDisabledGuideButton_AndCityRemainsBlocked()
        {
            config.mode = CityAccessMode.Bloqueada;
            CityAccessConfig.SetOverrideForTests(config);

            phoneGo = new GameObject("Phone_MapLaunch_Test");
            var phone = phoneGo.AddComponent<PhoneUIController>();

            phone.ShowMapa();

            // Modo vista previa: muestra el mapa completo, pero la ciudad sigue bloqueada para entrar.
            Assert.IsFalse(CityAccessConfig.IsCityAccessAllowed(out _), "La ciudad debe seguir bloqueada para entrar.");
            Assert.IsTrue(System.Array.Exists(UnityEngine.GameObject.Find("PhoneCanvas_Root").GetComponentsInChildren<UnityEngine.UI.RawImage>(true),
                img => img.name == "MapPhoto" && img.texture != null), "Falta la foto del mapa.");
            Assert.AreEqual(0, phone.MapRenderedRoadSegmentCount, "El mapa nuevo no dibuja calles vectoriales de documento; solo la ruta activa.");
            Assert.AreEqual(49, phone.MapRenderedPoiCount, "En vista previa debe renderizar los 49 POIs del centro.");

            string allText = CollectAllText(phoneGo);
            StringAssert.Contains("La ciudad se abrirá más adelante", allText);
            StringAssert.DoesNotContain("OSM", allText, "No debe exponer texto técnico OSM al jugador.");
            StringAssert.DoesNotContain("Y = 21", allText, "No debe exponer la coordenada interna Y = 21.");

            // Verificar que el boton "Llevame ahi" queda apagado al seleccionar un punto en modo vista previa.
            GameObject canvasRoot = GameObject.Find("PhoneCanvas_Root");
            Assert.IsNotNull(canvasRoot);
            Button poiBtn = null;
            foreach (Button b in canvasRoot.GetComponentsInChildren<Button>(true))
            {
                if (b != null && (b.gameObject.name.StartsWith("POI_") || b.gameObject.name.StartsWith("DirRow_")))
                {
                    poiBtn = b;
                    break;
                }
            }
            Assert.IsNotNull(poiBtn, "Debe existir al menos un pin o fila para abrir la ficha en vista previa.");
            poiBtn.onClick.Invoke();

            Transform btnLlevame = canvasRoot.transform.Find("SlidingSmartphone/ScreenArea") != null
                ? FindChildRecursive(canvasRoot.transform, "BtnLlevameAhi")
                : null;
            Assert.IsNotNull(btnLlevame, "Debe mostrarse el boton Llevame ahi en la ficha.");
            Button guideBtn = btnLlevame.GetComponent<Button>();
            Assert.IsNotNull(guideBtn);
            Assert.IsFalse(guideBtn.interactable, "Con la ciudad bloqueada el boton Llevame ahi debe estar apagado.");
        }

        private static Transform FindChildRecursive(Transform root, string exactName)
        {
            if (root == null) return null;
            if (root.name == exactName) return root;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform found = FindChildRecursive(root.GetChild(i), exactName);
                if (found != null) return found;
            }
            return null;
        }

        [Test]
        public void BuildQuickMapTab_WhenCityBlocked_TabIsHiddenEvenIfReactivated()
        {
            config.mode = CityAccessMode.Bloqueada;
            CityAccessConfig.SetOverrideForTests(config);

            phoneGo = new GameObject("Phone_MapLaunch_Test");
            var phone = phoneGo.AddComponent<PhoneUIController>();

            phone.EnsureUIBuilt();

            RectTransform mapTab = GetPrivateField<RectTransform>(phone, "mapTab");
            Assert.IsNotNull(mapTab, "BuildUI debe crear la pestaña rápida del mapa.");
            Assert.IsFalse(mapTab.gameObject.activeSelf, "La pestaña MAPA debe estar oculta mientras la ciudad esté bloqueada.");

            // Simula el toggle externo de PhoneUIController.cs: la pestaña no debe reaparecer en lanzamiento.
            mapTab.gameObject.SetActive(true);
            // En EditMode OnEnable puede no dispararse en esta ruta de reactivación; se invoca el guard explícitamente.
            InvokePrivateOnEnableGuard(mapTab);
            Assert.IsFalse(mapTab.gameObject.activeSelf, "La pestaña MAPA debe auto-ocultarse si código externo intenta reactivarla con la ciudad bloqueada.");
        }

        [Test]
        public void ShowMapa_WhenCityAllowed_RendersMapWithoutTechnicalOsmOrInternalCoordinate()
        {
            config.mode = CityAccessMode.Abierta;
            CityAccessConfig.SetOverrideForTests(config);

            phoneGo = new GameObject("Phone_MapLaunch_Test");
            var phone = phoneGo.AddComponent<PhoneUIController>();

            phone.ShowMapa();

            Assert.IsTrue(System.Array.Exists(UnityEngine.GameObject.Find("PhoneCanvas_Root").GetComponentsInChildren<UnityEngine.UI.RawImage>(true),
                img => img.name == "MapPhoto" && img.texture != null), "Falta la foto del mapa.");
            Assert.AreEqual(0, phone.MapRenderedRoadSegmentCount,
                $"El mapa nuevo no dibuja calles vectoriales de documento (actual={phone.MapRenderedRoadSegmentCount}).");
            Assert.AreEqual(49, phone.MapRenderedPoiCount,
                $"Con ciudad habilitada el mapa debe renderizar los 49 POIs (actual={phone.MapRenderedPoiCount}).");

            string allText = CollectAllText(phoneGo);
            StringAssert.DoesNotContain("OSM", allText, "El mapa no debe mostrar texto técnico OSM.");
            StringAssert.DoesNotContain("Y = 21", allText, "El mapa no debe mostrar la coordenada interna Y = 21.");
            StringAssert.DoesNotContain("El mapa de la ciudad estará disponible próximamente.", allText);
        }

        private static string CollectAllText(GameObject root)
        {
            // Incluye textos bajo PhoneCanvas_Root (la UI del teléfono se construye bajo un canvas propio).
            var sb = new StringBuilder();
            CollectTextFromRoot(root, sb);

            GameObject canvasRoot = GameObject.Find("PhoneCanvas_Root");
            if (canvasRoot != null && canvasRoot != root)
                CollectTextFromRoot(canvasRoot, sb);

            return sb.ToString();
        }

        private static void CollectTextFromRoot(GameObject root, StringBuilder sb)
        {
            if (root == null) return;
            Text[] texts = root.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Text t = texts[i];
                if (t != null && !string.IsNullOrEmpty(t.text))
                    sb.AppendLine(t.text);
            }
        }

        private static void InvokePrivateOnEnableGuard(RectTransform mapTab)
        {
            MonoBehaviour[] behaviours = mapTab.GetComponents<MonoBehaviour>();
            for (int i = 0; i < behaviours.Length; i++)
            {
                MonoBehaviour mb = behaviours[i];
                if (mb != null && mb.GetType().Name == "CityGateTabVisibility")
                {
                    MethodInfo onEnable = mb.GetType().GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic);
                    Assert.IsNotNull(onEnable, "CityGateTabVisibility debe exponer OnEnable para el guard de ciudad.");
                    onEnable.Invoke(mb, null);
                    return;
                }
            }

            Assert.Fail("No se encontró CityGateTabVisibility en mapTab.");
        }

        private static T GetPrivateField<T>(object target, string fieldName) where T : class
        {
            for (Type type = target.GetType(); type != null; type = type.BaseType)
            {
                FieldInfo field = type.GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (field != null)
                    return field.GetValue(target) as T;
            }

            Assert.Fail($"No se encontró el campo privado '{fieldName}' en {target.GetType().Name}.");
            return null;
        }
    }
}
#endif
