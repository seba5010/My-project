#if DEVELOPMENT_BUILD && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Cooking;
using VillaDelChef.Customers;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Phone;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.Core
{
    /// <summary>
    /// Robot de revisión que juega el tutorial del restaurante de principio a fin
    /// usando los mismos caminos del jugador y sacando capturas por estado.
    /// Uso: -qaDir "carpeta" -qaScene 02_Restaurant -qaTutorial 1 [-qaTactil 1]
    /// </summary>
    internal static class QaTutorial
    {
        private const float StepTimeoutSeconds = 60f;
        private const float PreShotWaitSeconds = 1f;

        /// <summary>
        /// Un jugador que no sabe qué hacer: solo aprieta "Siguiente" y "Ayúdame" cuando aparecen.
        /// Uso: -qaTutorial ayuda. Debe llegar al final sin trabarse.
        /// </summary>
        private static IEnumerator CorrerConAyuda(string dir)
        {
            const float LimiteSegundos = 900f;
            float inicio = Time.realtimeSinceStartup, inicioPaso = inicio, proximaAyuda = 0f;
            int fotos = 0;
            while (TutorialManager.Instance == null || !TutorialUI.IsPanelShowing)
            {
                if (TimedOut(inicio)) { AbortStuck(dir, "Inicio", inicio); yield break; }
                yield return null;
            }

            var tm = TutorialManager.Instance;
            TutorialStep paso = tm.currentStep;
            int pista = -1;
            while (TutorialManager.IsTutorialInProgress)
            {
                if (tm.currentStep != paso)
                {
                    LogStep(paso.ToString(), inicioPaso, "con ayuda");
                    paso = tm.currentStep;
                    inicioPaso = Time.realtimeSinceStartup;
                    pista = -1;
                }
                if (Time.realtimeSinceStartup - inicio > LimiteSegundos)
                {
                    AbortStuck(dir, paso.ToString(), inicioPaso);
                    yield break;
                }

                int nivel = tm.HelpAvailable ? 3 : tm.CurrentHintLevel;
                if (nivel != pista)
                {
                    pista = nivel;
                    yield return Foto(dir, $"ayuda_{fotos++:00}_{paso}_pista{nivel}.png");
                }

                var ui = TutorialUI.Instance;
                Button siguiente = ui != null ? ui.nextButton : null, ayuda = ui != null ? ui.helpButton : null;
                if (siguiente != null && siguiente.gameObject.activeInHierarchy && siguiente.interactable)
                {
                    siguiente.onClick.Invoke();
                }
                else if (ayuda != null && ayuda.gameObject.activeInHierarchy && Time.realtimeSinceStartup >= proximaAyuda)
                {
                    proximaAyuda = Time.realtimeSinceStartup + 6f;
                    Debug.Log($"[QA tutorial] Ayúdame en {paso} | cliente={GetCustomerDebugState()} | cocina={GetKitchenDebugState()}");
                    ayuda.onClick.Invoke();
                }
                yield return new WaitForSecondsRealtime(0.5f);
            }
            yield return Foto(dir, "ayuda_final.png");
            Debug.Log($"[QA tutorial] TERMINADO solo con ayuda en {Time.realtimeSinceStartup - inicio:0} s");
        }

        internal static IEnumerator Correr(string dir)
        {
            if (QaLaunchOptions.Arg("-qaTutorial") == "ayuda")
            {
                yield return CorrerConAyuda(dir);
                yield break;
            }
            if (QaLaunchOptions.Arg("-qaTactil") == "1")
            {
                UI.Multiplayer.ControlesPelea.MostrarTactil = true;
            }

            float runStart = Time.realtimeSinceStartup;
            int goldBefore = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;

            // Esperar a que TutorialManager y el primer cartel estén listos
            float initStart = Time.realtimeSinceStartup;
            while (TutorialManager.Instance == null || !TutorialUI.IsPanelShowing)
            {
                if (Time.realtimeSinceStartup - initStart > StepTimeoutSeconds)
                {
                    AbortStuck(dir, "Inicio", initStart);
                    yield break;
                }
                yield return null;
            }

            var tm = TutorialManager.Instance;

            // 1. Bienvenida
            if (tm.currentStep == TutorialStep.Bienvenida)
            {
                float stepStart = Time.realtimeSinceStartup;
                string cartel = ReadCartel();
                yield return Foto(dir, "tutorial_01_bienvenida.png");

                var nextBtn = TutorialUI.Instance != null ? TutorialUI.Instance.nextButton : null;
                if (nextBtn != null && nextBtn.gameObject.activeInHierarchy && nextBtn.interactable)
                {
                    nextBtn.onClick.Invoke();
                }

                while (tm.currentStep == TutorialStep.Bienvenida)
                {
                    if (TimedOut(stepStart))
                    {
                        AbortStuck(dir, "Bienvenida", stepStart);
                        yield break;
                    }
                    yield return null;
                }
                LogStep("Bienvenida", stepStart, cartel);
            }

            // 2. Moverse (pasos cortos menores a 1 unidad por cuadro)
            if (tm.currentStep == TutorialStep.Moverse)
            {
                float stepStart = Time.realtimeSinceStartup;
                string cartel = ReadCartel();
                yield return Foto(dir, "tutorial_02_moverse.png");

                Vector2[] dirs = { Vector2.down, Vector2.right, Vector2.up, Vector2.left };
                int dirIndex = 0;
                float nextDirSwitch = Time.realtimeSinceStartup + 0.8f;

                while (tm.currentStep == TutorialStep.Moverse)
                {
                    if (TimedOut(stepStart))
                    {
                        PlayerController.Instance?.SetTouchInput(Vector2.zero);
                        AbortStuck(dir, "Moverse", stepStart);
                        yield break;
                    }

                    if (Time.realtimeSinceStartup >= nextDirSwitch)
                    {
                        dirIndex = (dirIndex + 1) % dirs.Length;
                        nextDirSwitch = Time.realtimeSinceStartup + 0.8f;
                    }

                    PlayerController.Instance?.SetTouchInput(dirs[dirIndex]);
                    yield return null;
                }
                PlayerController.Instance?.SetTouchInput(Vector2.zero);
                LogStep("Moverse", stepStart, cartel);
            }

            // 3. AbrirRestaurante
            if (tm.currentStep == TutorialStep.AbrirRestaurante)
            {
                float stepStart = Time.realtimeSinceStartup;
                string cartel = ReadCartel();
                yield return Foto(dir, "tutorial_03_abrir_restaurante.png");

                var hud = UnityEngine.Object.FindAnyObjectByType<HUDController>();
                if (hud != null && hud.openCloseButton != null && hud.openCloseButton.interactable)
                {
                    hud.openCloseButton.onClick.Invoke();
                }

                while (tm.currentStep == TutorialStep.AbrirRestaurante)
                {
                    if (TimedOut(stepStart))
                    {
                        AbortStuck(dir, "AbrirRestaurante", stepStart);
                        yield break;
                    }
                    yield return null;
                }
                LogStep("AbrirRestaurante", stepStart, cartel);
            }

            // 4. TomarPedido
            if (tm.currentStep == TutorialStep.TomarPedido)
            {
                float stepStart = Time.realtimeSinceStartup;
                string cartel = ReadCartel();
                bool tookIncomingShot = false;
                bool tookReadyShot = false;

                while (tm.currentStep == TutorialStep.TomarPedido)
                {
                    if (TimedOut(stepStart))
                    {
                        AbortStuck(dir, "TomarPedido", stepStart);
                        yield break;
                    }

                    CustomerController customer = FindFirstActiveCustomer();
                    if (customer != null && !tookIncomingShot && customer.currentState != CustomerState.WaitingForOrderTaking)
                    {
                        tookIncomingShot = true;
                        yield return Foto(dir, "tutorial_04a_cliente_viene.png");
                        continue;
                    }

                    if (customer != null && customer.currentState == CustomerState.WaitingForOrderTaking)
                    {
                        if (!tookIncomingShot)
                        {
                            tookIncomingShot = true;
                            yield return Foto(dir, "tutorial_04a_cliente_viene.png");
                        }
                        if (!tookReadyShot)
                        {
                            tookReadyShot = true;
                            cartel = ReadCartel();
                            yield return Foto(dir, "tutorial_04b_cliente_listo.png");
                        }
                        customer.Interact();
                    }

                    yield return null;
                }
                LogStep("TomarPedido", stepStart, cartel);
            }

            // 5. CookFirstDish
            if (tm.currentStep == TutorialStep.CookFirstDish)
            {
                float stepStart = Time.realtimeSinceStartup;
                string cartel = ReadCartel();
                yield return Foto(dir, "tutorial_05a_cocinar.png");

                RecipeSO orderedRecipe = FindOrderedRecipe();
                CookingStation station = FindMatchingStation(orderedRecipe);
                if (station != null)
                {
                    station.Interact();
                }

                while (!CookStationUI.IsVisible && tm.currentStep == TutorialStep.CookFirstDish)
                {
                    if (TimedOut(stepStart))
                    {
                        AbortStuck(dir, "CookFirstDish", stepStart);
                        yield break;
                    }
                    yield return null;
                }

                if (CookStationUI.IsVisible)
                {
                    yield return Foto(dir, "tutorial_05b_cocina.png");

                    if (orderedRecipe != null)
                    {
                        Button recipeBtn = FindActiveButtonByName("Recipe_" + orderedRecipe.recipeID);
                        if (recipeBtn != null && recipeBtn.interactable)
                        {
                            recipeBtn.onClick.Invoke();
                            yield return null;
                        }
                    }

                    Button startBtn = FindActiveButtonByLabel("Comenzar");
                    if (startBtn != null && startBtn.interactable)
                    {
                        startBtn.onClick.Invoke();
                    }
                }

                while (tm.currentStep == TutorialStep.CookFirstDish)
                {
                    if (TimedOut(stepStart))
                    {
                        AbortStuck(dir, "CookFirstDish", stepStart);
                        yield break;
                    }
                    yield return null;
                }
                LogStep("CookFirstDish", stepStart, cartel);
            }

            // 6. RetirarPlato
            if (tm.currentStep == TutorialStep.RetirarPlato)
            {
                float stepStart = Time.realtimeSinceStartup;
                string cartel = ReadCartel();
                bool tookPreparingShot = false;
                bool tookReadyShot = false;
                bool collectRequested = false;

                while (tm.currentStep == TutorialStep.RetirarPlato)
                {
                    if (TimedOut(stepStart))
                    {
                        AbortStuck(dir, "RetirarPlato", stepStart);
                        yield break;
                    }

                    foreach (var station in CookingStation.activeStations)
                    {
                        if (station == null || !station.isActiveAndEnabled) continue;

                        if ((station.State == StationState.Preparing || station.State == StationState.Cooking) && !tookPreparingShot)
                        {
                            tookPreparingShot = true;
                            yield return Foto(dir, "tutorial_06a_preparando.png");
                            break;
                        }

                        if (station.CanAdvancePreparation)
                        {
                            station.AdvancePreparation(station.PreparationStep);
                        }
                        else if (station.State == StationState.Burnt)
                        {
                            station.Interact();
                        }
                        else if (station.State == StationState.DishReady && TutorialManager.ProducesDish(station.DisplayRecipe))
                        {
                            if (!tookReadyShot)
                            {
                                tookReadyShot = true;
                                cartel = ReadCartel();
                                yield return Foto(dir, "tutorial_06b_plato_listo.png");
                            }
                            if (!collectRequested)
                            {
                                collectRequested = true;
                                station.Interact();
                            }
                        }
                    }

                    foreach (var appliance in ApplianceWorkstation.Active)
                    {
                        if (appliance != null && appliance.CanAdvancePreparation)
                        {
                            appliance.AdvancePreparation(appliance.PreparationStep);
                        }
                    }

                    yield return null;
                }
                LogStep("RetirarPlato", stepStart, cartel);
            }

            // 7. ServeCustomer
            if (tm.currentStep == TutorialStep.ServeCustomer)
            {
                float stepStart = Time.realtimeSinceStartup;
                string cartel = ReadCartel();
                yield return Foto(dir, "tutorial_07_servir.png");

                float nextServeTry = 0f;
                while (tm.currentStep == TutorialStep.ServeCustomer)
                {
                    if (TimedOut(stepStart))
                    {
                        AbortStuck(dir, "ServeCustomer", stepStart);
                        yield break;
                    }

                    if (Time.realtimeSinceStartup >= nextServeTry)
                    {
                        nextServeTry = Time.realtimeSinceStartup + 0.5f;
                        var customer = FindCustomerInState(CustomerState.WaitingForFood);
                        if (customer != null)
                        {
                            customer.Interact();
                        }
                    }
                    yield return null;
                }
                LogStep("ServeCustomer", stepStart, cartel);
            }

            // 8. CobrarCuenta
            if (tm.currentStep == TutorialStep.CobrarCuenta)
            {
                float stepStart = Time.realtimeSinceStartup;
                string cartel = ReadCartel();
                bool tookEatingShot = false;
                bool tookBillReqShot = false;
                bool billDelivered = false;
                bool tookReceiptShot = false;

                while (tm.currentStep == TutorialStep.CobrarCuenta)
                {
                    if (TimedOut(stepStart))
                    {
                        AbortStuck(dir, "CobrarCuenta", stepStart);
                        yield break;
                    }

                    CustomerController customer = FindFirstActiveCustomer();
                    if (customer != null)
                    {
                        if (customer.currentState == CustomerState.Eating && !customer.BillRequested &&
                            customer.Bill == CustomerController.BillStage.None && !tookEatingShot)
                        {
                            tookEatingShot = true;
                            yield return Foto(dir, "tutorial_08a_comiendo.png");
                            continue;
                        }

                        if (customer.BillRequested && !tookBillReqShot)
                        {
                            tookBillReqShot = true;
                            cartel = ReadCartel();
                            yield return Foto(dir, "tutorial_08b_pide_cuenta.png");
                            continue;
                        }

                        if (customer.BillRequested && !billDelivered)
                        {
                            billDelivered = true;
                            customer.Interact();
                            continue;
                        }

                        if (!tookReceiptShot && (customer.Bill == CustomerController.BillStage.Writing ||
                            customer.Bill == CustomerController.BillStage.Paid ||
                            UnityEngine.Object.FindAnyObjectByType<ReceiptPaperUI>(FindObjectsInactive.Exclude) != null))
                        {
                            tookReceiptShot = true;
                            yield return Foto(dir, "tutorial_08c_boleta.png");
                            continue;
                        }
                    }

                    yield return null;
                }
                LogStep("CobrarCuenta", stepStart, cartel);
            }

            // 9. ComprarIngredientes
            if (tm.currentStep == TutorialStep.ComprarIngredientes)
            {
                float stepStart = Time.realtimeSinceStartup;
                string cartel = ReadCartel();
                yield return Foto(dir, "tutorial_09a_comprar_inicio.png");

                var phone = PhoneUIController.Instance ?? UnityEngine.Object.FindAnyObjectByType<PhoneUIController>(FindObjectsInactive.Include);
                if (phone != null && !phone.BlocksWorldInput && phone.PhoneTab != null)
                {
                    var tabBtn = phone.PhoneTab.GetComponent<Button>();
                    if (tabBtn != null && tabBtn.interactable) tabBtn.onClick.Invoke();
                }

                while (phone == null || !phone.BlocksWorldInput)
                {
                    if (TimedOut(stepStart))
                    {
                        AbortStuck(dir, "ComprarIngredientes_Telefono", stepStart);
                        yield break;
                    }
                    phone = PhoneUIController.Instance;
                    yield return null;
                }

                yield return Foto(dir, "tutorial_09b_telefono.png");

                Button shopTile = FindActiveButtonByName("Tile_Tienda");
                if (shopTile != null && shopTile.interactable)
                {
                    shopTile.onClick.Invoke();
                }

                while (phone.CurrentView != PhoneUIController.View.Tienda)
                {
                    if (TimedOut(stepStart))
                    {
                        AbortStuck(dir, "ComprarIngredientes_Tienda", stepStart);
                        yield break;
                    }
                    yield return null;
                }

                yield return Foto(dir, "tutorial_09c_tienda.png");

                // Elegir un ingrediente de la tienda
                Button prodBtn = FindPreferredShopProductButton();
                if (prodBtn != null && prodBtn.interactable)
                {
                    prodBtn.onClick.Invoke();
                    yield return null;
                }

                // Asegurar entrega Directo
                if (phone.CurrentDeliveryMode != PhoneDeliveryMode.Directo)
                {
                    Button directBtn = FindActiveButtonByNamePrefix("PillBtn_Directo");
                    if (directBtn != null && directBtn.interactable)
                    {
                        directBtn.onClick.Invoke();
                        yield return null;
                    }
                }

                // Comprar
                Button buyBtn = FindActiveButtonByNamePrefix("PillBtn_Comprar ");
                if (buyBtn != null && buyBtn.interactable)
                {
                    buyBtn.onClick.Invoke();
                }

                while (tm.currentStep == TutorialStep.ComprarIngredientes)
                {
                    if (TimedOut(stepStart))
                    {
                        AbortStuck(dir, "ComprarIngredientes", stepStart);
                        yield break;
                    }
                    yield return null;
                }
                LogStep("ComprarIngredientes", stepStart, cartel);
            }

            // 10. ExplainQuestsAndFinish
            if (tm.currentStep == TutorialStep.ExplainQuestsAndFinish)
            {
                float stepStart = Time.realtimeSinceStartup;
                string cartel = ReadCartel();
                yield return Foto(dir, "tutorial_10a_final.png");

                float waitBtnStart = Time.realtimeSinceStartup;
                Button nextBtn = null;
                bool touchable = false;
                while (Time.realtimeSinceStartup - waitBtnStart <= 5f)
                {
                    var ui = TutorialUI.Instance;
                    nextBtn = ui != null ? ui.nextButton : null;
                    if (ui != null && nextBtn != null && nextBtn.gameObject.activeInHierarchy &&
                        nextBtn.IsInteractable() && ui.canvasGroup != null && ui.canvasGroup.interactable &&
                        ui.tutorialRaycaster != null && ui.tutorialRaycaster.enabled)
                    {
                        touchable = true;
                        break;
                    }
                    yield return null;
                }

                if (!touchable)
                {
                    Debug.LogError("[QA tutorial] FALLA: boton A COCINAR no quedo tocable tras 5 s.");
                }

                yield return Foto(dir, "tutorial_10a2_boton_activo.png");

                if (nextBtn != null && nextBtn.gameObject.activeInHierarchy && nextBtn.IsInteractable())
                {
                    nextBtn.onClick.Invoke();
                }

                while (tm.currentStep != TutorialStep.Completed)
                {
                    if (TimedOut(stepStart))
                    {
                        AbortStuck(dir, "ExplainQuestsAndFinish", stepStart);
                        yield break;
                    }
                    yield return null;
                }
                LogStep("ExplainQuestsAndFinish", stepStart, cartel);

                // Captura final sin cartel, 2 s después
                yield return new WaitForSecondsRealtime(2f);
                QaCaptura.Guardar(Path.Combine(dir, "tutorial_10b_sin_cartel.png"));
                yield return null;
            }

            float totalSeconds = Time.realtimeSinceStartup - runStart;
            int goldAfter = EconomyManager.Instance != null ? EconomyManager.Instance.Coins : 0;
            bool completed = SaveManager.Instance != null && SaveManager.Instance.CurrentSave != null && SaveManager.Instance.CurrentSave.tutorialCompleted;
            Debug.Log($"[QA tutorial] COMPLETO en {totalSeconds:0.0} s, oro antes {goldBefore} y despues {goldAfter}, tutorialCompleted={completed}");
        }

        private static IEnumerator Foto(string dir, string filename)
        {
            yield return new WaitForSecondsRealtime(PreShotWaitSeconds);
            QaCaptura.Guardar(Path.Combine(dir, filename));
            yield return null;
        }

        private static bool TimedOut(float stepStart) => Time.realtimeSinceStartup - stepStart > StepTimeoutSeconds;

        private static void AbortStuck(string dir, string stepName, float stepStart)
        {
            QaCaptura.Guardar(Path.Combine(dir, $"tutorial_TRABADO_{stepName}.png"));
            Debug.LogError($"[QA tutorial] TRABADO en {stepName} tras {Time.realtimeSinceStartup - stepStart:0.0} s | cartel='{ReadCartel()}' | cliente={GetCustomerDebugState()} | cocina={GetKitchenDebugState()}");
        }

        private static void LogStep(string stepName, float stepStart, string cartel)
        {
            Debug.Log($"[QA tutorial] {stepName}: {Time.realtimeSinceStartup - stepStart:0.0} s | cartel='{cartel}'");
        }

        private static string ReadCartel()
        {
            var ui = TutorialUI.Instance;
            if (ui != null && ui.instructionText != null) return ui.instructionText.text ?? string.Empty;
            return string.Empty;
        }

        private static string GetCustomerDebugState()
        {
            var cm = CustomerManager.Instance;
            if (cm == null || cm.activeCustomers == null || cm.activeCustomers.Count == 0) return "sin clientes";
            var sb = new StringBuilder();
            for (int i = 0; i < cm.activeCustomers.Count; i++)
            {
                var c = cm.activeCustomers[i];
                if (c == null) continue;
                if (sb.Length > 0) sb.Append("; ");
                sb.Append($"{c.name}(state={c.currentState}, dish={c.orderedDish?.recipeID}, bill={c.Bill}, billReq={c.BillRequested})");
            }
            return sb.Length > 0 ? sb.ToString() : "sin clientes activos";
        }

        private static string GetKitchenDebugState()
        {
            var sb = new StringBuilder();
            foreach (var s in CookingStation.activeStations)
            {
                if (s == null) continue;
                if (sb.Length > 0) sb.Append("; ");
                sb.Append($"{s.name}(state={s.State}, recipe={s.currentRecipe?.recipeID}, prep={s.PreparationStep}/{s.PreparationStepCount})");
            }
            var actor = KitchenActor.DefaultActor;
            if (actor != null)
            {
                sb.Append($" | actor(busy={actor.IsBusy}, carried={actor.CarriedDish?.recipeData?.recipeID})");
            }
            return sb.Length > 0 ? sb.ToString() : "sin estaciones";
        }

        private static CustomerController FindFirstActiveCustomer()
        {
            var cm = CustomerManager.Instance;
            if (cm == null || cm.activeCustomers == null) return null;
            for (int i = 0; i < cm.activeCustomers.Count; i++)
            {
                var c = cm.activeCustomers[i];
                if (c != null && c.isActiveAndEnabled) return c;
            }
            return null;
        }

        private static CustomerController FindCustomerInState(CustomerState state)
        {
            var cm = CustomerManager.Instance;
            if (cm == null || cm.activeCustomers == null) return null;
            for (int i = 0; i < cm.activeCustomers.Count; i++)
            {
                var c = cm.activeCustomers[i];
                if (c != null && c.isActiveAndEnabled && c.currentState == state) return c;
            }
            return null;
        }

        private static RecipeSO FindOrderedRecipe()
        {
            var customer = FindFirstActiveCustomer();
            if (customer != null && customer.orderedDish != null) return customer.orderedDish;
            return RecipeManager.Instance != null ? RecipeManager.Instance.GetRecipeByID("rec_ensalada_chilena") : null;
        }

        private static CookingStation FindMatchingStation(RecipeSO recipe)
        {
            foreach (var s in CookingStation.activeStations)
            {
                if (s == null || !s.isActiveAndEnabled || s.State != StationState.Idle) continue;
                if (recipe == null || s.CanCook(recipe, out _)) return s;
            }
            foreach (var s in CookingStation.activeStations)
            {
                if (s != null && s.isActiveAndEnabled && s.State == StationState.Idle &&
                    (recipe == null || ProductionProfiles.CanCook(s.stationType, recipe.requiredStation)))
                    return s;
            }
            return null;
        }

        private static Button FindActiveButtonByName(string objName)
        {
            var buttons = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] != null && buttons[i].gameObject.name == objName) return buttons[i];
            }
            return null;
        }

        private static Button FindActiveButtonByNamePrefix(string prefix)
        {
            var buttons = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude);
            for (int i = 0; i < buttons.Length; i++)
            {
                if (buttons[i] != null && buttons[i].gameObject.name.StartsWith(prefix, StringComparison.Ordinal))
                    return buttons[i];
            }
            return null;
        }

        private static Button FindActiveButtonByLabel(string labelContains)
        {
            var buttons = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Exclude);
            for (int i = 0; i < buttons.Length; i++)
            {
                var btn = buttons[i];
                if (btn == null) continue;
                var txt = btn.GetComponentInChildren<Text>(true);
                if (txt != null && !string.IsNullOrEmpty(txt.text) &&
                    txt.text.IndexOf(labelContains, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return btn;
                }
            }
            return null;
        }

        private static Button FindPreferredShopProductButton()
        {
            string[] preferred = { "ProdCard_ing_sal", "ProdCard_ing_tomate", "ProdCard_ing_cebolla", "ProdCard_ing_palta" };
            for (int i = 0; i < preferred.Length; i++)
            {
                var btn = FindActiveButtonByName(preferred[i]);
                if (btn != null && btn.interactable) return btn;
            }
            return FindActiveButtonByNamePrefix("ProdCard_");
        }
    }
}
#endif
