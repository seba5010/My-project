#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Protocol;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    /// <summary>La apuesta antes del VS: acuerdo entre los dos equipos y plata que se mueve una sola vez.</summary>
    public class ApuestaVsEditModeTests
    {
        private EditModeStaticScope _scope;
        private GameObject _host;
        private KitchenTestSaveManager _save;
        private EconomyManager _caja;

        [SetUp]
        public void SetUp()
        {
            _scope = new EditModeStaticScope(typeof(SaveManager), typeof(EconomyManager));
            _host = new GameObject("ApuestaVsTest");
            _save = _host.AddComponent<KitchenTestSaveManager>();
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, _save);
            _caja = _host.AddComponent<EconomyManager>();
            EditModeStaticScope.InstanceField(typeof(EconomyManager)).SetValue(null, _caja);
            _caja.SettleDeferredIncome(100000 - _caja.Coins);
            if (_caja.Coins > 100000) _caja.SpendCoins(_caja.Coins - 100000);
            Assert.AreEqual(100000, _caja.Coins);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
            _scope.Dispose();
        }

        private static void Pasar(ApuestaVs de, ApuestaVs a) => a.Recibir(de.Mensaje());

        [Test]
        public void MontoLibre_ConTopeDelQueTieneMenos()
        {
            var rico = new ApuestaVs(1000000);
            var pobre = new ApuestaVs(50000);
            rico.Cambiar(12345);
            Assert.AreEqual(12345, rico.Monto, "El monto es libre");
            Pasar(pobre, rico);
            Pasar(rico, pobre);
            rico.Cambiar(999999);
            Assert.AreEqual(10000, rico.Monto, "Nadie pone más del 20 % del que tiene menos");
            pobre.Cambiar(-5);
            Assert.AreEqual(0, pobre.Monto);
            Assert.AreEqual(0, ApuestaVs.TopeDe(-100));
        }

        [Test]
        public void SiUnoCambia_ElOtroTieneQueVolverAAceptar()
        {
            var a = new ApuestaVs(100000);
            var b = new ApuestaVs(100000);
            Pasar(a, b);
            Pasar(b, a);
            a.Cambiar(5000); a.Aceptar(); Pasar(a, b);
            Assert.AreEqual(5000, b.Monto);
            Assert.IsFalse(b.Acordada);
            b.Aceptar(); Pasar(b, a);
            Assert.IsTrue(a.Acordada);
            Assert.IsTrue(b.Acordada);

            b.Cambiar(8000); Pasar(b, a);
            Assert.IsFalse(a.Listo, "Nadie queda amarrado a un monto que no aceptó");
            Assert.IsFalse(a.Acordada);
        }

        [Test]
        public void SoloSeJuegaPorLoAceptado()
        {
            var a = new ApuestaVs(100000);
            Assert.IsTrue(a.Vale(0));
            Assert.IsFalse(a.Vale(5000), "Todavía no acepta nada");
            a.Cambiar(5000);
            a.Aceptar();
            Assert.IsTrue(a.Vale(5000));
            Assert.IsFalse(a.Vale(5001));
            Assert.IsFalse(a.Vale(-5000));
        }

        [TestCase(FinApuesta.Ganada, 110000, 10000)]
        [TestCase(FinApuesta.Perdida, 90000, -10000)]
        [TestCase(FinApuesta.Devuelta, 100000, 0)]
        public void LaPlataSeMueveUnaSolaVez(FinApuesta fin, int queda, int enElBanco)
        {
            var bolsa = new BolsaApuesta();
            Assert.IsTrue(bolsa.Poner(10000));
            Assert.AreEqual(90000, _caja.Coins, "Se descuenta al partir");
            Assert.IsFalse(bolsa.Poner(10000), "No se apuesta dos veces");
            Assert.IsTrue(bolsa.Cerrar(fin, "Conny"));
            Assert.IsFalse(bolsa.Cerrar(FinApuesta.Ganada, "Conny"));
            Assert.AreEqual(queda, _caja.Coins);
            var movimientos = _save.CurrentSave.bankMovements;
            Assert.AreEqual(enElBanco == 0 ? 0 : 1, movimientos.Count);
            if (enElBanco != 0) Assert.AreEqual(enElBanco, movimientos[0].amount);
        }

        [Test]
        public void SinPlataOSinApuesta_NoSeMueveNada()
        {
            var bolsa = new BolsaApuesta();
            Assert.IsFalse(bolsa.Poner(100001));
            Assert.IsTrue(bolsa.Poner(0));
            Assert.IsFalse(bolsa.Cerrar(FinApuesta.Ganada, "Conny"));
            Assert.AreEqual(100000, _caja.Coins);
        }
    }
}
#endif
