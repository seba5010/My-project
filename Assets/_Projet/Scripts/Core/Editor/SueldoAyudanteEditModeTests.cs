#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Economy;
using VillaDelChef.Progression;
using VillaDelChef.Save;
using VillaDelChef.Workers;

namespace VillaDelChef.EditorTests
{
    /// <summary>Sueldo del ayudante: montos por nivel, quincena y fin de mes, gracia, aburrido y pagos.</summary>
    public class SueldoAyudanteEditModeTests
    {
        private EditModeStaticScope _scope;
        private GameObject _host;
        private SaveData _save;
        private EconomyManager _caja;

        [SetUp]
        public void SetUp()
        {
            _scope = new EditModeStaticScope(typeof(SaveManager), typeof(EconomyManager), typeof(ProgressionManager));
            _host = new GameObject("SueldoAyudanteTest");
            var manager = _host.AddComponent<KitchenTestSaveManager>();
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, manager);
            _save = manager.CurrentSave;
            _save.tutorialCompleted = true;
            _save.level = 5;
            _caja = _host.AddComponent<EconomyManager>();
            EditModeStaticScope.InstanceField(typeof(EconomyManager)).SetValue(null, _caja);
            _caja.SpendCoins(_caja.Coins);
            _caja.SettleDeferredIncome(2000000);
            SueldoAyudante.ReiniciarParaPartidaNueva();
        }

        [TearDown]
        public void TearDown()
        {
            SueldoAyudante.ReiniciarParaPartidaNueva();
            Object.DestroyImmediate(_host);
            _scope.Dispose();
        }

        private ResumenCierreSueldo CerrarDia(int dia, bool hayAyudante = true, bool tutorialCompleto = true, int nivel = 5) =>
            SueldoAyudante.CerrarDia(hayAyudante, tutorialCompleto, dia, nivel);

        private void CerrarDias(int desde, int hasta, int nivel = 5)
        {
            for (int d = desde; d <= hasta; d++) CerrarDia(d, nivel: nivel);
        }

        [Test]
        public void MontosPorNivel_SegunJornada()
        {
            // Nivel 1-2: un cuarto de jornada; 3-4: media; 5 o más: completa.
            Assert.AreEqual(138390, SueldoAyudante.SueldoDelMes(1));
            Assert.AreEqual(138390, SueldoAyudante.SueldoDelMes(2));
            Assert.AreEqual(276780, SueldoAyudante.SueldoDelMes(3));
            Assert.AreEqual(276780, SueldoAyudante.SueldoDelMes(4));
            Assert.AreEqual(553550, SueldoAyudante.SueldoDelMes(5));
            Assert.AreEqual(553550, SueldoAyudante.SueldoDelMes(9));

            Assert.AreEqual(4610, SueldoAyudante.SueldoDiario(1));
            Assert.AreEqual(4610, SueldoAyudante.SueldoDiario(2));
            Assert.AreEqual(9230, SueldoAyudante.SueldoDiario(3));
            Assert.AreEqual(9230, SueldoAyudante.SueldoDiario(4));
            Assert.AreEqual(18450, SueldoAyudante.SueldoDiario(5));

            Assert.AreEqual("un cuarto de jornada", SueldoAyudante.JornadaEtiqueta(2));
            Assert.AreEqual("media jornada", SueldoAyudante.JornadaEtiqueta(3));
            Assert.AreEqual("jornada completa", SueldoAyudante.JornadaEtiqueta(5));

            _save.level = 3;
            Assert.AreEqual(276780, SueldoAyudante.SueldoDelMes());
        }

        [Test]
        public void QuincenaYFinDeMes_PasanLoJuntadoAPorPagar()
        {
            CerrarDias(1, 14);
            Assert.AreEqual(14 * 18450, SueldoAyudante.Acumulado);
            Assert.AreEqual(0, SueldoAyudante.PorPagar);
            Assert.AreEqual(1, SueldoAyudante.DiasParaProximoPago);

            var quincena = CerrarDia(15);
            Assert.IsTrue(quincena.ContoDia);
            Assert.AreEqual(15 * 18450, quincena.MontoPorQuincena);
            Assert.AreEqual(0, quincena.MontoPorFinDeMes);
            Assert.AreEqual(15 * 18450, SueldoAyudante.PorPagar);
            Assert.AreEqual(0, SueldoAyudante.Acumulado);
            Assert.AreEqual(15, SueldoAyudante.DiasParaProximoPago);

            Assert.IsTrue(SueldoAyudante.Pagar()); // si no se paga, al tercer día se sienta y el mes no avanza
            CerrarDias(16, 29);
            var finDeMes = CerrarDia(30);
            Assert.AreEqual(15 * 18450, finDeMes.MontoPorFinDeMes);
            Assert.AreEqual(15 * 18450, SueldoAyudante.PorPagar);
            Assert.AreEqual(0, SueldoAyudante.DiasTrabajadosCiclo);
            Assert.AreEqual(15, SueldoAyudante.DiasParaProximoPago);
        }

