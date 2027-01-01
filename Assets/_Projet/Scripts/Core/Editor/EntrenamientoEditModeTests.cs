using NUnit.Framework;
using VillaDelChef.Network.Modes;

namespace VillaDelChef.EditorTests
{
    public class EntrenamientoEditModeTests
    {
        [Test]
        public void ComboPremioYLimite()
        {
            var juego = new EntrenamientoReglas(22);
            Assert.IsTrue(juego.Avanzar(juego.Objetivo,juego.Pedido));
            Assert.IsTrue(juego.Avanzar(juego.Objetivo-juego.Tiempo,juego.Pedido));
            Assert.AreEqual(21,juego.Puntos);
            Assert.IsFalse(juego.Avanzar(0,juego.Pedido));
            Assert.AreEqual(0,juego.Combo);
            Assert.AreEqual(0,juego.Premio(0));
            juego.Avanzar(45,null);
            Assert.IsTrue(juego.Terminado);
            Assert.AreEqual(21,juego.Premio(2));
            Assert.AreEqual(0,juego.Premio(3));
        }
    }
}
