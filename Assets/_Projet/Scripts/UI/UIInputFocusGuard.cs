using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace VillaDelChef.UI
{
    /// <summary>Puerta unica para impedir que el teclado de texto accione el mundo o cierre paneles.</summary>
    public static class UIInputFocusGuard
    {
        private static int escapeHandledFrame = -1;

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
            if (escapeHandledFrame == Time.frameCount) return true;
            if (!Input.GetKeyDown(KeyCode.Escape) || !IsTextInputFocused) return false;

            ReleaseTextFocus();
            escapeHandledFrame = Time.frameCount;
            return true;
        }
    }
}
