using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace VillaDelChef.UI
{
    public enum TipoEntrada { Teclado, Mando, Pantalla }

    /// <summary>
    /// Con qué está jugando la persona en este momento: lo último que tocó. Los botones en pantalla se muestran solo con
    /// <see cref="TipoEntrada.Pantalla"/>, y cada ayuda enseña las teclas o los botones que de verdad se están usando.
    /// </summary>
    public static class EntradaActual
    {
        private static TipoEntrada? _ultima;
        private static int _revisado = -1;

        /// <summary>Las revisiones automáticas dejan fijo el tipo de entrada.</summary>
        public static TipoEntrada? Fija;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _ultima = null;
            _revisado = -1;
            Fija = null;
        }

        public static bool EsPantalla => Tipo == TipoEntrada.Pantalla;

        public static TipoEntrada Tipo
        {
            get
            {
                if (Fija.HasValue) return Fija.Value;
                if (Application.isPlaying && Time.frameCount != _revisado)
                {
                    _revisado = Time.frameCount;
                    var usada = Revisar();
                    if (usada.HasValue) _ultima = usada;
                }
                return _ultima ?? (MobileTouchControlsUI.IsMobilePlatform() ? TipoEntrada.Pantalla : TipoEntrada.Teclado);
            }
        }

        /// <summary>Lo que se usó en este cuadro, o nada. El dedo manda sobre lo demás.</summary>
        private static TipoEntrada? Revisar()
        {
#if ENABLE_INPUT_SYSTEM
            var pantalla = Touchscreen.current;
            if (pantalla != null)
            {
                var touches = pantalla.touches;
                for (int i = 0; i < touches.Count; i++)
                    if (touches[i].press.isPressed) return TipoEntrada.Pantalla;
            }
            var mando = Gamepad.current;
            if (mando != null && UsaMando(mando)) return TipoEntrada.Mando;
            var teclado = Keyboard.current;
            // El botón atrás del celular llega como Escape: no cuenta como teclado.
            if (teclado != null && teclado.anyKey.wasPressedThisFrame && !teclado.escapeKey.wasPressedThisFrame && !Escribiendo) return TipoEntrada.Teclado;
#else
            if (Input.touchCount > 0) return TipoEntrada.Pantalla;
#endif
            return null;
        }

        /// <summary>El teclado que sale en la pantalla del celular al escribir tampoco cuenta.</summary>
        private static bool Escribiendo => TouchScreenKeyboard.isSupported && TouchScreenKeyboard.visible;

#if ENABLE_INPUT_SYSTEM
        private static bool UsaMando(Gamepad m) =>
            m.leftStick.ReadValue().sqrMagnitude > 0.2f || m.rightStick.ReadValue().sqrMagnitude > 0.2f || m.dpad.ReadValue().sqrMagnitude > 0.2f ||
            m.buttonSouth.isPressed || m.buttonEast.isPressed || m.buttonWest.isPressed || m.buttonNorth.isPressed ||
            m.leftShoulder.isPressed || m.rightShoulder.isPressed || m.leftTrigger.isPressed || m.rightTrigger.isPressed || m.startButton.isPressed;
#endif
    }
}
