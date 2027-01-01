#if UNITY_EDITOR
using System;
using System.IO;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Casino;
using VillaDelChef.Economy;
using VillaDelChef.Pool;
using VillaDelChef.Save;
using VillaDelChef.UI.Casino;
using VillaDelChef.UI.Pool;

namespace VillaDelChef.EditorTests
{
    /// <summary>Marcos y paneles del casino, el pool y la tienda de tacos.</summary>
    [Category("VDC_CASINO")]
    public sealed class MarcosMinijuegosEditModeTests
    {
        private const string Carpeta = "UI/Casino/";

        private Scene _testScene;
        private string _tempDir;

        [SetUp]
        public void SetUp()
        {
            EditModeSceneTestUtil.EnsureAdditiveSceneCreationAllowed("MarcosMinijuegosEditModeTests");
            _testScene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Additive);
            SceneManager.SetActiveScene(_testScene);

            _tempDir = Path.Combine(Path.GetTempPath(), "vdc_marcos_tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_tempDir);
            CasinoLimites.UsarParaPruebas(new CasinoLimites(Path.Combine(_tempDir, "casino.json")));
            PoolRegistro.UsarParaPruebas(new PoolRegistro(Path.Combine(_tempDir, "pool.json")));

            var saveGo = new GameObject("SaveManager_Test");
            SceneManager.MoveGameObjectToScene(saveGo, _testScene);
            var save = saveGo.AddComponent<SaveManager>();
            save.CurrentSave = new SaveData { currentDay = 1, coins = 100000, selectedPlayerCharacterID = "camilo" };

            var ecoGo = new GameObject("EconomyManager_Test");
            SceneManager.MoveGameObjectToScene(ecoGo, _testScene);
            ecoGo.AddComponent<EconomyManager>().RestoreCoinsSnapshot(100000);
        }

        [TearDown]
        public void TearDown()
        {
            if (JuntaYGanaUI.Activa != null) JuntaYGanaUI.Activa.Cerrar();
            if (TragamonedasUI.Activa != null) TragamonedasUI.Activa.Cerrar();
            if (SuperPichangaUI.Activa != null) SuperPichangaUI.Activa.Cerrar();
            if (PoolUI.Activa != null) PoolUI.Activa.Cerrar();
            if (TiendaTacosUI.Activa != null) TiendaTacosUI.Activa.Cerrar();
            CasinoLimites.UsarParaPruebas(null);
            PoolRegistro.UsarParaPruebas(null);

            if (_testScene.IsValid() && _testScene.isLoaded)
                EditorSceneManager.CloseScene(_testScene, true);

            try
            {
                if (!string.IsNullOrEmpty(_tempDir) && Directory.Exists(_tempDir))
                    Directory.Delete(_tempDir, true);
            }
            catch (Exception) { }
        }

        // Bordes en el orden de Unity: izquierda, abajo, derecha, arriba.
        [TestCase("panel_casino_9slice", 54, 54, 54, 54)]
        [TestCase("panel_pool_9slice", 54, 54, 54, 54)]
        [TestCase("marco_tablero_9slice", 54, 54, 54, 54)]
        [TestCase("barra_superior_9slice", 46, 14, 46, 13)]
        [TestCase("caja_madera_9slice", 22, 22, 22, 22)]
        [TestCase("caja_papel_9slice", 14, 14, 14, 14)]
        [TestCase("surco_9slice", 14, 6, 14, 6)]
        [TestCase("casilla_junta", 0, 0, 0, 0)]
        [TestCase("remate_tablero", 0, 0, 0, 0)]
        [TestCase("remate_panel_casino", 0, 0, 0, 0)]
        [TestCase("remate_panel_pool", 0, 0, 0, 0)]
        public void Pieza_CargaConSusBordes(string nombre, int izq, int abajo, int der, int arriba)
        {
            var sp = Resources.Load<Sprite>(Carpeta + nombre);
            Assert.IsNotNull(sp, nombre);
            Assert.AreEqual(new Vector4(izq, abajo, der, arriba), sp.border, nombre);
            Assert.AreEqual(33.333f, sp.pixelsPerUnit, 0.001f, nombre);
            Assert.AreEqual(FilterMode.Point, sp.texture.filterMode, nombre);
        }

        [Test]
        public void JuntaYGana_NingunPanelQuedaMasChicoQueSusBordes()
        {
            JuntaYGanaUI.Abrir();
            // barra, tablero, panel y surco
            Assert.AreEqual(4, RevisarMarcos(GameObject.Find("JuntaYGana_Canvas")));
        }

        [Test]
        public void Pool_NingunPanelQuedaMasChicoQueSusBordes()
        {
            PoolUI.Abrir();
            // 7 paneles, caja del rival, apuesta, lista Wi-Fi y placa de estado
            Assert.AreEqual(11, RevisarMarcos(GameObject.Find("Pool_Canvas")));
        }

        [Test]
        public void TiendaTacos_NingunPanelQuedaMasChicoQueSusBordes()
        {
            TiendaTacosUI.Abrir();
            // panel, confirmación y tres filas
            Assert.AreEqual(5, RevisarMarcos(GameObject.Find("TiendaTacos_Canvas")));
        }

        [Test]
        public void Tragamonedas_NingunPanelQuedaMasChicoQueSusBordes()
        {
            TragamonedasUI.Abrir().AbrirPremios();
            // barra, visor y tabla de premios
            Assert.AreEqual(3, RevisarMarcos(GameObject.Find("Tragamonedas_Canvas")));
        }

        [Test]
        public void SuperPichanga_PremiosConMarcoYEmpujarEnSuLugar()
        {
            SuperPichangaUI.Abrir().AbrirPremios();
            var canvas = GameObject.Find("SuperPichanga_Canvas");
            Assert.AreEqual(1, RevisarMarcos(canvas));

            RectTransform empujar = null;
            foreach (var rt in canvas.GetComponentsInChildren<RectTransform>(true))
                if (rt.name == "BtnEmpujar") empujar = rt;
            Assert.IsNotNull(empujar);
            Assert.AreEqual(new Vector2(1800f, -786f), empujar.anchoredPosition);
            Assert.AreEqual(new Vector2(120f, 90f), empujar.sizeDelta);
        }

        private static int RevisarMarcos(GameObject canvas)
        {
            Assert.IsNotNull(canvas, "No se encontró el canvas de la ventana.");
            int revisados = 0;
            foreach (var img in canvas.GetComponentsInChildren<Image>(true))
            {
                var sp = img.sprite;
                if (img.name == "Remate") Assert.IsFalse(img.raycastTarget, "El copete no debe tapar toques.");
                if (sp == null || !sp.name.EndsWith("_9slice") || Resources.Load<Sprite>(Carpeta + sp.name) != sp)
                    continue;

                Vector4 b = sp.border;
                float unidades = 100f / sp.pixelsPerUnit;
                Vector2 medida = img.rectTransform.sizeDelta;
                Assert.AreEqual(Image.Type.Sliced, img.type, img.name);
                Assert.AreEqual(1f, img.pixelsPerUnitMultiplier, 0.001f, img.name);
                Assert.GreaterOrEqual(medida.x + 0.01f, (b.x + b.z) * unidades, img.name + ": angosto para " + sp.name);
                Assert.GreaterOrEqual(medida.y + 0.01f, (b.y + b.w) * unidades, img.name + ": bajo para " + sp.name);
                revisados++;
            }
            return revisados;
        }
    }
}
#endif
