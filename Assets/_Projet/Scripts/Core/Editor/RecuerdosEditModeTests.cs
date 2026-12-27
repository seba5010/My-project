#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using Object = UnityEngine.Object;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.EditorTests;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.StoryEpisodes;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor
{
    [TestFixture]
    public class RecuerdosEditModeTests
    {
        private EditModeStaticScope _scope;
        private KitchenTestSaveManager _saveManager;
        private RecuerdosService _service;
        private CharacterAffinityService _affinity;
        private EconomyManager _economy;
        private TutorialManager _tutorial;
        private readonly List<UnityEngine.Object> _createdObjects = new List<Object>();

        [SetUp]
        public void SetUp()
        {
            _scope = new EditModeStaticScope(
                typeof(SaveManager),
                typeof(RecuerdosService),
                typeof(RecuerdoCardUI),
                typeof(CharacterAffinityService),
                typeof(EconomyManager),
                typeof(TutorialManager),
                typeof(RecipeManager),
                typeof(PreservationManager));

            _saveManager = CreateComponent<KitchenTestSaveManager>("TestSaveManager");
            _saveManager.CurrentSave = new SaveData
            {
                currentDay = 3,
                selectedPlayerCharacterID = "alex"
            };
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, _saveManager);

            _affinity = CreateComponent<CharacterAffinityService>("TestAffinity");
            EditModeStaticScope.InstanceField(typeof(CharacterAffinityService)).SetValue(null, _affinity);
            _economy = CreateComponent<EconomyManager>("TestEconomy");
            EditModeStaticScope.InstanceField(typeof(EconomyManager)).SetValue(null, _economy);
            _tutorial = CreateComponent<TutorialManager>("TestTutorial");
            _tutorial.isTutorialActive = false;
            _tutorial.currentStep = TutorialStep.Completed;
            EditModeStaticScope.InstanceField(typeof(TutorialManager)).SetValue(null, _tutorial);

            _service = CreateComponent<RecuerdosService>("TestRecuerdosService");
            EditModeStaticScope.InstanceField(typeof(RecuerdosService)).SetValue(null, _service);

            var cityLocked = ScriptableObject.CreateInstance<CityAccessConfig>();
            cityLocked.mode = CityAccessMode.Bloqueada;
            _createdObjects.Add(cityLocked);
            CityAccessConfig.SetOverrideForTests(cityLocked);
        }

        [TearDown]
        public void TearDown()
        {
            EntradaActual.Fija = null;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            if (RecuerdoCardUI.Instance != null) Object.DestroyImmediate(RecuerdoCardUI.Instance.gameObject);
            CityAccessConfig.ClearOverrideForTests();
            for (int i = _createdObjects.Count - 1; i >= 0; i--)
            {
                if (_createdObjects[i] != null) Object.DestroyImmediate(_createdObjects[i]);
            }
            _createdObjects.Clear();
            _scope?.Dispose();
        }

        private T CreateComponent<T>(string name) where T : Component
        {
            var go = new GameObject(name);
            _createdObjects.Add(go);
            return go.AddComponent<T>();
        }

        private CustomerController CreateWaitingCustomer(string recipeId, float currentPatience, float maxPatience)
        {
            var c = CreateComponent<CustomerController>("TestCustomer_" + recipeId);
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = recipeId;
            recipe.recipeName = recipeId;
            _createdObjects.Add(recipe);

            c.orderedDish = recipe;
            c.currentState = CustomerState.WaitingForFood;
            c.maxPatience = maxPatience;
            c.currentPatience = currentPatience;
            return c;
        }

        [Test]
        public void UnoPorDia_Y_NoSeRepiten()
        {
            var completo = CreateWaitingCustomer("rec_completo_italiano", 20f, 60f);
            CreateComponent<MicrowaveStation>("TestMicrowave");

            Assert.IsTrue(_service.EvaluarAhora("02_Restaurant"));
            _service.ElegirOpcion("A");
            RecuerdoCardUI.Instance?.HideImmediate();

            // Mismo día: no debe disparar un segundo recuerdo
            Assert.IsFalse(_service.EvaluarAhora("02_Restaurant"));

            // Día siguiente: dispara el segundo (microondas), pero nunca repite rec_v2_1
            _saveManager.CurrentSave.currentDay = 4;
            completo.ResetRecuerdoPatienceMultiplier();
            Assert.IsTrue(_service.EvaluarAhora("02_Restaurant"));
            _service.ElegirOpcion("B");
            RecuerdoCardUI.Instance?.HideImmediate();

            Assert.AreEqual(2, _saveManager.CurrentSave.recuerdosVistos.Count);
            Assert.AreEqual("rec_v2_1", _saveManager.CurrentSave.recuerdosVistos[0].id);
            Assert.AreEqual("rec_v2_2", _saveManager.CurrentSave.recuerdosVistos[1].id);

            // Día 5: ya vistos 1 y 2, los de ciudad están cerrados y los de receta faltan -> no repite
            _saveManager.CurrentSave.currentDay = 5;
            Assert.IsFalse(_service.EvaluarAhora("02_Restaurant"));
        }

        [Test]
        public void NoEnTutorial()
        {
            CreateWaitingCustomer("rec_completo_italiano", 20f, 60f);
            _tutorial.isTutorialActive = true;
            _tutorial.currentStep = TutorialStep.CookFirstDish;

            Assert.IsFalse(_service.EvaluarAhora("02_Restaurant"));
        }

        [Test]
        public void EfectosAB_Recuerdo1_Y_MultiplicadorVuelveA1()
        {
            var def1 = RecuerdosDefiniciones.ObtenerPorId("rec_v2_1");
            var completo = CreateWaitingCustomer("rec_completo_italiano", 25f, 60f);
            var otro = CreateWaitingCustomer("rec_cazuela", 40f, 60f);

            // Opción A: mitad de velocidad de caída y +3 afinidad con Zapallo (sebas)
            _service.AplicarEfecto(def1, "A", completo, null);
            Assert.AreEqual(0.5f, completo.RecuerdoPatienceMultiplier, 0.001f);
            Assert.AreEqual(3, _affinity.GetAffinity("alex", "sebas"));

            float antes = completo.currentPatience;
            completo.AdvancePatience(10f);
            float bajadoConA = antes - completo.currentPatience;

            // Al terminar la espera / deshabilitarse vuelve a 1
            completo.ResetRecuerdoPatienceMultiplier();
            Assert.AreEqual(1f, completo.RecuerdoPatienceMultiplier, 0.001f);

            float antesNormal = completo.currentPatience;
            completo.AdvancePatience(10f);
            float bajadoNormal = antesNormal - completo.currentPatience;
            Assert.Greater(bajadoNormal, bajadoConA);

            // Opción B: +25s al cliente (tope maxPatience) y -10s a otro (nunca bajo 15s)
            completo.currentPatience = 20f;
            otro.currentPatience = 18f;
            _service.AplicarEfecto(def1, "B", completo, null);
            Assert.AreEqual(45f, completo.currentPatience, 0.01f);
            Assert.AreEqual(15f, otro.currentPatience, 0.01f);
        }

        [Test]
        public void EfectosAB_Recuerdo2_Microondas()
        {
            var def2 = RecuerdosDefiniciones.ObtenerPorId("rec_v2_2");
            var micro = CreateComponent<MicrowaveStation>("TestMicrowave");

            _service.AplicarEfecto(def2, "A", null, null);
            Assert.AreEqual(4, _affinity.GetAffinity("alex", "seba"));
            Assert.IsTrue(_saveManager.CurrentSave.recuerdoMicroondasPendiente);
            Assert.IsTrue(_service.TryTriggerMicrowaveStoryReheat(micro));
            Assert.IsFalse(_saveManager.CurrentSave.recuerdoMicroondasPendiente);

            int repAntes = _economy.Reputation;
            _service.AplicarEfecto(def2, "B", null, null);
            Assert.AreEqual(repAntes + 1, _economy.Reputation);
            Assert.AreEqual(3, _affinity.GetAffinity("alex", "seba"));
        }

        [Test]
        public void RecuerdosConRecetaFaltante_NoAparecenNiDanError()
        {
            // Sin rec_carne_mechada ni rec_palitos_pollo en Resources/RecipeManager
            _saveManager.CurrentSave.currentDay = 5;
            Assert.DoesNotThrow(() =>
            {
                Assert.IsFalse(_service.EvaluarAhora("02_Restaurant"));
            });
        }

        [Test]
        public void RecuerdosDeCiudad_NoAparecenConCiudadCerrada()
        {
            _saveManager.CurrentSave.currentDay = 6;
            Assert.IsFalse(_service.EvaluarAhora("02_Restaurant"));

            var cityOpen = ScriptableObject.CreateInstance<CityAccessConfig>();
            cityOpen.mode = CityAccessMode.Abierta;
            _createdObjects.Add(cityOpen);
            CityAccessConfig.SetOverrideForTests(cityOpen);

            Assert.IsTrue(_service.EvaluarAhora("02_Restaurant"));
        }

        [Test]
        public void GuardarYCargar_Y_PartidaViejaSinCampos()
        {
            _saveManager.CurrentSave.recuerdosVistos.Add(new RecuerdoVistoEntry
            {
                id = "rec_v2_1",
                opcion = "A",
                dia = 3
            });
            _saveManager.CurrentSave.ultimoRecuerdoDia = 3;

            string json = JsonUtility.ToJson(_saveManager.CurrentSave);
            SaveData loaded = JsonUtility.FromJson<SaveData>(json);
            Assert.IsNotNull(loaded.recuerdosVistos);
            Assert.AreEqual(1, loaded.recuerdosVistos.Count);
            Assert.AreEqual("rec_v2_1", loaded.recuerdosVistos[0].id);
            Assert.AreEqual(3, loaded.ultimoRecuerdoDia);

            // Partida vieja sin campos recuerdosVistos ni ultimoRecuerdoDia
            SaveData oldSave = JsonUtility.FromJson<SaveData>("{\"currentDay\":5,\"coins\":1000}");
            _saveManager.CurrentSave = oldSave;
            Assert.DoesNotThrow(() =>
            {
                var resumen = RecuerdosService.GetRecuerdosVistosParaUI(oldSave);
                Assert.AreEqual(0, resumen.Count);
                _service.EvaluarAhora("02_Restaurant");
            });
        }

        [Test]
        public void Tarjeta_SeleccionaSoloConMando_IgnoraAceptarPrimeros06s_Y_LimpiaSeleccionAlEsconder()
        {
            var prevEs = EventSystem.current;
            var esGo = new GameObject("TestEventSystem");
            _createdObjects.Add(esGo);
            var es = esGo.AddComponent<EventSystem>();
            var registryField = typeof(EventSystem).GetField("m_EventSystems", BindingFlags.Static | BindingFlags.NonPublic);
            var registry = registryField?.GetValue(null) as List<EventSystem>;
            if (registry != null && !registry.Contains(es)) registry.Add(es);
            EventSystem.current = es;

            try
            {
                var externalGo = new GameObject("ExternalButton");
                _createdObjects.Add(externalGo);

                var card = CreateComponent<RecuerdoCardUI>("TestRecuerdoCard");
                EditModeStaticScope.InstanceField(typeof(RecuerdoCardUI)).SetValue(null, card);
                var def = RecuerdosDefiniciones.ObtenerPorId("rec_v2_1");

                // Con teclado o pantalla no debe seleccionar ningún botón de la tarjeta
                EntradaActual.Fija = TipoEntrada.Teclado;
                card.Mostrar(def, _ => { }, null);
                Assert.IsNull(es.currentSelectedGameObject);
                card.HideImmediate();

                EntradaActual.Fija = TipoEntrada.Pantalla;
                card.Mostrar(def, _ => { }, null);
                Assert.IsNull(es.currentSelectedGameObject);
                card.HideImmediate();

                // Con mando sí selecciona el botón A e ignora aceptar durante los primeros 0,6 s
                EntradaActual.Fija = TipoEntrada.Mando;
                string chosen = null;
                card.Mostrar(def, op => chosen = op, null);
                Assert.IsNotNull(es.currentSelectedGameObject);
                Assert.AreEqual("BtnOptionA", es.currentSelectedGameObject.name);

                card.SelectOption("A");
                Assert.IsNull(chosen);
                Assert.IsTrue(card.IsVisible);

                // Al esconder con uno de sus botones seleccionado, limpia la selección
                card.HideImmediate();
                Assert.IsNull(es.currentSelectedGameObject);

                // Tras pasar 0,6 s con mando, sí acepta la elección
                card.Mostrar(def, op => chosen = op, null);
                card.TickTimers(0.7f);
                card.SelectOption("A");
                Assert.AreEqual("A", chosen);

                // Si había un objeto externo seleccionado, HideImmediate no lo borra
                es.SetSelectedGameObject(externalGo);
                card.HideImmediate();
                Assert.AreSame(externalGo, es.currentSelectedGameObject);
            }
            finally
            {
                if (registry != null) registry.Remove(es);
                if (EventSystem.current == es) EventSystem.current = prevEs;
            }
        }

        [Test]
        public void EvaluarAhora_SiHayRecuerdoActivoSinTarjetaVisible_LimpiaYDejaParaOtroDia()
        {
            var completo = CreateWaitingCustomer("rec_completo_italiano", 20f, 60f);

            Assert.IsTrue(_service.EvaluarAhora("02_Restaurant"));
            Assert.IsNotNull(RecuerdoCardUI.Instance);
            Assert.IsTrue(RecuerdoCardUI.Instance.IsVisible);

            // Simula cambio de escena que destruye la tarjeta mientras RecuerdosService persiste
            Object.DestroyImmediate(RecuerdoCardUI.Instance.gameObject);

            // Mismo día: limpia _activeRecuerdo y lo deja para otro día
            Assert.IsFalse(_service.EvaluarAhora("02_Restaurant"));

            // Día siguiente: vuelve a disparar recuerdos normalmente
            _saveManager.CurrentSave.currentDay = 4;
            completo.ResetRecuerdoPatienceMultiplier();
            Assert.IsTrue(_service.EvaluarAhora("02_Restaurant"));
        }

        [Test]
        public void Microondas_SiEstaOcupadoDevuelveFalse_Y_AbortarDejaObjetivoPendiente()
        {
            var micro = CreateComponent<MicrowaveStation>("TestMicrowave");
            _saveManager.CurrentSave.recuerdoMicroondasPendiente = true;

            // Si está operando normalmente, devuelve false y no consume el objetivo
            micro.isOperating = true;
            Assert.IsFalse(_service.TryTriggerMicrowaveStoryReheat(micro));
            Assert.IsTrue(_saveManager.CurrentSave.recuerdoMicroondasPendiente);
            Assert.IsTrue(micro.isOperating);

            // Si se aborta (p.ej. destrucción o cambio de escena), libera la estación y mantiene el objetivo pendiente
            micro.isOperating = false;
            var activeStationField = typeof(RecuerdosService).GetField("_activeMicrowaveStation", BindingFlags.Instance | BindingFlags.NonPublic);
            var inProgressField = typeof(RecuerdosService).GetField("_microwaveHeatingInProgress", BindingFlags.Instance | BindingFlags.NonPublic);
            activeStationField.SetValue(_service, micro);
            inProgressField.SetValue(_service, true);
            micro.isOperating = true;

            _service.AbortMicrowaveStoryReheat();
            Assert.IsFalse(micro.isOperating);
            Assert.IsTrue(_saveManager.CurrentSave.recuerdoMicroondasPendiente);

            // Cuando está libre y completa, limpia el objetivo y deja la estación libre
            Assert.IsTrue(_service.TryTriggerMicrowaveStoryReheat(micro));
            Assert.IsFalse(micro.isOperating);
            Assert.IsFalse(_saveManager.CurrentSave.recuerdoMicroondasPendiente);
        }

        [Test]
        public void PalitosDePollo_EntregaDesdeTelefonoDescuentaDePreservationManager()
        {
            var preservation = CreateComponent<PreservationManager>("TestPreservation");
            EditModeStaticScope.InstanceField(typeof(PreservationManager)).SetValue(null, preservation);
            long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            _saveManager.CurrentSave.recuerdoPalitosLimiteDia = 5;
            _saveManager.CurrentSave.recuerdoPalitosEntregado = false;
            _saveManager.CurrentSave.storedPreparedDishes = new List<StoredPreparedDishEntry>
            {
                new StoredPreparedDishEntry
                {
                    storageID = "palitos_guardados_1",
                    recipeID = "rec_palitos_pollo",
                    preservationState = PreparedDishState.Chilled,
                    storedTimestampSeconds = now,
                    stateChangedTimestampSeconds = now,
                    expiresAtTimestampSeconds = now + 3600,
                    reheatCount = 0
                }
            };

            var handleSaveLoaded = typeof(PreservationManager).GetMethod("HandleSaveLoaded", BindingFlags.Instance | BindingFlags.NonPublic);
            handleSaveLoaded.Invoke(preservation, new object[] { _saveManager.CurrentSave });

            int repAntes = _economy.Reputation;
            Assert.IsTrue(RecuerdosService.IsPalitosDeliveryPending(_saveManager.CurrentSave));
            Assert.IsTrue(RecuerdosService.TryDeliverPalitosFromPhone());
            Assert.IsTrue(_saveManager.CurrentSave.recuerdoPalitosEntregado);
            Assert.AreEqual(0, preservation.GetStoredDishes().Count);
            Assert.AreEqual(repAntes + 2, _economy.Reputation);
        }
    }
}
#endif
