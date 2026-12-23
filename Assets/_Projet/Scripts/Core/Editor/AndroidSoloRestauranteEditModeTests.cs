#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.NPC;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTools
{
    [TestFixture]
    public class AndroidSoloRestauranteEditModeTests
    {
        private const BindingFlags StaticPrivate = BindingFlags.NonPublic | BindingFlags.Static;
        private static readonly FieldInfo LoadProbe;
        private static readonly PropertyInfo IsTransitioningProp;
        private static readonly PropertyInfo PendingEntryProp;
        private static readonly FieldInfo HasReturnField;
        private static readonly FieldInfo ReturnSceneField;
        private static readonly FieldInfo ReturnPosField;

        static AndroidSoloRestauranteEditModeTests()
        {
            LoadProbe = typeof(SceneAvailability).GetField("CanLoadForTests", StaticPrivate);
            Assert.IsNotNull(LoadProbe, "SceneAvailability.CanLoadForTests field not found");
            IsTransitioningProp = typeof(ShopTransitionManager).GetProperty("IsTransitioning", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(IsTransitioningProp, "ShopTransitionManager.IsTransitioning property not found");
            PendingEntryProp = typeof(ShopTransitionManager).GetProperty("PendingInteriorEntry", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(PendingEntryProp, "ShopTransitionManager.PendingInteriorEntry property not found");
            HasReturnField = typeof(ShopTransitionManager).GetField("_hasReturnPosition", StaticPrivate);
            Assert.IsNotNull(HasReturnField, "ShopTransitionManager._hasReturnPosition field not found");
            ReturnSceneField = typeof(ShopTransitionManager).GetField("_returnSceneName", StaticPrivate);
            Assert.IsNotNull(ReturnSceneField, "ShopTransitionManager._returnSceneName field not found");
            ReturnPosField = typeof(ShopTransitionManager).GetField("_returnPosition", StaticPrivate);
            Assert.IsNotNull(ReturnPosField, "ShopTransitionManager._returnPosition field not found");
        }

        private object previousProbe;
        private object previousIsTransitioning;
        private object previousPendingEntry;
        private object previousHasReturn;
        private object previousReturnScene;
        private object previousReturnPos;
        private string lastQuery;

        [SetUp]
        public void SetUp()
        {
            previousProbe = LoadProbe.GetValue(null);
            previousIsTransitioning = IsTransitioningProp.GetValue(null);
            previousPendingEntry = PendingEntryProp.GetValue(null);
            previousHasReturn = HasReturnField.GetValue(null);
            previousReturnScene = ReturnSceneField.GetValue(null);
            previousReturnPos = ReturnPosField.GetValue(null);
            lastQuery = null;
            LoadProbe.SetValue(null, new Func<string, bool>(scene =>
            {
                lastQuery = scene;
                return scene == "00_Boot" || scene == "01_MainMenu" || scene == "02_Restaurant";
            }));
        }

        [TearDown]
        public void TearDown()
        {
            LoadProbe.SetValue(null, previousProbe);
            IsTransitioningProp.SetValue(null, previousIsTransitioning);
            PendingEntryProp.SetValue(null, previousPendingEntry);
            HasReturnField.SetValue(null, previousHasReturn);
            ReturnSceneField.SetValue(null, previousReturnScene);
            ReturnPosField.SetValue(null, previousReturnPos);
        }

        [TestCase(false, "02_Restaurant")]
        [TestCase(true, "03_Prologue")]
        public void NuevaPartidaYContinuar_RespetanDisponibilidadDelPrologo(bool included, string expected)
        {
            if (included)
                LoadProbe.SetValue(null, new Func<string, bool>(s => s == "03_Prologue" || s == "02_Restaurant"));

            Assert.AreEqual(expected, SceneAvailability.GetInitialGameplayScene());
            var host = new GameObject("AndroidSolo_Save");
            host.SetActive(false); // Sin Awake ni acceso al archivo de guardado.
            try
            {
                var manager = host.AddComponent<SaveManager>();
                var data = new SaveData { hasStartedGame = true, prologueStep = 2 };
                manager.CurrentSave = data;
                Assert.AreEqual(expected, manager.GetTargetGameplayScene());
                Assert.IsFalse(data.prologueCompleted);
                Assert.AreEqual(2, data.prologueStep);

                data.prologueCompleted = true;
                Assert.AreEqual("02_Restaurant", manager.GetTargetGameplayScene());
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void CiudadAusente_NoPreparaSalida()
        {
            bool pending = ShopTransitionManager.HasReturnPosition;
            Vector3 position = ShopTransitionManager.ReturnPosition;
            Assert.IsFalse(ShopTransitionManager.ExitRestaurantToVicuna(new Vector3(53, 23, 0)));
            Assert.AreEqual("05_Vicuna", lastQuery);
            Assert.IsFalse(ShopTransitionManager.IsTransitioning);
            Assert.AreEqual(pending, ShopTransitionManager.HasReturnPosition);
            Assert.AreEqual(position, ShopTransitionManager.ReturnPosition);
        }

        [Test]
        public void TiendaAusente_NoCambiaTiendaNiRetorno()
        {
            string shop = ShopTransitionManager.CurrentShopID;
            bool pending = ShopTransitionManager.HasReturnPosition;
            Assert.IsFalse(ShopTransitionManager.EnterShop("test_shop", "Test", "test_npc", Vector3.up));
            Assert.AreEqual("04_ShopInterior", lastQuery);
            Assert.AreEqual(shop, ShopTransitionManager.CurrentShopID);
            Assert.AreEqual(pending, ShopTransitionManager.HasReturnPosition);
            Assert.IsFalse(ShopTransitionManager.IsTransitioning);
        }

        [TestCase("05_Vicuna", false, false)]
        [TestCase("04_ShopInterior", false, false)]
        [TestCase("02_Restaurant", false, true)]
        [TestCase("05_Vicuna", true, true)]
        [TestCase("04_ShopInterior", true, true)]
        public void RetornoPersistido_DescartaEscenasAusentesYConservaInterior(string scene, bool fullBuild, bool valid)
        {
            if (fullBuild)
                LoadProbe.SetValue(null, new Func<string, bool>(s =>
                    s == "02_Restaurant" || s == "04_ShopInterior" || s == "05_Vicuna"));

            // Simular un arranque en frío sin tocar la partida ni perder preferencias previas.
            var type = typeof(ShopTransitionManager);
            var cachedScene = type.GetField("_returnSceneName", StaticPrivate);
            Assert.IsNotNull(cachedScene, "ShopTransitionManager._returnSceneName field not found");
            var cachedPending = type.GetField("_hasReturnPosition", StaticPrivate);
            Assert.IsNotNull(cachedPending, "ShopTransitionManager._hasReturnPosition field not found");
            object previousScene = cachedScene.GetValue(null);
            object previousPending = cachedPending.GetValue(null);
            const string sceneKey = "VDC_ShopReturnScene";
            const string pendingKey = "VDC_ShopHasReturn";
            string oldScene = PlayerPrefs.HasKey(sceneKey) ? PlayerPrefs.GetString(sceneKey) : null;
            int? oldPending = PlayerPrefs.HasKey(pendingKey) ? PlayerPrefs.GetInt(pendingKey) : (int?)null;
            string[] keys = { "VDC_ShopReturnX", "VDC_ShopReturnY", "VDC_ShopReturnZ" };
            float?[] oldCoords = Array.ConvertAll(keys, k => PlayerPrefs.HasKey(k) ? PlayerPrefs.GetFloat(k) : (float?)null);
            try
            {
                cachedScene.SetValue(null, null);
                cachedPending.SetValue(null, false);
                PlayerPrefs.SetString(sceneKey, scene);
                PlayerPrefs.SetInt(pendingKey, 1);
                Vector3 target = scene == "02_Restaurant" ? new Vector3(1, 3, 0) : new Vector3(53, 23, 0);
                for (int i = 0; i < keys.Length; i++) PlayerPrefs.SetFloat(keys[i], target[i]);

                Assert.AreEqual(valid, ShopTransitionManager.ConsumePendingSpawnPosition("02_Restaurant", out var pos));
                Assert.AreEqual(valid ? target : Vector3.zero, pos);
                Assert.IsFalse(ShopTransitionManager.HasReturnPosition);
                Assert.IsFalse(ShopTransitionManager.ConsumePendingSpawnPosition("02_Restaurant", out _));
            }
            finally
            {
                cachedScene.SetValue(null, previousScene);
                cachedPending.SetValue(null, previousPending);
                if (oldScene != null) PlayerPrefs.SetString(sceneKey, oldScene);
                else PlayerPrefs.DeleteKey(sceneKey);
                if (oldPending.HasValue) PlayerPrefs.SetInt(pendingKey, oldPending.Value);
                else PlayerPrefs.DeleteKey(pendingKey);
                for (int i = 0; i < keys.Length; i++)
                {
                    if (oldCoords[i].HasValue) PlayerPrefs.SetFloat(keys[i], oldCoords[i].Value);
                    else PlayerPrefs.DeleteKey(keys[i]);
                }
                PlayerPrefs.Save();
            }
        }
    }
}
#endif
