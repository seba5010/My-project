using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using VillaDelChef.Social;
using VillaDelChef.UI;

namespace VillaDelChef.Core.Editor
{
    /// <summary>
    /// Pruebas EditMode de transferencias de plata entre amigos: límites locales,
    /// marcas de aplicación única, intención reintentable con el mismo
    /// client_id y la ventana sin servidor. Usa solo miembros públicos.
    /// </summary>
    public class TransferenciasBancoEditModeTests
    {
        private GameObject _clienteGo;
        private SocialClient _cliente;
        private GameObject _phoneGo;
        private Func<string> _urlOriginal;
        private bool _teniaIntencion;
        private string _intencionOriginal = "";
        private bool _teniaAplicadas;
        private string _aplicadasOriginal = "";

        [SetUp]
        public void Preparar()
        {
            _urlOriginal = SocialClient.ResolveUrlBase;
            _teniaIntencion = PlayerPrefs.HasKey(SocialClient.ClaveIntencionTransferencia);
            _intencionOriginal = PlayerPrefs.GetString(SocialClient.ClaveIntencionTransferencia, "");
            _teniaAplicadas = PlayerPrefs.HasKey(SocialClient.ClaveAplicadasTransferencias);
            _aplicadasOriginal = PlayerPrefs.GetString(SocialClient.ClaveAplicadasTransferencias, "");
            PlayerPrefs.DeleteKey(SocialClient.ClaveIntencionTransferencia);
            PlayerPrefs.DeleteKey(SocialClient.ClaveAplicadasTransferencias);
            PlayerPrefs.Save();

            _clienteGo = new GameObject("SocialClient_TransferenciasTest");
            _cliente = _clienteGo.AddComponent<SocialClient>();
            Assert.AreSame(_cliente, SocialClient.Instance);
        }

        [TearDown]
        public void Limpiar()
        {
            SocialClient.ResolveUrlBase = _urlOriginal;
            if (_phoneGo != null) UnityEngine.Object.DestroyImmediate(_phoneGo);
            if (_clienteGo != null) UnityEngine.Object.DestroyImmediate(_clienteGo);

            if (_teniaIntencion) PlayerPrefs.SetString(SocialClient.ClaveIntencionTransferencia, _intencionOriginal);
            else PlayerPrefs.DeleteKey(SocialClient.ClaveIntencionTransferencia);
            if (_teniaAplicadas) PlayerPrefs.SetString(SocialClient.ClaveAplicadasTransferencias, _aplicadasOriginal);
            else PlayerPrefs.DeleteKey(SocialClient.ClaveAplicadasTransferencias);
            PlayerPrefs.Save();
        }

        private PhoneUIController CrearTelefonoPrueba()
        {
            PhoneUIController existente = PhoneUIController.Instance;
            if (existente != null) return existente;
            _phoneGo = new GameObject("PhoneUIController_TransferenciasTest");
            return _phoneGo.AddComponent<PhoneUIController>();
        }

        [Test]
        public void ValidarEnvioLocal_AplicaNivelMontosTopeYSaldoMinimo()
        {
            Assert.AreEqual("", SocialClient.ValidarEnvioLocal(5, 20000, 10000, 0));
            Assert.AreEqual("", SocialClient.ValidarEnvioLocal(9, 11000, 1000, 99000));
            StringAssert.Contains("nivel 5", SocialClient.ValidarEnvioLocal(4, 100000, 10000, 0));
            StringAssert.Contains("$1.000", SocialClient.ValidarEnvioLocal(6, 100000, 999, 0));
            StringAssert.Contains("$50.000", SocialClient.ValidarEnvioLocal(6, 100000, 50001, 0));
            StringAssert.Contains("$100.000", SocialClient.ValidarEnvioLocal(6, 200000, 1000, 100000));
            StringAssert.Contains("$10.000", SocialClient.ValidarEnvioLocal(6, 10999, 1000, 0));
        }

        [Test]
        public void MarcasAplicadas_SoloUnaVezPorTipo()
        {
            Assert.IsTrue(SocialClient.MarcarTransferenciaAplicada("cid-marca", "debito"));
            Assert.IsTrue(SocialClient.YaAplicoTransferencia("cid-marca", "debito"));
            Assert.IsFalse(SocialClient.MarcarTransferenciaAplicada("cid-marca", "debito"));
            // Cobrar y devolver son movimientos distintos de descontar el envío.
            Assert.IsTrue(SocialClient.MarcarTransferenciaAplicada("cid-marca", "credito"));
            Assert.IsTrue(SocialClient.MarcarTransferenciaAplicada("cid-marca", "devolucion"));
            Assert.IsFalse(SocialClient.YaAplicoTransferencia("cid-otro", "debito"));
        }

