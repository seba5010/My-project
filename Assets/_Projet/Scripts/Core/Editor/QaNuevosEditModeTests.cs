using NUnit.Framework;
using VillaDelChef.Core;

namespace VillaDelChef.Core.Editor
{
    public class QaNuevosEditModeTests
    {
        [Test]
        public void FormatoPaso_OkYFalla_UsaFormatoEsperado()
        {
            string ok = QaNuevos.FormatoPaso("cocina", true, "todas las estaciones activas OK");
            string falla = QaNuevos.FormatoPaso("clientes", false, "no llego cliente");

            Assert.AreEqual("[QA nuevos] PASO cocina OK todas las estaciones activas OK", ok);
            Assert.AreEqual("[QA nuevos] PASO clientes FALLA no llego cliente", falla);
        }

        [Test]
        public void FormatoResumen_CuentaOkYFalla()
        {
            string resumen = QaNuevos.FormatoResumen(3, 2);

            Assert.AreEqual("[QA nuevos] COMPLETO ok=3 falla=2", resumen);
        }
    }
}
