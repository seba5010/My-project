#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.UI;
using VillaDelChef.URBAN;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_GUIA_CIUDAD")]
    public sealed class GuiaCiudadEditModeTests
    {
        private CityAccessConfig _config;
        private GameObject _phoneGo;

        [SetUp]
        public void SetUp()
        {
            GuiaCiudad.ReiniciarParaPruebas();
            GuiaCiudad.AsegurarInicializado();
            _config = ScriptableObject.CreateInstance<CityAccessConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            GuiaCiudad.CancelarGuia();
            GuiaCiudad.ReiniciarParaPruebas();
            CityAccessConfig.ClearOverrideForTests();

            if (_config != null)
            {
                Object.DestroyImmediate(_config);
                _config = null;
            }

            if (_phoneGo != null)
            {
                _phoneGo.SetActive(false);
                Object.DestroyImmediate(_phoneGo);
                _phoneGo = null;
            }

            GameObject canvasRoot = GameObject.Find("PhoneCanvas_Root");
            if (canvasRoot != null)
            {
                canvasRoot.SetActive(false);
                Object.DestroyImmediate(canvasRoot);
            }
        }

        [Test]
        public void TodosLosPuntosVicSonAlcanzablesDesdeElRestaurante()
        {
            GuiaCiudad.DestinoCiudad rest = GuiaCiudad.BuscarDestino(GuiaCiudad.IdRestaurante);
            Assert.IsNotNull(rest, "Debe existir el destino restaurante.");

            int vicCount = 0;
            IReadOnlyList<GuiaCiudad.DestinoCiudad> destinos = GuiaCiudad.Destinos;
            for (int i = 0; i < destinos.Count; i++)
            {
                GuiaCiudad.DestinoCiudad d = destinos[i];
                if (d == null || !d.Id.StartsWith("VIC-", StringComparison.OrdinalIgnoreCase)) continue;
                vicCount++;

                List<Vector2> ruta = GuiaCiudad.CalcularRuta(rest.PuertaMundo, d.PuertaMundo);
                Assert.IsNotNull(ruta, $"Ruta nula hacia {d.Id}.");
                Assert.GreaterOrEqual(ruta.Count, 2, $"Ruta insuficiente hacia {d.Id}.");
                Assert.LessOrEqual(Vector2.Distance(ruta[ruta.Count - 1], d.PuertaMundo), 0.5f,
                    $"La ruta hacia {d.Id} no termina en su puerta.");
            }

            Assert.AreEqual(45, vicCount, "Deben validarse los 45 puntos VIC.");
        }

        [Test]
        public void RutaNoCruzaManzanas()
        {
            GuiaCiudad.DestinoCiudad rest = GuiaCiudad.BuscarDestino(GuiaCiudad.IdRestaurante);
            GuiaCiudad.DestinoCiudad torreBauer = GuiaCiudad.BuscarDestino("VIC-001");
            GuiaCiudad.DestinoCiudad banco = GuiaCiudad.BuscarDestino("VIC-021");
            Assert.IsNotNull(rest);
            Assert.IsNotNull(torreBauer);
            Assert.IsNotNull(banco);

            AssertRutaSinManzanas(GuiaCiudad.CalcularRuta(rest.PuertaMundo, torreBauer.PuertaMundo), "Restaurante -> VIC-001");
            AssertRutaSinManzanas(GuiaCiudad.CalcularRuta(rest.PuertaMundo, banco.PuertaMundo), "Restaurante -> VIC-021");
        }

        private static void AssertRutaSinManzanas(List<Vector2> ruta, string label)
        {
            Assert.GreaterOrEqual(ruta.Count, 2, $"Ruta vacia para {label}.");
            for (int i = 0; i < ruta.Count - 1; i++)
            {
                Assert.IsFalse(GuiaCiudad.SegmentoCruzaManzana(ruta[i], ruta[i + 1]),
                    $"El tramo {i} ({ruta[i]} -> {ruta[i + 1]}) de {label} cruza una manzana o la plaza.");
            }
        }

        [Test]
        public void DesvioMayorA8CasillasRecalculaRuta()
        {
            Assert.IsTrue(GuiaCiudad.ActivarGuia("VIC-021", new Vector2(56f, -5.6f)));
            Assert.IsTrue(GuiaCiudad.GuiaActiva);

            // Desvio > 8 casillas hacia el norte (calle Gabriela Mistral)
            Vector2 posDesviada = new Vector2(56f, 54.5f);
            bool recalculoDisparado = false;
            void Handler() => recalculoDisparado = true;
            GuiaCiudad.OnGuiaActualizada += Handler;
            try
            {
                bool llego = GuiaCiudad.ActualizarProgreso(posDesviada, "Ciudad_Base");
                Assert.IsFalse(llego);
                Assert.IsTrue(recalculoDisparado, "Al desviarse > 8 casillas debe recalcular la ruta.");
                Assert.LessOrEqual(Vector2.Distance(GuiaCiudad.RutaActual[0], posDesviada), 0.5f,
                    "La ruta recalculada debe arrancar desde la nueva posicion del jugador.");
            }
            finally
            {
                GuiaCiudad.OnGuiaActualizada -= Handler;
            }
        }

        [Test]
        public void LlegadaMenorA3CasillasApagaLaGuia()
        {
            GuiaCiudad.DestinoCiudad banco = GuiaCiudad.BuscarDestino("VIC-021");
            Assert.IsNotNull(banco);
            Assert.IsTrue(GuiaCiudad.ActivarGuia(banco, new Vector2(56f, -5.6f)));

            GuiaCiudad.DestinoCiudad alcanzado = null;
            void Handler(GuiaCiudad.DestinoCiudad d) => alcanzado = d;
            GuiaCiudad.OnDestinoAlcanzado += Handler;
            try
            {
                Vector2 cercaPuerta = banco.PuertaMundo + new Vector2(1.5f, 0f);
                bool llego = GuiaCiudad.ActualizarProgreso(cercaPuerta, "Ciudad_Base");
                Assert.IsTrue(llego, "A menos de 3 casillas debe reportar llegada.");
                Assert.IsFalse(GuiaCiudad.GuiaActiva, "Al llegar la guia debe apagarse sola.");
                Assert.IsNotNull(alcanzado);
                Assert.AreEqual("VIC-021", alcanzado.Id);
            }
            finally
            {
                GuiaCiudad.OnDestinoAlcanzado -= Handler;
            }
        }

        [Test]
        public void MapaCreaPinesParaTodosLosPuntosDelCentroSinEscenasCargadas()
        {
            _config.mode = CityAccessMode.Abierta;
            CityAccessConfig.SetOverrideForTests(_config);

            _phoneGo = new GameObject("Phone_GuiaMap_Test");
            var phone = _phoneGo.AddComponent<PhoneUIController>();

            // Zoom alto para separar clusters y verificar los 47 pines individuales del centro
            FieldInfo zoomField = typeof(PhoneUIController).GetField("_mapZoom", BindingFlags.Instance | BindingFlags.NonPublic);
            FieldInfo openedOnceField = typeof(PhoneUIController).GetField("_mapOpenedOnce", BindingFlags.Instance | BindingFlags.NonPublic);
            zoomField?.SetValue(phone, 3.0f);
            openedOnceField?.SetValue(phone, true);

            phone.ShowMapa();

            Assert.AreEqual(49, phone.MapRenderedPoiCount, "Debe contar todos los puntos del centro sin escenas cargadas.");

            GameObject canvasRoot = GameObject.Find("PhoneCanvas_Root");
            Assert.IsNotNull(canvasRoot);
            int pinCount = 0;
            foreach (Transform t in canvasRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t != null && t.name.StartsWith("POI_", StringComparison.Ordinal))
                    pinCount++;
            }
            Assert.AreEqual(49, pinCount, "Con zoom acercado deben existir los 49 pines individuales en el viewport.");
        }

        [Test]
        public void MapaYGuiaSinImageConSpriteNullVisible_R27()
        {
            _config.mode = CityAccessMode.Abierta;
            CityAccessConfig.SetOverrideForTests(_config);

            _phoneGo = new GameObject("Phone_R27_Test");
            var phone = _phoneGo.AddComponent<PhoneUIController>();
            phone.ShowMapa();

            GameObject canvasRoot = GameObject.Find("PhoneCanvas_Root");
            Assert.IsNotNull(canvasRoot);
            foreach (Image img in canvasRoot.GetComponentsInChildren<Image>(true))
            {
                if (img == null || !img.enabled || !img.gameObject.activeInHierarchy) continue;
                Assert.IsNotNull(img.sprite, $"R27: Image visible '{img.gameObject.name}' en Mapa tiene sprite null.");
            }
        }

        [Test]
        public void ConCiudadBloqueada_BotonLlevameAhiEstaApagado()
        {
            _config.mode = CityAccessMode.Bloqueada;
            CityAccessConfig.SetOverrideForTests(_config);

            _phoneGo = new GameObject("Phone_BlockedBtn_Test");
            var phone = _phoneGo.AddComponent<PhoneUIController>();
            phone.ShowMapa();

            GameObject canvasRoot = GameObject.Find("PhoneCanvas_Root");
            Assert.IsNotNull(canvasRoot);

            Button dirBtn = null;
            foreach (Button b in canvasRoot.GetComponentsInChildren<Button>(true))
            {
                if (b != null && b.gameObject.name.StartsWith("DirRow_", StringComparison.Ordinal))
                {
                    dirBtn = b;
                    break;
                }
            }
            Assert.IsNotNull(dirBtn, "Debe existir una fila de directorio en vista previa.");
            dirBtn.onClick.Invoke();

            Button llevameBtn = null;
            foreach (Button b in canvasRoot.GetComponentsInChildren<Button>(true))
            {
                if (b != null && b.gameObject.name == "BtnLlevameAhi")
                {
                    llevameBtn = b;
                    break;
                }
            }
            Assert.IsNotNull(llevameBtn, "Debe existir el boton BtnLlevameAhi en la ficha.");
            Assert.IsFalse(llevameBtn.interactable, "Con ciudad bloqueada el boton Llevame ahi debe estar apagado.");
        }

        [Test]
        public void RestauranteABancoPatito_DirectoPorVereda_SinRetrocederAlOeste()
        {
            Vector2 origen = new Vector2(56f, -5.5f);
            GuiaCiudad.DestinoCiudad banco = GuiaCiudad.BuscarDestino("VIC-021");
            Assert.IsNotNull(banco, "Debe existir VIC-021 (Banco Patito).");

            List<Vector2> ruta = GuiaCiudad.CalcularRuta(origen, banco.PuertaMundo);
            AssertRutaSinManzanas(ruta, "Restaurante -> Banco Patito");

            float largo = GuiaCiudad.CalcularDistanciaRuta(ruta);
            float manhattan = Mathf.Abs(banco.PuertaMundo.x - origen.x) + Mathf.Abs(banco.PuertaMundo.y - origen.y);
            // La puerta del banco mira al paseo del sur: hay que rodear la hilera de locales por un pasaje.
            Assert.Less(largo, 1.7f * manhattan,
                $"Ruta restaurante->banco demasiado larga: {largo:F2} vs 1.7*Manhattan={1.7f * manhattan:F2}.");

            for (int i = 0; i < ruta.Count; i++)
            {
                // el pasaje para rodear la hilera pasa por X=49
                Assert.GreaterOrEqual(ruta[i].x, 48f,
                    $"Waypoint {i} ({ruta[i]}) retrocede al oeste de X=48.");
            }
        }

        [Test]
        public void VeinteParesAlAzar_LargoDentroDeCotaManhattan()
        {
            IReadOnlyList<GuiaCiudad.DestinoCiudad> destinos = GuiaCiudad.Destinos;
            Assert.GreaterOrEqual(destinos.Count, 10, "Debe haber suficientes destinos.");

            var rng = new System.Random(20261226);
            for (int k = 0; k < 20; k++)
            {
                GuiaCiudad.DestinoCiudad a = destinos[rng.Next(destinos.Count)];
                GuiaCiudad.DestinoCiudad b = destinos[rng.Next(destinos.Count)];
                if (a == b) b = destinos[(rng.Next(1, destinos.Count) + k) % destinos.Count];

                List<Vector2> ruta = GuiaCiudad.CalcularRuta(a.PuertaMundo, b.PuertaMundo);
                Assert.IsNotNull(ruta);
                Assert.GreaterOrEqual(ruta.Count, 2);

                float largo = GuiaCiudad.CalcularDistanciaRuta(ruta);
                float manhattan = Mathf.Abs(b.PuertaMundo.x - a.PuertaMundo.x) + Mathf.Abs(b.PuertaMundo.y - a.PuertaMundo.y);
                Assert.LessOrEqual(largo, 1.6f * manhattan + 12f,
                    $"Par {k} ({a.Id} -> {b.Id}): largo={largo:F2} > 1.6*Manhattan+12={(1.6f * manhattan + 12f):F2}.");
            }
        }
    }
}
#endif
