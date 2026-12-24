#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.Inventory;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode para GUARDAR_TRAS_COMPRAS:
    /// 1) Verificación por inspección de código fuente de que cada flujo de compra, expansión,
    ///    ayudante, muebles, desbloqueo de receta pagado y cobro de misión invoca RequestSaveSoon.
    /// 2) Prueba con MockSaveManager (regla R19) de que una compra real produce una solicitud
    ///    sin escribir nunca el guardado real.
    /// </summary>
    [Category("L4_12_GUARDAR_TRAS_COMPRAS")]
    public sealed class GuardarTrasComprasEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData mockSaveData = new SaveData
            {
                saveVersion = CURRENT_SAVE_VERSION,
                coins = 1000,
                level = 50,
                hasStartedGame = true
            };

            public int RequestSaveSoonCallCount { get; private set; }
            public string LastMotivo { get; private set; }
            public int SaveGameCallCount { get; private set; }

            public override SaveData CurrentSave
            {
                get => mockSaveData;
                set => mockSaveData = value;
            }

            public override SaveData SaveData => mockSaveData;

            protected override bool IsLoadingSession => false;

            public override void RequestSaveSoon(string motivo)
            {
                RequestSaveSoonCallCount++;
                LastMotivo = motivo;
                base.RequestSaveSoon(motivo);
            }

            public void AdvanceSaveSoonForTest(float unscaledDeltaTime)
            {
                TickSaveSoon(unscaledDeltaTime);
            }

            public override bool SaveGame()
            {
                SaveGameCallCount++;
                return true;
            }
        }

        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private string tempDir;
        private string tempSavePath;
        private string previousSavePathOverride;

        [SetUp]
        public void SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "VDC_GuardarTrasCompras_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            tempSavePath = Path.Combine(tempDir, SaveManager.SAVE_FILE_NAME);

            FieldInfo overrideField = typeof(SaveManager).GetField("saveFilePathOverride", BindingFlags.Static | BindingFlags.NonPublic);
            previousSavePathOverride = overrideField != null ? (string)overrideField.GetValue(null) : null;
            SaveManager.SetSaveFilePathForTests(tempSavePath);

            ResetSingletons();
            SetStaticField(typeof(SaveManager), "_applicationQuitting", false);
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            }
            createdObjects.Clear();

            ResetSingletons();
            SaveManager.SetSaveFilePathForTests(previousSavePathOverride);
            SetStaticField(typeof(SaveManager), "_applicationQuitting", false);

            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); }
                catch { /* Limpieza best-effort en temp */ }
            }
        }

        [Test]
        public void SourceCode_AllPurchaseAndRewardMethods_CallRequestSaveSoon()
        {
            AssertMethodCallsRequestSaveSoon(
                "Assets/_Projet/Scripts/Phone/PhoneShopService.cs",
                "private bool ExecuteOrder(",
                "RequestSaveSoon(\"compra_tienda_directa\")");

            AssertMethodCallsRequestSaveSoon(
                "Assets/_Projet/Scripts/Phone/PhoneShopService.cs",
                "private bool ExecuteCheckoutCart(",
                "RequestSaveSoon(\"compra_tienda_carrito\")");

            AssertMethodCallsRequestSaveSoon(
                "Assets/_Projet/Scripts/UI/PhoneUIController.cs",
                "private void ExecutePurchase(",
                "Shop.TryOrder(");

            AssertMethodCallsRequestSaveSoon(
                "Assets/_Projet/Scripts/UI/PhoneUIController.cs",
                "private void ExecuteCartCheckout(",
                "Shop.TryCheckoutCart(");

            AssertMethodCallsRequestSaveSoon(
                "Assets/_Projet/Scripts/Managers/ExpansionManager.cs",
                "public bool UnlockExpansion(",
                "RequestSaveSoon(\"compra_expansion\")");

            AssertMethodCallsRequestSaveSoon(
                "Assets/_Projet/Scripts/UI/HelperIntroDialogUI.cs",
                "public static bool TryHireHelper(CharacterSO candidate, CharacterOutfit outfit, bool allowReplace)",
                "RequestSaveSoon(\"contratar_ayudante\")");

            AssertMethodCallsRequestSaveSoon(
                "Assets/_Projet/Scripts/Building/BuildManager.cs",
                "public bool TryPlaceObject()",
                "RequestSaveSoon(\"compra_mueble\")");

            AssertMethodCallsRequestSaveSoon(
                "Assets/_Projet/Scripts/Building/BuildManager.cs",
                "public bool SellObject(GridObject obj)",
                "RequestSaveSoon(\"venta_mueble\")");

            AssertMethodCallsRequestSaveSoon(
                "Assets/_Projet/Scripts/Building/BuildManager.cs",
                "private bool TryPlaceCountertop()",
                "RequestSaveSoon(\"compra_mueble_meson\")");

            AssertMethodCallsRequestSaveSoon(
                "Assets/_Projet/Scripts/NPC/VendorController.cs",
                "private bool TryPurchaseItemInternal(",
                "RequestSaveSoon(\"desbloqueo_receta_pagado\")");

            AssertMethodCallsRequestSaveSoon(
                "Assets/_Projet/Scripts/Managers/QuestManager.cs",
                "public void CompleteQuest(ActiveQuest q)",
                "RequestSaveSoon(\"cobro_recompensa_mision\")");
        }

        [Test]
        public void PhoneShopDirectPurchase_WithMockSaveManager_RequestsSaveSoonWithoutWritingRealSave()
        {
            var saveGo = Track(new GameObject("MockSaveManager_CompraTest"));
            var mockSave = saveGo.AddComponent<MockSaveManager>();
            Assert.AreSame(mockSave, SaveManager.Instance);

            var econGo = Track(new GameObject("EconomyManager_CompraTest"));
            econGo.SetActive(false);
            var economy = econGo.AddComponent<EconomyManager>();
            SetField(economy, "coins", 1000);
            SetAutoPropertySingleton(typeof(EconomyManager), economy);

            var invGo = Track(new GameObject("InventoryManager_CompraTest"));
            invGo.SetActive(false);
            var inventory = invGo.AddComponent<InventoryManager>();
            SetAutoPropertySingleton(typeof(InventoryManager), inventory);

            var shopGo = Track(new GameObject("PhoneShopService_CompraTest"));
            shopGo.SetActive(false);
            var shop = shopGo.AddComponent<PhoneShopService>();
            SetAutoPropertySingleton(typeof(PhoneShopService), shop);

            IngredientSO flour = ScriptableObject.CreateInstance<IngredientSO>();
            createdObjects.Add(flour);
            flour.ingredientID = "test_harina_save_soon";
            flour.ingredientName = "Harina Test";
            flour.buyPrice = 100;
            flour.unlockLevel = 1;

            var catalog = GetField<List<IngredientSO>>(shop, "catalog");
            catalog.Add(flour);
            SetField(shop, "catalogLoaded", true);

            bool ok = shop.TryOrder(flour, 1, PhoneDeliveryMode.Directo, out string message);

            Assert.IsTrue(ok, "La compra directa debe completarse correctamente: " + message);
            Assert.AreEqual(1, mockSave.RequestSaveSoonCallCount, "La compra debe emitir una solicitud RequestSaveSoon.");
            Assert.AreEqual("compra_tienda_directa", mockSave.LastMotivo);

            int savesBeforeDebounce = mockSave.SaveGameCallCount;
            mockSave.AdvanceSaveSoonForTest(1.6f);
            Assert.AreEqual(savesBeforeDebounce + 1, mockSave.SaveGameCallCount,
                "Tras el antirrebote de 1.5 s, SaveSoon debe ejecutar el guardado en el mock.");
            Assert.IsFalse(File.Exists(tempSavePath), "El mock no debe escribir en disco.");
        }

        private static void AssertMethodCallsRequestSaveSoon(string relativeAssetPath, string methodSignature, string expectedSubstring)
        {
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string fullPath = Path.Combine(projectRoot, relativeAssetPath.Replace('/', Path.DirectorySeparatorChar));
            Assert.IsTrue(File.Exists(fullPath), "No se encontró el archivo fuente: " + fullPath);

            string source = File.ReadAllText(fullPath);
            string body = ExtractMethodBody(source, methodSignature, relativeAssetPath);
            Assert.IsTrue(body.Contains(expectedSubstring),
                $"El método '{methodSignature}' en {relativeAssetPath} debe contener '{expectedSubstring}'.");
        }

        private static string ExtractMethodBody(string source, string signature, string fileLabel)
        {
            int sigIndex = source.IndexOf(signature, StringComparison.Ordinal);
            Assert.GreaterOrEqual(sigIndex, 0, $"No se encontró la firma '{signature}' en {fileLabel}.");

            int openBrace = source.IndexOf('{', sigIndex);
            Assert.GreaterOrEqual(openBrace, 0, $"No se encontró apertura '{{' para '{signature}' en {fileLabel}.");

            int depth = 0;
            for (int i = openBrace; i < source.Length; i++)
            {
                char c = source[i];
                if (c == '{') depth++;
                else if (c == '}')
                {
                    depth--;
                    if (depth == 0)
                    {
                        return source.Substring(openBrace, i - openBrace + 1);
                    }
                }
            }

            Assert.Fail($"No se encontró cierre '}}' balanceado para '{signature}' en {fileLabel}.");
            return string.Empty;
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        private static void ResetSingletons()
        {
            SetStaticField(typeof(SaveManager), "_instance", null);
            SetAutoPropertySingleton(typeof(EconomyManager), null);
            SetAutoPropertySingleton(typeof(InventoryManager), null);
            SetAutoPropertySingleton(typeof(PhoneShopService), null);
        }

        private static void SetAutoPropertySingleton(Type type, object value)
        {
            PropertyInfo prop = type.GetProperty("Instance", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            MethodInfo setter = prop != null ? prop.GetSetMethod(true) : null;
            if (setter != null) setter.Invoke(null, new[] { value });
        }

        private static T GetField<T>(object target, string fieldName)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"No existe el campo {fieldName} en {target.GetType().Name}.");
            return (T)field.GetValue(target);
        }

        private static void SetField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(field, $"No existe el campo {fieldName} en {target.GetType().Name}.");
            field.SetValue(target, value);
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(null, value);
        }
    }
}
#endif
