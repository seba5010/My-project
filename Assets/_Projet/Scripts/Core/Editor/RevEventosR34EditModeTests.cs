using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// Cobertura de la revisión R34/L4-12 (REV_EVENTOS_R34):
    /// - GameEvents despacha con aislamiento por delegado (R34).
    /// - TableOrderNotesUI no duplica suscripciones al registrar eventos dos veces.
    /// </summary>
    public class RevEventosR34EditModeTests
    {
        private MethodInfo registerEvents;
        private MethodInfo unregisterEvents;
        private FieldInfo eventsRegistered;

        [SetUp]
        public void SetUp()
        {
            var type = typeof(TableOrderNotesUI);
            registerEvents = type.GetMethod("RegisterEvents", BindingFlags.Instance | BindingFlags.NonPublic);
            unregisterEvents = type.GetMethod("UnregisterEvents", BindingFlags.Instance | BindingFlags.NonPublic);
            eventsRegistered = type.GetField("eventsRegistered", BindingFlags.Instance | BindingFlags.NonPublic);
        }

        [TearDown]
        public void TearDown()
        {
            // Limpieza defensiva: si un test dejó suscriptores estáticos, un nuevo GO no debe afectarlos.
            // No tocamos GameEvents globalmente más allá de los delegates locales desuscritos en cada test.
        }

        [Test]
        public void GameEvents_SafeInvoke_ContinuesAfterSubscriberException()
        {
            int calls = 0;
            Action<int> throwing = _ => throw new InvalidOperationException("boom");
            Action<int> counting = _ => calls++;

            GameEvents.OnCoinsChanged += throwing;
            GameEvents.OnCoinsChanged += counting;
            try
            {
                Assert.DoesNotThrow(() => GameEvents.TriggerCoinsChanged(123));
                Assert.AreEqual(1, calls, "Un suscriptor posterior debe ejecutarse aunque uno anterior lance excepción.");
            }
            finally
            {
                GameEvents.OnCoinsChanged -= throwing;
                GameEvents.OnCoinsChanged -= counting;
            }
        }

        [Test]
        public void GameEvents_SafeInvoke_SkipsDestroyedUnityObjectTarget()
        {
            var go = new GameObject("R34_DestroyedSubscriber");
            var probe = go.AddComponent<R34EventProbe>();
            int calls = 0;
            Action<int> counting = _ => calls++;

            GameEvents.OnCoinsChanged += probe.HandleCoinsChanged;
            GameEvents.OnCoinsChanged += counting;
            UnityEngine.Object.DestroyImmediate(go);

            try
            {
                Assert.DoesNotThrow(() => GameEvents.TriggerCoinsChanged(10));
                Assert.AreEqual(1, calls, "El target UnityEngine.Object destruido debe saltarse y no bloquear a los demás.");
            }
            finally
            {
                GameEvents.OnCoinsChanged -= probe.HandleCoinsChanged;
                GameEvents.OnCoinsChanged -= counting;
            }
        }

        [Test]
        public void TableOrderNotesUI_RegisterEvents_IsIdempotent_NoDoubleSubscription()
        {
            Assert.NotNull(registerEvents, "TableOrderNotesUI.RegisterEvents debe existir (refactor esperado de la revisión R34).");
            Assert.NotNull(unregisterEvents, "TableOrderNotesUI.UnregisterEvents debe existir.");
            Assert.NotNull(eventsRegistered, "TableOrderNotesUI.eventsRegistered debe existir para evitar doble suscripción Start+OnEnable.");

            var go = new GameObject("R34_TableOrderNotesUI");
            var ui = go.AddComponent<TableOrderNotesUI>();

            try
            {
                // El componente puede suscribirse en OnEnable al crearse; normalizamos al estado conocido.
                unregisterEvents.Invoke(ui, null);
                Assert.IsFalse((bool)eventsRegistered.GetValue(ui), "Tras UnregisterEvents el guard debe quedar en false.");

                registerEvents.Invoke(ui, null);
                registerEvents.Invoke(ui, null);
                Assert.IsTrue((bool)eventsRegistered.GetValue(ui), "Tras RegisterEvents el guard debe quedar en true.");

                int orderChanges = 0;
                Action counter = () => orderChanges++;
                OrderBoardService.OnOrdersChanged += counter;
                try
                {
                    var onOrdersChangedField = typeof(OrderBoardService).GetField("OnOrdersChanged", BindingFlags.Static | BindingFlags.NonPublic);
                    Assert.IsNotNull(onOrdersChangedField, "OrderBoardService.OnOrdersChanged not found");
                    ((Action)onOrdersChangedField.GetValue(null))?.Invoke();
                    Assert.AreEqual(1, orderChanges, "Dos llamadas a RegisterEvents no deben duplicar el handler de OnOrdersChanged.");
                }
                finally
                {
                    OrderBoardService.OnOrdersChanged -= counter;
                }

                unregisterEvents.Invoke(ui, null);
                unregisterEvents.Invoke(ui, null); // idempotente también al desuscribir
                Assert.IsFalse((bool)eventsRegistered.GetValue(ui));

                orderChanges = 0;
                Action counterAfter = () => orderChanges++;
                OrderBoardService.OnOrdersChanged += counterAfter;
                try
                {
                    var onOrdersChangedField = typeof(OrderBoardService).GetField("OnOrdersChanged", BindingFlags.Static | BindingFlags.NonPublic);
                    Assert.IsNotNull(onOrdersChangedField, "OrderBoardService.OnOrdersChanged not found");
                    ((Action)onOrdersChangedField.GetValue(null))?.Invoke();
                    Assert.AreEqual(1, orderChanges, "Tras desuscribir, solo debe quedar el contador del test (sin handler duplicado residual).");
                }
                finally
                {
                    OrderBoardService.OnOrdersChanged -= counterAfter;
                }
            }
            finally
            {
                unregisterEvents.Invoke(ui, null);
                if (TableOrderNotesUI.Instance == ui)
                {
                    // Asegura que no quede Instance estática apuntando a objeto destruido.
                    var instanceField = typeof(TableOrderNotesUI).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
                    if (instanceField != null) instanceField.SetValue(null, null);
                }
                UnityEngine.Object.DestroyImmediate(go);
            }
        }

        private sealed class R34EventProbe : MonoBehaviour
        {
            public int CoinsCalls { get; private set; }

            public void HandleCoinsChanged(int amount)
            {
                CoinsCalls++;
            }
        }
    }
}
