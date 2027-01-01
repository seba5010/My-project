using System;
using System.IO;
using UnityEngine;

namespace VillaDelChef.Core
{
    /// <summary>
    /// Capturas a una ruta absoluta. En Android, ScreenCapture antepone persistentDataPath,
    /// así que hay que pasarle la ruta relativa a esa carpeta.
    /// </summary>
    public static class QaCaptura
    {
        public static void Guardar(string rutaAbsoluta, int superSize = 1) =>
            ScreenCapture.CaptureScreenshot(
                RutaParaCaptura(rutaAbsoluta, Application.persistentDataPath, Application.platform == RuntimePlatform.Android), superSize);

        public static string RutaParaCaptura(string ruta, string carpetaDatos, bool esAndroid)
        {
            if (!esAndroid || string.IsNullOrEmpty(ruta) || !ruta.StartsWith("/", StringComparison.Ordinal)) return ruta;
            string[] datos = carpetaDatos.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            string[] destino = ruta.Split(new[] { '/' }, StringSplitOptions.RemoveEmptyEntries);
            int comun = 0;
            while (comun < datos.Length && comun < destino.Length - 1 && datos[comun] == destino[comun]) comun++;
            var relativa = new System.Text.StringBuilder();
            for (int i = comun; i < datos.Length; i++) relativa.Append("../");
            relativa.Append(string.Join("/", destino, comun, destino.Length - comun));
            return relativa.ToString();
        }
    }
}
