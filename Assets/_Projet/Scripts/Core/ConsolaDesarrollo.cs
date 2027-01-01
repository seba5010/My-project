using UnityEngine;

namespace VillaDelChef.Core
{
    /// <summary>
    /// En el celular, las versiones de prueba dibujan la consola roja encima del juego.
    /// Se apaga solo la ventana: los mensajes siguen quedando en el registro.
    /// </summary>
    public static class ConsolaDesarrollo
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Iniciar()
        {
            if (Application.isMobilePlatform) Apagar();
        }

        public static void Apagar()
        {
            Debug.developerConsoleEnabled = false;
            Debug.developerConsoleVisible = false;
        }
    }
}
