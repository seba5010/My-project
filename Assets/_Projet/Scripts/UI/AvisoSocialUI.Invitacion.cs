using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Network;
using VillaDelChef.Social;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.UI
{
    /// <summary>Tarjeta de invitación a jugar. No sale encima de una partida: espera a que termine o venza.</summary>
    public sealed partial class AvisoSocialUI
    {
        private GameObject _tarjetaInvitacion;
        private Text _invitacionTitulo;
        private SocialInvitacion _invitacionMostrada;

        public bool InvitacionVisible => _tarjetaInvitacion != null && _tarjetaInvitacion.activeSelf;

        public static bool DebeRetenerInvitacion(bool avisoOculto, bool enPartida, bool enLlamada) =>
            avisoOculto || enPartida || enLlamada;

        private static bool EnPartida()
        {
            var red = MultiplayerManager.Existente;
            return Pool.PoolUI.Abierta || EscuelaPelea.Abierta || (red != null && red.Role != NetworkRole.None);
        }

        private static string NombreModoInvitacion(string modo) =>
            modo == "ChefVsChef" ? "un Chef VS Chef" : modo == "RecipeTrading" ? "un intercambio de recetas" : "en cooperativo";

        public void ActualizarInvitacion()
        {
            SocialInvitacion invitacion = _clienteSuscrito != null ? _clienteSuscrito.InvitacionVigente : null;
            // El pool se entra desde la ciudad, no desde una invitación.
            bool mostrar = invitacion != null && invitacion.Mode != "Pool" &&
                MultijugadorAcceso.PermitidoConPrueba(out _) &&
                !DebeRetenerInvitacion(EstaSuprimido(), EnPartida(), LlamadaVisible);
            if (!mostrar)
            {
                if (InvitacionVisible) _tarjetaInvitacion.SetActive(false);
                return;
            }
            if (InvitacionVisible && _invitacionMostrada == invitacion) return;
            if (_tarjetaInvitacion == null) ConstruirInvitacion();
            _invitacionMostrada = invitacion;
            string nombre = string.IsNullOrWhiteSpace(invitacion.Name) ? "Un amigo" : RecortarTexto(invitacion.Name, 24);
            _invitacionTitulo.text = $"{nombre} te invita a jugar {NombreModoInvitacion(invitacion.Mode)}";
            if (_tarjetaMensaje != null) _tarjetaMensaje.SetActive(false);
            _tarjetaInvitacion.SetActive(true);
            PosicionarBajoAreaSegura(_tarjetaInvitacion.GetComponent<RectTransform>(), 16f);
            SonarTimbre();
        }

        public void AceptarInvitacion()
        {
            SocialInvitacion invitacion = _invitacionMostrada;
            DescartarTarjetaInvitacion();
            if (invitacion == null) return;
            if (PhoneUIController.Instance != null) PhoneUIController.Instance.ForceClosePhone();
            MultiplayerLobbyUI.ShowLobby().EntrarConCodigo(invitacion.Room);
        }

        public void DescartarTarjetaInvitacion()
        {
            if (_clienteSuscrito != null) _clienteSuscrito.DescartarInvitacion();
            if (_tarjetaInvitacion != null) _tarjetaInvitacion.SetActive(false);
        }

        private void ConstruirInvitacion()
        {
            ConstruirUI();
            var tarjeta = Junta3UI.Imagen("AvisoInvitacionCard", _canvas.transform, Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"), Color.white, Vector2.zero, Vector2.zero);
            if (tarjeta.sprite != null) tarjeta.type = Image.Type.Sliced;
            tarjeta.raycastTarget = true;
            _tarjetaInvitacion = tarjeta.gameObject;
            AnclarArribaCentro(tarjeta.rectTransform, 520f, 176f, 16f);
            _invitacionTitulo = Junta3UI.Texto("Titulo", tarjeta.rectTransform, "", 22, Color.white, new Vector2(0f, 34f), new Vector2(470f, 68f));
            _invitacionTitulo.horizontalOverflow = HorizontalWrapMode.Wrap;
            _invitacionTitulo.supportRichText = false;
            Junta3UI.Boton("UnirmeBtn", tarjeta.rectTransform, "UNIRME", "success", new Vector2(-122f, -40f), new Vector2(228f, 62f), AceptarInvitacion);
            Junta3UI.Boton("AhoraNoBtn", tarjeta.rectTransform, "AHORA NO", "secondary", new Vector2(122f, -40f), new Vector2(228f, 62f), DescartarTarjetaInvitacion);
            _tarjetaInvitacion.SetActive(false);
        }
    }
}
