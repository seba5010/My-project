using System.Collections;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Restaurant;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    public sealed class WorkerTaskRoutineEditModeTests
    {
        [Test]
        public void ReleaseWithoutCounter_ClearsCarriedDishAndReturnsToIdle()
        {
            Assert.IsTrue(DeliveryCounter.Instance == null);
            var workerObject = new GameObject("WorkerTest");
            var dishObject = new GameObject("DishTest");
            try
            {
                var worker = workerObject.AddComponent<WorkerController>();
                worker.currentState = WorkerState.ReturningDish;
                worker.carryingDish = dishObject.AddComponent<DishInstance>();
                worker.carryingDish.isReserved = true;

                IEnumerator task = WorkerController.RunTaskRoutine(worker.ReturnDishRoutine(), worker.ReleaseReservations);
                Assert.IsFalse(task.MoveNext(), "Sin mostrador no debe esperar otro ciclo.");
                Assert.IsNull(worker.carryingDish);
                Assert.IsTrue(dishObject == null);
                Assert.AreEqual(WorkerState.Idle, worker.currentState);
                worker.ReleaseReservations();
                Assert.IsTrue(worker.IsAvailableForKitchenCommand);
            }
            finally
            {
                Object.DestroyImmediate(workerObject);
                if (dishObject != null) Object.DestroyImmediate(dishObject);
            }
        }

        [Test]
        public void ImmediateCompletion_ReleasesExactlyOnce()
        {
            int releases = 0;
            IEnumerator task = WorkerController.RunTaskRoutine(Empty(), () => releases++);
            Assert.IsFalse(task.MoveNext());
            ((System.IDisposable)task).Dispose();
            Assert.AreEqual(1, releases);

            IEnumerator Empty() { yield break; }
        }

        [Test]
        public void NestedWalkException_ReleasesWorkerAndPropagatesError()
        {
            var workerObject = new GameObject("WorkerTest");
            try
            {
                var worker = workerObject.AddComponent<WorkerController>();
                worker.currentState = WorkerState.WalkingToTakeOrder;
                IEnumerator task = WorkerController.RunTaskRoutine(Parent(), worker.ReleaseReservations);
                Assert.IsTrue(task.MoveNext());
                Assert.IsInstanceOf<WaitForFixedUpdate>(task.Current);
                Assert.Throws<System.InvalidOperationException>(() => task.MoveNext());
                Assert.IsTrue(worker.IsAvailableForKitchenCommand);
            }
            finally
            {
                Object.DestroyImmediate(workerObject);
            }

            IEnumerator Parent() { yield return Walk(); }
            IEnumerator Walk()
            {
                yield return new WaitForFixedUpdate();
                throw new System.InvalidOperationException("Fallo de ruta");
            }
        }

        [Test]
        public void Cancellation_DisposesWalkAndReturnBeforeReleasingTask()
        {
            string events = "";
            IEnumerator task = WorkerController.RunTaskRoutine(Delivery(), () => events += "release");
            Assert.IsTrue(task.MoveNext());
            Assert.IsNull(task.Current);
            Assert.IsEmpty(events);
            ((System.IDisposable)task).Dispose();
            Assert.IsFalse(task.MoveNext());
            Assert.AreEqual("walk return release", events);

            IEnumerator Delivery() { yield return ReturnDish(); }
            IEnumerator ReturnDish()
            {
                try { yield return Walk(); }
                finally { events += "return "; }
            }
            IEnumerator Walk()
            {
                try
                {
                    yield return null;
                    events += "unexpected movement";
                }
                finally { events += "walk "; }
            }
        }
    }
}
