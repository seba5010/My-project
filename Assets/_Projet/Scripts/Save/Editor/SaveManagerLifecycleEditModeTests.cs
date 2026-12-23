#if UNITY_EDITOR
using System;
using System.IO;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// REV_GUARDADO_ANDROID: ciclo de vida del guardado (pausa / pérdida de foco /
    /// cierre), reemplazo atómico, respaldo rotado y aislamiento en batchmode.
    /// Todas las escrituras se hacen en un directorio temporal propio por test.
    /// </summary>
    [Category("L4_12_SAVE_LIFECYCLE")]
    public sealed class SaveManagerLifecycleEditModeTests
    {
        private GameObject host;
        private SaveManager manager;
        private string tempDirectory;
        private string savePath;
        private string backupPath;

        private bool previousForceIgnoreBatchMode;
        private string previousSavePathOverride;

        [SetUp]
        public void SetUp()
        {
            tempDirectory = Path.Combine(
                Path.GetTempPath(),
                "VDC_SaveLifecycleTests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDirectory);

            savePath = Path.Combine(tempDirectory, SaveManager.SAVE_FILE_NAME);
            backupPath = savePath + ".bak";

            previousForceIgnoreBatchMode = SaveManager.ForceIgnoreBatchModeForTests;
            FieldInfo overrideField = typeof(SaveManager)
                .GetField("saveFilePathOverride", BindingFlags.Static | BindingFlags.NonPublic);
            Assert.IsNotNull(overrideField, "No se encontró saveFilePathOverride (contrato interno de SaveManager).");
            previousSavePathOverride = (string)overrideField.GetValue(null);

            SaveManager.SetSaveFilePathForTests(savePath);
            // Permite ejercitar las rutas de guardado también bajo -batchmode; el
            // archivo destino sigue siendo el temporal de este test.
            SaveManager.ForceIgnoreBatchModeForTests = true;
            SetStaticField(typeof(SaveManager), "_applicationQuitting", false);

            // Host inactivo: Awake no corre y cada test decide cuándo cargar/crear.
            host = new GameObject("SaveManager_LifecycleTest");
            host.SetActive(false);
            manager = host.AddComponent<SaveManager>();
        }

        [TearDown]
        public void TearDown()
        {
            if (host != null) UnityEngine.Object.DestroyImmediate(host);

            SaveManager.SetSaveFilePathForTests(previousSavePathOverride);
            SaveManager.ForceIgnoreBatchModeForTests = previousForceIgnoreBatchMode;
            SetStaticField(typeof(SaveManager), "_applicationQuitting", false);

            if (Directory.Exists(tempDirectory))
            {
                try { Directory.Delete(tempDirectory, true); }
                catch (Exception ex) { Debug.LogWarning($"[SaveLifecycleTests] No se pudo limpiar {tempDirectory}: {ex.Message}"); }
            }
        }

        [Test]
        public void FocusLost_PersistsStartedGame()
        {
            manager.LoadOrCreateData();
            manager.CurrentSave.hasStartedGame = true;
            manager.CurrentSave.coins = 4321;

            Invoke(manager, "OnApplicationFocus", false);

            Assert.AreEqual(4321, ReadSave(savePath).coins,
                "OnApplicationFocus(false) debe persistir la partida en Android.");
        }

        [Test]
        public void FocusGained_DoesNotSave()
        {
            manager.LoadOrCreateData();
            manager.CurrentSave.hasStartedGame = true;
            manager.CurrentSave.coins = 111;
            Assert.IsTrue(manager.SaveGame());
            manager.CurrentSave.coins = 222;

            Invoke(manager, "OnApplicationFocus", true);

            Assert.AreEqual(111, ReadSave(savePath).coins,
                "Recuperar el foco no debe escribir la partida.");
        }

        [Test]
        public void FocusLost_InBatchModeWithoutForce_DoesNotWrite()
        {
            if (!Application.isBatchMode)
            {
                Assert.Ignore("Solo aplica cuando las pruebas se ejecutan en -batchmode.");
            }

            manager.LoadOrCreateData();
            string before = File.ReadAllText(savePath);

            SaveManager.ForceIgnoreBatchModeForTests = false;
            manager.CurrentSave.hasStartedGame = true;
            manager.CurrentSave.coins = 999;

            Invoke(manager, "OnApplicationFocus", false);

            Assert.AreEqual(before, File.ReadAllText(savePath),
                "En batchmode nunca se debe escribir el save (ni el real ni el temporal del test).");
        }

        [Test]
        public void PauseStarted_PersistsStartedGame()
        {
            manager.LoadOrCreateData();
            manager.CurrentSave.hasStartedGame = true;
            manager.CurrentSave.coins = 555;

            Invoke(manager, "OnApplicationPause", true);

            Assert.AreEqual(555, ReadSave(savePath).coins,
                "OnApplicationPause(true) debe persistir la partida en Android.");
        }

        [Test]
        public void FocusLost_BeforeStarted_DoesNotOverwriteExistingSave()
        {
            File.WriteAllText(savePath, JsonUtility.ToJson(new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                hasStartedGame = true,
                coins = 777
            }));

            // Snapshot por defecto aún sin iniciar (p. ej. a mitad de carga de escena).
            manager.CurrentSave = new SaveData { hasStartedGame = false, coins = 1 };

            Invoke(manager, "OnApplicationFocus", false);

            Assert.AreEqual(777, ReadSave(savePath).coins,
                "Un SaveData sin iniciar no debe reemplazar una partida existente.");
        }

        [Test]
        public void ConsecutiveSaves_PreservePreviousBackup()
        {
            manager.LoadOrCreateData();
            manager.CurrentSave.hasStartedGame = true;

            manager.CurrentSave.coins = 100;
            Assert.IsTrue(manager.SaveGame());

            manager.CurrentSave.coins = 200;
            Assert.IsTrue(manager.SaveGame());

            Assert.AreEqual(200, ReadSave(savePath).coins, "El principal debe tener el último guardado.");
            Assert.AreEqual(100, ReadSave(backupPath).coins,
                "El respaldo debe conservar el guardado inmediatamente anterior sin pisarse.");
            Assert.IsFalse(File.Exists(savePath + ".tmp"), "No debe quedar un .tmp tras guardar.");
            Assert.IsFalse(File.Exists(backupPath + ".tmp"), "No debe quedar un .bak.tmp tras rotar el respaldo.");
        }

        [Test]
        public void CorruptPrimary_RestoresBackup_WithoutDeletingFiles()
        {
            File.WriteAllText(savePath, "{truncated");
            File.WriteAllText(backupPath, JsonUtility.ToJson(new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                economyPriceVersion = 1,
                hasStartedGame = true,
                coins = 888
            }));

            manager.LoadOrCreateData();

            Assert.IsTrue(manager.RestoredFromBackup);
            Assert.AreEqual(888, manager.CurrentSave.coins);
            Assert.IsTrue(File.Exists(savePath), "El principal corrupto no debe borrarse.");
            Assert.IsTrue(File.Exists(backupPath), "El respaldo usado no debe borrarse.");
            Assert.AreEqual(1, Directory.GetFiles(tempDirectory, SaveManager.SAVE_FILE_NAME + ".corrupt-*").Length,
                "El save rechazado debe conservarse como copia forense.");
        }

        [Test]
        public void FinishSession_PcPathSaves()
        {
            manager.LoadOrCreateData();
            manager.CurrentSave.hasStartedGame = true;
            manager.CurrentSave.coins = 654;

            try
            {
                Invoke(manager, "FinishSession", false);
                Assert.AreEqual(654, ReadSave(savePath).coins,
                    "OnApplicationQuit (PC) debe guardar la partida.");
                Assert.IsTrue(GetStaticField<bool>(typeof(SaveManager), "_applicationQuitting"));
            }
            finally
            {
                SetStaticField(typeof(SaveManager), "_applicationQuitting", false);
            }
        }

        [Test]
        public void FinishSession_BatchModeDoesNotWrite()
        {
            manager.LoadOrCreateData();
            string before = File.ReadAllText(savePath);

            try
            {
                Invoke(manager, "FinishSession", true);
                Assert.AreEqual(before, File.ReadAllText(savePath),
                    "En batchmode no se debe tocar el archivo de guardado.");
            }
            finally
            {
                SetStaticField(typeof(SaveManager), "_applicationQuitting", false);
            }
        }

        [Test]
        public void BatchMode_ResolvesToIsolationPath_NotPlayerSave()
        {
            if (!Application.isBatchMode)
            {
                Assert.Ignore("Solo aplica cuando las pruebas se ejecutan en -batchmode.");
            }

            SaveManager.ForceIgnoreBatchModeForTests = false;
            SaveManager.SetSaveFilePathForTests(null);

            string resolved = (string)FindMethod(typeof(SaveManager), "ResolveSaveFilePath")
                .Invoke(null, null);

            string playerSavePath = Path.Combine(Application.persistentDataPath, SaveManager.SAVE_FILE_NAME);
            Assert.AreNotEqual(playerSavePath, resolved,
                "En batchmode nunca se debe resolver la ruta del save real del jugador.");
            StringAssert.Contains("BatchmodeIsolation", resolved);
        }

        // ------------------------------------------------------------------
        // Helpers
        // ------------------------------------------------------------------

        private static SaveData ReadSave(string path)
        {
            SaveData data = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            Assert.IsNotNull(data, "El archivo de guardado debe ser JSON válido: " + path);
            return data;
        }

        private static object Invoke(object target, string methodName, params object[] args)
        {
            MethodInfo method = FindMethod(target.GetType(), methodName);
            Assert.IsNotNull(method, $"No se encontró el método {target.GetType().Name}.{methodName}");
            return method.Invoke(target, args);
        }

        private static MethodInfo FindMethod(Type type, string methodName)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            for (Type current = type; current != null; current = current.BaseType)
            {
                MethodInfo method = current.GetMethod(methodName, flags | BindingFlags.DeclaredOnly);
                if (method != null) return method;
            }
            return null;
        }

        private static T GetStaticField<T>(Type type, string fieldName)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo estático {type.Name}.{fieldName}");
            return (T)field.GetValue(null);
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            Assert.IsNotNull(field, $"No se encontró el campo estático {type.Name}.{fieldName}");
            field.SetValue(null, value);
        }
    }
}
#endif
