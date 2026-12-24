#if UNITY_EDITOR
using System;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    public sealed class RecuperacionGuardadoEditModeTests
    {
        const string First = "VDC.FirstSession.Memory";
        const string Service = "VDC.Service.Memory";
        bool first, service;
        string folder, path;
        GameObject host;
        SaveManager manager;

        [SetUp]
        public void SetUp()
        {
            first = SessionState.GetBool(First, false);
            service = SessionState.GetBool(Service, false);
            SessionState.SetBool(First, false);
            SessionState.SetBool(Service, false);
            folder = Path.Combine(Path.GetTempPath(), "vdc_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            path = Path.Combine(folder, "villadelchef_save.json");
            SaveManager.SetSaveFilePathForTests(path);
            host = new GameObject("RecuperacionGuardado");
            host.SetActive(false);
            manager = host.AddComponent<SaveManager>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(host);
            SaveManager.ClearSaveFilePathForTests();
            SessionState.SetBool(First, first);
            SessionState.SetBool(Service, service);
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        static string Partida(int xp) => JsonUtility.ToJson(new SaveData {
            saveVersion = SaveManager.CURRENT_SAVE_VERSION, economyPriceVersion = 1,
            experience = xp, hasStartedGame = true
        });

        void VerificarCopia(string archivo, byte[] original)
        {
            var copies = Directory.GetFiles(folder, Path.GetFileName(archivo) + ".corrupt-*");
            Assert.AreEqual(1, copies.Length);
            CollectionAssert.AreEqual(original, File.ReadAllBytes(copies[0]));
        }

        [TestCase("{\"experience\":153,")]
        [TestCase("json invalido")]
        public void PrincipalRechazado_RecuperaYConservaRespaldo(string roto)
        {
            File.WriteAllText(path, roto);
            File.WriteAllText(path + ".bak", Partida(37));
            var backup = File.ReadAllBytes(path + ".bak");
            manager.LoadOrCreateData();
            Assert.IsTrue(manager.RestoredFromBackup);
            Assert.AreEqual(37, manager.CurrentSave.experience);
            Assert.IsTrue(manager.SaveGame());
            CollectionAssert.AreEqual(backup, File.ReadAllBytes(path + ".bak"));
        }

        [Test]
        public void AmbosCorruptos_CreaPartidaYConservaAmbosOriginales()
        {
            File.WriteAllText(path, "{");
            File.WriteAllText(path + ".bak", "roto");
            var principal = File.ReadAllBytes(path);
            var backup = File.ReadAllBytes(path + ".bak");
            Assert.DoesNotThrow(manager.LoadOrCreateData);
            Assert.IsFalse(manager.RestoredFromBackup);
            Assert.IsFalse(manager.CurrentSave.hasStartedGame);
            Assert.AreEqual(0, manager.CurrentSave.experience);
            Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION,
                JsonUtility.FromJson<SaveData>(File.ReadAllText(path)).saveVersion);
            VerificarCopia(path, principal);
            VerificarCopia(path + ".bak", backup);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void TemporalHuerfano_NoDesplazaPrincipalNiRespaldo(bool principal)
        {
            if (principal) File.WriteAllText(path, Partida(31));
            File.WriteAllText(path + ".bak", Partida(22));
            File.WriteAllText(path + ".tmp", principal ? Partida(99) : "{");
            manager.LoadOrCreateData();
            Assert.AreEqual(!principal, manager.RestoredFromBackup);
            Assert.AreEqual(principal ? 31 : 22, manager.CurrentSave.experience);
        }

        [Test]
        public void Version15_ConservaProgresoYCompletaCampos()
        {
            File.WriteAllText(path, "{\"saveVersion\":15,\"experience\":72,\"economyPriceVersion\":1}");
            manager.LoadOrCreateData();
            Assert.AreEqual(72, manager.CurrentSave.experience);
            Assert.IsTrue(manager.CurrentSave.usarCompresion);
            Assert.IsNotNull(manager.CurrentSave.campaignObjectives);
            var migrated = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            Assert.AreEqual(SaveManager.CURRENT_SAVE_VERSION, migrated.saveVersion);
            Assert.IsTrue(migrated.usarCompresion);
        }

        [Test]
        public void TemporalBloqueado_FallaEscrituraSinPerderPartida()
        {
            File.WriteAllText(path, Partida(41));
            File.WriteAllText(path + ".bak", Partida(12));
            var principal = File.ReadAllBytes(path);
            var backup = File.ReadAllBytes(path + ".bak");
            manager.LoadOrCreateData();
            manager.CurrentSave.experience = 88;
            manager.MarkDirty();
            using (File.Open(path + ".tmp", FileMode.Create, FileAccess.Write, FileShare.None))
            {
                LogAssert.Expect(LogType.Error, new Regex("Failed to save game:"));
                Assert.IsFalse(manager.SaveGame());
            }
            Assert.IsTrue(manager.isSaveDirty);
            CollectionAssert.AreEqual(principal, File.ReadAllBytes(path));
            CollectionAssert.AreEqual(backup, File.ReadAllBytes(path + ".bak"));
            Assert.IsTrue(manager.SaveGame());
            CollectionAssert.AreEqual(principal, File.ReadAllBytes(path + ".bak"));
        }

        [Test]
        public void PrincipalBloqueado_ReintentaCopiaAntesDeSobrescribir()
        {
            File.WriteAllText(path, "{");
            var original = File.ReadAllBytes(path);
            using (File.Open(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
            {
                manager.LoadOrCreateData();
                Assert.IsFalse(manager.CurrentSave.hasStartedGame);
                Assert.IsFalse(manager.SaveGame());
            }
            CollectionAssert.AreEqual(original, File.ReadAllBytes(path));
            Assert.IsTrue(manager.SaveGame());
            VerificarCopia(path, original);
        }
    }
}
#endif
