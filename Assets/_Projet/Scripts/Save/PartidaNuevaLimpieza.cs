using System;
using UnityEngine;
using VillaDelChef.Casino;
using VillaDelChef.Economy;
using VillaDelChef.Pool;

namespace VillaDelChef.Save
{
    /// <summary>
    /// Limpia los archivos propios de los minijuegos (casino.json y pool.json) al empezar una partida nueva.
    /// Debe llamarse cuando la partida nueva ya es la actual, para que el casino tome su día.
    /// </summary>
    public static class PartidaNuevaLimpieza
    {
        private const string Identificador = "VDC_PartidaLocal";
        private static string ClaveBase
        {
            get
            {
#if DEVELOPMENT_BUILD && !UNITY_EDITOR
                if (Core.QaLaunchOptions.Active) return Identificador + "_QA_" + Core.QaLaunchOptions.Arg("-qaDir");
#endif
                return Identificador;
            }
        }

        public static string Clave(string dato) => ClaveBase + "_" + PlayerPrefs.GetString(ClaveBase, "inicial") + "_" + dato;

        public static void LimpiarDatosDeMinijuegos()
        {
            // Las pruebas del editor no deben tocar los archivos reales del jugador.
            if (!Application.isPlaying) return;
            PlayerPrefs.SetString(ClaveBase, Guid.NewGuid().ToString("N"));
            PlayerPrefs.Save();

            try
            {
                CasinoLimites.Actual.ReiniciarParaPartidaNueva();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[PartidaNuevaLimpieza] No se pudo reiniciar el casino: " + ex.Message);
            }

            try
            {
                PoolRegistro.Actual.ReiniciarParaPartidaNueva();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[PartidaNuevaLimpieza] No se pudo reiniciar el pool: " + ex.Message);
            }

            try
            {
                SueldoAyudante.ReiniciarParaPartidaNueva();
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[PartidaNuevaLimpieza] No se pudo reiniciar el sueldo del ayudante: " + ex.Message);
            }
        }
    }
}
