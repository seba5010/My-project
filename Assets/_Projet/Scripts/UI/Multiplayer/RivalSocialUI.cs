using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Social;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>AGREGAR AMIGO y BLOQUEAR para el rival, junto al resultado de una partida por internet.</summary>
    public sealed class RivalSocialUI : MonoBehaviour
    {
        private long _rival;
        private string _nombre;
        private Text _estado;
        private Button _agregar;
        private Button _bloquear;
        private bool _bloqueado;

        /// <summary>null si no hay servidor o no se sabe quién es (Wi-Fi local).</summary>
        public static RivalSocialUI Crear(Transform padre, Vector2 lugar, long rivalId, string nombre)
        {
            var anterior = padre.Find("RivalSocial");
            if (anterior != null) Quitar(anterior.gameObject);
            if (rivalId <= 0 || !SocialClient.HayServidorDisponible) return null;

            var go = new GameObject("RivalSocial", typeof(RectTransform));
            go.transform.SetParent(padre, false);
            var rt = (RectTransform)go.transform;
            rt.anchoredPosition = lugar;
            rt.sizeDelta = new Vector2(660f, 80f);
            var ui = go.AddComponent<RivalSocialUI>();
            ui._rival = rivalId;
            ui._nombre = string.IsNullOrWhiteSpace(nombre) ? "tu rival" : nombre;
            ui._agregar = Junta3UI.Boton("AgregarAmigoBtn", rt, "AGREGAR AMIGO", "success", new Vector2(-168f, 0f), new Vector2(316f, 76f), () => _ = ui.AgregarAsync());
            ui._bloquear = Junta3UI.Boton("BloquearRivalBtn", rt, "BLOQUEAR", "danger", new Vector2(168f, 0f), new Vector2(316f, 76f), ui.PedirBloqueo);
            ui._estado = Junta3UI.Texto("Estado", rt, "", 28, Color.white, new Vector2(-168f, 0f), new Vector2(316f, 76f));
            ui._estado.horizontalOverflow = HorizontalWrapMode.Wrap;
            ui.Pintar("");
            _ = ui.CargarAsync();
            return ui;
        }

        /// <summary>Para lo que no tiene pantalla de resultado (cooperativo): tarjeta abajo, con CERRAR.</summary>
        public static void MostrarTarjeta(long rivalId, string nombre)
        {
            if (rivalId <= 0 || !SocialClient.HayServidorDisponible) return;
            var anterior = GameObject.Find("TarjetaRival");
            if (anterior != null) Quitar(anterior);
            var go = new GameObject("TarjetaRival", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 880;
            var escala = go.GetComponent<CanvasScaler>();
            escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            escala.referenceResolution = new Vector2(1600f, 900f);
            escala.matchWidthOrHeight = 0.5f;
            var caja = Junta3UI.Imagen("Caja", go.transform, Resources.Load<Sprite>("UI/Panels/ui_wood_panel_9slice"), Color.white, Vector2.zero, new Vector2(900f, 200f));
            if (caja.sprite != null) caja.type = Image.Type.Sliced;
            caja.raycastTarget = true;
            caja.rectTransform.anchorMin = caja.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            caja.rectTransform.pivot = new Vector2(0.5f, 0f);
            caja.rectTransform.anchoredPosition = new Vector2(0f, 60f);
            var titulo = Junta3UI.Texto("Titulo", caja.rectTransform, "Jugaste con " + nombre, 30, Color.white, new Vector2(0f, 52f), new Vector2(700f, 50f));
            titulo.supportRichText = false;
            Crear(caja.rectTransform, new Vector2(-95f, -34f), rivalId, nombre);
            Junta3UI.Boton("CerrarTarjetaBtn", caja.rectTransform, "CERRAR", "secondary", new Vector2(338f, -34f), new Vector2(180f, 76f), () => Quitar(go));
        }

        private static void Quitar(GameObject go)
        {
            go.name += "_cerrado";
            if (Application.isPlaying) Destroy(go);
            else DestroyImmediate(go);
        }

        private async Task CargarAsync()
        {
            var cliente = SocialClient.Instance;
            var res = await cliente.CargarAmigosAsync();
            if (this != null && res.Ok) Pintar("");
        }

        private void Pintar(string aviso)
        {
            var cliente = SocialClient.ExistingInstance;
            string relacion = cliente != null ? cliente.RelacionCon(_rival) : "ninguna";
            string texto = _bloqueado ? "Bloqueado"
                : relacion == "amigos" ? "Ya son amigos"
                : relacion == "pendiente_enviada" ? "Solicitud enviada"
                : aviso;
            _estado.text = texto;
            _agregar.gameObject.SetActive(texto.Length == 0);
            _bloquear.gameObject.SetActive(!_bloqueado);
        }

        private async Task AgregarAsync()
        {
            var res = await SocialClient.Instance.AgregarPorIdAsync(_rival);
            if (this == null) return;
            Pintar(res.Ok ? "" : string.IsNullOrEmpty(res.ErrorDetail) ? "Sin conexión" : res.ErrorDetail);
        }

        private void PedirBloqueo() => DialogoSocial.Confirmar("¿Bloquear a " + _nombre + "?",
            DialogoSocial.TextoBloquear, "BLOQUEAR", () => _ = BloquearAsync());

        private async Task BloquearAsync()
        {
            var res = await SocialClient.Instance.BloquearUsuarioAsync(_rival);
            if (this == null) return;
            _bloqueado = res.Ok;
            Pintar(res.Ok ? "" : string.IsNullOrEmpty(res.ErrorDetail) ? "Sin conexión" : res.ErrorDetail);
        }
    }
}
