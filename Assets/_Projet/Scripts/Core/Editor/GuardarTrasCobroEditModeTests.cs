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
    /// Pruebas EditMode para RequestSaveSoon(string motivo) en SaveManager (hallazgo AGC-01).
    /// Usa un mock polimorfico de SaveManager (regla R19) y nunca escribe el guardado real.
    /// </summary>
    [Category("L4_12_GUARDAR_TRAS_COBRO")]
    public sealed class GuardarTrasCobroEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData mockSaveData = new SaveData { hasStartedGame = true };
            private bool mockLoadingSession;

            public int SaveGameCallCount { get; private set; }
            public int MarkDirtyCallCount { get; private set; }

            public override SaveData CurrentSave
            {
                get => mockSaveData;
                set => mockSaveData = value;
            }

            public override SaveData SaveData => mockSaveData;

            protected override bool IsLoadingSession => mockLoadingSession;

            public void SetLoadingSessionForTest(bool loading)
            {
                mockLoadingSession = loading;
            }

            public void AdvanceSaveSoonForTest(float unscaledDeltaTime)
            {
                TickSaveSoon(unscaledDeltaTime);
            }

            public override void MarkDirty()
            {
                MarkDirtyCallCount++;
                base.MarkDirty();
            }

            public override bool SaveGame()
            {
                SaveGameCallCount++;
                return true;
            }
        }

        private string tempDir;
        private string tempSavePath;
        private string previousSavePathOverride;
        private float previousTimeScale;

        [SetUp]
        public void SetUp()
        {
            tempDir = Path.Combine(Path.GetTempPath(), "VDC_GuardarTrasCobro_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            tempSavePath = Path.Combine(tempDir, SaveManager.SAVE_FILE_NAME);

            FieldInfo overrideField = typeof(SaveManager).GetField("saveFilePathOverride", BindingFlags.Static | BindingFlags.NonPublic);
            previousSavePathOverride = overrideField != null ? (string)overrideField.GetValue(null) : null;
            SaveManager.SetSaveFilePathForTests(tempSavePath);

            SetStaticField(typeof(SaveManager), "_applicationQuitting", false);
            SetStaticField(typeof(SaveManager), "_instance", null);
            previousTimeScale = Time.timeScale;
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = previousTimeScale;
            SaveManager.SetSaveFilePathForTests(previousSavePathOverride);
            SetStaticField(typeof(SaveManager), "_applicationQuitting", false);
            SetStaticField(typeof(SaveManager), "_instance", null);

            if (Directory.Exists(tempDir))
            {
                try { Directory.Delete(tempDir, true); }
                catch { /* Limpieza best-effort en temp */ }
            }
        }

        [Test]
        public void RequestSaveSoon_MultipleRequestsInRow_DebouncesAndSavesOnceAfterLastRequest()
        {
            var go = new GameObject("MockSaveManager_Debounce");
            try
            {
                var mock = go.AddComponent<MockSaveManager>();
                Assert.AreSame(mock, SaveManager.Instance);

                SaveManager.Instance.RequestSaveSoon("cobro_1");
                mock.AdvanceSaveSoonForTest(0.9f);
                Assert.AreEqual(0, mock.SaveGameCallCount, "No debe guardar antes de 1.5 s.");

                // Segunda y tercera solicitud reinician la ventana de 1.5 s
                SaveManager.Instance.RequestSaveSoon("cobro_2");
                mock.AdvanceSaveSoonForTest(1.0f);
                Assert.AreEqual(0, mock.SaveGameCallCount, "El antirrebote debe reiniciar el temporizador tras cobro_2.");

                SaveManager.Instance.RequestSaveSoon("cobro_3");
                mock.AdvanceSaveSoonForTest(1.4f);
                Assert.AreEqual(0, mock.SaveGameCallCount, "No debe guardar a los 1.4 s de la ultima solicitud.");

                mock.AdvanceSaveSoonForTest(0.15f);
                Assert.AreEqual(1, mock.SaveGameCallCount, "Varias solicitudes seguidas deben producir un solo guardado.");
                Assert.IsFalse(mock.isSaveDirty, "Debe limpiar isSaveDirty tras guardar correctamente.");

                // Ticks adicionales no deben volver a guardar
                mock.AdvanceSaveSoonForTest(2.0f);
                Assert.AreEqual(1, mock.SaveGameCallCount);
                Assert.IsFalse(File.Exists(tempSavePath), "El mock no debe escribir en disco.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void RequestSaveSoon_DuringPauseTimeScaleZero_SavesUsingUnscaledTime()
        {
            var go = new GameObject("MockSaveManager_Paused");
            try
            {
                var mock = go.AddComponent<MockSaveManager>();
                Time.timeScale = 0f;

                mock.RequestSaveSoon("cobro_pausa");
                mock.AdvanceSaveSoonForTest(1.5f);

                Assert.AreEqual(1, mock.SaveGameCallCount, "Debe guardar aunque Time.timeScale sea 0 (tiempo no escalado).");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void RequestSaveSoon_DuringLoadingSession_DoesNotSave()
        {
            var go = new GameObject("MockSaveManager_Loading");
            try
            {
                var mock = go.AddComponent<MockSaveManager>();
                mock.SetLoadingSessionForTest(true);

                mock.RequestSaveSoon("cobro_durante_carga");
                mock.AdvanceSaveSoonForTest(2.0f);
                Assert.AreEqual(0, mock.SaveGameCallCount, "No debe ejecutar guardado durante LoadingSession.");
                Assert.AreEqual(1, mock.MarkDirtyCallCount, "Debe marcar dirty para que el autosave la persista al terminar la carga.");

                // También si LoadingSession se activa mientras el temporizador estaba pendiente
                mock.SetLoadingSessionForTest(false);
                mock.RequestSaveSoon("cobro_antes_de_carga");
                mock.SetLoadingSessionForTest(true);
                mock.AdvanceSaveSoonForTest(2.0f);
                Assert.AreEqual(0, mock.SaveGameCallCount, "No debe guardar si LoadingSession esta activo al vencer el antirrebote.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void RequestSaveSoon_PendingRequestDuringLoading_DefersAndSavesAfterLoadEnds()
        {
            var go = new GameObject("MockSaveManager_LoadingDefer");
            try
            {
                var mock = go.AddComponent<MockSaveManager>();

                mock.RequestSaveSoon("cobro_antes_de_carga");
                mock.SetLoadingSessionForTest(true);
                mock.AdvanceSaveSoonForTest(2.0f);
                Assert.AreEqual(0, mock.SaveGameCallCount, "No debe guardar mientras LoadingSession siga activo.");

                mock.SetLoadingSessionForTest(false);
                mock.AdvanceSaveSoonForTest(1.4f);
                Assert.AreEqual(0, mock.SaveGameCallCount, "Al terminar la carga debe respetar el antirrebote restante.");

                mock.AdvanceSaveSoonForTest(0.15f);
                Assert.AreEqual(1, mock.SaveGameCallCount, "La solicitud pendiente no debe perderse; debe guardarse al terminar la carga.");
                Assert.IsFalse(mock.isSaveDirty, "Debe limpiar isSaveDirty tras guardar correctamente.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void RequestSaveSoon_WithoutStartedGameOrNullSave_DoesNotSave()
        {
            var go = new GameObject("MockSaveManager_InvalidState");
            try
            {
                var mock = go.AddComponent<MockSaveManager>();

                mock.CurrentSave.hasStartedGame = false;
                mock.RequestSaveSoon("sin_iniciar");
                mock.AdvanceSaveSoonForTest(2.0f);
                Assert.AreEqual(0, mock.SaveGameCallCount, "No debe guardar si hasStartedGame es false.");

                mock.CurrentSave = null;
                mock.RequestSaveSoon("save_nulo");
                mock.AdvanceSaveSoonForTest(2.0f);
                Assert.AreEqual(0, mock.SaveGameCallCount, "No debe guardar si CurrentSave es null.");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private static void SetStaticField(Type type, string fieldName, object value)
        {
            FieldInfo field = type.GetField(fieldName, BindingFlags.Static | BindingFlags.NonPublic);
            if (field != null)
            {
                field.SetValue(null, value);
            }
        }
    }
}
#endif
