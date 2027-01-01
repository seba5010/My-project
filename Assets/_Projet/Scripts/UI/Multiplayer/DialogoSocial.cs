using System;
using UnityEngine;
using UnityEngine.UI;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>Confirmación dentro del juego antes de eliminar o bloquear a alguien.</summary>
    public sealed class DialogoSocial : MonoBehaviour
    {
        public const string TextoEliminar = "Lo pueden volver a agregar después.";
        public const string TextoBloquear = "No podrá escribirte, llamarte ni entrar a tus salas.";

        public static DialogoSocial Activo { get; private set; }
        public static bool Abierto => Activo != null;

        private Action _accion;

        public static DialogoSocial Confirmar(string titulo, string texto, string rotulo, Action accion)
        {
            if (Activo != null) Activo.Cancelar();
            var go = new GameObject("DialogoSocial", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1200; // sobre el teléfono, el pool y el VS
            var escala = go.GetComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1600f, 900f);
            escala.matchWidthOrHeight = 0.5f;
            var dialogo = go.AddComponent<DialogoSocial>();
            dialogo._accion = accion;
            dialogo.Construir(titulo, texto, rotulo);
            Activo = dialogo;
            EscapeRouter.Register(dialogo, dialogo.Cancelar);
            return dialogo;
        }

        private void Construir(string titulo, string texto, string rotulo)
        {
            var velo = Junta3UI.Imagen("Velo", transform, null, new Color(0f, 0f, 0f, 0.6f), Vector2.zero, Vector2.zero);
            velo.raycastTarget = true;
            Junta3UI.Estirar(velo.rectTransform);
            var caja = Junta3UI.Imagen("Caja", transform, Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"), Color.white, Vector2.zero, new Vector2(760f, 400f));
            if (caja.sprite != null) caja.type = Image.Type.Sliced;
            var t = Junta3UI.Texto("Titulo", caja.rectTransform, titulo, 38, Color.white, new Vector2(0f, 122f), new Vector2(680f, 60f));
            t.supportRichText = false;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 20;
            t.resizeTextMaxSize = 38;
            var d = Junta3UI.Texto("Detalle", caja.rectTransform, texto, 28, Color.white, new Vector2(0f, 26f), new Vector2(660f, 110f));
            d.horizontalOverflow = HorizontalWrapMode.Wrap;
            Junta3UI.Boton("ConfirmarBtn", caja.rectTransform, rotulo, "danger", new Vector2(-170f, -108f), new Vector2(300f, 90f), Aceptar);
            Junta3UI.Boton("CancelarBtn", caja.rectTransform, "CANCELAR", "secondary", new Vector2(170f, -108f), new Vector2(300f, 90f), Cancelar);
        }

        private void Update()
        {
            if (UIInputFocusGuard.TomarAtras()) Cancelar();
        }

        public void Aceptar()
        {
            var accion = _accion;
            Cancelar();
            accion?.Invoke();
        }

        public void Cancelar()
        {
            _accion = null;
            EscapeRouter.Unregister(this);
            if (Activo == this) Activo = null;
            if (Application.isPlaying) Destroy(gameObject);
            else DestroyImmediate(gameObject);
        }
    }
}
