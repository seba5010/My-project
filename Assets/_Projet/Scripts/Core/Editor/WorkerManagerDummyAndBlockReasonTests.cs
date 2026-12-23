using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;

namespace VillaDelChef.Core.Editor
{
    public class WorkerManagerDummyAndBlockReasonTests
    {
        [Test]
        public void DisableSceneWorkerByNameIfDummy_DisablesActiveWorkerTomasDummy()
        {
            GameObject dummy = new GameObject("Worker_Tomas");
            dummy.SetActive(true);

            RestaurantBootstrap.DisableRestaurantSceneDummyWorkers();

            bool isActive = dummy.activeSelf;
            Object.DestroyImmediate(dummy);

            Assert.IsFalse(isActive, "Worker_Tomas dummy activo debe desactivarse en restaurante (regla 4.5 / H10).");
        }

        [Test]
        public void DisableSceneWorkerByNameIfDummy_KeepsInactiveWorkerTomasInactive()
        {
            GameObject dummy = new GameObject("Worker_Tomas");
            dummy.SetActive(false);

            RestaurantBootstrap.DisableRestaurantSceneDummyWorkers();

            bool isActive = dummy.activeSelf;
            Object.DestroyImmediate(dummy);

            Assert.IsFalse(isActive, "Worker_Tomas inactivo debe permanecer inactivo sin errores.");
        }

        [Test]
        public void DisableSceneWorkerByNameIfDummy_DoesNotDisableManagedWorkerHelper()
        {
            var previous = WorkerManager.Instance;
            var instance = typeof(WorkerManager).GetProperty(nameof(WorkerManager.Instance),
                BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
            GameObject managerGO = null;
            GameObject workerGO = null;
            try
            {
                instance.SetValue(null, null);
                managerGO = new GameObject("WorkerManager_Test");
                var manager = managerGO.AddComponent<WorkerManager>();
                instance.SetValue(null, manager);

                workerGO = new GameObject("Worker_Helper");
                var worker = workerGO.AddComponent<WorkerController>();
                manager.activeWorkers.Add(worker);

                RestaurantBootstrap.DisableRestaurantSceneDummyWorkers();

                Assert.IsTrue(workerGO.activeSelf, "El ayudante gestionado debe seguir activo.");
                Assert.Contains(worker, manager.activeWorkers);
            }
            finally
            {
                instance.SetValue(null, previous);
                if (workerGO != null) Object.DestroyImmediate(workerGO);
                if (managerGO != null) Object.DestroyImmediate(managerGO);
            }
        }

        [Test]
        public void DisableRestaurantSceneDummyWorkers_DisablesTomasAndUnmanagedHelper()
        {
            GameObject tomas = new GameObject("Worker_Tomas");
            tomas.SetActive(true);
            GameObject helperDummy = new GameObject("Worker_Helper");
            helperDummy.SetActive(true);

            RestaurantBootstrap.DisableRestaurantSceneDummyWorkers();

            bool tomasActive = tomas.activeSelf;
            bool helperActive = helperDummy.activeSelf;

            Object.DestroyImmediate(helperDummy);
            Object.DestroyImmediate(tomas);

            Assert.IsFalse(tomasActive, "Worker_Tomas dummy debe desactivarse.");
            Assert.IsFalse(helperActive, "Worker_Helper dummy no gestionado debe desactivarse.");
        }

        [Test]
        public void SyncWorkerBlockReasonsToSave_WritesCurrentReasonByWorkerId()
        {
            SaveData data = new SaveData();
            WorkerSO workerData = ScriptableObject.CreateInstance<WorkerSO>();
            workerData.workerID = "worker_test_01";

            GameObject workerGO = new GameObject("Worker_Test");
            WorkerController worker = workerGO.AddComponent<WorkerController>();
            worker.workerData = workerData;
            worker.currentBlockReason = BlockReason.MissingIngredients;

            List<WorkerController> workers = new List<WorkerController>();
            workers.Add(worker);

            WorkerManager.SyncWorkerBlockReasonsToSave(data, workers);

            bool hasEntry = data.workerBlockReasons.ContainsKey("worker_test_01");
            int storedReason = hasEntry ? data.workerBlockReasons["worker_test_01"] : -1;

            Object.DestroyImmediate(workerGO);
            Object.DestroyImmediate(workerData);

            Assert.IsTrue(hasEntry, "Debe persistirse el motivo de bloqueo del worker activo.");
            Assert.AreEqual((int)BlockReason.MissingIngredients, storedReason, "Debe guardarse el enum actual de bloqueo.");
        }

        [Test]
        public void SyncWorkerBlockReasonsToSave_ClearsStaleEntriesAndHandlesNullWorkers()
        {
            SaveData data = new SaveData();
            data.workerBlockReasons["stale_worker"] = (int)BlockReason.PathBlocked;

            WorkerManager.SyncWorkerBlockReasonsToSave(data, null);

            bool hasStaleEntry = data.workerBlockReasons.ContainsKey("stale_worker");
            int count = data.workerBlockReasons.Count;

            Assert.IsFalse(hasStaleEntry, "Las entradas stale deben limpiarse al sincronizar.");
            Assert.AreEqual(0, count, "Sin workers activos el diccionario debe quedar vacío.");
        }

        [Test]
        public void SyncWorkerBlockReasonsToSave_IgnoresWorkersWithoutValidId()
        {
            SaveData data = new SaveData();
            GameObject workerGO = new GameObject("Worker_NoId");
            WorkerController worker = workerGO.AddComponent<WorkerController>();
            worker.workerData = null;
            worker.currentBlockReason = BlockReason.CounterFull;

            List<WorkerController> workers = new List<WorkerController>();
            workers.Add(worker);

            WorkerManager.SyncWorkerBlockReasonsToSave(data, workers);

            int count = data.workerBlockReasons.Count;
            Object.DestroyImmediate(workerGO);

            Assert.AreEqual(0, count, "No debe persistirse un worker sin workerID válido.");
        }
    }
}
