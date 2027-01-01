#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.UI;
using VillaDelChef.URBAN;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    [Category("LANZAMIENTO")]
    public class MapaFotoCiudadEditModeTests
    {
        private CityAccessConfig config;
        private GameObject phoneGo;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<CityAccessConfig>();
            config.mode = CityAccessMode.Abierta;
            CityAccessConfig.SetOverrideForTests(config);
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
        public void CoordenadasMundo_PlazaYEsquinasCentro_CaenDondeCorresponde()
        {
            RectInt lim = CiudadSecciones.LimitesCentro;

            Vector2 plaza = PhoneUIController.WorldToMapNorm(new Vector2(56f, 27f));
            Vector2 min = PhoneUIController.WorldToMapNorm(new Vector2(lim.xMin, lim.yMin));
            Vector2 max = PhoneUIController.WorldToMapNorm(new Vector2(lim.xMax, lim.yMax));
            Vector2 minXMaxY = PhoneUIController.WorldToMapNorm(new Vector2(lim.xMin, lim.yMax));
            Vector2 maxXMinY = PhoneUIController.WorldToMapNorm(new Vector2(lim.xMax, lim.yMin));

            Assert.AreEqual(0f, min.x, 0.001f, "Esquina min X debe quedar en 0.");
            Assert.AreEqual(0f, min.y, 0.001f, "Esquina min Y debe quedar en 0.");
            Assert.AreEqual(1f, max.x, 0.001f, "Esquina max X debe quedar en 1.");
            Assert.AreEqual(1f, max.y, 0.001f, "Esquina max Y debe quedar en 1.");
            Assert.AreEqual(0f, minXMaxY.x, 0.001f);
            Assert.AreEqual(1f, minXMaxY.y, 0.001f);
            Assert.AreEqual(1f, maxXMinY.x, 0.001f);
            Assert.AreEqual(0f, maxXMinY.y, 0.001f);

            float expectedPlazaX = (56f - lim.xMin) / (float)lim.width;
            float expectedPlazaY = (27f - lim.yMin) / (float)lim.height;
            Assert.AreEqual(expectedPlazaX, plaza.x, 0.001f, "Plaza X normalizada.");
            Assert.AreEqual(expectedPlazaY, plaza.y, 0.001f, "Plaza Y normalizada.");
        }

        [Test]
        public void Proporcion_SeMantieneEnRecuadroVerticalYHorizontal()
        {
            RectInt lim = CiudadSecciones.LimitesCentro;
            float spanX = lim.width;
            float spanY = lim.height;
            Vector2 pan = new Vector2(0.5f, 0.5f);
            Vector2 a = PhoneUIController.WorldToMapNorm(new Vector2(56f, 27f));
            Vector2 b = PhoneUIController.WorldToMapNorm(new Vector2(66f, 37f)); // +10 casillas en ambos ejes

            Vector2 aV = PhoneUIController.MapNormToAnchor(a, pan, 2f, 300f, 500f, spanX, spanY);
            Vector2 bV = PhoneUIController.MapNormToAnchor(b, pan, 2f, 300f, 500f, spanX, spanY);
            Vector2 aH = PhoneUIController.MapNormToAnchor(a, pan, 2f, 800f, 400f, spanX, spanY);
            Vector2 bH = PhoneUIController.MapNormToAnchor(b, pan, 2f, 800f, 400f, spanX, spanY);

            float dxV = Mathf.Abs((bV.x - aV.x) * 300f);
            float dyV = Mathf.Abs((bV.y - aV.y) * 500f);
            float dxH = Mathf.Abs((bH.x - aH.x) * 800f);
            float dyH = Mathf.Abs((bH.y - aH.y) * 400f);

            Assert.AreEqual(dxV, dyV, 0.5f, "En recuadro vertical una casilla debe medir igual en X e Y.");
            Assert.AreEqual(dxH, dyH, 0.5f, "En recuadro horizontal una casilla debe medir igual en X e Y.");
        }

        [Test]
        public void Zoom1_CabeCiudadEntera_Y_ArrastreNoSaleDeLaImagen()
        {
            RectInt lim = CiudadSecciones.LimitesCentro;
            float spanX = lim.width;
            float spanY = lim.height;

            Vector2 visibleVertical = PhoneUIController.VisibleNormSizeForViewport(1f, 300f, 500f, spanX, spanY);
            Vector2 visibleHorizontal = PhoneUIController.VisibleNormSizeForViewport(1f, 800f, 400f, spanX, spanY);

            Assert.GreaterOrEqual(visibleVertical.x, 0.99f, "Zoom 1 debe cubrir todo el ancho (o más por letterbox).");
            Assert.GreaterOrEqual(visibleVertical.y, 0.99f, "Zoom 1 debe cubrir todo el alto (o más por letterbox).");
            Assert.GreaterOrEqual(visibleHorizontal.x, 0.99f);
            Assert.GreaterOrEqual(visibleHorizontal.y, 0.99f);

            Vector2 panLejos = PhoneUIController.ClampPanForViewport(new Vector2(9f, -9f), 2f, 300f, 500f, spanX, spanY);
            Vector2 visible2 = PhoneUIController.VisibleNormSizeForViewport(2f, 300f, 500f, spanX, spanY);
            float halfW = visible2.x * 0.5f;
            Assert.Greater(visible2.y, 1f);
            Assert.AreEqual(0.5f, panLejos.y, 0.001f);
            float halfH = Mathf.Min(1f, visible2.y) * 0.5f;

            Assert.GreaterOrEqual(panLejos.x, halfW - 0.001f);
            Assert.LessOrEqual(panLejos.x, 1f - halfW + 0.001f);
            Assert.GreaterOrEqual(panLejos.y, halfH - 0.001f);
            Assert.LessOrEqual(panLejos.y, 1f - halfH + 0.001f);
        }

        [Test]
        public void AgrandarYSalir_DevuelveTamanoNormal()
        {
            phoneGo = new GameObject("Phone_MapPhoto_Test");
            var phone = phoneGo.AddComponent<PhoneUIController>();
            phone.EnsureUIBuilt();
            phone.OpenToView(PhoneUIController.View.Mapa);

            RectTransform panel = GetPrivateField<RectTransform>(phone, "panel");
            Assert.IsNotNull(panel, "Debe existir panel.");

            Vector2 normal = panel.sizeDelta;
            Assert.AreEqual(480f, normal.x, 1f, "Tamaño normal ancho.");
            Assert.AreEqual(960f, normal.y, 1f, "Tamaño normal alto.");

            phone.SetMapExpanded(true);
            Assert.AreEqual(960f, panel.sizeDelta.x, 1f, "Agrandar debe usar ancho horizontal.");
            Assert.AreEqual(640f, panel.sizeDelta.y, 1f, "Agrandar debe usar alto horizontal.");

            // Salir de pantalla del mapa vuelve a tamaño normal.
            phone.OpenToView(PhoneUIController.View.Inicio);
            Assert.AreEqual(480f, panel.sizeDelta.x, 1f, "Al salir del mapa vuelve ancho normal.");
            Assert.AreEqual(960f, panel.sizeDelta.y, 1f, "Al salir del mapa vuelve alto normal.");

            // Abrir mapa, agrandar y cerrar telefono también vuelve a normal.
            phone.OpenToView(PhoneUIController.View.Mapa);
            phone.SetMapExpanded(true);
            Assert.AreEqual(960f, panel.sizeDelta.x, 1f);
            phone.ForceClosePhone();
            Assert.AreEqual(480f, panel.sizeDelta.x, 1f, "Cerrar telefono debe volver a normal.");
            Assert.AreEqual(960f, panel.sizeDelta.y, 1f, "Cerrar telefono debe volver a normal.");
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
