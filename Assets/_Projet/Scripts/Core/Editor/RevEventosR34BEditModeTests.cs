using System;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Narrative;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// Cobertura de la revisión R34B/L4-12 (REV_EVENTOS_R34B):
    /// - ChapterGameEvents (Narrative) aísla excepciones por suscriptor y salta targets Unity destruidos.
    /// Solo usa miembros públicos (eventos y Trigger*).
    /// </summary>
    public class RevEventosR34BEditModeTests
    {
        [Test]
        public void ChapterGameEvents_SafeInvoke_ContinuesAfterSubscriberException()
        {
            int calls = 0;
            Action<int> throwing = _ => throw new InvalidOperationException("boom");
            Action<int> counting = _ => calls++;

            ChapterGameEvents.OnGoldChanged += throwing;
            ChapterGameEvents.OnGoldChanged += counting;
            try
            {
                Assert.DoesNotThrow(() => ChapterGameEvents.TriggerGoldChanged(321));
                Assert.AreEqual(1, calls, "Un suscriptor posterior debe ejecutarse aunque uno anterior lance excepción.");
            }
            finally
            {
                ChapterGameEvents.OnGoldChanged -= throwing;
                ChapterGameEvents.OnGoldChanged -= counting;
            }
        }

        [Test]
        public void ChapterGameEvents_SafeInvoke_SkipsDestroyedUnityObjectTarget()
        {
            var go = new GameObject("R34B_DestroyedSubscriber");
            var probe = go.AddComponent<R34BEventProbe>();
            int calls = 0;
            Action<int> counting = _ => calls++;

            ChapterGameEvents.OnGoldChanged += probe.HandleGoldChanged;
            ChapterGameEvents.OnGoldChanged += counting;
            UnityEngine.Object.DestroyImmediate(go);

            try
            {
                Assert.DoesNotThrow(() => ChapterGameEvents.TriggerGoldChanged(10));
                Assert.AreEqual(0, probe.CoinsCalls, "El target destruido no debe recibir la llamada.");
                Assert.AreEqual(1, calls, "El target UnityEngine.Object destruido debe saltarse y no bloquear a los demás.");
            }
            finally
            {
                ChapterGameEvents.OnGoldChanged -= probe.HandleGoldChanged;
                ChapterGameEvents.OnGoldChanged -= counting;
            }
        }

        [Test]
        public void ChapterGameEvents_SafeInvoke_MultiArg_ContinuesAfterSubscriberException()
        {
            int calls = 0;
            Action<CustomerSO, RecipeSO, bool> throwing = (_, __, ___) => throw new InvalidOperationException("boom");
            Action<CustomerSO, RecipeSO, bool> counting = (_, __, ___) => calls++;

            ChapterGameEvents.OnOrderCompletedWithResult += throwing;
            ChapterGameEvents.OnOrderCompletedWithResult += counting;
            try
            {
                Assert.DoesNotThrow(() => ChapterGameEvents.TriggerOrderCompletedWithResult(null, null, true));
                Assert.AreEqual(1, calls, "La invocación de 3 argumentos debe aislar excepciones por suscriptor.");
            }
            finally
            {
                ChapterGameEvents.OnOrderCompletedWithResult -= throwing;
                ChapterGameEvents.OnOrderCompletedWithResult -= counting;
            }
        }

        [Test]
        public void ChapterGameEvents_SafeInvoke_DictionaryPayload_ContinuesAfterSubscriberException()
        {
            int calls = 0;
            var payload = new Dictionary<string, int> { { "ing_tomate", 2 } };
            Action<Dictionary<string, int>> throwing = _ => throw new InvalidOperationException("boom");
            Action<Dictionary<string, int>> counting = received =>
            {
                calls++;
                Assert.AreSame(payload, received, "El payload debe llegar intacto al suscriptor válido.");
            };

            ChapterGameEvents.OnInventoryChanged += throwing;
            ChapterGameEvents.OnInventoryChanged += counting;
            try
            {
                Assert.DoesNotThrow(() => ChapterGameEvents.TriggerInventoryChanged(payload));
                Assert.AreEqual(1, calls, "La invocación con payload de referencia debe continuar tras una excepción.");
            }
            finally
            {
                ChapterGameEvents.OnInventoryChanged -= throwing;
                ChapterGameEvents.OnInventoryChanged -= counting;
            }
        }

        private sealed class R34BEventProbe : MonoBehaviour
        {
            public int CoinsCalls { get; private set; }

            public void HandleGoldChanged(int amount)
            {
                CoinsCalls++;
            }
        }
    }
}
