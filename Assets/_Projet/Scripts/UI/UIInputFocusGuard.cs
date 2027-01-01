using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VillaDelChef.UI
{
    /// <summary>Puerta unica para impedir que el teclado de texto accione el mundo o cierre paneles.</summary>
    public static class UIInputFocusGuard
    {
        private static int escapeHandledFrame = -1;
        private static int kitchenClosedFrame = -1;
        private static System.Reflection.FieldInfo staffMenuRootField;
        private static System.Reflection.FieldInfo inventoryInstanceField;
        private static System.Reflection.FieldInfo masteryInstanceField;
        private static System.Reflection.FieldInfo cropSelectionInstanceField;
        private static System.Reflection.FieldInfo vendorInstanceField;
        private static System.Reflection.FieldInfo marketInstanceField;
        private static System.Reflection.FieldInfo craftingInstanceField;
        private static System.Reflection.MethodInfo phoneNavigateBackMethod;

        internal static bool KitchenBlocksInput => CookStationUI.IsVisible ||
            Discovery.RecipeExperimentUI.IsVisible || kitchenClosedFrame == Time.frameCount;

        public static bool IsPhoneBlockingWorld =>
            PhoneUIController.Instance != null && PhoneUIController.Instance.BlocksWorldInput;

        public static bool IsBuildModeActive =>
            Building.BuildManager.Instance != null && Building.BuildManager.Instance.isBuildMode;

        private static T GetExistingSingleton<T>(ref System.Reflection.FieldInfo cache, string fieldName) where T : UnityEngine.Object
        {
            if (cache == null)
            {
                cache = typeof(T).GetField(fieldName,
                    System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            }
            return cache?.GetValue(null) as T;
        }

        public static bool IsModalBlockingWorld
        {
            get
            {
                if (PauseMenuUI.IsPaused || MisControlesUI.Abierta || AlbumUI.IsVisible || Multiplayer.Junta3UI.Abierta ||
                    Casino.TragamonedasUI.Abierta || Casino.JuntaYGanaUI.Abierta ||
                    Casino.SuperPichangaUI.Abierta || Pool.PoolUI.Abierta || Pool.TiendaTacosUI.Abierta ||
                    EjecutivosBancoUI.Abierta || Multiplayer.ApuestaUI.Activa != null) return true;

                var trueque = Multiplayer.RecipeTradingUI.Instance;
                if (trueque != null && trueque.Abierto) return true;
                var paraderos = VillaDelChef.URBAN.ParaderosCiudad.Instance;
                if (paraderos != null && paraderos.MenuTaxiAbierto) return true;
                var trafico = VillaDelChef.URBAN.TraficoCiudad.Instance;
                if (trafico != null && trafico.MenuColectivoAbierto) return true;

                InventoryUI inventory = GetExistingSingleton<InventoryUI>(ref inventoryInstanceField, "_instance");
                if (inventory != null && inventory.IsOpen()) return true;

                RecipeMasteryUI mastery = GetExistingSingleton<RecipeMasteryUI>(ref masteryInstanceField, "_instance");
                if (mastery != null && mastery.IsOpen) return true;

                if (OrderBoardUI.Instance != null && OrderBoardUI.Instance.panelRoot != null && OrderBoardUI.Instance.panelRoot.activeInHierarchy)
                    return true;

                if (IsStaffMenuOpen()) return true;

                if (DaySummaryUI.Instance != null && DaySummaryUI.Instance.IsVisible) return true;

                CropSelectionUI cropSelection = GetExistingSingleton<CropSelectionUI>(ref cropSelectionInstanceField, "_instance");
                if (cropSelection != null && cropSelection.IsOpen) return true;

                if (NPCConversationDialogueUI.Instance != null && NPCConversationDialogueUI.Instance.IsOpen()) return true;

                VendorUI vendor = GetExistingSingleton<VendorUI>(ref vendorInstanceField, "_instance");
                if (vendor != null && vendor.IsOpen()) return true;

                MarketUI market = GetExistingSingleton<MarketUI>(ref marketInstanceField, "_instance");
                if (market != null && market.IsOpen()) return true;

                CraftingUI crafting = GetExistingSingleton<CraftingUI>(ref craftingInstanceField, "_instance");
                return crafting != null && crafting.IsOpen();
            }
        }

        /// <summary>
        /// Para la ventana de arriba: true si en este cuadro se apretó Atrás y le toca a ella cerrarse. Lo consume,
        /// así que nadie más cierra ni abre la pausa. Con un campo de texto enfocado solo suelta el campo.
        /// </summary>
        public static bool TomarAtras(bool? pulsado = null)
        {
            if (PauseMenuUI.IsPaused || EscapeRouter.WasConsumedThisFrame) return false;
            if (!(pulsado ?? EscapeRouter.IsBackOrEscapePressedThisFrame())) return false;
            if (HandleEscapeForTextFocus()) return false;
            EscapeRouter.ConsumeEscape();
            return true;
        }

        public static bool BlocksWorldMovementAndCamera =>
            IsTextInputFocused || KitchenBlocksInput || IsPhoneBlockingWorld || IsModalBlockingWorld ||
            VillaDelChef.URBAN.ViajeCiudad.ViajeEnCurso ||
            VillaDelChef.NPC.ShopInteriorController.TransicionPasoEnCurso;

        public static GameObject GetStaffMenuRoot()
        {
            var staff = StaffMenuUI.Instance;
            if (staff == null) return null;
            if (staffMenuRootField == null)
            {
                staffMenuRootField = typeof(StaffMenuUI).GetField("menuRoot",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            }
            return staffMenuRootField?.GetValue(staff) as GameObject;
        }

        private static bool IsStaffMenuOpen()
        {
            GameObject root = GetStaffMenuRoot();
            return root != null && root.activeInHierarchy;
        }

        public static bool IsGamepadBackPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var pad = UnityEngine.InputSystem.Gamepad.current;
            return pad != null && pad.buttonEast.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.JoystickButton1);
#endif
        }

        public static bool IsGamepadStartPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var pad = UnityEngine.InputSystem.Gamepad.current;
            return pad != null && pad.startButton.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.JoystickButton7);
#endif
        }

        public static bool IsGamepadNorthPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var pad = UnityEngine.InputSystem.Gamepad.current;
            return pad != null && pad.buttonNorth.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.JoystickButton3);
