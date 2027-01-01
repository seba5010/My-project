using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Core;
using VillaDelChef.Characters;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.UI.Multiplayer;

namespace VillaDelChef.URBAN
{
    public sealed class JugadorRemotoCiudad : MonoBehaviour
    {
        private Vector2 destino;
        private SpriteRenderer dibujo;
        private Sprite[] cuadros;
        private string personaje;
        private CharacterSO ficha;
        private Button tocar;
        private Text texto;
        private RectTransform lienzo;
        public CiudadEnLinea.Datos Datos { get; private set; }

        public static Vector2 Suavizar(Vector2 actual, Vector2 final, float dt) =>
            Vector2.Lerp(actual, final, 1f - Mathf.Exp(-14f * Mathf.Max(0, dt)));

        public void Crear(RectTransform raiz, System.Action<JugadorRemotoCiudad> elegir)
        {
            lienzo = raiz;
            dibujo = gameObject.AddComponent<SpriteRenderer>();
            dibujo.sortingOrder = 21;
            tocar = Junta3UI.Boton("ChefCiudad", raiz, "", "secondary", Vector2.zero, new Vector2(145, 52), () => elegir(this));
            tocar.targetGraphic.raycastTarget = true;
            texto = tocar.GetComponentInChildren<Text>();
            texto.supportRichText = false;
            texto.resizeTextForBestFit = true;
            texto.resizeTextMinSize = 16;
            texto.resizeTextMaxSize = 20;
        }

        public void Recibir(CiudadEnLinea.Datos d)
        {
            destino = new Vector2(d.x, d.y);
            if (Datos?.numero != d.numero) transform.position = destino;
            Datos = d;
            if (personaje != d.personaje)
            {
                personaje = d.personaje;
                ficha = CharacterCatalog.Load(personaje);
            }
            cuadros = ficha == null ? null : ficha.GetActionFrames(d.caminando ? CharacterAction.Walk : CharacterAction.Idle,
                (CharacterDirection)d.direccion, d.ropa == "blanco" ? CharacterOutfit.ChefWhite : CharacterOutfit.ChefBlack, true);
            texto.text = string.IsNullOrEmpty(d.gesto) ? d.nombre : d.gesto;
            gameObject.SetActive(cuadros != null && cuadros.Length > 0);
        }

        private void LateUpdate()
        {
            transform.position = Suavizar(transform.position, destino, Time.unscaledDeltaTime);
            var sprite = cuadros[(int)(Time.unscaledTime * 8) % cuadros.Length];
            if (sprite == null) { tocar.gameObject.SetActive(false); return; }
            dibujo.sprite = sprite;
            transform.localScale = Vector3.one * (CharacterAppearanceController.TargetWorldHeight * sprite.pixelsPerUnit / sprite.rect.height);
            var cam = Camera.main;
            if (cam == null) return;
            var punto = cam.WorldToScreenPoint(dibujo.bounds.center + Vector3.up * (dibujo.bounds.extents.y + .18f));
            bool visible = punto.z > 0 && Screen.safeArea.Contains(punto);
            tocar.gameObject.SetActive(visible);
            if (visible && RectTransformUtility.ScreenPointToLocalPointInRectangle(lienzo, punto, null, out var local))
                ((RectTransform)tocar.transform).anchoredPosition = local;
        }

        private void OnDisable() { if (tocar != null) tocar.gameObject.SetActive(false); }
    }
}
