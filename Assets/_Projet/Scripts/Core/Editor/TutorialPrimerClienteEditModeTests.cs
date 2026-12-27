#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Inventory;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>
    /// Pruebas EditMode del tutorial guiado del primer cliente (2026-12-26).
    /// </summary>
    [Category("VDC_TUTORIAL_PRIMER_CLIENTE")]
    public class TutorialPrimerClienteEditModeTests
    {
        private sealed class MockSaveManager : SaveManager
        {
            private SaveData mockData = new SaveData();
            public override SaveData CurrentSave { get => mockData; set => mockData = value; }
            public override SaveData SaveData => mockData;
            public override bool SaveGame() => true;
            public override void MarkDirty() { isSaveDirty = true; }
        }

        private const string TutorialCompletedPrefKey = "VillaDelChef_TutorialCompleted";
        private const string MemorySessionKey = "VDC.FirstSession.Memory";

        private readonly List<GameObject> createdObjects = new List<GameObject>();
        private readonly List<ScriptableObject> createdAssets = new List<ScriptableObject>();
        private bool previousMemoryMode;
        private TipoEntrada? previousFixedInput;
        private SaveManager previousSaveManager;
        private TutorialManager previousTutorialManager;
        private TutorialUI previousTutorialUI;
        private InventoryManager previousInventory;

        [SetUp]
        public void SetUp()
        {
            previousMemoryMode = SaveManager.InMemoryFirstSession;
            SessionState.SetBool(MemorySessionKey, true);
            previousFixedInput = EntradaActual.Fija;
            previousSaveManager = SaveManager.ExistingInstance;
            previousTutorialManager = TutorialManager.Instance;
            previousTutorialUI = TutorialUI.Instance;
            previousInventory = InventoryManager.Instance;
        }

        [TearDown]
        public void TearDown()
        {
            EntradaActual.Fija = null;
            for (int i = createdObjects.Count - 1; i >= 0; i--)
                if (createdObjects[i] != null) UnityEngine.Object.DestroyImmediate(createdObjects[i]);
            createdObjects.Clear();

            for (int i = createdAssets.Count - 1; i >= 0; i--)
                if (createdAssets[i] != null) UnityEngine.Object.DestroyImmediate(createdAssets[i]);
            createdAssets.Clear();

            SetStatic(typeof(SaveManager), "_instance", previousSaveManager);
            SetStatic(typeof(TutorialManager), "_instance", previousTutorialManager);
            SetStatic(typeof(TutorialUI), "<Instance>k__BackingField", previousTutorialUI);
            SetStatic(typeof(InventoryManager), "Instance", previousInventory);
            SessionState.SetBool(MemorySessionKey, previousMemoryMode);
        }

        private GameObject Track(GameObject go)
        {
            createdObjects.Add(go);
            return go;
        }

        private MockSaveManager CreateMockSave(SaveData data = null)
        {
            var go = Track(new GameObject("MockSave"));
            var mock = go.AddComponent<MockSaveManager>();
            mock.CurrentSave = data ?? new SaveData { tutorialCompleted = false, tutorialStep = 0, tutorialVersion = 2 };
            SetStatic(typeof(SaveManager), "_instance", mock);
            return mock;
        }

        private TutorialManager CreateTutorialManager(TutorialStep step = TutorialStep.Bienvenida)
        {
            var go = Track(new GameObject("Test_TutorialManager"));
            var tm = go.AddComponent<TutorialManager>();
            tm.currentStep = step;
            tm.isTutorialActive = step < TutorialStep.Completed;
            SetStatic(typeof(TutorialManager), "_instance", tm);
            return tm;
        }

        private InventoryManager CreateInventory()
        {
            var go = Track(new GameObject("Test_Inventory"));
            var inv = go.AddComponent<InventoryManager>();
            SetStatic(typeof(InventoryManager), "Instance", inv);
            return inv;
        }

        [Test]
        public void PasoDelServicio_TablaCompletaYVolverAtras()
        {
            // Cerrado siempre vuelve a AbrirRestaurante, incluso si había progreso previo
            Assert.AreEqual(TutorialStep.AbrirRestaurante, TutorialManager.PasoDelServicio(new EstadoServicio { abierto = false }));
            Assert.AreEqual(TutorialStep.AbrirRestaurante, TutorialManager.PasoDelServicio(new EstadoServicio
            {
                abierto = false, clienteEsperaPlato = true, platoListoOQuemado = true
            }));

            // Abierto sin pedido confirmado -> TomarPedido
            Assert.AreEqual(TutorialStep.TomarPedido, TutorialManager.PasoDelServicio(new EstadoServicio { abierto = true }));
            Assert.AreEqual(TutorialStep.TomarPedido, TutorialManager.PasoDelServicio(new EstadoServicio
            {
                abierto = true, clienteEsperaPedido = true
            }));

            // Pedido tomado -> CookFirstDish
            Assert.AreEqual(TutorialStep.CookFirstDish, TutorialManager.PasoDelServicio(new EstadoServicio
            {
                abierto = true, clienteEsperaPlato = true
            }));

            // Cocinando o listo/quemado -> RetirarPlato
            Assert.AreEqual(TutorialStep.RetirarPlato, TutorialManager.PasoDelServicio(new EstadoServicio
            {
                abierto = true, clienteEsperaPlato = true, platoCocinando = true
            }));
            Assert.AreEqual(TutorialStep.RetirarPlato, TutorialManager.PasoDelServicio(new EstadoServicio
            {
                abierto = true, clienteEsperaPlato = true, platoListoOQuemado = true
            }));

            // Al limpiar plato quemado vuelve atrás a CookFirstDish
            Assert.AreEqual(TutorialStep.CookFirstDish, TutorialManager.PasoDelServicio(new EstadoServicio
            {
                abierto = true, clienteEsperaPlato = true, platoCocinando = false, platoListoOQuemado = false
            }));

            // Lleva plato -> ServeCustomer
            Assert.AreEqual(TutorialStep.ServeCustomer, TutorialManager.PasoDelServicio(new EstadoServicio
            {
                abierto = true, clienteEsperaPlato = true, llevaPlato = true
            }));

            // Comiendo o pidiendo cuenta -> CobrarCuenta
            Assert.AreEqual(TutorialStep.CobrarCuenta, TutorialManager.PasoDelServicio(new EstadoServicio
            {
                abierto = true, comiendoOPidiendoCuenta = true
            }));
        }

        [Test]
        public void CaminarDosUnidadesCumple_TeletransporteNoCumple()
        {
            var tm = CreateTutorialManager(TutorialStep.Moverse);
            tm.ResetWalkTracking();

            Assert.IsFalse(tm.AccumulateWalkDistance(Vector3.zero));
            // Salto mayor a 1 unidad (teletransporte): no debe contar
            Assert.IsFalse(tm.AccumulateWalkDistance(new Vector3(5f, 0f, 0f)));
            // Pasos pequeños válidos hasta acumular 2 unidades
            Assert.IsFalse(tm.AccumulateWalkDistance(new Vector3(5.8f, 0f, 0f)));
            Assert.IsFalse(tm.AccumulateWalkDistance(new Vector3(6.6f, 0f, 0f)));
            Assert.IsTrue(tm.AccumulateWalkDistance(new Vector3(7.1f, 0f, 0f)));
        }

        [Test]
        public void CompraAnteriorAlPasoNoCuenta_CompraNuevaSiCuenta()
        {
            var save = CreateMockSave(new SaveData
            {
                tutorialCompleted = false,
                tutorialStep = (int)TutorialStep.Bienvenida,
                tutorialVersion = 2,
                phoneShopOrders = new List<PhoneShopOrder>
                {
                    new PhoneShopOrder
                    {
                        orderID = "old_order",
                        itemID = "ing_tomate",
                        quantity = 2,
                        status = PhoneOrderStatus.Entregado
                    }
                }
            });
            var inv = CreateInventory();
            inv.AddItem("ing_tomate", 2);

            var tm = CreateTutorialManager(TutorialStep.CobrarCuenta);
            tm.AdvanceStep(TutorialStep.ComprarIngredientes);

            // La orden antigua + stock inicial no deben completar el paso
            Assert.IsFalse(tm.TryCompletePhonePurchaseStepFromStock());
            Assert.AreEqual(TutorialStep.ComprarIngredientes, tm.currentStep);

            // Nueva compra entregada durante el paso sí completa
            save.CurrentSave.phoneShopOrders.Add(new PhoneShopOrder
            {
                orderID = "new_order",
                itemID = "ing_tomate",
                quantity = 1,
                status = PhoneOrderStatus.Entregado
            });
            inv.AddItem("ing_tomate", 1);

            Assert.IsTrue(tm.TryCompletePhonePurchaseStepFromStock());
            Assert.AreEqual(TutorialStep.ExplainQuestsAndFinish, tm.currentStep);
        }

        [Test]
        public void PartidaViejaAMedioCaminoParteEnBienvenida_YTerminadaNoSeToca()
        {
            var oldSave = CreateMockSave(new SaveData
            {
                tutorialCompleted = false,
                tutorialStep = 3,
                tutorialVersion = 1
            });
            var tm = CreateTutorialManager(TutorialStep.TomarPedido);
            InvokePrivate(tm, "Start");

            Assert.AreEqual(TutorialStep.Bienvenida, tm.currentStep);
            Assert.AreEqual(TutorialManager.CurrentTutorialVersion, oldSave.CurrentSave.tutorialVersion);
            Assert.IsTrue(tm.isTutorialActive);

            // Partida ya completada no se modifica
            var completedSave = CreateMockSave(new SaveData
            {
                tutorialCompleted = true,
                tutorialStep = 5,
                tutorialVersion = 1
            });
            var tmDone = CreateTutorialManager(TutorialStep.Bienvenida);
            InvokePrivate(tmDone, "Start");

            Assert.AreEqual(TutorialStep.Completed, tmDone.currentStep);
            Assert.IsFalse(tmDone.isTutorialActive);
            Assert.IsTrue(completedSave.CurrentSave.tutorialCompleted);
            Assert.AreEqual(1, completedSave.CurrentSave.tutorialVersion);
        }

        [Test]
        public void NingunTextoPasaDe120LetrasNiTraeEmojis_YCambianConEntradaActual()
        {
            var tm = CreateTutorialManager(TutorialStep.Bienvenida);
            TipoEntrada[] inputs = { TipoEntrada.Teclado, TipoEntrada.Pantalla, TipoEntrada.Mando };

            foreach (TipoEntrada input in inputs)
            {
                EntradaActual.Fija = input;
                for (TutorialStep step = TutorialStep.Bienvenida; step < TutorialStep.Completed; step++)
                {
                    string msg = tm.GetMessageForStep(step);
                    Assert.IsFalse(string.IsNullOrWhiteSpace(msg), $"Mensaje vacío en {step} ({input}).");
                    Assert.LessOrEqual(msg.Length, 120, $"Mensaje >120 caracteres en {step} ({input}): {msg}");
                    Assert.IsFalse(ContainsSurrogateOrEmoji(msg), $"Mensaje con emoji en {step} ({input}): {msg}");
                }
            }

            EntradaActual.Fija = TipoEntrada.Teclado;
            string moveKb = tm.GetMessageForStep(TutorialStep.Moverse);
            EntradaActual.Fija = TipoEntrada.Pantalla;
            string moveTouchPc = tm.GetMessageForStep(TutorialStep.Moverse);
            Assert.AreEqual(moveKb, moveTouchPc, "A10: En PC táctil sin MobileTouchControlsUI visible debe usar texto de teclado.");

            // Con MobileTouchControlsUI visible en móvil sí muestra el texto del círculo izquierdo.
            bool prevSim = MobileTouchControlsUI.simulateMobileInEditor;
            MobileTouchControlsUI.simulateMobileInEditor = true;
            var touchGo = Track(new GameObject("Test_MobileTouch", typeof(RectTransform)));
            var touchCtrl = touchGo.AddComponent<MobileTouchControlsUI>();
            SetStatic(typeof(MobileTouchControlsUI), "<Instance>k__BackingField", touchCtrl);
            string moveTouchMobile = tm.GetMessageForStep(TutorialStep.Moverse);
            MobileTouchControlsUI.simulateMobileInEditor = prevSim;
            SetStatic(typeof(MobileTouchControlsUI), "<Instance>k__BackingField", null);

            EntradaActual.Fija = TipoEntrada.Mando;
            string movePad = tm.GetMessageForStep(TutorialStep.Moverse);

            Assert.AreNotEqual(moveKb, moveTouchMobile);
            Assert.AreNotEqual(moveTouchMobile, movePad);
            Assert.AreNotEqual(moveKb, movePad);
        }

        [Test]
        public void A6_ExplainQuestsAndFinish_CierraTelefonoDespuesDeDelay_YDejaBotonActivo()
        {
            CreateMockSave();
            var tm = CreateTutorialManager(TutorialStep.ComprarIngredientes);

            var canvasGO = Track(new GameObject("A6Canvas", typeof(RectTransform), typeof(Canvas)));
            var panelGO = Track(new GameObject("A6Panel", typeof(RectTransform)));
            panelGO.transform.SetParent(canvasGO.transform, false);
            var ui = panelGO.AddComponent<TutorialUI>();
            SetStatic(typeof(TutorialUI), "<Instance>k__BackingField", ui);
            ui.EnsureVisualHierarchy();

            var phoneGO = Track(new GameObject("A6Phone", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster)));
            var phone = phoneGO.AddComponent<PhoneUIController>();
            SetStatic(typeof(PhoneUIController), "active", phone);
            typeof(PhoneUIController).GetField("opened", BindingFlags.Instance | BindingFlags.NonPublic)?.SetValue(phone, true);

            try
            {
                ui.RefreshTutorialPresentation();
                tm.AdvanceStep(TutorialStep.ExplainQuestsAndFinish);

                var autoCloseField = typeof(TutorialUI).GetField("autoClosePhoneAt", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(autoCloseField);
                float scheduled = (float)autoCloseField.GetValue(ui);
                Assert.Greater(scheduled, 0f, "Debe programar el cierre automático del teléfono en ExplainQuestsAndFinish.");

                // Simular que ya pasó el 1.5 s
                autoCloseField.SetValue(ui, Time.unscaledTime - 0.1f);
                InvokePrivate(ui, "Update");

                Assert.IsFalse(phone.BlocksWorldInput, "El teléfono debe cerrarse automáticamente.");
                Assert.IsTrue(ui.nextButton.gameObject.activeSelf && ui.nextButton.IsInteractable(), "El botón ¡A COCINAR! debe quedar activo.");
            }
            finally
            {
                SetStatic(typeof(PhoneUIController), "active", null);
            }
        }

        [Test]
        public void A1_CartelDonMateo_VaAbajoCuandoObjetivoEstaArriba_YSeQuedaEnElPaso()
        {
            CreateMockSave();
            var tm = CreateTutorialManager(TutorialStep.TomarPedido);

            var camGO = Track(new GameObject("A1Cam", typeof(Camera)));
            var cam = camGO.GetComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            camGO.tag = "MainCamera";
            VillaDelChef.Core.MainCameraCache.Invalidate();

            var canvasGO = Track(new GameObject("A1Canvas", typeof(RectTransform), typeof(Canvas)));
            var canvasRT = canvasGO.GetComponent<RectTransform>();
            canvasRT.sizeDelta = new Vector2(1920f, 1080f);
            var panelGO = new GameObject("A1Panel", typeof(RectTransform));
            panelGO.transform.SetParent(canvasGO.transform, false);
            var ui = panelGO.AddComponent<TutorialUI>();
            SetStatic(typeof(TutorialUI), "<Instance>k__BackingField", ui);
            ui.EnsureVisualHierarchy();

            var prevInd = TutorialTargetIndicator.Instance;
            SetStatic(typeof(TutorialTargetIndicator), "Instance", null);
            var indGO = Track(new GameObject("A1Indicator"));
            var ind = indGO.AddComponent<TutorialTargetIndicator>();
            InvokePrivate(ind, "Awake");
            SetStatic(typeof(TutorialTargetIndicator), "Instance", ind);

            try
            {
                // Cliente en la mitad superior de la pantalla
                ind.PointToPosition(new Vector3(0f, 2.5f, 0f), "¡TOMAR PEDIDO!", 1.7f);
                ui.ShowStep(TutorialStep.TomarPedido, tm.GetMessageForStep(TutorialStep.TomarPedido));

                var rootRT = ui.panelRoot.GetComponent<RectTransform>();
                Assert.AreEqual(0f, rootRT.anchorMin.y, 0.01f, "A1: en TomarPedido con cliente arriba el cartel debe ir abajo.");

                // Aunque el objetivo baje un poco dentro del mismo paso, el cartel no debe saltar
                ind.PointToPosition(new Vector3(0f, -1.5f, 0f), "¡TOMAR PEDIDO!", 1.7f);
                InvokePrivate(ui, "RelocateIfOverlappingTarget");
                Assert.AreEqual(0f, rootRT.anchorMin.y, 0.01f, "A1: el cartel debe quedarse abajo mientras dure el paso.");
            }
            finally
            {
                VillaDelChef.Core.MainCameraCache.Invalidate();
                SetStatic(typeof(TutorialTargetIndicator), "Instance", prevInd);
            }
        }

        [Test]
        public void A7_NoLleganClientesNuevosEnComprarIngredientesNiExplainQuestsAndFinish()
        {
            var tm = CreateTutorialManager(TutorialStep.TomarPedido);
            Assert.IsTrue(CustomerManager.ShouldSpawnCustomerInTutorial(tm));
            tm.currentStep = TutorialStep.CobrarCuenta;
            Assert.IsTrue(CustomerManager.ShouldSpawnCustomerInTutorial(tm));
            tm.currentStep = TutorialStep.ComprarIngredientes;
            Assert.IsFalse(CustomerManager.ShouldSpawnCustomerInTutorial(tm));
            tm.currentStep = TutorialStep.ExplainQuestsAndFinish;
            Assert.IsFalse(CustomerManager.ShouldSpawnCustomerInTutorial(tm));
        }

        [Test]
        public void A8_IsBeingServedByStaff_DetectaMesaReservadaParaEntrega()
        {
            var tableGO = Track(new GameObject("TestTable"));
            var table = tableGO.AddComponent<VillaDelChef.Restaurant.Table>();
            var custGO = Track(new GameObject("TestCustomer"));
            var customer = custGO.AddComponent<VillaDelChef.Customers.CustomerController>();
            customer.assignedTable = table;

            Assert.IsFalse(customer.IsBeingServedByStaff());

            table.pendingDinerOrders.Add(new VillaDelChef.Restaurant.Table.DinerOrderInfo
            {
                customer = customer,
                isDeliveryReserved = true,
                isServed = false
            });
            Assert.IsTrue(customer.IsBeingServedByStaff(), "Si la orden está reservada para entrega, IsBeingServedByStaff debe ser true.");
        }

        [Test]
        public void A8_IsBeingServedByStaff_PlatoDeOtroComensalEnMismaMesa_DevuelveFalse()
        {
            var tableGO = Track(new GameObject("TestTable"));
            var table = tableGO.AddComponent<VillaDelChef.Restaurant.Table>();
            var custGO = Track(new GameObject("TestCustomerA"));
            var customer = custGO.AddComponent<VillaDelChef.Customers.CustomerController>();
            customer.assignedTable = table;
            var otherGO = Track(new GameObject("TestCustomerB"));
            var otherCustomer = otherGO.AddComponent<VillaDelChef.Customers.CustomerController>();
            otherCustomer.assignedTable = table;

            var prevWm = WorkerManager.Instance;
            SetStatic(typeof(WorkerManager), "Instance", null);
            var wmGO = Track(new GameObject("TestWorkerManager"));
            var wm = wmGO.AddComponent<WorkerManager>();
            SetStatic(typeof(WorkerManager), "Instance", wm);
            try
            {
                var workerGO = Track(new GameObject("TestWorker"));
                var worker = workerGO.AddComponent<VillaDelChef.Workers.WorkerController>();
                wm.activeWorkers.Add(worker);

                var dishGO = Track(new GameObject("TestDish"));
                var dish = dishGO.AddComponent<VillaDelChef.Cooking.DishInstance>();
                dish.targetTable = table;
                dish.targetCustomer = otherCustomer;
                worker.carryingDish = dish;

                Assert.IsFalse(customer.IsBeingServedByStaff(), "Si el plato es de otro comensal de la misma mesa, debe devolver false.");
                Assert.IsTrue(otherCustomer.IsBeingServedByStaff(), "Para el comensal dueño del plato debe devolver true.");

                dish.targetCustomer = null;
                Assert.IsTrue(customer.IsBeingServedByStaff(), "Si targetCustomer es null y targetTable coincide, debe devolver true.");
            }
            finally
            {
                SetStatic(typeof(WorkerManager), "Instance", prevWm);
            }
        }

        [Test]
        public void RegalarIngredientesFaltantes_EntregaSoloLoQueFalta()
        {
            var inv = CreateInventory();
            var tomato = ScriptableObject.CreateInstance<IngredientSO>();
            tomato.ingredientID = "ing_tomate_picado";
            var onion = ScriptableObject.CreateInstance<IngredientSO>();
            onion.ingredientID = "ing_cebolla_picada";
            var recipe = ScriptableObject.CreateInstance<RecipeSO>();
            recipe.recipeID = "rec_ensalada_chilena";
            recipe.requiredIngredients = new List<IngredientRequirement>
            {
                new IngredientRequirement { ingredient = tomato, amount = 2 },
                new IngredientRequirement { ingredient = onion, amount = 1 }
            };
            createdAssets.Add(tomato);
            createdAssets.Add(onion);
            createdAssets.Add(recipe);

            // Tiene 1 tomate (falta 1) y 0 cebollas (falta 1)
            inv.AddItem("ing_tomate_picado", 1);

            int gifted = TutorialManager.RegalarIngredientesFaltantes(recipe, inv);
            Assert.AreEqual(2, gifted);
            Assert.AreEqual(2, inv.GetItemCount("ing_tomate_picado"));
            Assert.AreEqual(1, inv.GetItemCount("ing_cebolla_picada"));

            // Segunda llamada con stock completo no regala nada
            Assert.AreEqual(0, TutorialManager.RegalarIngredientesFaltantes(recipe, inv));
        }

        [Test]
        public void IsAwaitingAcknowledge_SoloEnBienvenidaYAlFinal()
        {
            CreateMockSave();
            var tm = CreateTutorialManager(TutorialStep.Bienvenida);

            var canvasGO = Track(new GameObject("AckCanvas", typeof(RectTransform), typeof(Canvas)));
            var panelGO = Track(new GameObject("AckPanel", typeof(RectTransform)));
            panelGO.transform.SetParent(canvasGO.transform, false);
            var ui = panelGO.AddComponent<TutorialUI>();
            SetStatic(typeof(TutorialUI), "<Instance>k__BackingField", ui);
            ui.EnsureVisualHierarchy();
            ui.ShowTutorialPanel();

            tm.currentStep = TutorialStep.Bienvenida;
            tm.TriggerCurrentStepMessage();
            Assert.IsTrue(TutorialManager.IsAwaitingAcknowledge, "Bienvenida debe esperar confirmación.");

            for (TutorialStep step = TutorialStep.Moverse; step <= TutorialStep.ComprarIngredientes; step++)
            {
                tm.currentStep = step;
                tm.TriggerCurrentStepMessage();
                Assert.IsFalse(TutorialManager.IsAwaitingAcknowledge, $"Paso de acción {step} no debe esperar confirmación.");
            }

            tm.currentStep = TutorialStep.ExplainQuestsAndFinish;
            tm.TriggerCurrentStepMessage();
            Assert.IsTrue(TutorialManager.IsAwaitingAcknowledge, "ExplainQuestsAndFinish debe esperar confirmación.");
        }

        private static bool ContainsSurrogateOrEmoji(string text)
        {
            for (int i = 0; i < text.Length; i++)
            {
                if (char.IsSurrogate(text[i])) return true;
                int code = text[i];
                if (code >= 0x2600 && code <= 0x27BF) return true;
            }
            return false;
        }

        private static object InvokePrivate(object target, string methodName, params object[] args)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.IsNotNull(method, $"Método no encontrado: {target.GetType().Name}.{methodName}");
            return method.Invoke(target, args);
        }

        private static void SetStatic(Type type, string fieldName, object value)
        {
            const BindingFlags flags = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;
            FieldInfo field = type.GetField(fieldName, flags)
                ?? type.GetField($"<{fieldName}>k__BackingField", flags);
            Assert.IsNotNull(field, $"Campo estático no encontrado: {type.Name}.{fieldName}");
            field.SetValue(null, value);
        }
    }
}
#endif
