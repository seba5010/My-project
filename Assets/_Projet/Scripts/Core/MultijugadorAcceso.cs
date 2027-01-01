using VillaDelChef.Network.Modes;
using VillaDelChef.NPC;

namespace VillaDelChef.Core
{
    /// <summary>
    /// Decisión del dueño 2026-12-27: el multijugador (salas, cooperativo, recetas y VS)
    /// se abre al llegar al nivel 5 con el tutorial del comienzo terminado. Amigos y chat no dependen de esto.
    /// </summary>
    public static class MultijugadorAcceso
    {
        public const int NivelRequerido = 5;
        public const string MensajeNivel = "El multijugador se abre al llegar al nivel 5.";
        public const string MensajeTutorial = "Termina el tutorial del comienzo para abrir el multijugador.";
        public const string MensajeServidor = "El multijugador está cerrado por un rato. Vuelve a intentarlo más tarde.";

        public static bool Permitido(out string motivo)
        {
            if (CityAccessConfig.GetCurrentPlayerLevel() < NivelRequerido)
            {
                motivo = MensajeNivel;
                return false;
            }
            if (!RestaurantExitDoorTrigger.IsExitAllowedByTutorial())
            {
                motivo = MensajeTutorial;
                return false;
            }
            // Interruptor del panel del dueño; sin respuesta del servidor vale abierto.
            if (!VillaDelChef.Network.Contenido.ContenidoRemoto.VsActivo)
            {
                motivo = MensajeServidor;
                return false;
            }
            motivo = string.Empty;
            return true;
        }

        /// <summary>Igual que <see cref="Permitido"/>, o con la prueba de desarrollo activada.</summary>
        public static bool PermitidoConPrueba(out string motivo)
        {
            if (Permitido(out motivo)) return true;
            if (!ChefVsChefController.QaPlaytestUnlockEnabled) return false;
            motivo = string.Empty;
            return true;
        }
    }
}