        [Test]
        public void GraciaDosDias_YAlTerceroSeAburre()
        {
            CerrarDias(1, 15);
            Assert.IsFalse(SueldoAyudante.EstaAburrido);

            CerrarDia(16); // atraso 1: gracia
            Assert.AreEqual(1, SueldoAyudante.DiasAtraso);
            Assert.IsFalse(SueldoAyudante.EstaAtrasado);
            Assert.IsFalse(SueldoAyudante.EstaAburrido);

            CerrarDia(17); // atraso 2: gracia
            Assert.AreEqual(2, SueldoAyudante.DiasAtraso);
            Assert.IsFalse(SueldoAyudante.EstaAburrido);

            var resumen = CerrarDia(18); // atraso 3: pasada la gracia
            Assert.IsTrue(resumen.QuedoAburrido);
            Assert.IsTrue(SueldoAyudante.EstaAtrasado);
            Assert.IsTrue(SueldoAyudante.EstaAburrido);
        }

        [Test]
        public void PagarTodoConCaja_LimpiaLaDeudaYQuedaRegistrado()
        {
            CerrarDias(1, 15);
            int deuda = SueldoAyudante.TotalExigible;
            int cajaAntes = _caja.Coins;

            Assert.IsTrue(SueldoAyudante.Pagar());
            Assert.AreEqual(0, SueldoAyudante.PorPagar);
            Assert.AreEqual(0, SueldoAyudante.Acumulado);
            Assert.IsFalse(SueldoAyudante.EstaAburrido);
            Assert.AreEqual(cajaAntes - deuda, _caja.Coins);
            Assert.AreEqual(1, _save.bankMovements.Count);
            Assert.AreEqual("Sueldo del ayudante", _save.bankMovements[0].label);
            Assert.AreEqual(-deuda, _save.bankMovements[0].amount);
        }

        [Test]
        public void PagarAdelantado_LoJuntadoAntesDeLaQuincena()
        {
            CerrarDias(1, 3);
            Assert.AreEqual(0, SueldoAyudante.PorPagar);
            Assert.Greater(SueldoAyudante.Acumulado, 0);

            Assert.IsTrue(SueldoAyudante.Pagar());
            Assert.AreEqual(0, SueldoAyudante.Acumulado);
            Assert.AreEqual(0, SueldoAyudante.TotalExigible);
        }

        [Test]
        public void PagarMitad_DevuelveAlTrabajoYElRestoEsperaLaProximaFecha()
        {
            CerrarDias(1, 18); // aburrido desde el día 18
            Assert.IsTrue(SueldoAyudante.EstaAburrido);
            int mitadPagada = SueldoAyudante.Mitad;
            int porPagarAntes = SueldoAyudante.PorPagar;

            Assert.IsTrue(SueldoAyudante.PagarMitad());
            Assert.IsFalse(SueldoAyudante.EstaAburrido);
            Assert.IsFalse(SueldoAyudante.EstaAtrasado);
            Assert.AreEqual(0, SueldoAyudante.DiasAtraso);
            Assert.AreEqual(porPagarAntes - mitadPagada, SueldoAyudante.PorPagar);

            CerrarDia(19); // el resto no vuelve a atrasar antes de la próxima fecha
            Assert.AreEqual(0, SueldoAyudante.DiasAtraso);
            Assert.IsFalse(SueldoAyudante.EstaAburrido);

            CerrarDias(20, 30); // fin de mes: el resto se junta con lo nuevo y corre la gracia de nuevo
            Assert.IsFalse(SueldoAyudante.EstaAburrido);
            Assert.AreEqual(porPagarAntes - mitadPagada + 15 * 18450, SueldoAyudante.PorPagar);
        }

        [Test]
        public void PagarConDebito_DescuentaElAhorroYRegistraElGasto()
        {
            CerrarDias(1, 15);
            _save.bankSavings = 500000;
            long gastoAntes = _save.totalMoneySpent;
            int deuda = SueldoAyudante.TotalExigible;

            Assert.IsTrue(SueldoAyudante.Pagar(true));
            Assert.AreEqual(500000 - deuda, _save.bankSavings);
            Assert.AreEqual(gastoAntes + deuda, _save.totalMoneySpent);
            Assert.AreEqual(0, SueldoAyudante.PorPagar);
        }

        [Test]
        public void SinPlata_NoPagaNadaNiQuedaNegativo()
        {
            CerrarDias(1, 15);
            int deuda = SueldoAyudante.PorPagar;
            _caja.SpendCoins(_caja.Coins);
            _save.bankSavings = 0;

            Assert.IsFalse(SueldoAyudante.Pagar());
            Assert.IsFalse(SueldoAyudante.Pagar(true));
            Assert.IsFalse(SueldoAyudante.PagarMitad());
            Assert.AreEqual(deuda, SueldoAyudante.PorPagar);
            Assert.AreEqual(0, _caja.Coins);
            Assert.AreEqual(0, _save.bankSavings);
        }

        [Test]
        public void MismoDia_NoSeCuentaDosVeces()
        {
            var primero = CerrarDia(5);
            var segundo = CerrarDia(5);
            Assert.IsTrue(primero.ContoDia);
            Assert.IsFalse(segundo.ContoDia);
            Assert.AreEqual(18450, SueldoAyudante.Acumulado);
            Assert.AreEqual(1, SueldoAyudante.DiasTrabajadosCiclo);
        }

