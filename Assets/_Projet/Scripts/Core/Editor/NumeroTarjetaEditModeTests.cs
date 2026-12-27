#if UNITY_EDITOR
using System;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Economy;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.EditorTests
{
    /// <summary>Pruebas de generación, persistencia y dibujo de números de tarjeta del Banco Patito.</summary>
    public class NumeroTarjetaEditModeTests
    {
        private EditModeStaticScope _scope;
        private GameObject _host;
        private KitchenTestSaveManager _manager;
        private SaveData _save;

        [SetUp]
        public void SetUp()
        {
            _scope = new EditModeStaticScope(typeof(SaveManager), typeof(EconomyManager));
            _host = new GameObject("NumeroTarjetaTest");
            _manager = _host.AddComponent<KitchenTestSaveManager>();
            EditModeStaticScope.InstanceField(typeof(SaveManager)).SetValue(null, _manager);
            _save = _manager.CurrentSave;
            _save.tutorialCompleted = true;
            _save.level = 5;
            _save.currentDay = 1;
            var caja = _host.AddComponent<EconomyManager>();
            EditModeStaticScope.InstanceField(typeof(EconomyManager)).SetValue(null, caja);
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

        private static bool PasaLuhn(string numero)
        {
            int suma = 0;
            bool duplicar = false;
            for (int i = numero.Length - 1; i >= 0; i--)
            {
                int d = numero[i] - '0';
                if (duplicar)
                {
                    d *= 2;
                    if (d > 9) d -= 9;
                }
                suma += d;
                duplicar = !duplicar;
            }
            return suma % 10 == 0;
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

        [Test]
        public void Generar_MilNumerosConSemillaFija_EmpiezanCon5010Tienen16DigitosYNoPasanLuhn()
        {
            var azar = new System.Random(20261226);
            for (int i = 0; i < 1000; i++)
            {
                string numero = NumeroTarjeta.Generar(azar);
                Assert.AreEqual(16, numero.Length);
                StringAssert.StartsWith("5010", numero);
                Assert.IsTrue(NumeroTarjeta.EsValidoParaElJuego(numero));
                Assert.IsFalse(PasaLuhn(numero), $"El número {numero} no debe pasar Luhn");
            }
        }

        [Test]
        public void EsValidoParaElJuego_RechazaCasosInvalidos()
        {
            Assert.IsFalse(NumeroTarjeta.EsValidoParaElJuego(null));
            Assert.IsFalse(NumeroTarjeta.EsValidoParaElJuego(""));
            Assert.IsFalse(NumeroTarjeta.EsValidoParaElJuego("4010123456789012"));
            Assert.IsFalse(NumeroTarjeta.EsValidoParaElJuego("50101234"));
            Assert.IsFalse(NumeroTarjeta.EsValidoParaElJuego("501012345678901a"));
            // 5010000000000004: suma Luhn = (5*2-9)+0+(1*2)+0... + 4 = 1+2+4 = 7 (no pasa);
            // ajustamos último dígito a 7 -> 1+2+7 = 10 => pasa Luhn y debe ser rechazado.
            Assert.IsFalse(NumeroTarjeta.EsValidoParaElJuego("5010000000000007"));
        }

        [Test]
        public void DebitoYCtm_NoCambianAlVolverAPedirlosNiAlPasarPorJsonUtility()
        {
            _manager.isSaveDirty = false;
            string debito1 = NumeroTarjeta.Debito(_save);
            string ctm1 = NumeroTarjeta.Ctm(_save);

            Assert.IsTrue(_manager.isSaveDirty);
            Assert.IsTrue(NumeroTarjeta.EsValidoParaElJuego(debito1));
            Assert.IsTrue(NumeroTarjeta.EsValidoParaElJuego(ctm1));
            Assert.AreNotEqual(debito1, ctm1);

            Assert.AreEqual(debito1, NumeroTarjeta.Debito(_save));
            Assert.AreEqual(ctm1, NumeroTarjeta.Ctm(_save));

            string json = JsonUtility.ToJson(_save);
            SaveData cargada = JsonUtility.FromJson<SaveData>(json);
            Assert.AreEqual(debito1, NumeroTarjeta.Debito(cargada));
            Assert.AreEqual(ctm1, NumeroTarjeta.Ctm(cargada));
        }

        [Test]
        public void DosPartidasDistintas_DanNumerosDistintos()
        {
            var partidaA = new SaveData();
            var partidaB = new SaveData();

            Assert.AreNotEqual(NumeroTarjeta.Debito(partidaA), NumeroTarjeta.Debito(partidaB));
            Assert.AreNotEqual(NumeroTarjeta.Ctm(partidaA), NumeroTarjeta.Ctm(partidaB));
        }

        [Test]
        public void PartidaAntiguaConCamposNull_YConSaveNull_NoFallan()
        {
            _save.debitCardNumber = null;
            _save.creditCardNumber = null;

            string debito = NumeroTarjeta.Debito(_save);
            string ctm = NumeroTarjeta.Ctm(_save);

            Assert.IsTrue(NumeroTarjeta.EsValidoParaElJuego(debito));
            Assert.IsTrue(NumeroTarjeta.EsValidoParaElJuego(ctm));
            Assert.AreNotEqual(debito, ctm);

            string debitoNull = NumeroTarjeta.Debito(null);
            string ctmNull = NumeroTarjeta.Ctm(null);
            Assert.IsTrue(NumeroTarjeta.EsValidoParaElJuego(debitoNull));
            Assert.IsTrue(NumeroTarjeta.EsValidoParaElJuego(ctmNull));
        }

        [Test]
        public void DebitoYCtm_EnMismaPartidaSonDistintos_YEnGruposFormatea()
        {
            string repetido = NumeroTarjeta.Generar(new System.Random(77));
            _save.debitCardNumber = repetido;
            _save.creditCardNumber = repetido;

            string ctm = NumeroTarjeta.Ctm(_save);
            Assert.AreNotEqual(_save.debitCardNumber, ctm);
            Assert.AreEqual("5010 1234 5678 9012", NumeroTarjeta.EnGrupos("5010123456789012"));
        }

        [Test]
        public void BancoUI_Crea16DigitosPorTarjetaConUvRectCorrecto()
        {
            var phone = _host.AddComponent<PhoneUIController>();
            phone.ShowBank();

            VerificarTarjetaEnUI(FindInPhone(phone, "TarjetaCtmVisual"), _save.creditCardNumber, "UI/Phone/numeros_ctm");
            VerificarTarjetaEnUI(FindInPhone(phone, "TarjetaDebitoVisual"), _save.debitCardNumber, "UI/Phone/numeros_debito");

            // CTM apagada antes del nivel 3 también muestra su número con la misma transparencia del resto
            _save.level = 1;
            phone.ShowBank();
            GameObject ctmApagada = FindInPhone(phone, "TarjetaCtmVisual");
            Assert.IsNotNull(ctmApagada);
            CanvasGroup cg = ctmApagada.GetComponent<CanvasGroup>();
            Assert.IsNotNull(cg);
            Assert.AreEqual(0.55f, cg.alpha, 0.001f);
            VerificarTarjetaEnUI(ctmApagada, _save.creditCardNumber, "UI/Phone/numeros_ctm");
        }

        private static void VerificarTarjetaEnUI(GameObject cardVisual, string esperado, string digitsPath)
        {
            Assert.IsNotNull(cardVisual);
            Assert.IsTrue(NumeroTarjeta.EsValidoParaElJuego(esperado));
            Transform cont = cardVisual.transform.Find("TarjetaNumero");
            Assert.IsNotNull(cont);

            Texture2D tex = Resources.Load<Texture2D>(digitsPath);
            if (tex != null)
            {
                Assert.AreEqual(16, cont.childCount);
                for (int i = 0; i < 16; i++)
                {
                    RawImage raw = cont.GetChild(i).GetComponent<RawImage>();
                    Assert.IsNotNull(raw);
                    Assert.IsFalse(raw.raycastTarget);
                    int digito = esperado[i] - '0';
                    Assert.AreEqual(digito * 0.1f, raw.uvRect.x, 0.0001f);
                    Assert.AreEqual(0f, raw.uvRect.y, 0.0001f);
                    Assert.AreEqual(0.1f, raw.uvRect.width, 0.0001f);
                    Assert.AreEqual(1f, raw.uvRect.height, 0.0001f);
                }
            }
            else
            {
                Text fallback = cont.GetComponentInChildren<Text>(true);
                Assert.IsNotNull(fallback);
                Assert.AreEqual(NumeroTarjeta.EnGrupos(esperado), fallback.text);
                Assert.IsFalse(fallback.raycastTarget);
            }
        }
    }
}
#endif
