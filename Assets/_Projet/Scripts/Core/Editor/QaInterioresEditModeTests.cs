using System.Collections.Generic;
using NUnit.Framework;

namespace VillaDelChef.Core.Tests
{
    public class QaInterioresEditModeTests
    {
        [Test]
        public void ResolverListaInteriores_Todos_OrdenaPorNombreYSinDuplicados()
        {
            var disponibles = new[] { "pool_taco", "casino_peso_perdido", "heladeria_escarcha", "pool_taco" };
            List<string> resultado = QaInteriores.ResolverListaInteriores("todos", disponibles);

            Assert.AreEqual(new[] { "casino_peso_perdido", "heladeria_escarcha", "pool_taco" }, resultado);
        }

        [Test]
        public void ResolverListaInteriores_VacioONulo_DevuelveListaVacia()
        {
            var disponibles = new[] { "casino_peso_perdido" };
            Assert.IsEmpty(QaInteriores.ResolverListaInteriores("", disponibles));
            Assert.IsEmpty(QaInteriores.ResolverListaInteriores("   ", disponibles));
            Assert.IsEmpty(QaInteriores.ResolverListaInteriores(null, disponibles));
        }

        [Test]
        public void ResolverListaInteriores_IdsConEspaciosYRepetidos_LimpiaYDeduplica()
        {
            var disponibles = new[] { "casino_peso_perdido", "pool_taco", "heladeria_escarcha" };
            List<string> resultado = QaInteriores.ResolverListaInteriores(
                " casino_peso_perdido , pool_taco, , CASINO_PESO_PERDIDO , heladeria_escarcha ",
                disponibles);

            Assert.AreEqual(new[] { "casino_peso_perdido", "pool_taco", "heladeria_escarcha" }, resultado);
        }
    }
}
