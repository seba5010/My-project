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
        public void ShowMapa_WhenCityBlocked_ShowsNeutralComingSoonMessage_AndDoesNotRenderCity()
        {
            config.mode = CityAccessMode.Bloqueada;
            CityAccessConfig.SetOverrideForTests(config);

            phoneGo = new GameObject("Phone_MapLaunch_Test");
            var phone = phoneGo.AddComponent<PhoneUIController>();

            phone.ShowMapa();

            Assert.AreEqual(0, phone.MapRenderedPoiCount, "Con ciudad bloqueada no debe renderizar POIs del mapa.");
            Assert.AreEqual(0, phone.MapRenderedRoadSegmentCount, "Con ciudad bloqueada no debe renderizar calles del mapa.");

            string allText = CollectAllText(phoneGo);
            StringAssert.Contains("El mapa de la ciudad estará disponible próximamente.", allText);
            StringAssert.DoesNotContain("OSM", allText, "No debe exponer texto técnico OSM al jugador.");
            StringAssert.DoesNotContain("Y = 21", allText, "No debe exponer la coordenada interna Y = 21.");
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

            Assert.GreaterOrEqual(phone.MapRenderedRoadSegmentCount, 400,
                $"Con ciudad habilitada el mapa debe renderizar calles (actual={phone.MapRenderedRoadSegmentCount}).");
            Assert.AreEqual(45, phone.MapRenderedPoiCount,
                $"Con ciudad habilitada el mapa debe renderizar los 45 POIs (actual={phone.MapRenderedPoiCount}).");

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
