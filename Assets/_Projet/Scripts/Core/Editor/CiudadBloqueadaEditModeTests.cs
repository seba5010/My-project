#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.NPC;
using VillaDelChef.Save;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTools
{
    [TestFixture]
    public sealed class CiudadBloqueadaEditModeTests
    {
        private const BindingFlags Flags = BindingFlags.Static | BindingFlags.NonPublic;
        private static readonly FieldInfo Probe = typeof(SceneAvailability).GetField("CanLoadForTests", Flags);
        private static readonly PropertyInfo Entry = typeof(ShopTransitionManager).GetProperty("PendingInteriorEntry", Flags);
        private static readonly FieldInfo Pending = typeof(ShopTransitionManager).GetField("_hasReturnPosition", Flags);
        private static readonly FieldInfo Destination = typeof(ShopTransitionManager).GetField("_returnSceneName", Flags);
        private static readonly string[] Coordinates = { "VDC_ShopReturnX", "VDC_ShopReturnY", "VDC_ShopReturnZ" };
        private const string ReturnKey = "VDC_ShopHasReturn";

        private object previousProbe, previousEntry, previousPending, previousDestination;
        private int? previousReturn;
        private float?[] previousCoordinates;
        private CityAccessConfig config;
        private SaveManager manager;

        [SetUp]
        public void SetUp()
        {
            previousProbe = Probe.GetValue(null);
            previousEntry = Entry.GetValue(null);
            previousPending = Pending.GetValue(null);
            previousDestination = Destination.GetValue(null);
            previousReturn = PlayerPrefs.HasKey(ReturnKey) ? PlayerPrefs.GetInt(ReturnKey) : (int?)null;
            previousCoordinates = Array.ConvertAll(Coordinates,
                key => PlayerPrefs.HasKey(key) ? PlayerPrefs.GetFloat(key) : (float?)null);

            Probe.SetValue(null, new Func<string, bool>(_ => true));
            Pending.SetValue(null, false);
            Destination.SetValue(null, "05_Vicuna");
            PlayerPrefs.SetInt(ReturnKey, 0);
            config = ScriptableObject.CreateInstance<CityAccessConfig>();
            config.mode = CityAccessMode.Bloqueada;
            CityAccessConfig.SetOverrideForTests(config);
            var host = new GameObject("CiudadBloqueada_Save");
            host.SetActive(false); // Evitar Awake y el archivo de guardado real.
            manager = host.AddComponent<SaveManager>();
        }

        [TearDown]
        public void TearDown()
        {
            CityAccessConfig.ClearOverrideForTests();
            Probe.SetValue(null, previousProbe);
            Entry.SetValue(null, previousEntry);
            Pending.SetValue(null, previousPending);
            Destination.SetValue(null, previousDestination);
            if (previousReturn.HasValue) PlayerPrefs.SetInt(ReturnKey, previousReturn.Value);
            else PlayerPrefs.DeleteKey(ReturnKey);
            for (int i = 0; i < Coordinates.Length; i++)
            {
                if (previousCoordinates[i].HasValue) PlayerPrefs.SetFloat(Coordinates[i], previousCoordinates[i].Value);
                else PlayerPrefs.DeleteKey(Coordinates[i]);
            }
            PlayerPrefs.Save();
            Object.DestroyImmediate(manager.gameObject);
            Object.DestroyImmediate(config);
        }

        [TestCase("05_Vicuna", true, true)]
        [TestCase("04_ShopInterior", true, true)]
        [TestCase("05_Vicuna", false, true)]
        [TestCase("04_ShopInterior", false, true)]
        [TestCase("05_Vicuna", false, false)]
        public void ContinuarBloqueada_UsaPuertaUnaVezSinModificarPartida(string scene, bool pendingReturn, bool prologue)
        {
            manager.CurrentSave = new SaveData
            {
                hasStartedGame = true, prologueCompleted = prologue, currentSceneName = scene,
                hasExteriorPosition = true, exteriorPosX = 53, exteriorPosY = 23, exteriorPosZ = 1
            };
            if (pendingReturn)
            {
                PlayerPrefs.SetInt(ReturnKey, 1);
                PlayerPrefs.SetFloat(Coordinates[0], 53);
                PlayerPrefs.SetFloat(Coordinates[1], 23);
            }

            string before = JsonUtility.ToJson(manager.CurrentSave);
            string target = manager.GetTargetGameplayScene();
            Assert.AreEqual("02_Restaurant", target);
            Assert.IsTrue(ShopTransitionManager.ConsumePendingSpawnPosition(target, out Vector3 spawn));
            Assert.AreEqual(ShopTransitionManager.DefaultRestaurantInteriorSpawn, spawn);
            Assert.IsFalse(ShopTransitionManager.ConsumePendingSpawnPosition(target, out _));
            Assert.AreEqual(before, JsonUtility.ToJson(manager.CurrentSave));
        }

        [TestCase("05_Vicuna")]
        [TestCase("04_ShopInterior")]
        public void ContinuarAbierta_R37RedirigeALaPuerta(string scene)
        {
            manager.CurrentSave = new SaveData
            {
                hasStartedGame = true, prologueCompleted = true, currentSceneName = scene
            };
            Assert.AreEqual("02_Restaurant", manager.GetTargetGameplayScene());
            config.mode = CityAccessMode.Abierta;
            Assert.AreEqual("02_Restaurant", manager.GetTargetGameplayScene());
            Assert.IsTrue(ShopTransitionManager.ConsumePendingSpawnPosition("02_Restaurant", out var spawn));
            Assert.AreEqual(ShopTransitionManager.DefaultRestaurantInteriorSpawn, spawn);
        }

        [Test]
        public void Bloqueada_ImpideTransicionesDirectasAunqueExistanLasEscenas()
        {
            string shop = ShopTransitionManager.CurrentShopID;
            Assert.IsFalse(ShopTransitionManager.ExitRestaurantToVicuna());
            Assert.IsFalse(ShopTransitionManager.EnterShop("test", "Tienda", "npc", Vector3.up));
            Assert.IsFalse(ShopTransitionManager.ExitShop());
            Assert.AreEqual(shop, ShopTransitionManager.CurrentShopID);
            Assert.IsFalse(ShopTransitionManager.HasReturnPosition);
            Assert.IsFalse(ShopTransitionManager.IsTransitioning);
        }
    }
}
#endif