#endif
        }

        public static bool TryNavigatePhoneBack()
        {
            var phone = PhoneUIController.Instance;
            if (phone == null || !phone.BlocksWorldInput) return false;
            if (phoneNavigateBackMethod == null)
            {
                phoneNavigateBackMethod = typeof(PhoneUIController).GetMethod("NavigateBack",
                    System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
            }
            if (phoneNavigateBackMethod != null)
            {
                phoneNavigateBackMethod.Invoke(phone, null);
                return true;
            }
            phone.ForceClosePhone();
            return true;
        }

        public static GameObject EnsureModalSelection(GameObject modalRoot)
        {
            if (modalRoot == null || !modalRoot.activeInHierarchy) return null;
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null) return null;

            GameObject current = eventSystem.currentSelectedGameObject;
            if (current != null && current.activeInHierarchy && current.transform.IsChildOf(modalRoot.transform))
            {
                Selectable currentSel = current.GetComponent<Selectable>();
                if (currentSel != null && currentSel.IsActive() && currentSel.IsInteractable())
                {
                    return current;
                }
            }

            Selectable[] selectables = modalRoot.GetComponentsInChildren<Selectable>(false);
            for (int i = 0; i < selectables.Length; i++)
            {
                Selectable sel = selectables[i];
                if (sel != null && sel.IsActive() && sel.IsInteractable() && sel.navigation.mode != Navigation.Mode.None)
                {
                    eventSystem.SetSelectedGameObject(sel.gameObject);
                    return sel.gameObject;
                }
            }
            return null;
        }

        public static void HandleDpadNavigation(GameObject modalRoot)
        {
#if ENABLE_INPUT_SYSTEM
            if (modalRoot == null || !modalRoot.activeInHierarchy) return;
            EventSystem eventSystem = EventSystem.current;
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad == null || eventSystem == null || !(eventSystem.currentInputModule is StandaloneInputModule)) return;

            GameObject selectedGo = EnsureModalSelection(modalRoot);
            if (selectedGo == null) return;
            Selectable current = selectedGo.GetComponent<Selectable>();
            if (current == null) return;

            Selectable next = pad.dpad.left.wasPressedThisFrame ? current.FindSelectableOnLeft() :
                pad.dpad.right.wasPressedThisFrame ? current.FindSelectableOnRight() :
                pad.dpad.up.wasPressedThisFrame ? current.FindSelectableOnUp() :
                pad.dpad.down.wasPressedThisFrame ? current.FindSelectableOnDown() : null;

            if (next != null && next.IsActive() && next.IsInteractable() && next.transform.IsChildOf(modalRoot.transform))
            {
                next.Select();
            }
