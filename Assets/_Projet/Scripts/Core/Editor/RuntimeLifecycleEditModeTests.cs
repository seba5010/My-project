#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// VDC-L4-12 / ORDEN_RUNTIME_LIFECYCLE: valida el comportamiento de RuntimeLifecycle.IsQuitting
    /// y MarkQuitting en modo editor, asegurando que los caminos normales de reparenting
    /// (ObjectPoolManager.Despawn, etc.) no se ven afectados cuando IsQuitting es false.
    /// </summary>
    [TestFixture]
    [Category("VDC_L4_12_RUNTIME_LIFECYCLE")]
    public sealed class RuntimeLifecycleEditModeTests
    {
        private static readonly FieldInfo QuittingField = typeof(RuntimeLifecycle)
            .GetField("quitting", BindingFlags.NonPublic | BindingFlags.Static);
        private bool previousQuitting;

        [SetUp]
        public void SetUp()
        {
            previousQuitting = RuntimeLifecycle.IsQuitting;
            Assert.IsNotNull(QuittingField);
            QuittingField.SetValue(null, false);
        }

        [TearDown]
        public void TearDown()
        {
            QuittingField.SetValue(null, previousQuitting);
        }

        [Test]
        public void ResetStatics_ClearsQuittingAfterShutdown()
        {
            RuntimeLifecycle.MarkQuitting();
            var reset = typeof(RuntimeLifecycle).GetMethod("ResetStatics", BindingFlags.NonPublic | BindingFlags.Static);
            Assert.IsNotNull(reset);
            reset.Invoke(null, null);
            Assert.IsFalse(RuntimeLifecycle.IsQuitting);
        }

        [Test]
        public void MarkQuitting_SetsIsQuittingToTrue()
        {
            Assert.IsFalse(RuntimeLifecycle.IsQuitting);
            RuntimeLifecycle.MarkQuitting();
            Assert.IsTrue(RuntimeLifecycle.IsQuitting);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void Despawn_ReturnsToContainerOnlyWhenNotQuitting(bool quitting)
        {
            const string key = "test_pool";
            var root = new GameObject("ObjectPoolManager_Test");
            var template = new GameObject("TempTestObj");
            try
            {
                var pool = root.AddComponent<ObjectPoolManager>();
                pool.Prewarm(key, template, 1);
                var spawned = pool.Spawn(key, Vector3.zero, Quaternion.identity);
                Assert.IsNotNull(spawned);
                Assert.IsTrue(spawned.activeSelf);
                var container = spawned.transform.parent;
                Assert.AreSame(root.transform, container.parent);
                spawned.transform.SetParent(template.transform);

                if (quitting) RuntimeLifecycle.MarkQuitting();
                pool.Despawn(key, spawned);

                Assert.AreSame(quitting ? template.transform : container, spawned.transform.parent);
                Assert.IsFalse(spawned.activeSelf);
                Assert.AreEqual(1, pool.GetAvailableCount(key));
            }
            finally
            {
                Object.DestroyImmediate(template);
                Object.DestroyImmediate(root);
            }
        }
    }
}
#endif