        [Test]
        public void IntencionPendiente_SeGuardaLeeYSeLimpiaConSuId()
        {
            _cliente.GuardarIntencionTransferencia("cid-intento", 42, 7000);
            Assert.IsTrue(_cliente.LeerIntencionTransferencia(out string cid, out long destino, out int monto));
            Assert.AreEqual(("cid-intento", 42L, 7000), (cid, destino, monto));

            Assert.IsFalse(_cliente.LimpiarIntencionTransferencia("otro-id"));
            Assert.IsTrue(_cliente.LeerIntencionTransferencia(out _, out _, out _));
            Assert.IsTrue(_cliente.LimpiarIntencionTransferencia("cid-intento"));
            Assert.IsFalse(_cliente.LeerIntencionTransferencia(out _, out _, out _));
        }

        [Test]
        public void EnviarDosVeces_ReusaElMismoClientIdYConfirmaUnaIntencion()
        {
            SocialClient.ResolveUrlBase = () => "https://prueba.local";
            var cuerpos = new List<string>();
            _cliente.EnviarHttpOverride = (metodo, ruta, cuerpo) =>
            {
                cuerpos.Add(cuerpo ?? "");
                string json = "{\"id\":7,\"from_user_id\":99,\"to_user_id\":2,\"from_name\":\"Yo\",\"to_name\":\"Ana\",\"amount\":5000,\"estado\":\"pendiente\",\"client_id\":\"cid-reintento\",\"created_at\":\"\",\"resolved_at\":\"\"}";
                return Task.FromResult(new SocialHttpResult<string> { Ok = true, StatusCode = 201, Data = json });
            };

            _cliente.GuardarIntencionTransferencia("cid-reintento", 2, 5000);
            var r1 = _cliente.EnviarTransferenciaAsync(2, 5000, "cid-reintento").GetAwaiter().GetResult();
            var r2 = _cliente.EnviarTransferenciaAsync(2, 5000, "cid-reintento").GetAwaiter().GetResult();

            Assert.IsTrue(r1.Ok);
            Assert.IsTrue(r2.Ok);
            Assert.AreEqual(7, r2.Data.id);
            Assert.AreEqual(2, cuerpos.Count);
            StringAssert.Contains("cid-reintento", cuerpos[0]);
            StringAssert.Contains("cid-reintento", cuerpos[1]);
            // En EditMode no hay EconomyManager: el descuento local no se aplica
            // y la intención queda guardada, lista para reintentar con el mismo id.
            Assert.IsTrue(_cliente.LeerIntencionTransferencia(out string cidFinal, out _, out _));
            Assert.AreEqual("cid-reintento", cidFinal);
        }

        [Test]
        public void AvisoTransferenciaEntrante_LevantaEventoYGuardaEnCache()
        {
            SocialClient.ResolveUrlBase = () => "https://prueba.local";
            _cliente.EnviarHttpOverride = (metodo, ruta, cuerpo) =>
            {
                if (ruta == "me")
                    return Task.FromResult(new SocialHttpResult<string>
                    {
                        Ok = true,
                        StatusCode = 200,
                        Data = "{\"user_id\":99,\"name\":\"Yo\",\"character_id\":\"\",\"level\":6,\"wins\":0,\"losses\":0,\"online\":false,\"unread\":0,\"last_message\":null,\"code\":\"\",\"accept_requests\":true}"
                    });
                if (ruta == "transfers/5/receive")
                    return Task.FromResult(new SocialHttpResult<string>
                    {
                        Ok = true,
                        StatusCode = 200,
                        Data = "{\"transfer\":{\"id\":5,\"from_user_id\":2,\"to_user_id\":99,\"from_name\":\"Ana\",\"to_name\":\"Yo\",\"amount\":5000,\"estado\":\"recibida\",\"client_id\":\"cid-aviso\",\"created_at\":\"\",\"resolved_at\":\"\"},\"acreditado\":true}"
                    });
                return Task.FromResult(new SocialHttpResult<string> { Ok = true, StatusCode = 204, Data = "" });
            };

            var perfil = _cliente.CargarPerfilAsync().GetAwaiter().GetResult();
            Assert.IsTrue(perfil.Ok);

            SocialTransferencia recibida = null;
            _cliente.TransferenciaRecibida += t => recibida = t;
            _cliente.ProcesarMensajeWs("{\"t\":\"transfer\",\"transfer\":{\"id\":5,\"from_user_id\":2,\"to_user_id\":99,\"from_name\":\"Ana\",\"to_name\":\"Yo\",\"amount\":5000,\"estado\":\"pendiente\",\"client_id\":\"cid-aviso\",\"created_at\":\"\",\"resolved_at\":\"\"}}");

            Assert.IsNotNull(recibida);
            Assert.AreEqual(5, recibida.id);
            Assert.AreEqual(1, _cliente.Transferencias.Count);
            Assert.AreEqual("pendiente", recibida.estado, "El aviso llega antes de cobrar.");
            Assert.AreEqual("recibida", _cliente.Transferencias[0].estado, "Se cobra sola al llegar el aviso.");
        }

        [Test]
        public void VentanaSinServidor_MuestraAvisoSinRomperElTelefono()
        {
            SocialClient.ResolveUrlBase = () => "";
            PhoneUIController telefono = CrearTelefonoPrueba();
            Assert.DoesNotThrow(() => telefono.ShowTransferencias());
        }
    }
}
