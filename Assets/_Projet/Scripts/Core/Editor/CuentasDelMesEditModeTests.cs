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
    /// <summary>Cuentas de luz, agua y gas del restaurante.</summary>
    public class CuentasDelMesEditModeTests
    {
        private EditModeStaticScope _scope;
        private GameObject _host;
        private SaveData _save;
        private EconomyManager _caja;

        [SetUp]
        public void SetUp()
        {
            _scope = new EditModeStaticScope(typeof(SaveManager), typeof(EconomyManager));
            _host = new GameObject("CuentasDelMesTest");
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
        }

        [TearDown]
        public void TearDown()
        {
            CuentasDelMes.DejarDeEscuchar();
            foreach (var dato in new[] { "luz_repo", "luz_parche", "luz_corte_dia", "luz_visita_resuelta", "luz_pelea_boleta", "agua_repo", "agua_corte_dia" })
                PlayerPrefs.DeleteKey(PartidaNuevaLimpieza.Clave(dato)); // los cargos del corte no pasan a otra prueba
            Object.DestroyImmediate(_host);
            _scope.Dispose();
        }

        private bool CerrarDia(int dia, bool atendio = true)
        {
            if (atendio) _save.receipts.Insert(0, new ReceiptSaveEntry { day = dia });
            return CuentasDelMes.CerrarDia();
        }

        private void SimularCocina(StationType tipo)
        {
            var go = new GameObject("Estacion");
            var st = go.AddComponent<CookingStation>();
            var so = ScriptableObject.CreateInstance<StationSO>();
            so.stationType = tipo;
            st.stationData = so;
            GameEvents.TriggerCookingStarted(st, null);
            Object.DestroyImmediate(so);
            Object.DestroyImmediate(go);
        }

        [Test]
        public void AntesDelTutorial_NoCuentaNada()
        {
            _save.tutorialCompleted = false;
            SimularCocina(StationType.Cocina);
            GameEvents.TriggerFoodWashed("tomate", "tomate_lavado", 2);
            GameEvents.TriggerDishDelivered(null, null);
            Assert.IsFalse(CerrarDia(1));
            Assert.AreEqual(0, CuentasDelMes.LlevasGastado);
            Assert.AreEqual(0, CuentasDelMes.Total);
        }

        [Test]
        public void CocinarLavarYEntregar_SumanALaCuentaCorrecta()
        {
            SimularCocina(StationType.Cocina);          // 130 Gas
            SimularCocina(StationType.HornoIndustrial); // 200 Luz
            SimularCocina(StationType.Horno);           // 0 (leña)
            GameEvents.TriggerFoodWashed("papa", "papa_lavada", 3); // 75 Agua
            GameEvents.TriggerDishDelivered(null, null);            // 30 Agua

            Assert.AreEqual(130 + 200 + 75 + 30, CuentasDelMes.LlevasGastado);

            for (int d = 1; d <= 7; d++) CerrarDia(d);
            // Fijos por 7 días: Luz 4200, Agua 1400, Gas 1050. Primera boleta = mitad de precio.
            Assert.AreEqual((200 + 4200) / 2, CuentasDelMes.TotalDe(CuentaDeCasa.Luz));
            Assert.AreEqual((105 + 1400) / 2, CuentasDelMes.TotalDe(CuentaDeCasa.Agua));
            Assert.AreEqual((130 + 1050) / 2, CuentasDelMes.TotalDe(CuentaDeCasa.Gas));
        }

        [Test]
        public void MismoDia_NoSeCuentaDosVeces()
        {
            Assert.IsFalse(CerrarDia(1));
            int gastoDia1 = CuentasDelMes.LlevasGastado;
            Assert.IsFalse(CerrarDia(1));
            Assert.AreEqual(gastoDia1, CuentasDelMes.LlevasGastado);
            Assert.AreEqual(1, _save.utilityBills.diasContados);
        }

        [Test]
        public void ALosSieteDiasLlegaLaPrimeraAMitad_YLaSegundaCompleta()
        {
            for (int d = 1; d <= 6; d++) Assert.IsFalse(CerrarDia(d));
            Assert.IsTrue(CerrarDia(7));
            Assert.IsTrue(CuentasDelMes.EsPrimeraBoleta);
            // Fijos diarios = 600 + 200 + 150 = 950 * 7 = 6650; mitad = 3325.
            Assert.AreEqual(3325, CuentasDelMes.Total);
            Assert.IsTrue(CuentasDelMes.Pagar());

            for (int d = 8; d <= 13; d++) Assert.IsFalse(CerrarDia(d));
            Assert.IsTrue(CerrarDia(14));
            Assert.IsFalse(CuentasDelMes.EsPrimeraBoleta);
            Assert.AreEqual(6650, CuentasDelMes.Total);
        }

        [Test]
        public void Pagar_DescuentaYLimpia_SinPlataNoCambiaNada()
        {
            for (int d = 1; d <= 7; d++) CerrarDia(d);
            int deuda = CuentasDelMes.Total;
            Assert.Greater(deuda, 0);

            _caja.SpendCoins(_caja.Coins);
            Assert.IsFalse(CuentasDelMes.Pagar());
            Assert.AreEqual(deuda, CuentasDelMes.Total);
            Assert.AreEqual(0, _caja.Coins);

            _caja.SettleDeferredIncome(10000);
            Assert.IsTrue(CuentasDelMes.Pagar());
            Assert.AreEqual(10000 - deuda, _caja.Coins);
            Assert.AreEqual(0, CuentasDelMes.Total);
            Assert.IsFalse(CuentasDelMes.HayPorPagar);
            Assert.AreEqual(0, _save.utilityBills.diasAtraso);
            Assert.AreEqual(1, _save.bankMovements.Count);
        }

        [Test]
        public void PasadaLaGracia_HayRecargoUnaSolaVez()
        {
            for (int d = 1; d <= 7; d++) CerrarDia(d);
            int baseDeuda = CuentasDelMes.Total; // 3325 -> 5% = 166.25 -> redondeado a 10 = 170

            CerrarDia(8);  // atraso 1 (gracia)
            CerrarDia(9);  // atraso 2 (gracia)
            Assert.IsFalse(CuentasDelMes.Atrasada);
            Assert.AreEqual(0, CuentasDelMes.RecargoActual);

            CerrarDia(10); // atraso 3 (> 2): aplica recargo
            Assert.IsTrue(CuentasDelMes.Atrasada);
            Assert.AreEqual(170, CuentasDelMes.RecargoActual);
            Assert.AreEqual(baseDeuda + 170, CuentasDelMes.Total);

            CerrarDia(11); // atraso 4: NO vuelve a aplicar recargo
            Assert.AreEqual(170, CuentasDelMes.RecargoActual);
        }

        [Test]
        public void Corte_RespetaTutorialYTrasladaSoloElSaldo()
        {
            for (int dia = 1; dia <= 9; dia++) CerrarDia(dia);
            Assert.IsTrue(CuentasDelMes.AvisoCorte);
            Assert.IsFalse(CuentasDelMes.SinLuz);
            CerrarDia(10);
            Assert.IsTrue(CuentasDelMes.SinLuz);
            _save.tutorialCompleted = false;
            Assert.IsFalse(CuentasDelMes.SinLuz);
            _save.tutorialCompleted = true;
            int saldo = CuentasDelMes.Total / 2;
            int uso = CuentasDelMes.LlevasGastado;
            int antes = _caja.Coins;
            int pago = CuentasDelMes.Mitad;
            Assert.IsTrue(CuentasDelMes.PagarMitad());
            Assert.AreEqual(antes - pago, _caja.Coins);
            Assert.AreEqual(uso + saldo, CuentasDelMes.LlevasGastado);
            Assert.IsFalse(CuentasDelMes.SinLuz);
            Assert.IsFalse(CuentasDelMes.PagarMitad());
        }

        [Test]
        public void DosBoletasSinPagar_SeSuman_YNoRepiteRecargo()
        {
            for (int d = 1; d <= 7; d++) CerrarDia(d);
            int primera = CuentasDelMes.Total; // 3325

            for (int d = 8; d <= 13; d++) CerrarDia(d);
            int recargo = CuentasDelMes.RecargoActual;
            Assert.AreEqual(170, recargo);

            Assert.IsTrue(CerrarDia(14)); // segunda boleta = 6650
            Assert.AreEqual(primera + 6650 + recargo + CuentasDelMes.CargosPendientes, CuentasDelMes.Total); // al quinto día se corta el agua

            CerrarDia(15); // el recargo ya aplicado no se vuelve a aplicar
            Assert.AreEqual(recargo, CuentasDelMes.RecargoActual);
        }

        [Test]
        public void PartidaViejaConListasVaciasONulas_NoFalla()
        {
            _save.utilityBills = null;
            Assert.AreEqual(0, CuentasDelMes.Total);
            Assert.AreEqual(0, CuentasDelMes.LlevasGastado);

            _save.utilityBills = new UtilityBillsSaveEntry { uso = null, porPagar = new List<int>() };
            CuentasDelMes.Anotar(GastoDeCasa.CocinaGas, 130);
            Assert.AreEqual(130, CuentasDelMes.LlevasGastado);
            Assert.IsFalse(CerrarDia(1));
        }
    }
}
#endif