        [Test]
        public void SinAyudante_NoSumaNiAvanzaLaGracia()
        {
            for (int d = 1; d <= 15; d++)
                Assert.IsFalse(CerrarDia(d, hayAyudante: false).ContoDia);
            Assert.AreEqual(0, SueldoAyudante.Acumulado);
            Assert.AreEqual(0, SueldoAyudante.PorPagar);
            Assert.AreEqual(0, SueldoAyudante.DiasTrabajadosCiclo);

            CerrarDias(1, 15);
            CerrarDias(16, 20, nivel: 5);
            Assert.AreEqual(3, SueldoAyudante.DiasAtraso); // aburrido desde el tercero: los demás días no suman
            for (int d = 21; d <= 25; d++) CerrarDia(d, hayAyudante: false);
            Assert.AreEqual(3, SueldoAyudante.DiasAtraso); // sin ayudante la gracia no avanza
        }

        [Test]
        public void TutorialIncompleto_NoSuma()
        {
            for (int d = 1; d <= 15; d++)
                Assert.IsFalse(CerrarDia(d, tutorialCompleto: false).ContoDia);
            Assert.AreEqual(0, SueldoAyudante.Acumulado);
            Assert.AreEqual(0, SueldoAyudante.PorPagar);

            // El mismo día sí cuenta cuando el tutorial ya está completo.
            Assert.IsTrue(CerrarDia(15).ContoDia);
            Assert.AreEqual(18450, SueldoAyudante.Acumulado);
        }

        [Test]
        public void LaDeudaQuedaIgualSiSeDespideOCambiaAlAyudante()
        {
            CerrarDias(1, 15);
            int deuda = SueldoAyudante.PorPagar;

            // Sin ayudante los días no suman, pero el saldo vencido no se borra.
            for (int d = 16; d <= 20; d++) CerrarDia(d, hayAyudante: false);
            Assert.AreEqual(deuda, SueldoAyudante.PorPagar);
            Assert.AreEqual(0, SueldoAyudante.DiasAtraso);

            // El nuevo ayudante retoma la misma deuda y la gracia sigue corriendo.
            CerrarDia(21);
            Assert.AreEqual(1, SueldoAyudante.DiasAtraso);
            Assert.AreEqual(deuda, SueldoAyudante.PorPagar);
            Assert.GreaterOrEqual(SueldoAyudante.PendienteYProximo7Dias, deuda);
        }

        [Test]
        public void Presupuesto_SumaElPendienteYLoQueVieneEnSieteDias()
        {
            int comprometidoAntes = Presupuesto.Comprometido;
            Assert.AreEqual(0, SueldoAyudante.PendienteYProximo7Dias);

            CerrarDias(1, 14); // la quincena llega mañana: entra lo juntado más el día que falta
            int esperado = 15 * 18450;
            Assert.AreEqual(esperado, SueldoAyudante.ProximoPagoEnProximos7Dias(5));
            Assert.AreEqual(comprometidoAntes + esperado, Presupuesto.Comprometido);
        }

        [Test]
        public void PartidaNueva_DejaElSueldoEnCero()
        {
            CerrarDias(1, 18);
            Assert.Greater(SueldoAyudante.TotalExigible, 0);
            Assert.IsTrue(SueldoAyudante.EstaAburrido);

            SueldoAyudante.ReiniciarParaPartidaNueva();
            Assert.AreEqual(0, SueldoAyudante.Acumulado);
            Assert.AreEqual(0, SueldoAyudante.PorPagar);
            Assert.AreEqual(0, SueldoAyudante.DiasTrabajadosCiclo);
            Assert.AreEqual(0, SueldoAyudante.DiasAtraso);
            Assert.IsFalse(SueldoAyudante.EstaAburrido);
        }

        [Test]
        public void AyudanteAburrido_NoTomaTareasHastaQueLePaguen()
        {
            CerrarDias(1, 18);
            Assert.IsTrue(SueldoAyudante.EstaAburrido);

            var go = new GameObject("AyudantePrueba");
            go.transform.SetParent(_host.transform, false);
            var worker = go.AddComponent<WorkerController>();
            Assert.IsFalse(worker.EstaAburrido);
            Assert.IsTrue(worker.IsAvailableForKitchenCommand);

            // La revisión periódica del ayudante lo deja aburrido sin tomar tareas.
            var tick = typeof(WorkerController).GetMethod("TickWork", BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.NotNull(tick);
            tick.Invoke(worker, new object[] { 0.5f });
            Assert.IsTrue(worker.EstaAburrido);
            Assert.IsFalse(worker.IsAvailableForKitchenCommand);

            Assert.IsTrue(SueldoAyudante.PagarMitad());
            worker.SetAburridoPorSueldo(SueldoAyudante.EstaAburrido);
            Assert.IsFalse(worker.EstaAburrido);
            Assert.IsTrue(worker.IsAvailableForKitchenCommand);
        }
    }
}
#endif
