#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Narrative;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// REV_CAPITULOS: regresión EditMode de bugs reales de la campaña CH01-CH16.
    /// - CH02 no debe repetir desbloqueo al reanudar y debe completarse al cocinar.
    /// - CH03 no debe atascar la campaña en lanzamiento solo-restaurante.
    /// - CH12 debe parsear CH10+ y no duplicar conteo por evento repetido.
    /// - CH14 no debe disparar unlock de capítulo por cada logro individual.
    /// - CH15 no debe duplicar progreso/recompensa al reabrir.
    /// </summary>
    [Category("VDC_L4_12_REV_CAPITULOS")]
    public class ChapterCampaignResumeEditModeTests
    {
        private class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public override SaveData CurrentSave { get => mockData; set => mockData = value; }
            public override SaveData SaveData => mockData;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private readonly List<GameObject> objects = new List<GameObject>();
        private readonly List<ScriptableObject> scriptables = new List<ScriptableObject>();
        private MockSaveManager mockSave;

        [SetUp]
        public void SetUp()
        {
            Cleanup();
            var saveGo = new GameObject("MockSaveManager_REV_CAPITULOS");
            objects.Add(saveGo);
            mockSave = saveGo.AddComponent<MockSaveManager>();
            mockSave.CurrentSave = new SaveData
            {
                saveVersion = SaveManager.CURRENT_SAVE_VERSION,
                level = 1,
                coins = 0,
                quests = new List<QuestSaveData>()
            };
            SetSingleton(typeof(SaveManager), "_instance", mockSave);
        }

        [TearDown]
        public void TearDown() => Cleanup();

        [Test]
        public void CH02_ResumeCompleted_DoesNotRefireUnlock_AndRecipeCompletesChapter()
        {
            mockSave.CurrentSave.ch01Completed = true;
            mockSave.CurrentSave.ch01ServicesServed = 1;
            mockSave.CurrentSave.ch02Unlocked = true;
            mockSave.CurrentSave.ch02RecipesCooked = 1;
            mockSave.CurrentSave.ch02ClientsServed = 0;

            var go = CreateObject("CH01_02");
            var chapter = go.AddComponent<Chapter01_02_PrimerFuego>();

            int unlockCount = 0;
            Action<string, string> handler = (id, _) => { if (id == "CH02") unlockCount++; };
            ChapterUnlockedEvents.OnChapterUnlocked += handler;
            try
            {
                chapter.Initialize();
                Assert.AreEqual(ChapterState.Completado, chapter.ch02State, "CH02 completado debe reanudarse como Completado.");

                ChapterGameEvents.TriggerCustomerServed(ScriptableObject.CreateInstance<CustomerSO>());
                Assert.AreEqual(0, unlockCount, "Reanudar CH02 completado no debe repetir unlock/recompensa.");
            }
            finally
            {
                ChapterUnlockedEvents.OnChapterUnlocked -= handler;
            }

            // Caso fresco: cocinar debe completar CH02 (no quedar atascado esperando otro evento).
            Cleanup();
            SetUp();
            mockSave.CurrentSave.ch01Completed = true;
            mockSave.CurrentSave.ch01ServicesServed = 1;
            mockSave.CurrentSave.ch02Unlocked = true;
            mockSave.CurrentSave.ch02RecipesCooked = 0;

            var go2 = CreateObject("CH01_02_Fresh");
            var fresh = go2.AddComponent<Chapter01_02_PrimerFuego>();
            int freshUnlocks = 0;
            Action<string, string> handler2 = (id, _) => { if (id == "CH02") freshUnlocks++; };
            ChapterUnlockedEvents.OnChapterUnlocked += handler2;
            try
            {
                fresh.Initialize();
                ChapterGameEvents.TriggerRecipeCooked(ScriptableObject.CreateInstance<RecipeSO>());
                Assert.AreEqual(ChapterState.Completado, fresh.ch02State, "Cocinar la primera receta debe completar CH02.");
                Assert.AreEqual(1, freshUnlocks, "El unlock de CH02 debe emitirse una sola vez.");
            }
            finally
            {
                ChapterUnlockedEvents.OnChapterUnlocked -= handler2;
            }
        }

        [Test]
        public void CH03_RestaurantOnlyInventory_UnlocksWithoutCitySuppliers()
        {
            var go = CreateObject("CH03");
            var chapter = go.AddComponent<Chapter03_IngredienteFaltante>();
            chapter.Initialize();

            int unlockCount = 0;
            Action<string, string> handler = (id, _) => { if (id == "CH03") unlockCount++; };
            ChapterUnlockedEvents.OnChapterUnlocked += handler;
            try
            {
                ChapterGameEvents.TriggerInventoryChanged(new Dictionary<string, int>
                {
                    { "ing_pan", 2 },
                    { "ing_tomate", 1 },
                    { "ing_queso", 3 }
                });

                Assert.IsTrue(chapter.IsUnlocked(), "CH03 debe poder completarse con inventario real en restaurante (sin ciudad).");
                Assert.AreEqual(1, unlockCount, "CH03 no debe emitir unlock duplicado.");
            }
            finally
            {
                ChapterUnlockedEvents.OnChapterUnlocked -= handler;
            }
        }

        [Test]
        public void CH12_ParsesDoubleDigitChapterIds_AndIgnoresDuplicateUnlock()
        {
            var go = CreateObject("CH12");
            var chapter = go.AddComponent<Chapter12_CampanaCompleta>();

            chapter.MarcarCapituloDesbloqueado("CH10");
            chapter.MarcarCapituloDesbloqueado("CH10");
            chapter.MarcarCapituloDesbloqueado("CH11");

            Assert.AreEqual(2, chapter.GetCapitulosDesbloqueados(), "CH12 debe contar CH10/CH11 una sola vez.");
        }

        [Test]
        public void CH14_DoesNotEmitChapterUnlockPerAchievement_OnlyAtThreshold()
        {
            var go = CreateObject("CH14");
            var chapter = go.AddComponent<Chapter14_LogrosTrofeos>();
            chapter.Initialize();

            int ch14Unlocks = 0;
            Action<string, string> handler = (id, _) => { if (id == "CH14") ch14Unlocks++; };
            ChapterUnlockedEvents.OnChapterUnlocked += handler;
            try
            {
                chapter.ActualizarProgresoLogro("Cocinero Novato", 10);
                Assert.AreEqual(0, ch14Unlocks, "Un logro individual no debe marcar CH14 como capítulo desbloqueado.");

                // Forzar umbral: 15 logros desbloqueados.
                for (int i = 0; i < chapter.definicionesLogros.Count && chapter.totalLogrosDesbloqueados < 15; i++)
                {
                    var logro = chapter.definicionesLogros[i];
                    if (logro == null || logro.desbloqueado) continue;
                    chapter.ActualizarProgresoLogro(logro.nombreLogro, logro.progresoRequerido);
                }

                Assert.GreaterOrEqual(chapter.totalLogrosDesbloqueados, 15);
                Assert.AreEqual(1, ch14Unlocks, "CH14 debe emitirse una sola vez al alcanzar el umbral.");
            }
            finally
            {
                ChapterUnlockedEvents.OnChapterUnlocked -= handler;
            }
        }

        [Test]
        public void CH15_Reinitialize_DoesNotDuplicateSeasonProgress()
        {
            var go = CreateObject("CH15");
            var chapter = go.AddComponent<Chapter15_EventosEstacionales>();
            chapter.Initialize();

            int firstCount = chapter.eventosEstacionalesActivados;
            int firstHistory = chapter.historialEventos.Count;
            Assert.Greater(firstCount, 0, "La estación real debe activarse en restaurante sin depender de ciudad.");

            chapter.Initialize();

            Assert.AreEqual(firstCount, chapter.eventosEstacionalesActivados, "Reabrir/reinicializar no debe duplicar progreso estacional.");
            Assert.AreEqual(firstHistory, chapter.historialEventos.Count, "No debe duplicar historial de la misma estación.");
        }

        private GameObject CreateObject(string name)
        {
            var go = new GameObject(name);
            objects.Add(go);
            return go;
        }

        private void Cleanup()
        {
            for (int i = 0; i < objects.Count; i++)
            {
                if (objects[i] != null) UnityEngine.Object.DestroyImmediate(objects[i]);
            }
            objects.Clear();

            for (int i = 0; i < scriptables.Count; i++)
            {
                if (scriptables[i] != null) UnityEngine.Object.DestroyImmediate(scriptables[i]);
            }
            scriptables.Clear();

            ClearSingleton(typeof(SaveManager), "_instance");
            SaveManager.ClearSaveFilePathForTests();
        }

        private static void SetSingleton(Type type, string memberName, object value)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo field = type.GetField(memberName, flags);
            if (field != null)
            {
                field.SetValue(null, value);
                return;
            }

            PropertyInfo prop = type.GetProperty(memberName, flags);
            if (prop != null && prop.CanWrite)
            {
                prop.SetValue(null, value);
                return;
            }

            Assert.Fail($"SetSingleton: no se encontró campo ni propiedad escribible '{memberName}' en {type.Name}.");
        }

        private static void ClearSingleton(Type type, string memberName)
        {
            SetSingleton(type, memberName, null);
        }
    }
}
#endif
