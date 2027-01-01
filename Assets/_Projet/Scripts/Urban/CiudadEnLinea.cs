using System;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Core;
using VillaDelChef.Network;
using VillaDelChef.Save;
using VillaDelChef.Social;
using VillaDelChef.UI;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.URBAN
{
    public sealed class CiudadEnLinea : MonoBehaviour
    {
        [Serializable] public class Datos
        {
            public string numero, nombre, personaje, ropa, gesto;
            public float x, y;
            public int direccion;
            public bool caminando;
        }
        [Serializable] private class Mensaje
        {
            public string t, numero, gesto, sala, personaje, ropa;
            public int direccion, seccion;
            public float x, y;
            public bool caminando;
        }
        [Serializable] private class Lote
        {
            public Datos[] jugadores;
            public string aviso, reto, nombre;
        }
        public static bool Visible
        {
            get => PlayerPrefs.GetInt("VDC_VermeCiudad", 1) == 1;
            set { PlayerPrefs.SetInt("VDC_VermeCiudad", value ? 1 : 0); PlayerPrefs.Save(); }
        }
        private readonly List<JugadorRemotoCiudad> remotos = new List<JugadorRemotoCiudad>();
        private ClientWebSocket socket;
        private CancellationTokenSource ciclo;
        private RectTransform lienzo;
        private GameObject tarjeta;
        private Datos elegido;
        private string retado;
        private float proximo, espera = 2, envio;
        private bool entrando, ocupado;
        private static readonly string[] Gestos = { "saludo", "risa", "aplauso", "corazon", "vamos", "chao" };

        private void Update()
        {
            var jugador = PlayerController.Instance;
            if (!Visible || jugador == null || !CityAccessConfig.IsCityAccessAllowed(out _) ||
                !MultijugadorAcceso.Permitido(out _) || !SocialClient.HayServidorDisponible ||
                !CiudadSecciones.EsEscenaCiudad(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name))
            {
                if (socket != null) Desconectar();
                return;
            }
            if (socket == null)
            {
                if (Time.unscaledTime < proximo) return;
                proximo = Time.unscaledTime + espera;
                var social = SocialClient.Instance;
                if (social == null) return;
                social.Conectar();
                if (!string.IsNullOrEmpty(social.PaseVigente)) _ = Conectar(social.PaseVigente);
                return;
            }
            if (socket.State != WebSocketState.Open || ocupado || Time.unscaledTime < envio) return;
            var partida = SaveManager.ExistingInstance?.CurrentSave;
            var pos = jugador.transform.position;
            var zona = CiudadSecciones.SeccionEn(pos);
            if (partida == null || zona == null) return;
            var dir = jugador.FacingDirection;
            int cara = Mathf.Abs(dir.x) > Mathf.Abs(dir.y) ? (dir.x < 0 ? 2 : 3) : (dir.y > 0 ? 1 : 0);
            Enviar(new Mensaje { t = entrando ? "entrar" : "mover", x = pos.x, y = pos.y, seccion = zona.Numero,
                personaje = partida.selectedPlayerCharacterID, ropa = partida.selectedChefOutfit == ScriptableObjects.CharacterOutfit.ChefWhite ? "blanco" : "negro",
                direccion = cara, caminando = jugador.IsMoving });
            entrando = false;
            envio = Time.unscaledTime + .21f;
        }

        private async Task Conectar(string pase)
        {
            var ws = socket = new ClientWebSocket();
            ciclo = new CancellationTokenSource();
            var token = ciclo.Token;
            try
            {
                var uri = new UriBuilder(SocialClient.ObtenerUrlBase());
                uri.Scheme = uri.Scheme == "https" ? "wss" : "ws";
                uri.Path = "/ws/ciudad/";
                ws.Options.SetRequestHeader("Authorization", "Bearer " + pase);
                ciclo.CancelAfter(10000);
                await ws.ConnectAsync(uri.Uri, token);
                if (socket != ws) return;
                ciclo.CancelAfter(Timeout.Infinite);
                entrando = true;
                var bytes = new byte[32768];
                while (socket == ws && ws.State == WebSocketState.Open)
                {
                    int n = 0;
                    WebSocketReceiveResult parte;
                    do
                    {
                        parte = await ws.ReceiveAsync(new ArraySegment<byte>(bytes,n,bytes.Length-n),token);
                        if (parte.MessageType != WebSocketMessageType.Text || n + parte.Count >= bytes.Length) return;
                        n += parte.Count;
                    } while (!parte.EndOfMessage);
                    if (socket != ws) return;
                    espera = 2;
                    var lote = JsonUtility.FromJson<Lote>(Encoding.UTF8.GetString(bytes,0,n));
                    if (lote != null) Recibir(lote);
                }
            }
            catch (Exception) { /* La ciudad local sigue disponible. */ }
            finally { if (socket == ws) Desconectar(); }
        }

        private async void Enviar(Mensaje dato)
        {
            var ws = socket;
            if (ocupado || ws == null || ws.State != WebSocketState.Open) return;
            ocupado = true;
            try
            {
                var bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(dato));
                await ws.SendAsync(new ArraySegment<byte>(bytes),WebSocketMessageType.Text,true,ciclo.Token);
            }
            catch (Exception) { if (socket == ws) Desconectar(); }
            finally { if (socket == ws) ocupado = false; }
        }

        private void Recibir(Lote lote)
        {
            if (lienzo == null)
            {
                var root = new GameObject("NombresCiudad",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
                root.transform.SetParent(transform,false);
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = 45;
                var escala = root.GetComponent<CanvasScaler>();
                escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                escala.referenceResolution = new Vector2(1280,720);
                escala.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
                lienzo = (RectTransform)root.transform;
            }
            if (!string.IsNullOrEmpty(lote.aviso)) HUDController.NotifyPlayer(lote.aviso,3);
            if (!string.IsNullOrEmpty(lote.reto))
            {
                Cerrar();
                tarjeta = new GameObject("Reto",typeof(RectTransform));
                tarjeta.transform.SetParent(lienzo,false);
                Boton(lote.nombre + " te reta. Entrar", 0, () => MultiplayerLobbyUI.Instance?.EntrarConCodigo(lote.reto));
                Boton("Ahora no", -62, Cerrar);
                return;
            }
            if (lote.jugadores == null) return;
            int cantidad = Mathf.Min(24,lote.jugadores.Length);
            for (int i=0;i<cantidad;i++)
            {
                if (i == remotos.Count)
                {
                    var go = new GameObject("ChefRemoto");
                    go.transform.SetParent(transform,false);
                    var nuevo = go.AddComponent<JugadorRemotoCiudad>();
                    nuevo.Crear(lienzo,Elegir);
                    remotos.Add(nuevo);
                }
                remotos[i].Recibir(lote.jugadores[i]);
            }
            for (int i=cantidad;i<remotos.Count;i++) remotos[i].gameObject.SetActive(false);
            if (tarjeta != null) tarjeta.transform.SetAsLastSibling();
        }

        private void Boton(string nombre, float y, Action accion)
        {
            var boton = Junta3UI.Boton("Accion",tarjeta.transform,nombre,"secondary",new Vector2(0,y),new Vector2(440,56),
                () => { Cerrar(); accion(); });
            boton.targetGraphic.raycastTarget = true;
        }
        private void Elegir(JugadorRemotoCiudad remoto)
        {
            Cerrar();
            elegido = remoto.Datos;
            tarjeta = new GameObject("AccionesCiudad",typeof(RectTransform));
            tarjeta.transform.SetParent(lienzo,false);
            Boton("Agregar a " + elegido.nombre, 130, () => Enviar(new Mensaje { t="amigo", numero=elegido.numero }));
            Boton("Retar a VS",68,Retar);
            Boton("Saludar",6,MostrarGestos);
            Boton("Bloquear",-56,() => Enviar(new Mensaje { t="bloquear", numero=elegido.numero }));
            Boton("Cerrar",-118,Cerrar);
        }
        private void MostrarGestos()
        {
            tarjeta = new GameObject("Gestos",typeof(RectTransform));
            tarjeta.transform.SetParent(lienzo,false);
            for (int i=0;i<Gestos.Length;i++)
            {
                string gesto = Gestos[i];
                Boton(gesto,186-62*i,() => Enviar(new Mensaje { t="gesto", gesto=gesto }));
            }
            Boton("Cerrar",-186,Cerrar);
        }
        private void Retar()
        {
            var red = MultiplayerManager.Instance;
            if (red == null || red.IsConnected || !MultijugadorAcceso.Permitido(out _)) return;
            retado = elegido.numero;
            ElegirModoVsUI.Abrir("ELIGE EL MODO", modo =>
            {
                if (this == null || socket == null || red == null) return;
                red.OnOnlineRoomCreated -= Invitar;
                red.OnOnlineRoomCreated += Invitar;
                red.ModoVs = modo;
                red.HostOnline(MultiplayerGameMode.ChefVsChef);
            });
        }
        private void Invitar(string codigo)
        {
            MultiplayerManager.Instance.OnOnlineRoomCreated -= Invitar;
            Enviar(new Mensaje { t="reto", numero=retado, sala=codigo });
        }
        private void Cerrar()
        {
            if (tarjeta != null) { tarjeta.SetActive(false); Destroy(tarjeta); tarjeta = null; }
        }
        private void OnDisable() => Desconectar();
        private void Desconectar()
        {
            if (MultiplayerManager.Instance != null) MultiplayerManager.Instance.OnOnlineRoomCreated -= Invitar;
            var ws = socket;
            socket = null;
            ciclo?.Cancel();
            ciclo?.Dispose();
            ciclo = null;
            ws?.Dispose();
            ocupado = false;
            proximo = Time.unscaledTime + espera;
            espera = Mathf.Min(60,espera*2);
            Cerrar();
            foreach (var remoto in remotos) if (remoto != null) remoto.gameObject.SetActive(false);
        }
    }
}
