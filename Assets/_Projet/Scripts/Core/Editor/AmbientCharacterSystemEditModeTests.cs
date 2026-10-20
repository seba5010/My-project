#if UNITY_EDITOR
using NUnit.Framework;
using VillaDelChef.EditorTools;

namespace VillaDelChef.EditorTests
{
    [Category("VDC_AMBIENT_001")]
    public sealed class AmbientCharacterSystemEditModeTests
    {
        /// <summary>
        /// VDC-QA-AMBIENT-001: Ejecuta la suite completa de validación del Sistema de Personajes Ambientales (Fase 7.UI.C.1).
        /// Valida: spawn de actores, límites de pool, rutas, depth sorting, animaciones, pies en suelo,
        /// aislamiento de guardado, prevención de duplicados, vestuario casual (rnormal), 
        /// normalización canónica 4x16, mapeo de estados, animación frame-a-frame, retención de orientación, pooling.
        /// </summary>
        [Test]
        public void VDC_QA_AMBIENT_001_FullSuite()
        {
            // Ejecutar la suite completa de tests del sistema ambiental
            bool passed = AmbientCharacterSystemTest.RunTest();
            
            // En batchmode, el test original hace EditorApplication.Exit(1) si falla
            // Aquí usamos Assert para que el test runner de NUnit reporte correctamente
            Assert.IsTrue(passed, "Uno o más tests del sistema de personajes ambientales fallaron. Revisar logs para detalles.");
        }
    }
}
#endif