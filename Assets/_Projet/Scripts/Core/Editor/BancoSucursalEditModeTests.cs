#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Save;
using VillaDelChef.UI;
using VillaDelChef.URBAN.Interiores;

namespace VillaDelChef.EditorTests
{
    /// <summary>Pruebas EditMode del segundo piso del Banco Patito (Ahorro a Plazo y Préstamo para el local).</summary>
    [Category("VDC_BANCO_SUCURSAL")]
    public class BancoSucursalEditModeTests
    {
        private EditModeStaticScope _scope;
        private GameObject _host;
        private SaveData _save;
        private EconomyManager _caja;

        [SetUp]
        public void SetUp()
        {
            _scope = new EditModeStaticScope(typeof(SaveManager), typeof(EconomyManager));
            _host = new GameObject("BancoSucursalTest");
            var manager = _host.AddComponent<KitchenTestSaveManager>();
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, manager);
            _save = manager.CurrentSave;
            _save.tutorialCompleted = true;
            _save.level = 5;
            _save.currentDay = 1;

            _caja = _host.AddComponent<EconomyManager>();
            EditModeStaticScope.InstanceField(typeof(EconomyManager)).SetValue(null, _caja);
            _caja.SpendCoins(_caja.Coins);
            _caja.SettleDeferredIncome(300000);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (EjecutivosBancoUI.Activa != null)
                    EjecutivosBancoUI.Activa.Cerrar();
                if (_host != null)
                    UnityEngine.Object.DestroyImmediate(_host);
            }
            finally
            {
                try
                {
                    var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
                    for (int i = 0; i < canvases.Length; i++)
                    {
                        if (canvases[i] != null &&
                            (canvases[i].name == "PhoneCanvas_Root" || canvases[i].name == "EjecutivosBanco_Canvas"))
                        {
                            UnityEngine.Object.DestroyImmediate(canvases[i].gameObject);
                        }
                    }
                }
                finally
                {
                    _scope.Dispose();
                }
            }
        }

        private void RegistrarBoletaDia(int dia)
        {
            _save.receipts.Insert(0, new ReceiptSaveEntry { day = dia });
        }

        [Test]
        public void DepositoPlazo_SimulacionDeCadaPlazo()
        {
            var s3 = DepositoPlazo.Simular(100000, 3);
            Assert.AreEqual(4000, s3.ganancia);
            Assert.AreEqual(104000, s3.total);

            var s7 = DepositoPlazo.Simular(100000, 7);
            Assert.AreEqual(10000, s7.ganancia);
            Assert.AreEqual(110000, s7.total);

            var s14 = DepositoPlazo.Simular(100000, 14);
            Assert.AreEqual(21000, s14.ganancia);
            Assert.AreEqual(121000, s14.total);

            Assert.AreEqual(0, DepositoPlazo.Simular(100000, 5).ganancia);
        }

        [Test]
        public void DepositoPlazo_LimitesMinimoMultiploMaxCantidadYTope500k()
        {
            Assert.IsFalse(DepositoPlazo.Abrir(19000, 3, false, out _), "Mínimo 20.000");
            Assert.IsFalse(DepositoPlazo.Abrir(20500, 3, false, out _), "Múltiplo de 1.000");
            Assert.IsFalse(DepositoPlazo.Abrir(20000, 5, false, out _), "Plazo inválido");

            _caja.SettleDeferredIncome(1000000);
            Assert.IsTrue(DepositoPlazo.Abrir(200000, 3, false, out _));
            Assert.IsTrue(DepositoPlazo.Abrir(200000, 7, false, out _));
            Assert.IsFalse(DepositoPlazo.Abrir(101000, 14, false, out _), "Tope total 500.000");
            Assert.IsTrue(DepositoPlazo.Abrir(100000, 14, false, out _));
            Assert.AreEqual(500000, DepositoPlazo.TotalInvertido);

            // Romper uno para liberar tope y probar límite de 3 depósitos
            Assert.IsTrue(DepositoPlazo.Romper(2, out _)); // quedan 2 (total 400.000)
            Assert.IsTrue(DepositoPlazo.Abrir(50000, 3, false, out _)); // 3 activos (450.000)
            Assert.IsFalse(DepositoPlazo.Abrir(20000, 3, false, out _), "Máximo 3 depósitos a la vez");
        }

        [Test]
        public void DepositoPlazo_PagoConCajaYAhorroSinMezclarYRespetaCajaIntocable()
        {
            _caja.SpendCoins(_caja.Coins - 25000); // 15.000 sobre CajaIntocable (10.000)
            _save.bankSavings = 15000;

            Assert.IsFalse(DepositoPlazo.Abrir(20000, 3, false, out _), "No baja de CajaIntocable ni mezcla con ahorro");
            Assert.IsFalse(DepositoPlazo.Abrir(20000, 3, true, out _), "No mezcla ahorro con caja");
            Assert.AreEqual(25000, _caja.Coins);
            Assert.AreEqual(15000, _save.bankSavings);

            _caja.SettleDeferredIncome(10000); // caja = 35.000 (25.000 sobre intocable)
            Assert.IsTrue(DepositoPlazo.Abrir(20000, 3, false, out _));
            Assert.AreEqual(15000, _caja.Coins);
            Assert.AreEqual(15000, _save.bankSavings);

            _save.bankSavings = 30000;
            Assert.IsTrue(DepositoPlazo.Abrir(20000, 7, true, out _));
            Assert.AreEqual(15000, _caja.Coins);
            Assert.AreEqual(10000, _save.bankSavings);
        }

        [Test]
        public void DepositoPlazo_VencimientoPagaUnaSolaVezYSoloGananciaCuentaEnEstadisticas()
        {
            _save.currentDay = 2;
            _save.totalMoneyEarned = 0;
            _save.bankSavings = 0;
            Assert.IsTrue(DepositoPlazo.Abrir(100000, 3, false, out _)); // gana 4.000

            // Día en que se abre no cuenta
            RegistrarBoletaDia(2);
            var rDia2 = DepositoPlazo.CerrarDia();
            Assert.AreEqual(0, rDia2.vencidos);
            Assert.AreEqual(3, _save.termDeposits[0].diasFaltan);

            // Día repetido no procesa
            var rDia2Rep = DepositoPlazo.CerrarDia();
            Assert.AreEqual(0, rDia2Rep.vencidos);
            Assert.AreEqual(3, _save.termDeposits[0].diasFaltan);

            // Día 3 y 4: avanzan días
            RegistrarBoletaDia(3);
            DepositoPlazo.CerrarDia();
            Assert.AreEqual(2, _save.termDeposits[0].diasFaltan);

            RegistrarBoletaDia(4);
            DepositoPlazo.CerrarDia();
            Assert.AreEqual(1, _save.termDeposits[0].diasFaltan);

            // Día 5: vence y paga monto + ganancia al ahorro; solo ganancia cuenta como ingreso
            RegistrarBoletaDia(5);
            var rDia5 = DepositoPlazo.CerrarDia();
            Assert.AreEqual(1, rDia5.vencidos);
            Assert.AreEqual(104000, rDia5.totalPagado);
            Assert.AreEqual(4000, rDia5.gananciaPagada);
            Assert.AreEqual(104000, BancoAhorro.Saldo);
            Assert.AreEqual(0, DepositoPlazo.Cantidad);
            Assert.AreEqual(4000, _save.totalMoneyEarned, "Solo la ganancia cuenta como ingreso");

            // Repetir día 5 no paga de nuevo
            var rDia5Rep = DepositoPlazo.CerrarDia();
            Assert.AreEqual(0, rDia5Rep.vencidos);
            Assert.AreEqual(104000, BancoAhorro.Saldo);
        }

        [Test]
        public void DepositoPlazo_RomperAntesDevuelveSoloCapitalAlAhorro()
        {
            _save.bankSavings = 5000;
            Assert.IsTrue(DepositoPlazo.Abrir(50000, 14, false, out _));
            Assert.AreEqual(1, DepositoPlazo.Cantidad);

            Assert.IsTrue(DepositoPlazo.Romper(0, out _));
            Assert.AreEqual(0, DepositoPlazo.Cantidad);
            Assert.AreEqual(55000, BancoAhorro.Saldo);
        }

        [TestCase(4, 0)]
        [TestCase(5, 200000)]
        [TestCase(6, 300000)]
        [TestCase(10, 700000)]
        [TestCase(13, 1000000)]
        [TestCase(20, 1000000)]
        public void PrestamoSucursal_CupoPorNivel(int nivel, int esperado)
        {
            Assert.AreEqual(esperado, PrestamoSucursal.Cupo(nivel));
        }

        [TestCase(50000, 7)]
        [TestCase(110000, 14)]
        [TestCase(200000, 28)]
        [TestCase(500000, 28)]
        public void PrestamoSucursal_CuotasYUltimaCuotaSumanExacto(int monto, int cuotas)
        {
            var sim = PrestamoSucursal.Simular(monto, cuotas);
            var p = new CreditLoanSaveEntry
            {
                capital = monto,
                comision = (int)sim.comision,
                cuotas = cuotas
            };

            long suma = 0;
            for (int i = 1; i <= cuotas; i++)
            {
                long c = PrestamoSucursal.CuotaNumero(p, i);
                Assert.Greater(c, 0);
                if (i < cuotas) Assert.AreEqual(0, c % 10);
                suma += c;
            }
            Assert.AreEqual((long)monto + sim.comision, suma);
            Assert.AreEqual(sim.total, suma);
        }

        [Test]
        public void PrestamoSucursal_BloqueadoPorNivelTutorialOtroPrestamoOCtmAtrasada()
        {
            _save.tutorialCompleted = false;
            Assert.IsFalse(PrestamoSucursal.Pedir(50000, 7, out _));

            _save.tutorialCompleted = true;
            _save.level = 4;
            Assert.IsFalse(PrestamoSucursal.Pedir(50000, 7, out _));

            _save.level = 5;
            Assert.IsTrue(TarjetaCtm.Pedir(20000, 3, out _));
            _save.creditLoans[0].vencidas = 1;
            Assert.IsFalse(PrestamoSucursal.Pedir(50000, 7, out string motivoCtm), "CTM atrasada bloquea préstamo local");
            StringAssert.Contains("CTM", motivoCtm);

            _save.creditLoans.Clear();
            Assert.IsFalse(PrestamoSucursal.Pedir(40000, 7, out _), "Mínimo 50.000");
            Assert.IsFalse(PrestamoSucursal.Pedir(55000, 7, out _), "Múltiplo de 10.000");
            Assert.IsTrue(PrestamoSucursal.Pedir(100000, 7, out _));
            Assert.IsFalse(PrestamoSucursal.Pedir(50000, 7, out _), "Solo uno a la vez");
        }

        [Test]
        public void PrestamoSucursal_CobroAutomaticoDiaRepetidoYAtrasoConTope20PorCiento()
        {
            _save.currentDay = 1;
            _caja.ModifyReputation(20); // 10 + 20 = 30
            int repInicial = _caja.Reputation;

            Assert.IsTrue(PrestamoSucursal.Pedir(100000, 7, out _)); // 104.000 total, 7 cuotas
            _caja.SpendCoins(_caja.Coins); // caja = 0, ahorro = 0

            // Día 1 no cobra
            RegistrarBoletaDia(1);
            var r1 = PrestamoSucursal.CerrarDia();
            Assert.AreEqual(0, r1.cobrado);
            Assert.AreEqual(0, r1.atrasado);

            // Día 2 vence cuota 1 -> queda atrasada con 3 %
            RegistrarBoletaDia(2);
            var r2 = PrestamoSucursal.CerrarDia();
            Assert.Greater(r2.atrasado, 0);
            Assert.Greater(r2.recargoNuevo, 0);

            // Día 2 repetido no procesa dos veces
            var r2Rep = PrestamoSucursal.CerrarDia();
            Assert.AreEqual(0, r2Rep.recargoNuevo);

            // Simular muchos días de atraso: tope 20 % (20.000) y sin bajar reputación ni apagar tarjeta
            for (int d = 3; d <= 20; d++)
            {
                RegistrarBoletaDia(d);
                PrestamoSucursal.CerrarDia();
            }

            Assert.LessOrEqual(_save.branchLoans[0].recargoAcumulado, 20000, "Tope 20 % del monto pedido");
            Assert.AreEqual(repInicial, _caja.Reputation, "Nunca baja la reputación");
            // RollCard sortea si el cliente paga con tarjeta: se mira lo que de verdad la apaga.
            Assert.Less(TarjetaCtm.NivelMora, 3, "Nunca apaga la máquina de tarjetas");
        }

        [Test]
        public void PrestamoSucursal_CobroAutomaticoDeAhorroYSinMezclar()
        {
            _save.currentDay = 1;
            Assert.IsTrue(PrestamoSucursal.Pedir(100000, 7, out _)); // cuota ~14.850
            long cuota1 = PrestamoSucursal.CuotaNumero(_save.branchLoans[0], 1);

            _caja.SpendCoins(_caja.Coins - 20000); // solo 10.000 sobre CajaIntocable (no alcanza)
            _save.bankSavings = (int)cuota1 + 1000;

            RegistrarBoletaDia(2);
            var r = PrestamoSucursal.CerrarDia();
            Assert.AreEqual((int)cuota1, r.cobrado);
            Assert.AreEqual((int)cuota1, r.cobradoDebito);
            Assert.AreEqual(20000, _caja.Coins, "No toca caja si no alcanza respetando CajaIntocable");
            Assert.AreEqual(1000, _save.bankSavings);
        }

        [Test]
        public void PrestamoSucursal_PagarTodoPerdonaComisionFuturaYNuncaNegativo()
        {
            _save.currentDay = 1;
            Assert.IsTrue(PrestamoSucursal.Pedir(100000, 14, out _)); // comisión 8.000
            int todo = PrestamoSucursal.MontoPagarTodo(0);
            Assert.Greater(todo, 100000);
            Assert.Less(todo, 108000, "Perdona comisión de cuotas futuras");

            _save.bankSavings = 200000;
            Assert.IsTrue(PrestamoSucursal.PagarTodo(0, conDebito: true));
            Assert.AreEqual(200000 - todo, BancoAhorro.Saldo);
            Assert.AreEqual(0, PrestamoSucursal.Cantidad);
            Assert.AreEqual(0, PrestamoSucursal.Deuda);
        }

        [Test]
        public void PartidaVieja_ListasNulasYNegativos_SeLimpianSinFallar()
        {
            _save.termDeposits = null;
            _save.branchLoans = null;
            _save.branchLastDay = -4;
            _save.branchLoanLastDay = -2;

            Assert.AreEqual(0, DepositoPlazo.Cantidad);
            Assert.AreEqual(0, DepositoPlazo.TotalInvertido);
            Assert.AreEqual(0, PrestamoSucursal.Cantidad);
            Assert.AreEqual(0, PrestamoSucursal.Deuda);

            _save.termDeposits = new List<TermDepositSaveEntry>
            {
                null,
                new TermDepositSaveEntry { monto = -500, diasTotal = 3 },
                new TermDepositSaveEntry { monto = 30000, diasTotal = 3, interes = -10, diasFaltan = -1, diaInicio = -2 }
            };
            _save.branchLoans = new List<CreditLoanSaveEntry>
            {
                null,
                new CreditLoanSaveEntry { capital = -100, cuotas = 7 },
                new CreditLoanSaveEntry { capital = 50000, cuotas = 7, comision = -1, pagadas = -1, vencidas = -1, recargo = -5 }
            };

            Assert.AreEqual(1, DepositoPlazo.Cantidad);
            Assert.AreEqual(30000, DepositoPlazo.TotalInvertido);
            Assert.AreEqual(1, PrestamoSucursal.Cantidad);
            Assert.AreEqual(50000, PrestamoSucursal.Deuda);
        }

        [Test]
        public void Presupuesto_SumaCuotasSucursalYNoCuentaPlazoFijoComoLibre()
        {
            _save.currentDay = 1;
            int cajaInicial = _caja.Coins;
            Assert.IsTrue(DepositoPlazo.Abrir(100000, 7, false, out _));
            Assert.AreEqual(cajaInicial - 100000, Presupuesto.LibreParaGastar, "Plata a plazo no cuenta como libre");

            Assert.IsTrue(PrestamoSucursal.Pedir(100000, 14, out _)); // 14 cuotas: próximos 7 días suman 7 cuotas
            long esperado7 = 0;
            for (int k = 1; k <= 7; k++)
                esperado7 += PrestamoSucursal.CuotaNumero(_save.branchLoans[0], k);

            Assert.AreEqual((int)esperado7, Presupuesto.CuotasProximos7Dias);
        }

        [Test]
        public void Enganches_AccionEjecutivosYBancoTelefono()
        {
            Assert.IsFalse(EjecutivosBancoUI.Abierta);
            InteriorLocalInteraccion.EjecutarAccion("abrir_ejecutivos", "banco_patito_p2");
            Assert.IsTrue(EjecutivosBancoUI.Abierta);
            Assert.IsTrue(UIInputFocusGuard.IsModalBlockingWorld);

            EjecutivosBancoUI.Activa.Cerrar();
            Assert.IsFalse(EjecutivosBancoUI.Abierta);
            Assert.IsFalse(UIInputFocusGuard.IsModalBlockingWorld);

            var acceso = ScriptableObject.CreateInstance<CityAccessConfig>();
            acceso.mode = CityAccessMode.Abierta;
            CityAccessConfig.SetOverrideForTests(acceso);
            var phone = _host.AddComponent<PhoneUIController>();
            try { phone.ShowBank(); }
            finally
            {
                CityAccessConfig.ClearOverrideForTests();
                UnityEngine.Object.DestroyImmediate(acceso);
            }
            var sc = typeof(PhoneUIController)
                .GetField("screenContent", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.GetValue(phone) as RectTransform;
            Assert.IsNotNull(sc);
            var sucursalCard = sc.Find("BankSucursalP2");
            Assert.IsNotNull(sucursalCard);

            bool vioNotaSucursal = false;
            foreach (var txt in sucursalCard.GetComponentsInChildren<Text>(true))
            {
                if (txt.text.Contains("Pasa al segundo piso del Banco Patito.")) vioNotaSucursal = true;
            }
            Assert.IsTrue(vioNotaSucursal);
        }
    }
}
#endif
