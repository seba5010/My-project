using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Sprites;
using UnityEngine.UI;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>
    /// Un billete que se mueve como papel: sale girando, se mece o da vueltas al caer, se dobla con el aire,
    /// resbala al tocar el piso y vuelve a volar con el viento de una caída. Es solo un dibujo: no mueve plata.
    /// </summary>
    internal sealed class BilletePapel : MaskableGraphic
    {
        private enum Fase { Salta, Cae, Piso }

        private const int Tramos = 8;
        private const float Tendido = -62f; // inclinación con que se ve acostado en el piso
        private const int Maximo = 44;      // más que esto tapa la pelea y pesa en el teléfono

        /// <summary>Velocidad del aire: baja en la cámara lenta del nocaut y es 0 en pausa.</summary>
        internal static float Ritmo = 1f;
        private static readonly List<BilletePapel> Activos = new List<BilletePapel>();

        private Sprite _sprite;
        private Image _sombra;
        private Transform _capa;
        private Fase _fase;
        private Vector2 _lugar, _velocidad;
        private float _piso, _atraso, _prisa, _enPiso, _quedarse;
        private float _fasor, _compas, _deriva, _amplitud;
        private bool _trompo;
        private float _inclina, _giroInclina, _rumbo, _giroRumbo, _balanceo, _doblez, _onda, _tiempo;

        public override Texture mainTexture => _sprite != null ? _sprite.texture : s_WhiteTexture;

        /// <summary>Suelta un billete. La capa es lo primero que debe quedar delante de los que caen al fondo.</summary>
        internal static BilletePapel Soltar(RectTransform mundo, Sprite dibujo, Vector2 desde, Vector2 velocidad, float piso, Transform capa, float atraso = 0f, float prisa = 1f, float ancho = 122f)
        {
            if (dibujo == null || Activos.Count >= Maximo) return null;
            var sombra = capa != null ? Junta3UI.Imagen("SombraBillete", mundo, VsEfectos.Brillo, Color.clear, new Vector2(desde.x, piso), new Vector2(ancho * 1.1f, ancho * 0.36f)) : null;
            if (sombra != null) sombra.transform.SetSiblingIndex(capa.GetSiblingIndex());
            var go = new GameObject("Billete", typeof(RectTransform), typeof(CanvasRenderer));
            go.transform.SetParent(mundo, false);
            var b = go.AddComponent<BilletePapel>();
            b.raycastTarget = false;
            b._sprite = dibujo;
            b._sombra = sombra;
            b._capa = capa;
            b.rectTransform.sizeDelta = new Vector2(ancho, ancho * dibujo.rect.height / dibujo.rect.width);
            b._lugar = desde;
            b._velocidad = velocidad;
            b._piso = piso;
            b._atraso = atraso;
            b._prisa = prisa;
            b._quedarse = Random.Range(2.2f, 3.6f);
            b._trompo = Random.value < 0.35f;
            b._fasor = Random.Range(0f, 6.28f);
            b._compas = Random.Range(3.4f, 4.8f);
            b._amplitud = Random.Range(85f, 150f);
            b._deriva = Random.Range(-60f, 60f);
            b._inclina = Random.Range(-180f, 180f);
            b._giroInclina = Random.Range(620f, 1250f) * (Random.value < 0.5f ? -1f : 1f);
            b._rumbo = Random.Range(-60f, 60f);
            b._giroRumbo = Random.Range(-420f, 420f);
            b._fase = velocidad.y > 0f ? Fase.Salta : Fase.Cae;
            if (b._fase == Fase.Cae && capa != null) go.transform.SetSiblingIndex(capa.GetSiblingIndex());
            b.Colocar();
            return b;
        }

        /// <summary>Aire que levanta los billetes que ya están en el piso.</summary>
        internal static void Soplar(float x, float alcance, float fuerza)
        {
            foreach (var b in Activos)
            {
                float lejos = b._lugar.x - x;
                if (b._fase != Fase.Piso || b._enPiso < 0.12f || Mathf.Abs(lejos) > alcance) continue;
                float empuje = fuerza * (1f - 0.6f * Mathf.Abs(lejos) / alcance);
                b._velocidad = new Vector2((lejos < 0f ? -1f : 1f) * Random.Range(120f, 420f), Random.Range(420f, 820f)) * empuje;
                b._giroInclina = Random.Range(380f, 820f) * (Random.value < 0.5f ? -1f : 1f) * empuje;
                b._giroRumbo = Random.Range(-260f, 260f) * empuje;
                b._fase = Fase.Salta;
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            Activos.Add(this);
        }

        protected override void OnDisable()
        {
            Activos.Remove(this);
            base.OnDisable();
        }

        protected override void OnDestroy()
        {
            if (_sombra != null) Destroy(_sombra.gameObject);
            base.OnDestroy();
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f) * Ritmo;
            if (dt <= 0f) return;
            if (_atraso > 0f) { _atraso -= dt; return; }
            _tiempo += dt;
            if (_fase == Fase.Salta) Saltar(dt);
            else if (_fase == Fase.Cae) Caer(dt);
            else Posar(dt);
            if (_enPiso > _quedarse || _tiempo > 9f) { Destroy(gameObject); return; }
            Colocar();
            SetVerticesDirty();
        }

        private void Saltar(float dt)
        {
            _velocidad.y -= 2100f * dt;
            _velocidad *= 1f - 0.9f * dt; // el papel frena en el aire
            _lugar += _velocidad * dt;
            _inclina += _giroInclina * dt;
            _rumbo += _giroRumbo * dt;
            _doblez = Mathf.MoveTowards(_doblez, 1.5f, dt * 9f); // el golpe lo arruga
            _onda += dt * 16f;
            if (_velocidad.y > -70f) return;
            _fase = Fase.Cae;
            _fasor = _velocidad.x < 0f ? 3.14f : 0f; // el primer mecido sigue para donde iba
            if (_capa != null && Random.value < 0.88f) transform.SetSiblingIndex(_capa.GetSiblingIndex()); // casi todos bajan detrás de los chefs, para no taparles la cara
        }

        private void Caer(float dt)
        {
            _velocidad.x = Mathf.Lerp(_velocidad.x, _deriva, dt * 2.2f);
            _fasor += _compas * dt;
            _onda += dt * 7f;
            _rumbo += _giroRumbo * 0.25f * dt;
            if (_trompo)
            {
                // Cae girando sobre sí mismo y se va de costado.
                _velocidad.y = Mathf.Lerp(_velocidad.y, -330f * _prisa, dt * 5f);
                _inclina += Mathf.Sign(_giroInclina) * 760f * dt;
                _balanceo = Mathf.Lerp(_balanceo, 16f * Mathf.Sin(_fasor * 0.6f), dt * 5f);
                _doblez = Mathf.Lerp(_doblez, 0.35f, dt * 5f);
                _lugar += (_velocidad + Vector2.right * (Mathf.Sign(_deriva) * 90f)) * dt;
            }
            else
            {
                // Se mece como hoja: rápido al centro, y en cada punta casi se queda colgado.
                _velocidad.y = Mathf.Lerp(_velocidad.y, -235f * _prisa, dt * 5f);
                float punta = Mathf.Sin(_fasor);
                _lugar += (_velocidad + new Vector2(_amplitud * _compas * Mathf.Cos(_fasor), 150f * Mathf.Sin(2f * _fasor))) * dt;
                _balanceo = Mathf.Lerp(_balanceo, 30f * punta, dt * 9f);
                float cara = Mathf.Round((_inclina + 40f) / 180f) * 180f - 40f; // la cara que iba quedando a la vista
                _inclina = Mathf.Lerp(_inclina, cara + 30f * Mathf.Cos(_fasor), dt * 6f);
                _doblez = Mathf.Lerp(_doblez, 0.55f + 0.45f * Mathf.Abs(punta), dt * 6f);
            }
            if (_lugar.y > _piso) return;
            _lugar.y = _piso;
            _fase = Fase.Piso;
            _giroInclina *= 0.35f;
            _velocidad = new Vector2(_velocidad.x + (_trompo ? Mathf.Sign(_deriva) * 200f : _amplitud * _compas * Mathf.Cos(_fasor) * 0.6f), 0f);
            // Los que caen al fondo quedan detrás de los chefs.
            if (_capa != null && _piso > Junta3UI.Suelo) transform.SetSiblingIndex(_capa.GetSiblingIndex());
        }

        private void Posar(float dt)
        {
            _enPiso += dt;
            _velocidad.x *= Mathf.Max(0f, 1f - 5f * dt); // resbala y se detiene
            _lugar.x += _velocidad.x * dt;
            _lugar.y = _piso + 14f * Mathf.Exp(-_enPiso * 5f) * Mathf.Abs(Mathf.Sin(_enPiso * 13f));
            float cara = Mathf.Round((_inclina - Tendido) / 180f) * 180f + Tendido;
            _giroInclina += ((cara - _inclina) * 190f - _giroInclina * 13f) * dt; // aletea antes de quedar plano
            _inclina += _giroInclina * dt;
            _balanceo = Mathf.Lerp(_balanceo, 0f, dt * 12f);
            _rumbo += _velocidad.x * 0.12f * dt;
            _onda += dt * 9f * Mathf.Exp(-_enPiso * 2.5f);
            _doblez = Mathf.Lerp(_doblez, 0.22f, dt * 5f); // una punta queda levantada
        }

        private void Colocar()
        {
            rectTransform.anchoredPosition = _lugar;
            rectTransform.localRotation = Quaternion.Euler(0f, 0f, _balanceo);
            float vista = _atraso > 0f ? 0f : Mathf.Clamp01((_quedarse - _enPiso) * 2.5f);
            color = new Color(1f, 1f, 1f, vista);
            if (_sombra == null) return;
            float cerca = Mathf.Clamp01(1f - (_lugar.y - _piso) / 620f);
            _sombra.rectTransform.anchoredPosition = new Vector2(_lugar.x, _piso - 6f);
            _sombra.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1f, cerca);
            _sombra.color = new Color(0f, 0f, 0f, 0.5f * cerca * cerca * vista);
        }

        /// <summary>Dobla el billete a lo largo, lo gira y le pone la luz a cada tramo.</summary>
        protected override void OnPopulateMesh(VertexHelper malla)
        {
            malla.Clear();
            if (_sprite == null || color.a <= 0f) return;
            Vector4 uv = DataUtility.GetOuterUV(_sprite);
            float ancho = rectTransform.sizeDelta.x, alto = rectTransform.sizeDelta.y * 0.5f, paso = ancho / Tramos;
            float cosR = Mathf.Cos(_rumbo * Mathf.Deg2Rad), senR = Mathf.Sin(_rumbo * Mathf.Deg2Rad);
            float cosP = Mathf.Cos(_inclina * Mathf.Deg2Rad), senP = Mathf.Sin(_inclina * Mathf.Deg2Rad);

            // Primero el largo doblado, centrado para que gire en su sitio.
            float x = 0f, z = 0f, medioX = 0f, medioZ = 0f;
            for (int i = 0; i <= Tramos; i++)
            {
                medioX += x / (Tramos + 1);
                medioZ += z / (Tramos + 1);
                float a = Curva(i + 0.5f);
                x += Mathf.Cos(a) * paso;
                z += Mathf.Sin(a) * paso;
            }
            x = z = 0f;
            for (int i = 0; i <= Tramos; i++)
            {
                float a = Curva(i), px = x - medioX, pz = z - medioZ;
                // Luz desde arriba a la izquierda; por el revés el papel se ve más apagado.
                float nx = -Mathf.Sin(a) * cosR, ny = -Mathf.Sin(a) * senR, nz = Mathf.Cos(a);
                float ty = ny * cosP - nz * senP, tz = ny * senP + nz * cosP, lado = tz < 0f ? -1f : 1f;
                float luz = Mathf.Clamp01(lado * (-0.35f * nx + 0.55f * ty + 0.76f * tz));
                float tono = Mathf.Lerp(0.58f, 1f, luz);
                Color tinta = lado < 0f ? new Color(tono * 0.86f, tono * 0.88f, tono * 0.82f, color.a) : new Color(tono, tono, tono, color.a);
                float u = Mathf.Lerp(uv.x, uv.z, i / (float)Tramos);
                for (int k = -1; k <= 1; k += 2)
                {
                    float y = k * alto, gx = px * cosR - y * senR, gy = px * senR + y * cosR;
                    malla.AddVert(new Vector3(gx, gy * cosP - pz * senP), tinta, new Vector2(u, k < 0 ? uv.y : uv.w));
                }
                if (i > 0)
                {
                    int v = i * 2;
                    malla.AddTriangle(v - 2, v - 1, v + 1);
                    malla.AddTriangle(v - 2, v + 1, v);
                }
                float sigue = Curva(i + 0.5f);
                x += Mathf.Cos(sigue) * paso;
                z += Mathf.Sin(sigue) * paso;
            }
        }

        private float Curva(float tramo) => _doblez * Mathf.Cos(tramo / Tramos * 3.6f + _onda);
    }
}
