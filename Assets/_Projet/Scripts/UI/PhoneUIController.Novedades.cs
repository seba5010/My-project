using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Network.Contenido;
using VillaDelChef.Network.Transport;

namespace VillaDelChef.UI
{
    /// <summary>Novedades que publica el servidor. Se entra desde la tarjeta de arriba en Mensajes.</summary>
    public sealed partial class PhoneUIController
    {
        private readonly List<Sprite> _imagenesNovedades = new List<Sprite>();

        /// <summary>Tarjetas al principio de Mensajes. Sin novedades no agrega nada.</summary>
        private void AgregarTarjetasNovedades()
        {
            if (ContenidoRemoto.HayVersionNueva)
                AddInfoText("Hay una versión nueva del juego. Actualízalo cuando puedas.", 72);

            var novedades = ContenidoRemoto.Novedades();
            if (novedades.Count == 0) return;
            int sinLeer = ContenidoRemoto.NovedadesSinLeer();
            CreateButton(sinLeer > 0 ? $"NOVEDADES ({sinLeer} sin leer)" : "NOVEDADES",
                sinLeer > 0 ? EmeraldGreen : SageLight, ShowNovedades, 52);
        }

        public void ShowNovedades()
        {
            BeginScreen(View.Novedades, "NOVEDADES");
            LiberarImagenesNovedades();

            var novedades = ContenidoRemoto.Novedades();
            var leidas = ContenidoRemoto.NovedadesLeidas();
            if (novedades.Count == 0 && BackendConfig.HayServidor && EsperaServidor.Fallos > 0)
            {
                AddInfoText(EsperaServidor.Mensaje, 72);
                CreateButton("REINTENTAR", WarmAmber, () =>
                    ContenidoRemoto.Revisar(true, () => { if (this != null && opened && currentView == View.Novedades) ShowNovedades(); }), 46);
            }
            else if (novedades.Count == 0) AddInfoText("No hay novedades por ahora.", 72);
            foreach (var novedad in novedades)
            {
                RectTransform tarjeta = AddCard("Novedad_" + novedad.codigo, 96, ScreenCreamColor);
                // La altura la decide el contenido.
                LayoutElement medida = tarjeta.GetComponent<LayoutElement>();
                medida.minHeight = medida.preferredHeight = -1f;
                VerticalLayoutGroup columna = tarjeta.gameObject.AddComponent<VerticalLayoutGroup>();
                columna.padding = new RectOffset(14, 14, 12, 12);
                columna.spacing = 6;
                columna.childControlWidth = true;
                columna.childControlHeight = true;
                columna.childForceExpandWidth = true;
                columna.childForceExpandHeight = false;

                Sprite dibujo = ContenidoRemoto.CargarImagen(novedad);
                if (dibujo != null)
                {
                    _imagenesNovedades.Add(dibujo);
                    RectTransform marco = NewUIObject("Imagen", tarjeta).GetComponent<RectTransform>();
                    LayoutElement alto = marco.gameObject.AddComponent<LayoutElement>();
                    alto.minHeight = alto.preferredHeight = 180f;
                    Image imagen = marco.gameObject.AddComponent<Image>();
                    imagen.sprite = dibujo;
                    imagen.preserveAspect = true;
                    imagen.raycastTarget = false;
                }

                string titulo = leidas.Contains(novedad.codigo) ? novedad.titulo : "NUEVA: " + novedad.titulo;
                AddLabel(tarjeta, titulo, 19, TextAnchor.MiddleLeft, DarkText, true).supportRichText = false;
                if (novedad.texto.Length > 0)
                    AddLabel(tarjeta, novedad.texto, 16, TextAnchor.UpperLeft, DarkText).supportRichText = false;
            }
            ContenidoRemoto.MarcarLeidas(novedades);
            RefreshBadge();
            CreateButton("Volver a Mensajes", SageLight, ShowMessages, 44);
        }

        private void LiberarImagenesNovedades()
        {
            foreach (Sprite dibujo in _imagenesNovedades) ContenidoRemoto.Liberar(dibujo);
            _imagenesNovedades.Clear();
        }
    }
}
