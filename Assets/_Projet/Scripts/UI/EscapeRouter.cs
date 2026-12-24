using UnityEngine;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Capas de prioridad para el botón Atrás de Android / tecla Escape en 02_Restaurant.
    /// Mayor valor numérico implica mayor prioridad (se cierra primero).
    /// </summary>
    public enum EscapePriority
    {
        World = 10,
        Pause = 20,
        Panel = 30,
        Phone = 40,
        Kitchen = 50,
        Dialog = 60
    }

    /// <summary>
    /// Enrutador mínimo y guarda de frame único para Escape / botón Atrás de Android.
    /// Evita cierres múltiples o abrir la pausa en el mismo frame en que se cierra un modal.
    /// </summary>
    public static class EscapeRouter
    {
        private static int consumedFrame = -1;
        private static readonly System.Collections.Generic.List<BackPanelEntry> backStack = new System.Collections.Generic.List<BackPanelEntry>();

        /// <summary>True si algún panel o campo de texto ya consumió Escape en el frame actual.</summary>
        public static bool WasConsumedThisFrame => consumedFrame == Time.frameCount;

        /// <summary>Marca Escape como consumido en el frame actual.</summary>
        public static void ConsumeEscape()
        {
            consumedFrame = Time.frameCount;
        }

        /// <summary>Reinicia el estado de frame consumido y la pila para pruebas EditMode.</summary>
        public static void ResetForTests()
        {
            consumedFrame = -1;
            backStack.Clear();
            UIInputFocusGuard.ResetForTests();
        }

        /// <summary>Número de paneles registrados en la pila de Atrás.</summary>
        public static int BackStackCount => backStack.Count;

        private static bool IsOwnerAlive(object owner)
        {
            return owner != null && !(owner is UnityEngine.Object unityObj && unityObj == null);
        }

        /// <summary>Devuelve el dueño del panel superior de la pila, o null si está vacía.</summary>
        public static object PeekBackStack()
        {
            for (int i = backStack.Count - 1; i >= 0; i--)
            {
                if (IsOwnerAlive(backStack[i].Owner)) return backStack[i].Owner;
            }
            return null;
        }

        /// <summary>Registra un panel en la pila LIFO (el último abierto queda arriba).</summary>
        public static void Register(object owner, System.Action onBack)
        {
            if (owner == null || onBack == null) return;
            Unregister(owner);
            backStack.Add(new BackPanelEntry(owner, onBack));
        }

        /// <summary>Quita un panel de la pila, conservando el orden del resto.</summary>
        public static void Unregister(object owner)
        {
            if (owner == null) return;
            for (int i = backStack.Count - 1; i >= 0; i--)
            {
                if (ReferenceEquals(backStack[i].Owner, owner))
                {
                    backStack.RemoveAt(i);
                }
            }
        }

        /// <summary>Limpia la pila de paneles (útil en cambios de escena/pruebas).</summary>
        public static void ClearBackStack()
        {
            backStack.Clear();
        }

        /// <summary>
        /// Procesa Atrás/Escape con pila LIFO: cierra solo el panel superior.
        /// Devuelve true si cerró un panel; false si no había paneles (el llamador puede abrir/cerrar pausa).
        /// Nunca cierra más de un panel por frame.
        /// </summary>
        public static bool HandleBackPress(bool? escapePressedOverride = null)
        {
            if (WasConsumedThisFrame) return false;

            bool pressed = escapePressedOverride.HasValue ? escapePressedOverride.Value : IsBackOrEscapePressedThisFrame();
            if (!pressed) return false;

            if (UIInputFocusGuard.HandleEscapeForTextFocus())
            {
                return false;
            }

            // Purga referencias muertas (incluyendo MonoBehaviours destruidos) sin consumir el gesto.
            for (int i = backStack.Count - 1; i >= 0; i--)
            {
                if (!IsOwnerAlive(backStack[i].Owner)) backStack.RemoveAt(i);
            }

            if (backStack.Count == 0) return false;

            BackPanelEntry top = backStack[backStack.Count - 1];
            backStack.RemoveAt(backStack.Count - 1);
            ConsumeEscape();
            top.OnBack?.Invoke();
            return true;
        }

        private readonly struct BackPanelEntry
        {
            public readonly object Owner;
            public readonly System.Action OnBack;
            public BackPanelEntry(object owner, System.Action onBack)
            {
                Owner = owner;
                OnBack = onBack;
            }
        }

        /// <summary>Detecta pulsación de Escape o botón B del gamepad.</summary>
        public static bool IsBackOrEscapePressedThisFrame()
        {
            return IsEscapePressedThisFrame() || UIInputFocusGuard.IsGamepadBackPressed();
        }

        /// <summary>Detecta pulsación de Escape / botón Atrás en Input System o Legacy Input.</summary>
        public static bool IsEscapePressedThisFrame()
        {
#if ENABLE_INPUT_SYSTEM
            if (UnityEngine.InputSystem.Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            {
                return true;
            }
#endif
            try
            {
                return Input.GetKeyDown(KeyCode.Escape);
            }
            catch (System.InvalidOperationException)
            {
                return false;
            }
        }

        /// <summary>
        /// Indica si hay algún modal de prioridad estrictamente superior abierto en escena.
        /// </summary>
        public static bool HasHigherPriorityModalOpen(EscapePriority priority)
        {
            // La pausa puede abrirse sobre otro panel al perder el foco.
            if (PauseMenuUI.IsPaused && priority != EscapePriority.Pause)
            {
                return true;
            }

            if (priority < EscapePriority.Dialog && IsAnyDialogOpen())
            {
                return true;
            }

            if (priority < EscapePriority.Kitchen && UIInputFocusGuard.KitchenBlocksInput)
            {
                return true;
            }

            if (priority < EscapePriority.Phone && UIInputFocusGuard.IsPhoneBlockingWorld)
            {
                return true;
            }

            if (priority < EscapePriority.Panel && (UIInputFocusGuard.IsModalBlockingWorld ||
                UIInputFocusGuard.IsBuildModeActive ||
                (QuestUI.Instance != null && QuestUI.Instance.IsOpen()) ||
                (StoryCampaignUI.Instance != null && StoryCampaignUI.Instance.IsOpen) ||
                (BuildUI.Instance != null && BuildUI.Instance.isActiveAndEnabled &&
                    (BuildUI.Instance.panelRoot == null || BuildUI.Instance.panelRoot.activeInHierarchy))))
            {
                return true;
            }

            return false;
        }

        /// <summary>
        /// Intenta consumir Escape para un panel de la prioridad indicada.
        /// Devuelve true una sola vez por frame y solo si no hay un modal superior abierto.
        /// </summary>
        public static bool TryConsume(EscapePriority priority, bool? escapePressedOverride = null)
        {
            if (WasConsumedThisFrame)
            {
                return false;
            }

            bool pressed = escapePressedOverride.HasValue
                ? escapePressedOverride.Value
                : IsEscapePressedThisFrame();

            if (!pressed)
            {
                return false;
            }

            if (UIInputFocusGuard.HandleEscapeForTextFocus())
            {
                ConsumeEscape();
                return false;
            }

            if (HasHigherPriorityModalOpen(priority))
            {
                return false;
            }

            ConsumeEscape();
            return true;
        }

        private static bool IsAnyDialogOpen()
        {
            if (ExpansionUI.IsVisible || KitchenEquipmentView.IsVisible) return true;

            if (LevelUpModalUI.Instance != null &&
                LevelUpModalUI.Instance.panelRoot != null &&
                LevelUpModalUI.Instance.panelRoot.activeInHierarchy)
            {
                return true;
            }

            if (HelperIntroDialogUI.Instance != null && HelperIntroDialogUI.Instance.IsModalVisible)
            {
                return true;
            }

            if (NPCConversationDialogueUI.Instance != null && NPCConversationDialogueUI.Instance.IsOpen())
            {
                return true;
            }

            if (DaySummaryUI.Instance != null && DaySummaryUI.Instance.IsVisible)
            {
                return true;
            }

            if (ServiceRecoveryPresenter.Instance != null && ServiceRecoveryPresenter.Instance.IsOpen)
            {
                return true;
            }

            if (StoryDetailUI.Instance != null && StoryDetailUI.Instance.IsOpen())
            {
                return true;
            }

            return false;
        }
    }
}
