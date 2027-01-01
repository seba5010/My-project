#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Cooking;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.EditorTests
{
    public class CuentasDelMesDonVoltioEditModeTests
    {
        private EditModeStaticScope _scope;
        private GameObject _host;
        private SaveData _save;
        private EconomyManager _caja;

        [SetUp]
        public void SetUp()
        {
            _scope = new EditModeStaticScope(typeof(SaveManager), typeof(EconomyManager));
            _host = new GameObject("CuentasDonVoltioTest");
            var manager = _host.AddComponent<KitchenTestSaveManager>();
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, manager);
            _save = manager.CurrentSave;
            _save.tutorialCompleted = true;
            _caja = _host.AddComponent<EconomyManager>();
            EditModeStaticScope.InstanceField(typeof(EconomyManager)).SetValue(null, _caja);
            _caja.SpendCoins(_caja.Coins);
            _caja.SettleDeferredIncome(1000000);
            CuentasDelMes.DejarDeEscuchar();
            CuentasDelMes.Escuchar();
            LimpiarPrefs();
        }

        [TearDown]
        public void TearDown()
        {
            CuentasDelMes.DejarDeEscuchar();
            LimpiarPrefs();
            Object.DestroyImmediate(_host);
            _scope.Dispose();
        }

        private static void LimpiarPrefs()
        {
            string[] keys =
            {
                "luz_repo", "luz_parche", "luz_corte_dia", "luz_visita_resuelta", "luz_pelea_boleta",
                "agua_repo", "agua_corte_dia", "donvoltio_visitas", "donvoltio_ultimo", "donvoltio_al_dia"
            };
            for (int i = 0; i < keys.Length; i++)
                PlayerPrefs.DeleteKey(PartidaNuevaLimpieza.Clave(keys[i]));
            PlayerPrefs.Save();
        }

        private bool CerrarDia(int dia, bool atendio = true)
        {
            if (atendio) _save.receipts.Insert(0, new ReceiptSaveEntry { day = dia });
            return CuentasDelMes.CerrarDia();
        }

        private void PrepararBoleta()
        {
            _save.utilityBills = new UtilityBillsSaveEntry();
            _save.utilityBills.uso = new List<int>();
            _save.utilityBills.porPagar = new List<int>();
            for (int i = 0; i < 10; i++) { _save.utilityBills.uso.Add(0); _save.utilityBills.porPagar.Add(0); }
            _save.utilityBills.diasContados = CuentasDelMes.DiasPorBoleta - 1;
            _save.utilityBills.emitidas = 1;
            _save.utilityBills.ultimoDia = 0;
            _save.utilityBills.diasAtraso = 0;
            _save.utilityBills.recargo = 0;
            CuentasDelMes.Anotar(GastoDeCasa.HornoIndustrial, 9400);
            CuentasDelMes.Anotar(GastoDeCasa.CocinaGas, 12350);
            CuentasDelMes.Anotar(GastoDeCasa.Lavado, 3175);
            CerrarDia(1);
        }

        private void LlevarACorteLuz()
        {
            PrepararBoleta();
            CerrarDia(2);
            CerrarDia(3);
            CerrarDia(4);
        }

        [Test]
        public void GanarPelea_DaTresDiasDeLuz_YDejaLaDeuda()
        {
            LlevarACorteLuz();
            Assert.IsTrue(CuentasDelMes.SinLuz);
            int deuda = CuentasDelMes.Total;
            Assert.Greater(deuda, 0);

            Assert.IsTrue(CuentasDelMes.GanarPeleaLuz());

            Assert.IsFalse(CuentasDelMes.SinLuz);
            Assert.AreEqual(deuda, CuentasDelMes.Total);

            CerrarDia(5);
            Assert.IsFalse(CuentasDelMes.SinLuz);
            CerrarDia(6);
            Assert.IsFalse(CuentasDelMes.SinLuz);
            CerrarDia(7);
            Assert.IsTrue(CuentasDelMes.SinLuz);
        }

        [Test]
        public void SoloSePuedePelearUnaVezPorBoleta()
        {
            LlevarACorteLuz();
            Assert.IsTrue(CuentasDelMes.PuedePelearPorLuz());
            Assert.IsTrue(CuentasDelMes.GanarPeleaLuz());
            Assert.IsFalse(CuentasDelMes.PuedePelearPorLuz());
            Assert.IsFalse(CuentasDelMes.GanarPeleaLuz());
        }

        [Test]
        public void PerderPelea_CortaYSumaCargos()
        {
            LlevarACorteLuz();
            int totalAntes = CuentasDelMes.Total;
            Assert.IsTrue(CuentasDelMes.SinLuz);

            CuentasDelMes.RegistrarPerdidaPeleaLuz();

            Assert.IsTrue(CuentasDelMes.SinLuz);
            Assert.AreEqual(totalAntes + CuentasDelMes.CargoRepoLuz + CuentasDelMes.CargoParchePelea, CuentasDelMes.Total);
            Assert.IsFalse(CuentasDelMes.PuedePelearPorLuz());
        }

        [Test]
        public void CorteDeAgua_AlQuintoDiaDeAtraso()
        {
            PrepararBoleta();
            CerrarDia(2);
            CerrarDia(3);
            CerrarDia(4);
            CerrarDia(5);
            Assert.IsFalse(CuentasDelMes.SinAgua);
            Assert.IsTrue(CuentasDelMes.AvisoCorteAgua);

            CerrarDia(6);
            Assert.IsTrue(CuentasDelMes.SinAgua);
        }

        [Test]
        public void CargosDeReposicion_SeCarganUnaSolaVez()
        {
            LlevarACorteLuz();
            CuentasDelMes.RegistrarCorteLuzSinPelea();
            int total1 = CuentasDelMes.Total;
            Assert.AreEqual(CuentasDelMes.CargoRepoLuz, CuentasDelMes.CargoReposicionLuz);

            CuentasDelMes.RegistrarCorteLuzSinPelea();
            Assert.AreEqual(total1, CuentasDelMes.Total);
            Assert.AreEqual(CuentasDelMes.CargoRepoLuz, CuentasDelMes.CargoReposicionLuz);
        }

        [Test]
        public void PagarLimpiaTodo()
        {
            LlevarACorteLuz();
            CuentasDelMes.RegistrarCorteLuzSinPelea();
            CuentasDelMes.AplicarParcheCurita();
            _save.utilityBills.diasAtraso = 5;
            CuentasDelMes.MarcarVisitaCorteResuelta();
            Assert.Greater(CuentasDelMes.Total, 0);

            Assert.IsTrue(CuentasDelMes.Pagar(false));

            Assert.AreEqual(0, CuentasDelMes.Total);
            Assert.AreEqual(0, CuentasDelMes.CargoReposicionLuz);
            Assert.AreEqual(0, CuentasDelMes.CargoParcheCurita);
            Assert.AreEqual(0, CuentasDelMes.CargoReposicionAgua);
            Assert.IsFalse(CuentasDelMes.SinLuz);
            Assert.IsFalse(CuentasDelMes.SinAgua);
        }

        [Test]
        public void AbonarLaMitad_NoCobraLosCargosDosVeces()
        {
            LlevarACorteLuz();
            CuentasDelMes.RegistrarPerdidaPeleaLuz();
            int total = CuentasDelMes.Total, mitad = CuentasDelMes.Mitad;
            Assert.IsTrue(CuentasDelMes.PagarMitad());
            Assert.LessOrEqual(CuentasDelMes.Total, total - mitad + 1);
            Assert.AreEqual(0, CuentasDelMes.CargosPendientes);
            Assert.IsFalse(CuentasDelMes.SinLuz);
            Assert.IsFalse(CuentasDelMes.PuedePelearPorLuz());
        }

        [Test]
        public void VisitaResuelta_NoVuelveAlDiaSiguiente()
        {
            LlevarACorteLuz();
            Assert.IsTrue(CuentasDelMes.DebeMostrarVisitaCorte());
            CuentasDelMes.RegistrarCorteLuzSinPelea();
            CerrarDia(5);
            Assert.IsFalse(CuentasDelMes.DebeMostrarVisitaCorte());
        }

        [Test]
        public void Tutorial_NoCortaNiGeneraCargos()
        {
            _save.tutorialCompleted = false;
            PrepararBoleta();
            CerrarDia(2);
            CerrarDia(3);
            CerrarDia(4);
            Assert.IsFalse(CuentasDelMes.SinLuz);
            Assert.IsFalse(CuentasDelMes.SinAgua);
            Assert.IsFalse(CuentasDelMes.DebeMostrarVisitaCorte());
        }
    }
}
#endif
