#if UNITY_EDITOR
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>Cuenta de ahorro del Banco Patito.</summary>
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
            try
            {
                if (_host != null) Object.DestroyImmediate(_host);
            }
            finally
            {
                var canvases = Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include);
                for (int i = 0; i < canvases.Length; i++)
                {
                    if (canvases[i] != null && canvases[i].name == "PhoneCanvas_Root")
                        Object.DestroyImmediate(canvases[i].gameObject);
                }
                _scope.Dispose();
            }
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

        [Test]
        public void PagarConDebito_DescuentaAhorroYAjustaBaseSinTocarCaja()
        {
            BancoAhorro.Guardar(50000);
            CerrarDia(1); // bankInterestBase = 50000
            int cajaAntes = _caja.Coins;

            Assert.IsFalse(BancoAhorro.PagarConDebito(0, "Cero"));
            Assert.IsFalse(BancoAhorro.PagarConDebito(-100, "Negativo"));
            Assert.IsFalse(BancoAhorro.PagarConDebito(50001, "No alcanza"));
            Assert.AreEqual(50000, BancoAhorro.Saldo);

            Assert.IsTrue(BancoAhorro.PagarConDebito(15000, "Compra de prueba"));
            Assert.AreEqual(35000, BancoAhorro.Saldo);
            Assert.AreEqual(35000, _save.bankInterestBase);
            Assert.AreEqual(cajaAntes, _caja.Coins);
            Assert.AreEqual("Compra de prueba", _save.bankMovements[0].label);
            Assert.AreEqual(-15000, _save.bankMovements[0].amount);
        }

        [Test]
        public void CuentasDelMes_PagarConDebito_DescuentaAhorroYLimpiaBoleta()
        {
            _save.tutorialCompleted = true;
            BancoAhorro.Guardar(50000);
            for (int d = 1; d <= 7; d++)
            {
                _save.receipts.Insert(0, new ReceiptSaveEntry { day = d });
                CuentasDelMes.CerrarDia();
            }
            int deuda = CuentasDelMes.Total;
            Assert.Greater(deuda, 0);
            int cajaAntes = _caja.Coins;

            Assert.IsTrue(CuentasDelMes.Pagar(true));
            Assert.AreEqual(50000 - deuda, BancoAhorro.Saldo);
            Assert.AreEqual(cajaAntes, _caja.Coins);
            Assert.AreEqual(0, CuentasDelMes.Total);
        }

        [Test]
        public void UI_AhorroEnBanco_AltoExactoTextoIzquierdaYPlaceholderCentrado()
        {
            var phone = _host.AddComponent<PhoneUIController>();
            phone.ShowBank();

            var sc = typeof(PhoneUIController)
                .GetField("screenContent", BindingFlags.Instance | BindingFlags.NonPublic)
                ?.GetValue(phone) as RectTransform;
            Assert.IsNotNull(sc);

            var savingsCard = sc.Find("BankSavings") as RectTransform;
            Assert.IsNotNull(savingsCard);
            // El teléfono está cerrado en EditMode. LayoutUtility omite sus componentes inactivos.
            var layout = savingsCard.GetComponent<LayoutElement>();
            Assert.AreEqual(388f, layout.minHeight, 0.01f);
            Assert.AreEqual(-1f, layout.preferredHeight, "La tarjeta debe crecer con el contenido.");

            var vlg = savingsCard.GetComponent<VerticalLayoutGroup>();
            Assert.IsNotNull(vlg);
            Assert.AreEqual(14, vlg.padding.bottom);

            bool hasTienesGuardado = false;
            Text notaDebito = null;
            foreach (var txt in savingsCard.GetComponentsInChildren<Text>(true))
            {
                if (txt.text == "Tienes guardado") hasTienesGuardado = true;
                if (txt.text == "Débito: tu plata. CTM: plata prestada.") notaDebito = txt;
            }
            Assert.IsTrue(hasTienesGuardado);
            Assert.IsNotNull(notaDebito);
            Assert.AreEqual(TextAnchor.MiddleLeft, notaDebito.alignment);

            var bankAmount = sc.Find("BankAmount");
            Assert.IsNotNull(bankAmount);
            var input = bankAmount.GetComponentInChildren<InputField>(true);
            Assert.IsNotNull(input);
            var ph = input.placeholder as Text;
            Assert.IsNotNull(ph);
            Assert.AreEqual(TextAnchor.MiddleCenter, ph.alignment);
            Assert.AreEqual(input.textComponent.fontSize, ph.fontSize);
        }
    }
}
#endif
