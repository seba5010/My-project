using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Network.Transport;
using VillaDelChef.Social;
using VillaDelChef.UI;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.Core.Editor
{
    /// <summary>Amigos dentro del multijugador: panel, confirmaciones, invitaciones y rival.</summary>
    public class AmigosMultijugadorEditModeTests
    {
        private Func<string> _url;
        private Func<double> _reloj;
        private double _ahora;
        private GameObject _clienteGo;
        private GameObject _ventana;
        private SocialClient _cliente;
        private bool _habiaEventSystem;
        private readonly List<string> _pedidos = new List<string>();

        [SetUp]
        public void Preparar()
        {
            _url = SocialClient.ResolveUrlBase;
            _reloj = EsperaServidor.Reloj;
            _ahora = 1000d;
            EsperaServidor.Reloj = () => _ahora;
            _habiaEventSystem = UnityEngine.Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include) != null;
            SocialClient.ResolveUrlBase = () => "https://prueba.local";
            _clienteGo = new GameObject("SocialClient_Test");
            _cliente = _clienteGo.AddComponent<SocialClient>();
            Assert.AreSame(_cliente, SocialClient.Instance);
            _pedidos.Clear();
            _cliente.EnviarHttpOverride = Responder;
            _ventana = new GameObject("Ventana", typeof(RectTransform));
        }

        [TearDown]
        public void Limpiar()
        {
            if (DialogoSocial.Abierto) DialogoSocial.Activo.Cancelar();
            if (AmigosPanelUI.Abierto) AmigosPanelUI.Activo.Cerrar();
            SocialClient.ResolveUrlBase = _url;
            EsperaServidor.Reloj = _reloj;
            EsperaServidor.Reiniciar();
            UnityEngine.Object.DestroyImmediate(_ventana);
            UnityEngine.Object.DestroyImmediate(_clienteGo);
            EscapeRouter.ResetForTests();
            if (!_habiaEventSystem)
            {
                var es = UnityEngine.Object.FindAnyObjectByType<EventSystem>(FindObjectsInactive.Include);
                if (es != null) UnityEngine.Object.DestroyImmediate(es.gameObject);
            }
        }

        private Task<SocialHttpResult<string>> Responder(string metodo, string ruta, string cuerpo)
        {
            _pedidos.Add(metodo + " " + ruta);
            string json = "";
            if (ruta == "me") json = "{\"user_id\":1,\"code\":\"ABCD2345\"}";
            else if (ruta == "friends") json = "{\"friends\":[{\"user_id\":2,\"name\":\"Beto\",\"online\":true}],\"incoming\":[],\"outgoing\":[]}";
            else if (ruta == "recent") json = "{\"recent\":[{\"user_id\":3,\"name\":\"Carla\",\"relacion\":\"ninguna\"}]}";
            else if (ruta == "blocks" && metodo == "GET") json = "{\"blocks\":[{\"user_id\":4,\"name\":\"Dani\"}]}";
            return Task.FromResult(new SocialHttpResult<string> { Ok = true, StatusCode = 200, Data = json });
        }

        private static Button Buscar(Transform raiz, string nombre)
        {
            foreach (var b in raiz.GetComponentsInChildren<Button>(true))
                if (b.name == nombre) return b;
            return null;
        }

        [Test]
        public void Panel_MuestraCodigoYLasTresPestanas()
        {
            var panel = AmigosPanelUI.Abrir(_ventana.transform);

            Assert.IsNotNull(Buscar(panel.transform, "CopiarBtn"));
            Assert.IsNotNull(Buscar(panel.transform, "EliminarBtn"));
            Assert.IsNotNull(Buscar(panel.transform, "BloquearBtn"));
            Assert.IsNull(Buscar(panel.transform, "InvitarBtn"), "Sin sala por internet no se invita.");
            panel.Elegir(AmigosPanelUI.Pestana.Recientes);
            Assert.IsNotNull(Buscar(panel.transform, "AgregarBtn"));
            panel.Elegir(AmigosPanelUI.Pestana.Bloqueados);
            Assert.IsNotNull(Buscar(panel.transform, "DesbloquearBtn"));
        }

        [Test]
        public void Panel_SinServidor_ExplicaYDejaReintentar()
        {
            SocialClient.ResolveUrlBase = () => "";
            var panel = AmigosPanelUI.Abrir(_ventana.transform);

            Assert.IsNotNull(Buscar(panel.transform, "ReintentarBtn"));
            Assert.IsEmpty(_pedidos);
        }

        [Test]
        public void Eliminar_PideConfirmacionAntes()
        {
            var panel = AmigosPanelUI.Abrir(_ventana.transform);

            Buscar(panel.transform, "EliminarBtn").onClick.Invoke();

            Assert.IsTrue(DialogoSocial.Abierto);
            CollectionAssert.DoesNotContain(_pedidos, "DELETE friends/2");
            DialogoSocial.Activo.Aceptar();
            CollectionAssert.Contains(_pedidos, "DELETE friends/2");
            Assert.IsFalse(DialogoSocial.Abierto);
        }

        [Test]
        public void Invitacion_VenceALosSesentaSegundos()
        {
            _cliente.ProcesarMensajeWs("{\"t\":\"invite\",\"user_id\":2,\"name\":\"Beto\",\"room\":\"ABC234\",\"mode\":\"Coop\"}");

            Assert.AreEqual("ABC234", _cliente.InvitacionVigente.Room);
            _ahora += SocialClient.SegundosInvitacion - 1f;
            Assert.IsNotNull(_cliente.InvitacionVigente);
            _ahora += 2f;
            Assert.IsNull(_cliente.InvitacionVigente);
        }

        [Test]
        public void Invitacion_EsperaMientrasHayPartida()
        {
            Assert.IsTrue(AvisoSocialUI.DebeRetenerInvitacion(false, true, false));
            Assert.IsTrue(AvisoSocialUI.DebeRetenerInvitacion(true, false, false));
            Assert.IsFalse(AvisoSocialUI.DebeRetenerInvitacion(false, false, false));
        }

        [Test]
        public void Bloquear_QuitaRecienteEInvitacion()
        {
            _ = _cliente.CargarRecientesAsync();
            _cliente.ProcesarMensajeWs("{\"t\":\"invite\",\"user_id\":3,\"room\":\"ABC234\",\"mode\":\"Coop\"}");

            _ = _cliente.BloquearUsuarioAsync(3);

            Assert.IsEmpty(_cliente.Recientes);
            Assert.IsNull(_cliente.InvitacionVigente);
        }

        [Test]
        public void Rival_YaAmigo_NoOfreceAgregar_YPorWifiNoHayBotones()
        {
            Assert.IsNull(RivalSocialUI.Crear(_ventana.transform, Vector2.zero, 0, "Beto"));

            var ui = RivalSocialUI.Crear(_ventana.transform, Vector2.zero, 2, "Beto");

            Assert.IsFalse(Buscar(ui.transform, "AgregarAmigoBtn").gameObject.activeSelf);
            Assert.IsTrue(Buscar(ui.transform, "BloquearRivalBtn").gameObject.activeSelf);
        }
    }
}
