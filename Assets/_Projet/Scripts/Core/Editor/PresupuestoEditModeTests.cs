#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Core;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>Pruebas EditMode de Presupuesto, meta de ahorro y bloque LO QUE VIENE.</summary>
    public class PresupuestoEditModeTests
    {
        private EditModeStaticScope _scope;
        private GameObject _host;
        private SaveData _save;
        private EconomyManager _caja;
        private ExpansionManager _expansions;
        private readonly List<ExpansionSO> _createdExpansions = new List<ExpansionSO>();

        [SetUp]
        public void SetUp()
        {
            _scope = new EditModeStaticScope(typeof(SaveManager), typeof(EconomyManager), typeof(ExpansionManager));
            _host = new GameObject("PresupuestoTest");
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

            _expansions = _host.AddComponent<ExpansionManager>();
            SetExpansionInstance(_expansions);
        }

        [TearDown]
        public void TearDown()
        {
            try
            {
                for (int i = 0; i < _createdExpansions.Count; i++)
                {
                    if (_createdExpansions[i] != null) UnityEngine.Object.DestroyImmediate(_createdExpansions[i]);
                }
                _createdExpansions.Clear();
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

        private static void SetExpansionInstance(ExpansionManager instance)
        {
            PropertyInfo prop = typeof(ExpansionManager).GetProperty("Instance", BindingFlags.Static | BindingFlags.Public);
            if (prop != null && prop.SetMethod != null) prop.SetValue(null, instance);
            FieldInfo backing = typeof(ExpansionManager).GetField("<Instance>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic);
            if (backing != null) backing.SetValue(null, instance);
        }

        private ExpansionSO CrearExpansion(string id, string nombre, int costo, bool desbloqueada = false)
        {
            var exp = ScriptableObject.CreateInstance<ExpansionSO>();
            exp.expansionID = id;
            exp.displayName = nombre;
            exp.costGold = costo;
            _createdExpansions.Add(exp);

            FieldInfo listField = typeof(ExpansionManager).GetField("allExpansions", BindingFlags.Instance | BindingFlags.NonPublic);
            var list = listField?.GetValue(_expansions) as List<ExpansionSO>;
            list?.Add(exp);

            if (desbloqueada)
            {
                FieldInfo setField = typeof(ExpansionManager).GetField("unlockedIDs", BindingFlags.Instance | BindingFlags.NonPublic);
                var set = setField?.GetValue(_expansions) as HashSet<string>;
                set?.Add(id);
            }
            return exp;
        }

        [TestCase(0, 3000, 3000)]
        [TestCase(3, 3000, 7000)]
        [TestCase(6, 6000, 7000)]
        public void EstimadoProximaBoleta_ProyectaSegunDiasPasados(int diasPasados, int gastado, int esperado)
        {
            _save.utilityBills.emitidas = 2;
            _save.utilityBills.diasContados = diasPasados;
            CuentasDelMes.Anotar(GastoDeCasa.CocinaGas, gastado);
            Assert.AreEqual(esperado, Presupuesto.EstimadoProximaBoleta);
        }

        [Test]
        public void EstimadoProximaBoleta_PrimeraBoletaVaAMitadYRedondeadoA10()
        {
            _save.utilityBills.diasContados = 3;
            CuentasDelMes.Anotar(GastoDeCasa.CocinaGas, 3000); // proyectado 7000

            _save.utilityBills.emitidas = 0; // ProximaEsLaPrimera == true
            Assert.AreEqual(3500, Presupuesto.EstimadoProximaBoleta);

            _save.utilityBills.emitidas = 1; // ya salió la primera, la que viene sale completa
            Assert.AreEqual(7000, Presupuesto.EstimadoProximaBoleta);
        }

        [Test]
        public void EstimadoProximaBoleta_ConDiaEnCursoSumaUnoConTopeDeDiasPorBoleta()
        {
            _save.utilityBills.emitidas = 2;
            _save.utilityBills.ultimoDia = 3;
            _save.utilityBills.diasContados = 3;
            CuentasDelMes.Anotar(GastoDeCasa.CocinaGas, 3000);
            Assert.IsFalse(CuentasDelMes.HayDiaEnCurso);
            Assert.AreEqual(7000, Presupuesto.EstimadoProximaBoleta);

            _save.receipts = new List<ReceiptSaveEntry> { new ReceiptSaveEntry { day = 4 } };
            CuentasDelMes.Anotar(GastoDeCasa.CocinaGas, 1000); // total 4000 en 4 días (3 cerrados + 1 en curso)
            Assert.IsTrue(CuentasDelMes.HayDiaEnCurso);
            Assert.AreEqual(7000, Presupuesto.EstimadoProximaBoleta);

            // Tope de DiasPorBoleta cuando ya van 7 días cerrados y hay día en curso
            _save.utilityBills.diasContados = CuentasDelMes.DiasPorBoleta;
            Assert.AreEqual(4000, Presupuesto.EstimadoProximaBoleta);
        }

        [Test]
        public void CuotasProximos7Dias_Suma3_6_12YAtrasoSinPasarseNiContarDoble()
        {
            _save.currentDay = 1;
            Assert.IsTrue(TarjetaCtm.Pedir(10000, 3, out _));  // total 10500 (3 cuotas de 3500)
            Assert.IsTrue(TarjetaCtm.Pedir(20000, 6, out _));  // total 22000 (6 cuotas)
            Assert.IsTrue(TarjetaCtm.Pedir(30000, 12, out _)); // total 35400 (7 cuotas próximas)

            long esperado = 10500 + 22000;
            for (int k = 1; k <= 7; k++)
                esperado += TarjetaCtm.CuotaNumero(_save.creditLoans[2], k);

            Assert.AreEqual((int)esperado, Presupuesto.CuotasProximos7Dias);

            // Simular 1 cuota vencida con recargo en el préstamo de 3 cuotas
            _save.creditLoans[0].vencidas = 1;
            _save.creditLoans[0].recargo = 180;
            Assert.AreEqual((int)(esperado + 180), Presupuesto.CuotasProximos7Dias);
        }

        [Test]
        public void LibreParaGastar_NuncaNegativoYNoIncluyeAhorro()
        {
            _save.bankSavings = 500000;
            _save.utilityBills.porPagar = new List<int> { 150000 };
            _caja.SpendCoins(_caja.Coins);
            _caja.SettleDeferredIncome(40000);

            Assert.AreEqual(0, Presupuesto.LibreParaGastar);

            _caja.SettleDeferredIncome(200000); // caja = 240000, comprometido = 150000
            Assert.AreEqual(90000, Presupuesto.LibreParaGastar);
        }

        [Test]
        public void MetaDeAhorro_PorDefectoMasBarata_CambiaConVuelta_YSeAdaptaAlComprar()
        {
            var eCara = CrearExpansion("exp_cara", "Mercado", 500000);
            var eBarata = CrearExpansion("exp_barata", "Huerto", 150000);
            var eMedia = CrearExpansion("exp_media", "Terraza", 300000);

            Assert.AreEqual("exp_barata", Presupuesto.MetaActual.expansionID);

            Presupuesto.MetaSiguiente();
            Assert.AreEqual("exp_media", Presupuesto.MetaActual.expansionID);

            Presupuesto.MetaSiguiente();
            Assert.AreEqual("exp_cara", Presupuesto.MetaActual.expansionID);

            Presupuesto.MetaSiguiente();
            Assert.AreEqual("exp_barata", Presupuesto.MetaActual.expansionID, "Debe dar la vuelta");

            // Si la meta elegida ya se compró, vuelve a la más barata pendiente
            _save.savingsGoalId = "exp_barata";
            _expansions.ApplyExpansion(eBarata, false);
            Assert.AreEqual("exp_media", Presupuesto.MetaActual.expansionID);

            // Si el id no existe, cae a la más barata pendiente
            _save.savingsGoalId = "id_inexistente";
            Assert.AreEqual("exp_media", Presupuesto.MetaActual.expansionID);

            // Si todas están compradas, no hay meta
            _expansions.ApplyExpansion(eMedia, false);
            _expansions.ApplyExpansion(eCara, false);
            Assert.IsNull(Presupuesto.MetaActual);
            Assert.AreEqual(0f, Presupuesto.ProgresoMeta);
            Assert.AreEqual(0, Presupuesto.FaltaParaMeta);
        }

        [Test]
        public void ProgresoYFaltaParaMeta_UsaLibreMasAhorro()
        {
            CrearExpansion("exp_huerto", "Huerto", 200000);
            _save.bankSavings = 50000;
            // caja = 100000, comprometido = 0 -> libre = 100000, total disponible = 150000
            Assert.AreEqual(0.75f, Presupuesto.ProgresoMeta, 0.001f);
            Assert.AreEqual(50000, Presupuesto.FaltaParaMeta);
        }

        [Test]
        public void Consejo_PrioridadCompletaDeLosSeisCasos()
        {
            CrearExpansion("exp_huerto", "Huerto", 50000);

            // 1. Atraso CTM
            Assert.IsTrue(TarjetaCtm.Pedir(10000, 3, out _));
            _save.creditLoans[0].vencidas = 1;
            Assert.AreEqual("Primero ponte al día con la CTM, que cada día sale más caro.", Presupuesto.Consejo());

            // 2. Boleta sin pagar
            _save.creditLoans.Clear();
            _save.utilityBills.porPagar = new List<int> { 5000 };
            Assert.AreEqual("Tienes la boleta de luz, agua y gas sin pagar.", Presupuesto.Consejo());

            // 3. Comprometido > caja
            _save.utilityBills.porPagar.Clear();
            _save.utilityBills.diasContados = 1;
            CuentasDelMes.Anotar(GastoDeCasa.CocinaGas, 60000); // primera boleta a mitad: estimado 210000 > caja 110000
            Assert.AreEqual("Ojo: lo que viene es más que lo que tienes en la caja.", Presupuesto.Consejo());

            // 4. Meta alcanzada
            _save.utilityBills.uso.Clear();
            _save.utilityBills.diasContados = 0; // faltan 7 días, caja = 110000 >= meta 50000
            Assert.AreEqual("Ya te alcanza para tu meta y para pagar las cuentas.", Presupuesto.Consejo());

            // 5. Faltan 2 días o 1 día
            _save.utilityBills.diasContados = 5; // faltan 2 días
            _caja.SpendCoins(_caja.Coins - 20000); // < meta 50000
            Assert.AreEqual("La boleta llega en 2 días. No te gastes todo.", Presupuesto.Consejo());

            _save.utilityBills.diasContados = 6; // falta 1 día
            Assert.AreEqual("La boleta llega mañana. No te gastes todo.", Presupuesto.Consejo());

            // 6. Todo bien
            _save.utilityBills.diasContados = 2; // faltan 5 días
            Assert.AreEqual("Vas bien. Guarda un poco cada día para tu meta.", Presupuesto.Consejo());
        }

        [Test]
        public void Consejo_SinMeta_DevuelveMensajeSinMencionarMeta()
        {
            var exp = CrearExpansion("exp_unica", "Huerto", 50000);
            _expansions.ApplyExpansion(exp, false);
            _save.utilityBills.diasContados = 2; // faltan 5 días

            Assert.IsNull(Presupuesto.MetaActual);
            Assert.AreEqual("Vas bien. Guarda un poco cada día.", Presupuesto.Consejo());
        }

        [Test]
        public void PartidaViejaYSinManagers_SonNullSafe()
        {
            _save.savingsGoalId = null;
            _save.utilityBills = null;
            _save.creditLoans = null;
            CrearExpansion("exp_1", "Huerto", 100000);

            Assert.AreEqual(0, Presupuesto.EstimadoProximaBoleta);
            Assert.AreEqual(0, Presupuesto.CuotasProximos7Dias);
            Assert.AreEqual("exp_1", Presupuesto.MetaActual.expansionID);

            var saveMgr = _host.GetComponent<KitchenTestSaveManager>();
            if (saveMgr != null) UnityEngine.Object.DestroyImmediate(saveMgr);
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, null);
            Assert.AreEqual(0, Presupuesto.EstimadoProximaBoleta);
            Assert.AreEqual(0, Presupuesto.CuotasProximos7Dias);
            Assert.AreEqual(0, Presupuesto.Comprometido);
            Assert.AreEqual(0, Presupuesto.LibreParaGastar);
            Assert.IsNull(Presupuesto.MetaActual);
            Assert.AreEqual(string.Empty, Presupuesto.Consejo());
        }

        [Test]
        public void MontosEnormes_NoSeDesbordan()
        {
            _save.utilityBills.diasContados = 1;
            _save.utilityBills.uso = new List<int> { int.MaxValue };
            Assert.Greater(Presupuesto.EstimadoProximaBoleta, 0);
            Assert.Greater(Presupuesto.Comprometido, 0);
            Assert.GreaterOrEqual(Presupuesto.LibreParaGastar, 0);

            _save.creditLoans = new List<CreditLoanSaveEntry>
            {
                new CreditLoanSaveEntry { capital = int.MaxValue, comision = int.MaxValue, cuotas = 12 }
            };
            Assert.Greater(Presupuesto.CuotasProximos7Dias, 0);
            Assert.Greater(Presupuesto.Comprometido, 0);
        }

        [Test]
        public void UI_BancoYResumenDelDia_RespetanTutorial()
        {
            CrearExpansion("exp_huerto", "Huerto", 150000);
            CrearExpansion("exp_terraza", "Terraza", 300000);
            _save.tutorialCompleted = false;

            var phone = _host.AddComponent<PhoneUIController>();
            phone.ShowBank();
            Assert.IsNull(FindInPhone(phone, "BankPresupuesto"), "Antes del tutorial no se muestra LO QUE VIENE.");
            Assert.AreEqual(string.Empty, DaySummaryUI.FormatComingUp());

            _save.tutorialCompleted = true;
            _save.utilityBills.diasContados = 4; // faltan 3 días
            CuentasDelMes.Anotar(GastoDeCasa.CocinaGas, 2400); // estimado = 4200
            Assert.IsTrue(TarjetaCtm.Pedir(10000, 3, out _));

            phone.ShowBank();
            Assert.IsNotNull(FindInPhone(phone, "BankPresupuesto"));
            StringAssert.Contains("Viene:", DaySummaryUI.FormatComingUp());
            StringAssert.Contains("luz, agua y gas en 3 días", DaySummaryUI.FormatComingUp());
            StringAssert.Contains("cuotas CTM por", DaySummaryUI.FormatComingUp());
        }

        [Test]
        public void UI_BloquePresupuesto_BarraAhorroRecienEmpiezaYAltoSinBotonExterno()
        {
            CrearExpansion("exp_huerto", "Huerto", 150000);
            CrearExpansion("exp_terraza", "Terraza", 300000);
            _save.bankSavings = 60000;
            _caja.SpendCoins(_caja.Coins - 20000); // libre 20000 + ahorro 60000 = 80000 < 150000

            var phone = _host.AddComponent<PhoneUIController>();
            phone.ShowBank();

            var block = FindInPhone(phone, "BankPresupuesto");
            Assert.IsNotNull(block);
            Assert.IsNull(block.transform.Find("PresupuestoMetaBtnRow"), "CAMBIAR META no debe colgar del bloque.");
            Assert.IsNotNull(block.transform.Find("PresupuestoProgressBar/PresupuestoBarTrack/PresupuestoBarFill"));
            var pctTxt = block.transform.Find("PresupuestoProgressBar/PresupuestoBarPct")?.GetComponent<UnityEngine.UI.Text>();
            Assert.IsNotNull(pctTxt);
            Assert.GreaterOrEqual(pctTxt.fontSize, 14);

            bool vioRecienEmpieza = false;
            bool vioContandoAhorro = false;
            foreach (var txt in block.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                if (txt.text == "recién empieza") vioRecienEmpieza = true;
                if (txt.text.Contains("(contando tu ahorro)")) vioContandoAhorro = true;
            }
            Assert.IsTrue(vioRecienEmpieza);
            Assert.IsTrue(vioContandoAhorro);

            // Ahora alcanza sumando el ahorro (libre 100000 + ahorro 60000 >= 150000)
            _caja.SettleDeferredIncome(80000);
            phone.ShowBank();
            block = FindInPhone(phone, "BankPresupuesto");
            bool vioAlcanzaConAhorro = false;
            foreach (var txt in block.GetComponentsInChildren<UnityEngine.UI.Text>(true))
            {
                if (txt.text == "Ya te alcanza (con tu ahorro)") vioAlcanzaConAhorro = true;
            }
            Assert.IsTrue(vioAlcanzaConAhorro);
        }
    }
}
#endif
