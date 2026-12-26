#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.Save;

namespace VillaDelChef.EditorTests
{
    /// <summary>Cuenta de ahorro del Banco 5010.</summary>
    public class BancoAhorroEditModeTests
    {
        private EditModeStaticScope _scope;
        private GameObject _host;
        private SaveData _save;
        private EconomyManager _caja;

        [SetUp]
        public void SetUp()
        {
            _scope = new EditModeStaticScope(typeof(SaveManager), typeof(EconomyManager));
            _host = new GameObject("BancoAhorroTest");
            var manager = _host.AddComponent<KitchenTestSaveManager>();
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, manager);
            _save = manager.CurrentSave;
            _caja = _host.AddComponent<EconomyManager>();
            EditModeStaticScope.InstanceField(typeof(EconomyManager)).SetValue(null, _caja);
            _caja.SpendCoins(_caja.Coins);
            _caja.SettleDeferredIncome(1000000);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);
            _scope.Dispose();
        }

        private int CerrarDia(int dia, bool atendio = true)
        {
            if (atendio) _save.receipts.Insert(0, new ReceiptSaveEntry { day = dia });
            return BancoAhorro.PagarDia();
        }

        [Test]
        public void Interes_EsUnoPorCiento_ConMaximo()
        {
            Assert.AreEqual(1000, BancoAhorro.InteresDe(100000));
            Assert.AreEqual(5000, BancoAhorro.InteresDe(500000));
            Assert.AreEqual(5000, BancoAhorro.InteresDe(int.MaxValue));
            Assert.AreEqual(0, BancoAhorro.InteresDe(99));
            Assert.AreEqual(0, BancoAhorro.InteresDe(-5));
        }

        [Test]
        public void GuardarYSacar_NoCreaNiPierdePlata()
        {
            Assert.IsTrue(BancoAhorro.Guardar(300000));
            Assert.AreEqual(700000, _caja.Coins);
            Assert.AreEqual(300000, BancoAhorro.Saldo);
            Assert.IsFalse(BancoAhorro.Guardar(700001));
            Assert.IsFalse(BancoAhorro.Guardar(-1));
            Assert.IsFalse(BancoAhorro.Retirar(300001));
            Assert.IsFalse(BancoAhorro.Retirar(-1));
            Assert.IsTrue(BancoAhorro.Retirar(100000));
            Assert.AreEqual(1000000, _caja.Coins + BancoAhorro.Saldo);
            Assert.AreEqual(2, _save.bankMovements.Count);
        }

        [Test]
        public void LoGuardadoHoy_GanaDesdeManana_YUnaVezPorDia()
        {
            BancoAhorro.Guardar(100000);
            Assert.AreEqual(0, CerrarDia(1), "Depositar justo antes de cerrar no sirve");
            Assert.AreEqual(1000, CerrarDia(2));
            Assert.AreEqual(0, CerrarDia(2), "Abrir y cerrar de nuevo el mismo día no paga otra vez");
            Assert.AreEqual(1010, CerrarDia(3), "El interés también gana");
            Assert.AreEqual(102010, BancoAhorro.Saldo);
        }

        [Test]
        public void SinAtenderANadie_NoPaga()
        {
            BancoAhorro.Guardar(100000);
            CerrarDia(1);
            Assert.AreEqual(0, CerrarDia(2, false));
            Assert.AreEqual(0, CerrarDia(3, false));
            Assert.AreEqual(1000, CerrarDia(4), "Los días saltados no se acumulan");
        }

        [Test]
        public void SacarYVolverAGuardar_NoMantieneElInteres()
        {
            BancoAhorro.Guardar(100000);
            CerrarDia(1);
            BancoAhorro.Retirar(100000);
            BancoAhorro.Guardar(100000);
            Assert.AreEqual(0, CerrarDia(2));
        }

        [Test]
        public void SeGuardaConLaPartida()
        {
            _save.bankSavings = 5000; _save.bankInterestBase = 4000; _save.bankInterestDay = 7;
            var otra = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(_save));
            Assert.AreEqual(5000, otra.bankSavings);
            Assert.AreEqual(4000, otra.bankInterestBase);
            Assert.AreEqual(7, otra.bankInterestDay);
        }
    }
}
#endif
