using System;
using UnityEngine;
using VillaDelChef.Characters;
using VillaDelChef.Interaction;
using VillaDelChef.UI;
using VillaDelChef.URBAN.Interiores;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Permite tocar o accionar sobre la boletería, buses, colectivos y personas del terminal
    /// para mostrar su globo de diálogo con el sistema existente.
    /// </summary>
    public sealed class TerminalInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string rol = "guardia";
        private bool _boleteraHablada;
        private bool _globoMio;

        public string Rol => rol;
        public string InteractionPrompt => "Hablar";
        public bool CanInteract => isActiveAndEnabled;

        public void Configurar(string rolAsignado)
        {
            rol = rolAsignado ?? "guardia";
        }

        public void Interact()
        {
            bool esBoletera = string.Equals(rol, "boletera", StringComparison.OrdinalIgnoreCase) ||
                              string.Equals(rol, "boleteria", StringComparison.OrdinalIgnoreCase);
            string texto = SalidasTerminal.TextoParaRol(rol, esBoletera && _boleteraHablada);
            if (esBoletera) _boleteraHablada = true;

            InteriorLocalInteraccion.MostrarGloboExterno(texto, 4.5f);
            _globoMio = true;
        }

        // En la ciudad no hay puntos de interior activos que cierren el globo: lo cierra quien hablo.
        private void Update()
        {
            if (!_globoMio) return;
            InteriorLocalInteraccion.ActualizarGloboPorTiempo(Time.unscaledTime);
            if (!InteriorLocalInteraccion.GloboAbierto) _globoMio = false;
        }

        private void OnDisable()
        {
            if (_globoMio) InteriorLocalInteraccion.OcultarGlobo();
            _globoMio = false;
        }

        private void OnMouseDown()
        {
            if (UIInputFocusGuard.BlocksWorldMovementAndCamera) return;
            PlayerController player = PlayerController.Instance;
            if (player != null && Vector2.Distance(player.transform.position, transform.position) <= 6f)
                Interact();
        }
    }
}
