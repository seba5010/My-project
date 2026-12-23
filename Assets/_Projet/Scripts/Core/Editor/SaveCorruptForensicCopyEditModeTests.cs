#if UNITY_EDITOR
using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    public sealed class SaveCorruptForensicCopyEditModeTests
    {
        private string savePath;
        private string tempDirectory;
        private GameObject host;
        private SaveManager manager;

        [SetUp]
        public void SetUp()
        {
            tempDirectory = Path.Combine(Path.GetTempPath(), "VDC_CorruptSave_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDirectory);
            savePath = Path.Combine(tempDirectory, "villadelchef_save.json");
            SaveManager.SetSaveFilePathForTests(savePath);
            host = new GameObject("CorruptSaveTest");
            host.SetActive(false);
            manager = host.AddComponent<SaveManager>();
        }

        [TearDown]
        public void TearDown()
        {
            SaveManager.ClearSaveFilePathForTests();
            UnityEngine.Object.DestroyImmediate(host);
            if (Directory.Exists(tempDirectory))
            {
                Directory.Delete(tempDirectory, true);
            }
        }

        [Test]
        public void PrimaryRejected_NoBackup_PreservesCorruptCopyBeforeDefaultOverwrite()
        {
            string corruptContent = "{}";
            File.WriteAllText(savePath, corruptContent);

            manager.LoadOrCreateData();

            string[] corruptCopies = Directory.GetFiles(tempDirectory, "villadelchef_save.json.corrupt-*");
            Assert.AreEqual(1, corruptCopies.Length, "Debe existir una copia forense del save principal rechazado.");
            Assert.AreEqual(corruptContent, File.ReadAllText(corruptCopies[0]), "La copia forense debe conservar el contenido rechazado.");
            Assert.IsFalse(manager.RestoredFromBackup, "Sin backup válido debe crearse un save por defecto.");
            Assert.IsNotNull(manager.CurrentSave);
            Assert.IsTrue(manager.CurrentSave.hasStartedGame == false, "El save por defecto no debe marcar partida iniciada.");
            Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION, manager.CurrentSave.saveVersion);

            SaveData saved = JsonUtility.FromJson<SaveData>(File.ReadAllText(savePath));
            Assert.IsNotNull(saved, "El archivo principal debe haber sido reemplazado por un save válido por defecto.");
            Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION, saved.saveVersion);
        }

        [Test]
        public void PrimaryAndBackupRejected_PreservesForensicCopiesForBoth()
        {
            string primaryCorrupt = "{\"saveVersion\":16,\"economyPriceVersion\":1}";
            string backupCorrupt = "{";
            File.WriteAllText(savePath, primaryCorrupt);
            File.WriteAllText(savePath + ".bak", backupCorrupt);

            manager.LoadOrCreateData();

            string[] primaryCopies = Directory.GetFiles(tempDirectory, "villadelchef_save.json.corrupt-*");
            string[] backupCopies = Directory.GetFiles(tempDirectory, "villadelchef_save.json.bak.corrupt-*");

            Assert.AreEqual(1, primaryCopies.Length, "Debe preservarse una copia forense del principal rechazado.");
            Assert.AreEqual(1, backupCopies.Length, "Debe preservarse una copia forense del .bak rechazado.");
            Assert.AreEqual(primaryCorrupt, File.ReadAllText(primaryCopies[0]));
            Assert.AreEqual(backupCorrupt, File.ReadAllText(backupCopies[0]));
            Assert.IsFalse(manager.RestoredFromBackup);
            Assert.IsNotNull(manager.CurrentSave);
            Assert.AreEqual(VillaDelChef.Economy.ChileEconomyPrices.InitialWorkingCapital, manager.CurrentSave.coins);
        }

        [Test]
        public void CorruptCopies_ArePrunedToThreeMostRecentPerFile()
        {
            string prefix = "villadelchef_save.json.corrupt-";
            string oldest = Path.Combine(tempDirectory, prefix + "20000101-000001");
            string middle = Path.Combine(tempDirectory, prefix + "20000101-000002");
            string newest = Path.Combine(tempDirectory, prefix + "20000101-000003");
            File.WriteAllText(oldest, "old1");
            File.WriteAllText(middle, "old2");
            File.WriteAllText(newest, "old3");

            File.WriteAllText(savePath, "{}");

            manager.LoadOrCreateData();

            string[] corruptCopies = Directory.GetFiles(tempDirectory, prefix + "*");
            Assert.AreEqual(3, corruptCopies.Length, "Debe conservar como máximo 3 copias forenses por archivo.");

            bool keepsMiddle = false;
            bool keepsNewest = false;
            bool removedOldest = true;
            bool hasFreshCopy = false;
            for (int i = 0; i < corruptCopies.Length; i++)
            {
                string name = Path.GetFileName(corruptCopies[i]);
                if (name == prefix + "20000101-000002") keepsMiddle = true;
                if (name == prefix + "20000101-000003") keepsNewest = true;
                if (name == prefix + "20000101-000001") removedOldest = false;
                if (name != null && name.StartsWith(prefix, StringComparison.Ordinal) &&
                    name != prefix + "20000101-000001" &&
                    name != prefix + "20000101-000002" &&
                    name != prefix + "20000101-000003")
                {
                    hasFreshCopy = true;
                }
            }

            Assert.IsTrue(keepsMiddle, "Debe conservar las copias más recientes.");
            Assert.IsTrue(keepsNewest, "Debe conservar las copias más recientes.");
            Assert.IsTrue(removedOldest, "Debe eliminar solo la copia forense más antigua al superar el límite.");
            Assert.IsTrue(hasFreshCopy, "La copia forense nueva del rechazo actual debe conservarse.");
        }

        [Test]
        public void CorruptCopies_ClockMovedBack_KeepsCurrentRejection()
        {
            for (int i = 1; i <= 3; i++)
            {
                string path = savePath + ".corrupt-20990101-00000" + i;
                File.WriteAllText(path, "previous");
                File.SetLastWriteTimeUtc(path, new DateTime(2099, 1, 1, 0, 0, i, DateTimeKind.Utc));
            }
            File.WriteAllText(savePath, "{}");

            manager.LoadOrCreateData();

            string[] copies = Directory.GetFiles(tempDirectory, "villadelchef_save.json.corrupt-*");
            Assert.AreEqual(3, copies.Length);
            Assert.IsTrue(Array.Exists(copies, path => File.ReadAllText(path) == "{}"));
        }

        [Test]
        public void ValidSave_DoesNotCreateCorruptCopy()
        {
            SaveData valid = new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                economyPriceVersion = 1,
                coins = 1234
            };
            File.WriteAllText(savePath, JsonUtility.ToJson(valid));

            manager.LoadOrCreateData();

            string[] corruptCopies = Directory.GetFiles(tempDirectory, "villadelchef_save.json.corrupt-*");
            Assert.AreEqual(0, corruptCopies.Length, "Un save válido no debe generar copias forenses.");
            Assert.AreEqual(1234, manager.CurrentSave.coins);
        }
    }
}
#endif
