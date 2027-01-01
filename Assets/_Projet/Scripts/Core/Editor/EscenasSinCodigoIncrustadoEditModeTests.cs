#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;

namespace VillaDelChef.EditorTools.Tests
{
    /// <summary>
    /// Un componente cuya clase no vive en un archivo con su mismo nombre queda guardado dentro
    /// de la escena. En el editor funciona, pero el juego compilado se cae al cargarla.
    /// </summary>
    public class EscenasSinCodigoIncrustadoEditModeTests
    {
        [Test]
        public void NingunaEscenaDelJuego_LlevaCodigoIncrustado()
        {
            var malas = new List<string>();
            foreach (EditorBuildSettingsScene escena in EditorBuildSettings.scenes)
            {
                if (!escena.enabled || !File.Exists(escena.path)) continue;
                foreach (string linea in File.ReadLines(escena.path))
                {
                    if (!linea.StartsWith("--- !u!115 ")) continue;
                    malas.Add(escena.path);
                    break;
                }
            }
            Assert.IsEmpty(malas, "Escenas con código incrustado: " + string.Join(", ", malas));
        }
    }
}
#endif