#endif
        }

        internal static void KitchenClosed()
        {
            kitchenClosedFrame = Time.frameCount;
            EscapeRouter.ConsumeEscape();
        }

        internal static void ResetForTests()
        {
            escapeHandledFrame = -1;
            kitchenClosedFrame = -1;
        }

        internal static bool KitchenBackPressed
        {
            get
            {
                if (kitchenClosedFrame == Time.frameCount || EscapeRouter.WasConsumedThisFrame) return false;
                if (EscapeRouter.HasHigherPriorityModalOpen(EscapePriority.Kitchen)) return false;
#if ENABLE_INPUT_SYSTEM
                if (UnityEngine.InputSystem.Gamepad.current?.buttonEast.wasPressedThisFrame == true ||
                    UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true) return true;
#endif
                return Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.JoystickButton1);
            }
        }

        // La ruta explícita impide que uGUI salte a botones del HUD bajo el libro.
        internal static Button BindKitchenButtons(Transform panel, string selectedName, Button start = null)
        {
            var buttons = new System.Collections.Generic.List<Button>();
            panel.GetComponentsInChildren(false, buttons);
            buttons.RemoveAll(b => !b.IsInteractable() || b.name.StartsWith("RecipeBlocked_") ||
                b.name == "Favorite" && b.transform.parent.name.StartsWith("RecipeBlocked_"));
            if (buttons.Count == 0) return null;
            Button selected = buttons.Find(b => b.name == selectedName) ?? buttons[0];
            for (int i = 0; i < buttons.Count; i++)
            {
                Button button = buttons[i];
                Button previous = buttons[(i + buttons.Count - 1) % buttons.Count];
                Button next = buttons[(i + 1) % buttons.Count];
                bool recipe = button.name.StartsWith("Recipe_");
                Button favorite = recipe ? button.transform.Find("Favorite")?.GetComponent<Button>() : null;
                if (recipe && next == favorite) next = buttons[(i + 2) % buttons.Count];
                if (recipe && previous.name == "Favorite") previous = buttons[(i + buttons.Count - 2) % buttons.Count];
                button.navigation = new Navigation {
                    mode = Navigation.Mode.Explicit, selectOnLeft = previous, selectOnRight = next,
                    selectOnUp = recipe && start != null && start.IsInteractable() ? start : previous,
                    selectOnDown = button == start ? selected : favorite != null ? favorite : next
                };
            }
            return selected;
        }

        // StandaloneInputModule lee los ejes del stick. La cruceta llega por Input System.
        internal static void MoveKitchenFocus(Button current)
        {
#if ENABLE_INPUT_SYSTEM
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (current == null || pad == null || EventSystem.current == null || !(EventSystem.current.currentInputModule is StandaloneInputModule)) return;
            var nav = current.navigation;
            var next = pad.dpad.left.wasPressedThisFrame ? nav.selectOnLeft :
                pad.dpad.right.wasPressedThisFrame ? nav.selectOnRight :
                pad.dpad.up.wasPressedThisFrame ? nav.selectOnUp :
                pad.dpad.down.wasPressedThisFrame ? nav.selectOnDown : null;
            if (next != null && next.IsInteractable()) next.Select();
#endif
        }

        public static bool IsTextInputFocused
        {
            get
            {
                EventSystem eventSystem = EventSystem.current;
                if (eventSystem == null || eventSystem.currentSelectedGameObject == null) return false;
                InputField field = eventSystem.currentSelectedGameObject.GetComponentInParent<InputField>();
                if (field != null && field.isActiveAndEnabled && field.interactable) return true;
                TMPro.TMP_InputField tmp = eventSystem.currentSelectedGameObject.GetComponentInParent<TMPro.TMP_InputField>();
                return tmp != null && tmp.isActiveAndEnabled && tmp.interactable;
            }
        }

        public static bool ReleaseTextFocus()
        {
            EventSystem eventSystem = EventSystem.current;
            if (eventSystem == null || eventSystem.currentSelectedGameObject == null) return false;
            InputField field = eventSystem.currentSelectedGameObject.GetComponentInParent<InputField>();
            if (field != null && field.isActiveAndEnabled)
            {
                field.DeactivateInputField();
                eventSystem.SetSelectedGameObject(null);
                return true;
            }
            TMPro.TMP_InputField tmp = eventSystem.currentSelectedGameObject.GetComponentInParent<TMPro.TMP_InputField>();
            if (tmp != null && tmp.isActiveAndEnabled)
            {
                tmp.DeactivateInputField();
                eventSystem.SetSelectedGameObject(null);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Consume Escape para salir del campo de texto sin que otro Update del
        /// mismo frame lo interprete como cierre de telefono o de panel.
        /// </summary>
        public static bool HandleEscapeForTextFocus()
        {
            if (escapeHandledFrame == Time.frameCount || EscapeRouter.WasConsumedThisFrame) return true;
            if (!IsTextInputFocused || !EscapeRouter.IsBackOrEscapePressedThisFrame()) return false;

            ReleaseTextFocus();
            escapeHandledFrame = Time.frameCount;
            EscapeRouter.ConsumeEscape();
            return true;
        }
    }
}
