#if UNITY_EDITOR
using System;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Managers;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// R34/L4-12 (FIX_R34_MILAGROS): MiracleManager debe recorrer GetInvocationList,
    /// saltar suscriptores UnityEngine.Object destruidos y aislar excepciones por delegado
    /// al disparar OnMiracleActivated y OnMiracleDeactivated.
    /// </summary>
    [Category("VDC_L3_MIRACLES")]
    public class MiracleR34EditModeTests
    {
        private sealed class MiracleR34Probe : MonoBehaviour
        {
            public int Calls { get; private set; }

            public void HandleMiracle(MiracleSO miracle)
            {
                Calls++;
                // Acceso a miembro Unity: tras DestroyImmediate lanzaría MissingReferenceException.
                _ = gameObject.name;
            }
        }

        private GameObject managerGO;
        private MiracleManager manager;
        private MiracleSO miracle;
        private GameObject probeGO;
        private MiracleR34Probe probe;
        private Action<MiracleSO> destroyedHandler;
        private Action<MiracleSO> activatedCounter;
        private Action<MiracleSO> deactivatedCounter;
        private int activatedCalls;
        private int deactivatedCalls;

        [SetUp]
        public void SetUp()
        {
            managerGO = new GameObject("MiracleR34_Manager");
            manager = managerGO.AddComponent<MiracleManager>();
            MiracleManager.SetInstanceForTesting(manager);

            miracle = ScriptableObject.CreateInstance<MiracleSO>();
            miracle.miracleID = "m_r34";
            miracle.miracleName = "m_r34";
            miracle.duration = 30f;
            miracle.cooldown = 0f;
            miracle.fatigueDuration = 2f;
            miracle.miraclePointsCost = 0;
            manager.allMiracles.Add(miracle);
            Assert.IsTrue(manager.TryUnlockMiracle(miracle.miracleID));

            probeGO = new GameObject("MiracleR34_Probe");
            probe = probeGO.AddComponent<MiracleR34Probe>();
            destroyedHandler = probe.HandleMiracle;
            activatedCounter = _ => activatedCalls++;
            deactivatedCounter = _ => deactivatedCalls++;

            MiracleManager.OnMiracleActivated += destroyedHandler;
            MiracleManager.OnMiracleActivated += activatedCounter;
            MiracleManager.OnMiracleDeactivated += destroyedHandler;
            MiracleManager.OnMiracleDeactivated += deactivatedCounter;

            UnityEngine.Object.DestroyImmediate(probeGO);
        }

        [TearDown]
        public void TearDown()
        {
            MiracleManager.OnMiracleActivated -= destroyedHandler;
            MiracleManager.OnMiracleActivated -= activatedCounter;
            MiracleManager.OnMiracleDeactivated -= destroyedHandler;
            MiracleManager.OnMiracleDeactivated -= deactivatedCounter;

            MiracleManager.SetInstanceForTesting(null);
            if (managerGO != null) UnityEngine.Object.DestroyImmediate(managerGO);
            if (miracle != null) UnityEngine.Object.DestroyImmediate(miracle);
        }

        [Test]
        public void ActivatedAndDeactivated_SkipDestroyedSubscriber_AndReachTheRest()
        {
            Assert.IsTrue(manager.TryActivateMiracle(miracle.miracleID));
            Assert.AreEqual(0, probe.Calls, "El suscriptor destruido no debe recibir OnMiracleActivated.");
            Assert.AreEqual(1, activatedCalls, "Los suscriptores válidos deben recibir OnMiracleActivated pese al destruido.");

            Assert.DoesNotThrow(() => manager.ForceEndActiveForTesting());
            Assert.AreEqual(0, probe.Calls, "El suscriptor destruido no debe recibir OnMiracleDeactivated.");
            Assert.AreEqual(1, deactivatedCalls, "Los suscriptores válidos deben recibir OnMiracleDeactivated pese al destruido.");
        }
    }
}
#endif
