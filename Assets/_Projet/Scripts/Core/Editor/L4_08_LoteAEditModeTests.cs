using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Building;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using Object = UnityEngine.Object;

namespace VillaDelChef.EditorTests
{
    public sealed class L4_08_LoteAEditModeTests
    {
        const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [Test]
        public void UAT032_VistaPreviaRespetaEscalaYLaRestableceSinPrefab()
        {
            var root = new GameObject();
            root.SetActive(false);
            var data = ScriptableObject.CreateInstance<FurnitureSO>();
            try
            {
                var build = root.AddComponent<BuildManager>();
                build.selectedFurniture = data;
                data.prefab = root;
                root.transform.localScale = new Vector3(.85f, .75f, 1f);
                var ghost = new GameObject();
                ghost.transform.SetParent(root.transform, false);
                ghost.AddComponent<SpriteRenderer>();
                build.ghostPreviewInstance = ghost;
                var update = typeof(BuildManager).GetMethod("UpdateGhostVisuals", Private);
                update.Invoke(build, null);
                Assert.AreEqual(root.transform.localScale, ghost.transform.localScale);
                data.prefab = null;
                update.Invoke(build, null);
                Assert.AreEqual(Vector3.one, ghost.transform.localScale);
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(data);
            }
        }

        [Test]
        public void UAT049_EnvioExpresRevierteSaldoEstadoYPlazoSiFallaGuardado()
        {
            var root = new GameObject();
            root.SetActive(false);
            var originals = new Dictionary<FieldInfo, object>();
            T Install<T>(string field = "<Instance>k__BackingField") where T : MonoBehaviour
            {
                var instance = root.AddComponent<T>();
                var info = typeof(T).GetField(field, BindingFlags.Static | BindingFlags.NonPublic);
                originals.Add(info, info.GetValue(null));
                info.SetValue(null, instance);
                return instance;
            }
            try
            {
                var save = Install<SaveManager>("_instance");
                var economy = Install<EconomyManager>("_instance");
                Install<InventoryManager>();
                var shop = root.AddComponent<PhoneShopService>();
                long eta = DateTimeOffset.UtcNow.ToUnixTimeSeconds() + 12;
                var order = new PhoneShopOrder { orderID = "expres", availableAtUtc = eta };
                var data = new SaveData { coins = 2500, hasStartedGame = true,
                    phoneShopOrders = new List<PhoneShopOrder> { order } };
                typeof(SaveManager).GetField("currentSaveData", Private).SetValue(save, data);
                typeof(SaveManager).GetField("saveFilePath", Private).SetValue(save,
                    Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "partida.json"));
                typeof(EconomyManager).GetField("coins", Private).SetValue(economy, data.coins);
                LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("Failed to save game:"));
                Assert.IsFalse(shop.TryAccelerateOrderWithFee(order.orderID, out _));
                Assert.AreEqual(2500, economy.Coins);
                Assert.AreEqual(2500, data.coins);
                Assert.AreEqual(eta, order.availableAtUtc);
                Assert.AreEqual(PhoneOrderStatus.EnCamino, order.status);
            }
            finally
            {
                foreach (var entry in originals) entry.Key.SetValue(null, entry.Value);
                Object.DestroyImmediate(root);
            }
        }
    }
}
