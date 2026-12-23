#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Restaurant;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    [Category("PULIDO_C2")]
    public sealed class PulidoC2EditModeTests
    {
        private readonly List<UnityEngine.Object> createdObjects = new List<UnityEngine.Object>();
        private readonly List<string> tempDirs = new List<string>();

        private SaveManager previousSaveInstance;
        private DaySummaryUI previousSummaryInstance;
        private ShiftSummaryService previousShiftInstance;
        private OrderBoardService previousOrderBoardInstance;

        [SetUp]
        public void SetUp()
        {
            previousSaveInstance = GetStaticField<SaveManager>(typeof(SaveManager), "_instance");
            previousSummaryInstance = DaySummaryUI.Instance;
            previousShiftInstance = ShiftSummaryService.Instance;
            previousOrderBoardInstance = OrderBoardService.Instance;

            SaveManager.ClearSaveFilePathForTests();
            SaveManager.PersistentDataPathProviderForTests = null;
            SaveManager.EnsureDirectoryForTests = null;
            SaveManager.ForceIgnoreBatchModeForTests = false;
        }

        [TearDown]
        public void TearDown()
        {
            SaveManager.ClearSaveFilePathForTests();
            SaveManager.PersistentDataPathProviderForTests = null;
            SaveManager.EnsureDirectoryForTests = null;
            SaveManager.ForceIgnoreBatchModeForTests = false;

            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.Reset();

            for (int i = createdObjects.Count - 1; i >= 0; i--)
            {
                if (createdObjects[i] != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObjects[i]);
                }
            }
            createdObjects.Clear();

            for (int i = 0; i < tempDirs.Count; i++)
            {
                try
                {
                    if (Directory.Exists(tempDirs[i]))
                    {
                        Directory.Delete(tempDirs[i], true);
                    }
                }
                catch
                {
                }
            }
            tempDirs.Clear();

            SetStaticField(typeof(SaveManager), "_instance", previousSaveInstance);
            SetStaticProperty(typeof(DaySummaryUI), "Instance", previousSummaryInstance);
            SetStaticProperty(typeof(ShiftSummaryService), "Instance", previousShiftInstance);
            SetStaticProperty(typeof(OrderBoardService), "Instance", previousOrderBoardInstance);
        }

        [Test]
        public void SaveManager_PersistentDirEmpty_DoesNotFallbackToTemp_AndCancelsSave()
        {
            SaveManager.ForceIgnoreBatchModeForTests = true;
            SaveManager.PersistentDataPathProviderForTests = () => string.Empty;

            LogAssert.Expect(LogType.Error, new Regex("persistentDataPath"));
            string resolved = InvokeResolveSaveFilePath();
            Assert.IsNull(resolved, "Si falla persistentDataPath no debe devolver ruta temporal.");

            var saveGo = Track(new GameObject("PulidoC2_SaveManager"));
            var saveManager = saveGo.AddComponent<SaveManager>();
            SetStaticField(saveManager, "saveFilePath", null);
            SetStaticField(saveManager, "currentSaveData", new SaveData { saveVersion = SaveManager.CURRENT_SAVE_VERSION });

            LogAssert.Expect(LogType.Error, new Regex("persistentDataPath|directorio persistente"));
            LogAssert.Expect(LogType.Error, new Regex("directorio persistente"));
            bool saved = saveManager.SaveGame();
            Assert.IsFalse(saved, "SaveGame debe devolver false cuando no hay directorio persistente válido.");
        }

        [Test]
        public void SaveManager_PersistentDirRetriesOnce_AndSucceedsOnSecondAttempt()
        {
            string tempDir = CreateTempDir();
            int attempts = 0;

            SaveManager.ForceIgnoreBatchModeForTests = true;
            SaveManager.PersistentDataPathProviderForTests = () => tempDir;
            SaveManager.EnsureDirectoryForTests = dir =>
            {
                attempts++;
                return attempts >= 2;
            };

            string resolved = InvokeResolveSaveFilePath();
            Assert.AreEqual(2, attempts, "Debe reintentar crear el directorio persistente una vez si falla el primer intento.");
            Assert.AreEqual(Path.Combine(tempDir, SaveManager.SAVE_FILE_NAME), resolved);
        }

        [Test]
        public void SaveManager_PersistentDirFailsAfterRetry_PreservesExistingSaveFile()
        {
            string tempDir = CreateTempDir();
            string existingPath = Path.Combine(tempDir, SaveManager.SAVE_FILE_NAME);
            File.WriteAllText(existingPath, "EXISTING_SAVE_PROTECTED");

            SaveManager.ForceIgnoreBatchModeForTests = true;
            SaveManager.PersistentDataPathProviderForTests = () => tempDir;
            SaveManager.EnsureDirectoryForTests = _ => false;

            var saveGo = Track(new GameObject("PulidoC2_SaveManager_Protected"));
            var saveManager = saveGo.AddComponent<SaveManager>();
            SetStaticField(saveManager, "saveFilePath", existingPath);
            SetStaticField(saveManager, "currentSaveData", new SaveData { saveVersion = SaveManager.CURRENT_SAVE_VERSION });

            LogAssert.Expect(LogType.Error, new Regex("directorio persistente"));
            bool saved = saveManager.SaveGame();
            Assert.IsFalse(saved, "Si falla el acceso al directorio persistente tras reintentar, SaveGame debe abortar.");
            Assert.AreEqual("EXISTING_SAVE_PROTECTED", File.ReadAllText(existingPath),
                "No se debe sobrescribir ni borrar el archivo de guardado existente.");
        }

        [Test]
        public void OrderBoardService_OnCustomerLeft_ReusesScratchLists_AndCancelsOrders()
        {
            var service = Track(new GameObject("PulidoC2_OrderBoardService")).AddComponent<OrderBoardService>();
            service.Initialize();

            var table = Track(new GameObject("PulidoC2_Table")).AddComponent<Table>();
            var recipe = Track(ScriptableObject.CreateInstance<RecipeSO>());
            recipe.recipeID = "rec_pulido_c2";
            recipe.recipeName = "Completo C2";

            var customerA = CreateWaitingCustomer("PulidoC2_CustA", table, recipe, 40f);
            var customerB = CreateWaitingCustomer("PulidoC2_CustB", table, recipe, 35f);
            table.RegisterDinerOrder(customerA, recipe);
            table.RegisterDinerOrder(customerB, recipe);

            GameEvents.TriggerCustomerOrdered(customerA);
            GameEvents.TriggerCustomerOrdered(customerB);
            Assert.AreEqual(2, service.GetActiveOrders().Count);

            var keysScratchBefore = GetInstanceField<List<string>>(service, "_keysToRemoveScratch");
            var outcomesScratchBefore = GetInstanceField<List<OrderBoardService.OrderOutcome>>(service, "_outcomesScratch");
            Assert.IsNotNull(keysScratchBefore);
            Assert.IsNotNull(outcomesScratchBefore);

            var finalized = new List<OrderBoardService.OrderOutcome>();
            Action<OrderBoardService.OrderOutcome> handler = finalized.Add;
            OrderBoardService.OnOrderFinalized += handler;
            try
            {
                GameEvents.TriggerCustomerLeft(customerA);
                GameEvents.TriggerCustomerLeft(customerB);
            }
            finally
            {
                OrderBoardService.OnOrderFinalized -= handler;
                service.Shutdown();
            }

            Assert.AreEqual(2, finalized.Count);
            Assert.IsFalse(finalized[0].served);
            Assert.IsFalse(finalized[1].served);
            Assert.AreEqual(0, service.GetActiveOrders().Count);

            var keysScratchAfter = GetInstanceField<List<string>>(service, "_keysToRemoveScratch");
            var outcomesScratchAfter = GetInstanceField<List<OrderBoardService.OrderOutcome>>(service, "_outcomesScratch");
            Assert.AreSame(keysScratchBefore, keysScratchAfter, "La lista de claves de trabajo debe reutilizarse.");
            Assert.AreSame(outcomesScratchBefore, outcomesScratchAfter, "La lista de outcomes de trabajo debe reutilizarse.");
            Assert.AreEqual(0, keysScratchAfter.Count);
            Assert.AreEqual(0, outcomesScratchAfter.Count);
        }

        [Test]
        public void DaySummaryUI_DisplaysServedOrdersAndAverageWait_WithTips_MinFont14()
        {
            DayStatsTracker.DetachOperatingManager();
            DayStatsTracker.Reset();
            DayStatsTracker.Initialize();

            var operating = Track(new GameObject("PulidoC2_Operating")).AddComponent<RestaurantOperatingManager>();
            DayStatsTracker.AttachOperatingManager(operating);

            var shiftService = Track(new GameObject("PulidoC2_ShiftSummary")).AddComponent<ShiftSummaryService>();
            SetStaticProperty(typeof(ShiftSummaryService), "Instance", shiftService);

            var canvasGo = Track(new GameObject("PulidoC2_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;

            var summaryGo = Track(new GameObject("PulidoC2_DaySummaryUI", typeof(RectTransform)));
            summaryGo.transform.SetParent(canvasGo.transform, false);
            var summaryUI = summaryGo.AddComponent<DaySummaryUI>();
            summaryUI.EnsureUI();
            summaryUI.AttachOperatingManager(operating);

            operating.OpenRestaurant();
            shiftService.BeginShift(0f);
            shiftService.RecordOutcome(new OrderBoardService.OrderOutcome
            {
                outcomeId = "c2_1",
                recipeId = "rec_a",
                served = true,
                waitSeconds = 10f
            });
            shiftService.RecordOutcome(new OrderBoardService.OrderOutcome
            {
                outcomeId = "c2_2",
                recipeId = "rec_b",
                served = true,
                waitSeconds = 20f
            });
            shiftService.RecordOutcome(new OrderBoardService.OrderOutcome
            {
                outcomeId = "c2_3",
                recipeId = "rec_c",
                served = false,
                waitSeconds = 30f
            });

            operating.CloseRestaurant();
            shiftService.CloseShift(60f);

            Assert.IsTrue(summaryUI.IsVisible);
            Assert.IsNotNull(summaryUI.ServedOrdersText);
            Assert.IsNotNull(summaryUI.AverageWaitText);
            Assert.AreEqual("Pedidos atendidos: 2", summaryUI.ServedOrdersText.text);
            Assert.AreEqual("Espera promedio: 20 s", summaryUI.AverageWaitText.text);
            StringAssert.Contains("Propinas", summaryUI.TipsText.text);

            Text[] texts = summaryUI.PanelRect.GetComponentsInChildren<Text>(true);
            for (int i = 0; i < texts.Length; i++)
            {
                Assert.GreaterOrEqual(texts[i].fontSize, DaySummaryUI.MinFontSize,
                    $"El texto '{texts[i].name}' debe tener fuente >= {DaySummaryUI.MinFontSize}.");
            }

            Assert.AreEqual(HorizontalWrapMode.Wrap, summaryUI.ServedOrdersText.horizontalOverflow);
            Assert.AreEqual(HorizontalWrapMode.Wrap, summaryUI.AverageWaitText.horizontalOverflow);
            Assert.AreEqual("Espera promedio: 0 s", DaySummaryUI.FormatAverageWait(0f));
            Assert.AreEqual("Espera promedio: 1m 15s", DaySummaryUI.FormatAverageWait(75f));

            summaryUI.DetachOperatingManager();
        }

        private CustomerController CreateWaitingCustomer(string name, Table table, RecipeSO recipe, float patience)
        {
            var customer = Track(new GameObject(name)).AddComponent<CustomerController>();
            customer.OnSpawnFromPool();
            customer.assignedTable = table;
            customer.orderedDish = recipe;
            customer.currentState = CustomerState.WaitingForFood;
            customer.maxPatience = 60f;
            customer.currentPatience = patience;
            return customer;
        }

        private string CreateTempDir()
        {
            string dir = Path.Combine(Path.GetTempPath(), "VDC_PulidoC2_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            tempDirs.Add(dir);
            return dir;
        }

        private T Track<T>(T obj) where T : UnityEngine.Object
        {
            createdObjects.Add(obj);
            return obj;
        }

        private static string InvokeResolveSaveFilePath()
        {
            MethodInfo method = typeof(SaveManager).GetMethod("ResolveSaveFilePath", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(method);
            return method.Invoke(null, null) as string;
        }

        private static T GetStaticField<T>(Type type, string fieldName) where T : class
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            return field != null ? field.GetValue(null) as T : null;
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(null, value);
        }

        private static void SetStaticField(object target, string fieldName, object value)
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            if (field != null) field.SetValue(target, value);
        }

        private static T GetInstanceField<T>(object target, string fieldName) where T : class
        {
            FieldInfo field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            return field != null ? field.GetValue(target) as T : null;
        }

        private static void SetStaticProperty(Type type, string propName, object value)
        {
            PropertyInfo prop = type.GetProperty(propName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null && prop.SetMethod != null)
            {
                prop.SetValue(null, value);
                return;
            }
            FieldInfo backing = type.GetField($"<{propName}>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (backing != null) backing.SetValue(null, value);
        }
    }
}
#endif
