#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Network.Modes;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>Pruebas de la Tarjeta de Crédito CTM del Banco Patito.</summary>
    public class TarjetaCtmEditModeTests
    {
        private EditModeStaticScope _scope;
        private GameObject _host;
        private SaveData _save;
        private EconomyManager _caja;

        [SetUp]
        public void SetUp()
        {
            _scope = new EditModeStaticScope(typeof(SaveManager), typeof(EconomyManager));
            _host = new GameObject("TarjetaCtmTest");
            var manager = _host.AddComponent<KitchenTestSaveManager>();
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, manager);
            _save = manager.CurrentSave;
            _save.tutorialCompleted = true;
            _save.level = 5;
            _save.currentDay = 1;
            _caja = _host.AddComponent<EconomyManager>();
            EditModeStaticScope.InstanceField(typeof(EconomyManager)).SetValue(null, _caja);
            _caja.SpendCoins(_caja.Coins);
            _caja.SettleDeferredIncome(100000);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                if (_host != null) UnityEngine.Object.DestroyImmediate(_host);
            }
            finally
            {
                try
                {
                    var canvases = UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
                    for (int i = 0; i < canvases.Length; i++)
                    {
                        if (canvases[i] != null && canvases[i].name == "PhoneCanvas_Root")
                            UnityEngine.Object.DestroyImmediate(canvases[i].gameObject);
                    }
                }
                finally
                {
                    _scope.Dispose();
                }
            }
        }

        private static GameObject FindInPhone(PhoneUIController phone, string name)
        {
            var sc = typeof(PhoneUIController)
                .GetField("screenContent", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.GetValue(phone) as RectTransform;
            Transform root = sc != null ? sc : GameObject.Find("PhoneCanvas_Root")?.transform;
            if (root == null) return null;

            GameObject found = null;
            var transforms = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < transforms.Length; i++)
            {
                if (transforms[i] != null && transforms[i].name == name)
                    found = transforms[i].gameObject;
            }
            return found;
        }

        private ResumenCierreTarjeta CerrarDia(int dia, bool atendio = true)
        {
            if (atendio) _save.receipts.Insert(0, new ReceiptSaveEntry { day = dia });
            return TarjetaCtm.CerrarDia();
        }

        [Test]
        public void NombreDelBanco_EsBancoPatito()
        {
            Assert.AreEqual("Banco Patito", RestaurantPayments.BankName);
        }

        [TestCase(1, 0)]
        [TestCase(2, 0)]
        [TestCase(3, 100000)]
        [TestCase(4, 125000)]
        [TestCase(5, 150000)]
        [TestCase(19, 500000)]
        [TestCase(30, 500000)]
        public void Cupo_PorNivelYConTope(int nivel, int esperado)
        {
            Assert.AreEqual(esperado, TarjetaCtm.Cupo(nivel));
        }

        [TestCase(10000, 3)]
        [TestCase(13000, 3)]
        [TestCase(100000, 6)]
        [TestCase(127000, 12)]
        [TestCase(500000, 12)]
        public void CuotaNumero_SumaExactaEnVariosMontosYPlazos(int monto, int cuotas)
        {
            var sim = TarjetaCtm.Simular(monto, cuotas);
            var p = new CreditLoanSaveEntry
            {
                capital = monto,
                comision = (int)sim.comision,
                cuotas = cuotas
            };

            long suma = 0;
            for (int i = 1; i <= cuotas; i++)
            {
                long c = TarjetaCtm.CuotaNumero(p, i);
                Assert.Greater(c, 0);
                if (i < cuotas) Assert.AreEqual(0, c % 10, "Las cuotas previas van redondeadas a 10");
                suma += c;
            }
            Assert.AreEqual((long)monto + sim.comision, suma);
            Assert.AreEqual(sim.total, suma);
        }

        [Test]
        public void Comision_PorPlazoYRedondeadaA10()
        {
            Assert.AreEqual(500, TarjetaCtm.Simular(10000, 3).comision);
            Assert.AreEqual(1000, TarjetaCtm.Simular(10000, 6).comision);
            Assert.AreEqual(1800, TarjetaCtm.Simular(10000, 12).comision);
            Assert.AreEqual(550, TarjetaCtm.Simular(11000, 3).comision);
            Assert.AreEqual(1980, TarjetaCtm.Simular(11000, 12).comision);
        }

        [Test]
        public void Pedir_ValidaMinimoMultiploCupoNivelTutorialYMax3Prestamos()
        {
            _save.tutorialCompleted = false;
            Assert.IsFalse(TarjetaCtm.Activa);
            Assert.IsFalse(TarjetaCtm.Pedir(10000, 3, out _));

            _save.tutorialCompleted = true;
            _save.level = 2;
            Assert.IsFalse(TarjetaCtm.Activa);
            Assert.IsFalse(TarjetaCtm.Pedir(10000, 3, out _));

            _save.level = 3; // cupo 100000
            Assert.IsTrue(TarjetaCtm.Activa);
            Assert.IsFalse(TarjetaCtm.Pedir(9000, 3, out _), "Mínimo 10000");
            Assert.IsFalse(TarjetaCtm.Pedir(10500, 3, out _), "Múltiplo de 1000");
            Assert.IsFalse(TarjetaCtm.Pedir(10000, 5, out _), "Plazo inválido");
            Assert.IsFalse(TarjetaCtm.Pedir(101000, 3, out _), "Supera el cupo");

            Assert.IsTrue(TarjetaCtm.Pedir(20000, 3, out _));
            Assert.IsTrue(TarjetaCtm.Pedir(20000, 6, out _));
            Assert.IsTrue(TarjetaCtm.Pedir(20000, 12, out _));
            Assert.AreEqual(40000, TarjetaCtm.CupoDisponible);
            Assert.IsFalse(TarjetaCtm.Pedir(10000, 3, out _), "Máximo 3 préstamos a la vez");
        }

        [Test]
        public void Pedir_PlataPrestadaNoCuentaComoVentaNiParaMisiones()
        {
            int ventasAntes = (int)_caja.TotalDishSales;
            int earnedEvents = 0;
            int questEvents = 0;
            Action<int, CoinSource> onEarned = (_, __) => earnedEvents++;
            Action<QuestType, string, int> onQuest = (type, _, __) => { if (type == QuestType.EarnCoins) questEvents++; };
            EconomyManager.OnCoinsEarned += onEarned;
            GameEvents.OnQuestProgressMade += onQuest;
            try
            {
                Assert.IsTrue(TarjetaCtm.Pedir(50000, 6, out _));
                Assert.AreEqual(150000, _caja.Coins);
                Assert.AreEqual(ventasAntes, _caja.TotalDishSales);
                Assert.AreEqual(0, earnedEvents);
                Assert.AreEqual(0, questEvents);
            }
            finally
            {
                EconomyManager.OnCoinsEarned -= onEarned;
                GameEvents.OnQuestProgressMade -= onQuest;
            }
        }

        [Test]
        public void CerrarDia_NoCobraElDiaDelPedido_YCobraUnaVezPorDia()
        {
            _save.currentDay = 2;
            Assert.IsTrue(TarjetaCtm.Pedir(10000, 3, out _));
            int saldoTrasPedir = _caja.Coins; // 110000

            var diaPedido = CerrarDia(2, true);
            Assert.AreEqual(0, diaPedido.cobrado, "No cobra el día en que se pidió");
            Assert.AreEqual(saldoTrasPedir, _caja.Coins);

            var diaSiguiente = CerrarDia(3, true);
            Assert.AreEqual(3500, diaSiguiente.cobrado);
            Assert.AreEqual(saldoTrasPedir - 3500, _caja.Coins);

            var mismoDia = CerrarDia(3, true);
            Assert.AreEqual(0, mismoDia.cobrado, "Mismo día no cobra dos veces");
            Assert.AreEqual(saldoTrasPedir - 3500, _caja.Coins);
        }

        [Test]
        public void CerrarDia_DiaSinClientesNoCobra()
        {
            _save.currentDay = 1;
            Assert.IsTrue(TarjetaCtm.Pedir(10000, 3, out _));
            int saldo = _caja.Coins;

            var sinClientes = CerrarDia(2, false);
            Assert.AreEqual(0, sinClientes.cobrado);
            Assert.AreEqual(saldo, _caja.Coins);
        }

        [Test]
        public void CerrarDia_AtrasoNoRepiteRecargoCincoYSumaMoraDiariaDosPorCientoYCajaIntocable()
        {
            _save.currentDay = 1;
            Assert.IsTrue(TarjetaCtm.Pedir(100000, 3, out _)); // cuota = 35000, recargo 5% = 1750
            _caja.SpendCoins(_caja.Coins - 20000); // queda con 20000 (< 10000 + 35000)

            var r1 = CerrarDia(2, true);
            Assert.AreEqual(0, r1.cobrado);
            Assert.AreEqual(20000, _caja.Coins, "Respeta CajaIntocable de 10000");
            Assert.AreEqual(1, _save.creditLoans[0].vencidas);
            Assert.AreEqual(1750, _save.creditLoans[0].recargo);
            Assert.IsTrue(TarjetaCtm.TieneAtraso);
            Assert.IsFalse(TarjetaCtm.Pedir(10000, 3, out _), "Bloqueada con atraso");

            // Si no vence otra cuota nueva (ya todas están vencidas), no repite el 5 % de esa cuota;
            // al segundo día de mora solo suma el 2 % diario sobre lo atrasado redondeado a 10 (2140 -> 3890).
            _save.creditLoans[0].cuotas = 1;
            var r2 = CerrarDia(3, true);
            Assert.AreEqual(2140, r2.recargoNuevo);
            Assert.AreEqual(3890, _save.creditLoans[0].recargo);
        }

        [Test]
        public void PagarAtraso_PagaAtrasadasYRecargoIgnorandoCajaIntocable()
        {
            _save.currentDay = 1;
            Assert.IsTrue(TarjetaCtm.Pedir(100000, 3, out _)); // cuota 35000
            _caja.SpendCoins(_caja.Coins - 40000); // 40000 - 35000 < 10000 => no cobra automático

            CerrarDia(2, true);
            Assert.AreEqual(1, _save.creditLoans[0].vencidas);
            Assert.AreEqual(1750, _save.creditLoans[0].recargo);

            int esperado = 35000 + 1750;
            Assert.AreEqual(esperado, TarjetaCtm.MontoAtraso(0));
            Assert.IsTrue(TarjetaCtm.PagarAtraso(0), "El jugador decide pagar aunque baje de 10000");
            Assert.AreEqual(40000 - esperado, _caja.Coins);
            Assert.AreEqual(0, _save.creditLoans[0].vencidas);
            Assert.AreEqual(0, _save.creditLoans[0].recargo);
        }

        [Test]
        public void PagarTodo_PerdonaComisionRestanteYNuncaEsGratis()
        {
            _save.currentDay = 1;
            Assert.IsTrue(TarjetaCtm.Pedir(100000, 6, out _)); // comisión total = 10000
            int montoMismoDia = TarjetaCtm.MontoPagarTodo(0);
            Assert.Greater(montoMismoDia, 100000, "Devolver el mismo día siempre cuesta una cuota de comisión");
            Assert.Less(montoMismoDia, 110000, "Perdona el resto de la comisión");

            _caja.SettleDeferredIncome(50000);
            int antes = _caja.Coins;
            Assert.IsTrue(TarjetaCtm.PagarTodo(0));
            Assert.AreEqual(antes - montoMismoDia, _caja.Coins);
            Assert.AreEqual(0, TarjetaCtm.CantidadPrestamos);
            Assert.AreEqual(0, TarjetaCtm.Deuda);
        }

        [TestCase(3)]
        [TestCase(6)]
        [TestCase(12)]
        public void PrestarYAhorrar_NuncaDaGananciaEnLosTresPlazos(int plazo)
        {
            int monto = 100000;
            var sim = TarjetaCtm.Simular(monto, plazo);

            // Simulamos ahorrar el préstamo completo desde el día 0 durante todo el plazo.
            double ahorro = monto;
            for (int d = 0; d < plazo; d++)
            {
                ahorro += Math.Floor(Math.Min(ahorro, BancoAhorro.MaximoQueGana) * (double)(decimal)BancoAhorro.Interes);
            }
            double gananciaAhorro = ahorro - monto;
            Assert.Less(gananciaAhorro, sim.comision, $"En {plazo} cuotas el ahorro ({gananciaAhorro}) nunca supera la comisión ({sim.comision})");
        }

        [Test]
        public void PartidaVieja_ConListaNulaONegativos_SeLimpiaSinFallar()
        {
            _save.creditLoans = null;
            _save.creditLastDay = -5;
            Assert.AreEqual(0, TarjetaCtm.Deuda);
            Assert.AreEqual(0, TarjetaCtm.CupoUsado);
            Assert.AreEqual(0, TarjetaCtm.CantidadPrestamos);

            _save.creditLoans = new List<CreditLoanSaveEntry>
            {
                null,
                new CreditLoanSaveEntry { capital = -100, cuotas = 3 },
                new CreditLoanSaveEntry { capital = 20000, cuotas = 3, comision = -50, pagadas = -2, vencidas = -1, recargo = -10, diaPedido = -1 }
            };
            Assert.AreEqual(20000, TarjetaCtm.CupoUsado);
            Assert.AreEqual(1, TarjetaCtm.CantidadPrestamos);
            Assert.AreEqual(0, _save.creditLoans[0].recargo);
        }

        [Test]
        public void ApuestaVs_LaPlataPrestadaSirveParaApostar()
        {
            _save.currentDay = 1;
            Assert.IsTrue(TarjetaCtm.Pedir(100000, 6, out _)); // caja = 200000, deuda = 110000
            var apuesta = new ApuestaVs(_caja.Coins);
            Assert.AreEqual(ApuestaVs.TopeDe(200000), apuesta.MiTope);
        }

        [Test]
        public void MontosEnormes_NoSeDesbordan()
        {
            var sim = TarjetaCtm.Simular(int.MaxValue, 12);
            Assert.Greater(sim.total, (long)int.MaxValue);
            Assert.Greater(sim.cuota, 0L);
            Assert.Greater(sim.ultimaCuota, 0L);

            var p = new CreditLoanSaveEntry
            {
                capital = int.MaxValue,
                comision = int.MaxValue,
                cuotas = 3
            };
            long suma = 0;
            for (int i = 1; i <= 3; i++) suma += TarjetaCtm.CuotaNumero(p, i);
            Assert.AreEqual((long)int.MaxValue + int.MaxValue, suma);
        }

        [Test]
        public void BancoYCuotasUI_AltosLogoNombreYBotonesCumplenContrato()
        {
            _save.currentDay = 1;
            Assert.IsTrue(TarjetaCtm.Pedir(20000, 3, out _));

            var phone = _host.AddComponent<PhoneUIController>();
            phone.ShowBank();

            var headerGo = FindInPhone(phone, "BankHeader");
            Assert.IsNotNull(headerGo);
            var logoTr = headerGo.transform.Find("BankLogo");
            Assert.IsNotNull(logoTr);
            var logoLe = logoTr.GetComponent<LayoutElement>();
            Assert.IsTrue(logoLe != null && logoLe.ignoreLayout);
            var logoRt = logoTr.GetComponent<RectTransform>();
            Assert.AreEqual(new Vector2(72f, 72f), logoRt.sizeDelta);
            var logoImg = logoTr.GetComponent<Image>();
            Assert.IsFalse(logoImg.raycastTarget);
            Assert.IsTrue(logoImg.preserveAspect);
            bool tieneLogo = Resources.Load<Sprite>("UI/Phone/logo_banco_patito") != null;
            Assert.AreEqual(tieneLogo, logoImg.enabled);

            var blockGo = FindInPhone(phone, "BankTarjetaCtm");
            Assert.IsNotNull(blockGo);
            Assert.AreEqual(332f, blockGo.GetComponent<LayoutElement>().preferredHeight, 0.01f,
                "El bloque debe sumar los espacios reales entre filas sin incluir los botones PEDIR PLATA ni MIS CUOTAS.");

            var visualTr = blockGo.transform.Find("TarjetaVisualRow/TarjetaCtmVisual");
            Assert.IsNotNull(visualTr);
            bool tieneTarjeta = Resources.Load<Sprite>("UI/Phone/tarjeta_ctm") != null;
            if (tieneTarjeta)
                Assert.AreEqual(Color.clear, visualTr.GetComponent<Image>().color);

            var holderTr = visualTr.Find("TarjetaHolder");
            Assert.IsNotNull(holderTr);
            var holderRt = holderTr.GetComponent<RectTransform>();
            Assert.AreEqual(new Vector2(19f, 13f), holderRt.anchoredPosition);
            Assert.AreEqual(new Vector2(155f, 18f), holderRt.sizeDelta);
            var holderTxt = holderTr.GetComponent<Text>();
            Assert.AreEqual(TextAnchor.MiddleLeft, holderTxt.alignment);
            Assert.AreEqual(15, holderTxt.fontSize);
            Assert.AreNotEqual(HorizontalWrapMode.Overflow, holderTxt.horizontalOverflow);

            phone.ShowTarjetaPedir();
            var pedirBtnGo = FindInPhone(phone, "ActionBtn_PEDIR");
            Assert.IsNotNull(pedirBtnGo);
            Assert.IsNotNull(pedirBtnGo.GetComponent<VillaDelChef.UI.MainMenu.JuicyButton>());
            var pedirAmountGo = FindInPhone(phone, "TarjetaAmount");
            Assert.IsNotNull(pedirAmountGo);
            var pedirInput = pedirAmountGo.GetComponentInChildren<InputField>(true);
            Assert.IsNotNull(pedirInput);
            var pedirPh = pedirInput.placeholder as Text;
            Assert.IsNotNull(pedirPh);
            Assert.AreEqual(TextAnchor.MiddleCenter, pedirPh.alignment);
            Assert.AreEqual(pedirInput.textComponent.fontSize, pedirPh.fontSize);

            phone.ShowTarjetaCuotas();
            var cardSinAtraso = FindInPhone(phone, "PrestamoCard_0");
            Assert.IsNotNull(cardSinAtraso);
            Assert.AreEqual(128f, cardSinAtraso.GetComponent<LayoutElement>().preferredHeight, 0.01f);
            var barBg = cardSinAtraso.transform.Find("ProgressBarBg")?.GetComponent<Image>();
            Assert.IsNotNull(barBg);
            Assert.AreEqual(new Color(0.85f, 0.80f, 0.70f, 1f), barBg.color);

            _save.creditLoans[0].vencidas = 1;
            _save.creditLoans[0].recargo = 350;
            _save.creditLoans[0].diasMora = 1;
            phone.ShowTarjetaCuotas();
            var cardConAtraso = FindInPhone(phone, "PrestamoCard_0");
            Assert.IsNotNull(cardConAtraso);
            Assert.AreEqual(158f, cardConAtraso.GetComponent<LayoutElement>().preferredHeight, 0.01f);
            var moraBanner = FindInPhone(phone, "TarjetaMoraBanner");
            Assert.IsNotNull(moraBanner);
            var moraTxt = moraBanner.GetComponentInChildren<Text>(true);
            Assert.IsNotNull(moraTxt);
            Assert.IsFalse(moraTxt.text.Contains("Escalón"));
            StringAssert.Contains("1 día de atraso", moraTxt.text);
        }

        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(2, 2)]
        [TestCase(3, 3)]
        [TestCase(4, 3)]
        [TestCase(5, 4)]
        [TestCase(12, 4)]
        public void NivelDeMora_CumpleCadaEscalonEnSuDiaExacto(int dias, int esperado)
        {
            Assert.AreEqual(esperado, TarjetaCtm.NivelDeMora(dias));
        }

        [Test]
        public void InteresMora_NoPasaDel30PorCientoNiCon60DiasDeAtraso()
        {
            _save.currentDay = 1;
            Assert.IsTrue(TarjetaCtm.Pedir(100000, 3, out _));
            _caja.SpendCoins(_caja.Coins); // sin plata en caja ni ahorro

            for (int d = 2; d <= 61; d++)
                CerrarDia(d, true);

            var p = _save.creditLoans[0];
            Assert.AreEqual(60, p.diasMora);
            Assert.LessOrEqual(p.recargoAcumulado, 30000, "Recargo acumulado no pasa del 30% del capital");
            Assert.AreEqual(30000, p.recargoAcumulado, "Llega exactamente al tope de 30%");
            Assert.LessOrEqual(p.recargo, 30000);
        }

        [Test]
        public void MaquinaTarjetas_SeApagaAlDia3YVuelveAlPonerseAlDia()
        {
            _save.currentDay = 1;
            _save.level = 5;
            Assert.IsTrue(TarjetaCtm.Pedir(100000, 3, out _));
            _caja.SpendCoins(_caja.Coins);

            CerrarDia(2, true); // dia 1 mora
            Assert.AreEqual(1, TarjetaCtm.NivelMora);
            Assert.IsTrue(RestaurantPayments.UsesCard(5, 0f));

            CerrarDia(3, true); // dia 2 mora
            Assert.AreEqual(2, TarjetaCtm.NivelMora);

            CerrarDia(4, true); // dia 3 mora -> maquina apagada
            Assert.AreEqual(3, TarjetaCtm.NivelMora);
            Assert.IsFalse(RestaurantPayments.RollCard());

            _caja.SettleDeferredIncome(500000);
            Assert.IsTrue(TarjetaCtm.PagarAtraso(0));
            Assert.AreEqual(0, TarjetaCtm.NivelMora);
            Assert.IsTrue(RestaurantPayments.UsesCard(5, 0f));
        }

        [Test]
        public void ListaNegra_ReputacionBajaUnaSolaVezPorAtraso()
        {
            _save.currentDay = 1;
            _caja.ModifyReputation(25); // 10 + 25 = 35
            Assert.IsTrue(TarjetaCtm.Pedir(100000, 3, out _));
            _caja.SpendCoins(_caja.Coins);

            for (int d = 2; d <= 5; d++) CerrarDia(d, true); // dias 1..4
            Assert.AreEqual(35, _caja.Reputation);
            Assert.IsFalse(_save.creditReported);

            CerrarDia(6, true); // dia 5 -> lista negra (-10 rep)
            Assert.AreEqual(25, _caja.Reputation);
            Assert.IsTrue(_save.creditReported);

            CerrarDia(7, true); // dia 6 -> NO vuelve a bajar
            CerrarDia(8, true); // dia 7 -> NO vuelve a bajar
            Assert.AreEqual(25, _caja.Reputation);
        }

        [Test]
        public void ListaNegra_MedioCupoPor7DiasTrabajadosYLuegoNormal()
        {
            _save.currentDay = 1;
            _save.level = 4; // cupo base 125000 -> mitad 62500 -> redondeado a 1000 = 62000
            Assert.AreEqual(125000, TarjetaCtm.CupoActual);
            Assert.IsTrue(TarjetaCtm.Pedir(100000, 3, out _));
            _caja.SpendCoins(_caja.Coins);

            for (int d = 2; d <= 6; d++) CerrarDia(d, true); // 5 dias mora
            Assert.IsTrue(_save.creditReported);

            _caja.SettleDeferredIncome(500000);
            Assert.IsTrue(TarjetaCtm.PagarTodo(0));
            Assert.IsFalse(_save.creditReported);
            Assert.AreEqual(7, _save.creditPenaltyDays);
            Assert.AreEqual(62000, TarjetaCtm.CupoActual);

            // 6 dias trabajados: sigue a la mitad
            for (int d = 7; d <= 12; d++)
            {
                CerrarDia(d, true);
                Assert.Greater(_save.creditPenaltyDays, 0);
                Assert.AreEqual(62000, TarjetaCtm.CupoActual);
            }

            // 7mo dia trabajado: vuelve a la normalidad
            CerrarDia(13, true);
            Assert.AreEqual(0, _save.creditPenaltyDays);
            Assert.AreEqual(125000, TarjetaCtm.CupoActual);
        }

        [Test]
        public void DebitoAutomatico_CobraDeAhorroAntesDeAtrasar_YSinMezclarConCaja()
        {
            _save.currentDay = 1;
            Assert.IsTrue(TarjetaCtm.Pedir(100000, 3, out _)); // cuota = 35000
            _caja.SpendCoins(_caja.Coins - 20000); // caja 20000 (< 10000 + 35000)
            _save.bankSavings = 40000;
            _save.bankInterestBase = 40000;

            var r1 = CerrarDia(2, true);
            Assert.AreEqual(35000, r1.cobrado);
            Assert.AreEqual(35000, r1.cobradoDebito);
            Assert.AreEqual(20000, _caja.Coins, "No toca la caja");
            Assert.AreEqual(5000, _save.bankSavings);
            Assert.AreEqual(5000, _save.bankInterestBase);
            Assert.AreEqual(0, _save.creditLoans[0].vencidas);

            // Quedan 5000 en ahorro y 20000 en caja (10000 sobre CajaIntocable): NO se mezclan para juntar 35000
            var r2 = CerrarDia(3, true);
            Assert.AreEqual(0, r2.cobrado);
            Assert.AreEqual(0, r2.cobradoDebito);
            Assert.AreEqual(20000, _caja.Coins);
            Assert.AreEqual(5000, _save.bankSavings);
            Assert.AreEqual(1, _save.creditLoans[0].vencidas);
        }

        [Test]
        public void DiasSinClientes_NoSumanMoraNiDescuentanCastigo()
        {
            _save.currentDay = 1;
            Assert.IsTrue(TarjetaCtm.Pedir(100000, 3, out _));
            _caja.SpendCoins(_caja.Coins);
            CerrarDia(2, true); // 1 dia mora
            _save.creditPenaltyDays = 5;

            var sinClientes = CerrarDia(3, false);
            Assert.AreEqual(0, sinClientes.cobrado);
            Assert.AreEqual(1, _save.creditLoans[0].diasMora);
            Assert.AreEqual(5, _save.creditPenaltyDays);
        }

        [Test]
        public void PartidaVieja_SinCamposNuevosONegativos_SeLimpiaSinFallar()
        {
            _save.creditPenaltyDays = -3;
            _save.creditLoans = new List<CreditLoanSaveEntry>
            {
                new CreditLoanSaveEntry
                {
                    capital = 20000,
                    cuotas = 3,
                    diasMora = -4,
                    recargoAcumulado = -100
                }
            };
            Assert.AreEqual(0, TarjetaCtm.NivelMora);
            Assert.AreEqual(0, _save.creditPenaltyDays);
            Assert.AreEqual(0, _save.creditLoans[0].diasMora);
            Assert.AreEqual(0, _save.creditLoans[0].recargoAcumulado);
        }

        [Test]
        public void PagarAtrasoYPagarTodo_ConDebito_NoTocanCaja()
        {
            _save.currentDay = 1;
            Assert.IsTrue(TarjetaCtm.Pedir(100000, 3, out _));
            _caja.SpendCoins(_caja.Coins);
            CerrarDia(2, true); // vencidas = 1, atraso = 36750

            _save.bankSavings = 200000;
            _save.bankInterestBase = 200000;
            int atraso = TarjetaCtm.MontoAtraso(0);
            Assert.IsTrue(TarjetaCtm.PagarAtraso(0, true));
            Assert.AreEqual(0, _caja.Coins);
            Assert.AreEqual(200000 - atraso, BancoAhorro.Saldo);

            int todo = TarjetaCtm.MontoPagarTodo(0);
            Assert.IsTrue(TarjetaCtm.PagarTodo(0, true));
            Assert.AreEqual(0, _caja.Coins);
            Assert.AreEqual(200000 - atraso - todo, BancoAhorro.Saldo);
            Assert.AreEqual(0, TarjetaCtm.CantidadPrestamos);
        }

        [Test]
        public void TipoDeTarjeta_ReparteCercaDe60Y40YEsDeterminista()
        {
            int debito = 0;
            int ctm = 0;
            for (int i = 1; i <= 1000; i++)
            {
                var r = new ReceiptSaveEntry { number = i, card = true };
                string tipo1 = RestaurantPayments.TipoDeTarjeta(r);
                string tipo2 = RestaurantPayments.TipoDeTarjeta(r);
                Assert.AreEqual(tipo1, tipo2, "Siempre igual para la misma boleta");
                if (tipo1 == "Débito") debito++;
                else if (tipo1 == "CTM") ctm++;
                else Assert.Fail("Tipo inesperado: " + tipo1);
            }
            Assert.AreEqual(1000, debito + ctm);
            Assert.GreaterOrEqual(debito, 550);
            Assert.LessOrEqual(debito, 650);
            Assert.GreaterOrEqual(ctm, 350);
            Assert.LessOrEqual(ctm, 450);
        }
    }
}
#endif
