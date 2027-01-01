using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>Movimientos de la hoja de pelea.</summary>
    public enum PosePelea { Guardia, Puno, Patada, Salto, Defensa, Golpeado, Caido, Victoria, Agachado, Barrida, Gancho, Remate, Caminar, PatadaAerea, Volando }

    /// <summary>
    /// Hoja de pelea de un chef: Resources/Characters/Pelea/ID_negro, ID_blanco o ID_normal, 1280x1920, 24 dibujos en celdas de 320 px.
    /// Todos miran a la derecha. La arma Reports/Dispatch/arte/empaqueta_pelea.py.
    /// La hoja de caminar es aparte: ID_negro_paso o ID_blanco_paso, 1920x320, con los 6 momentos de un paso completo.
    /// Mientras un chef no tenga la suya, pelea con los movimientos del juego.
    /// </summary>
    public static class HojaPelea
    {
        public const int Celda = 320, Columnas = 4, Filas = 6;
        private static readonly Dictionary<string, Sprite[]> Cargadas = new Dictionary<string, Sprite[]>();

        /// <summary>Qué dibujos usa cada movimiento, en orden de avance. Van contados desde 0, por filas.</summary>
        private static readonly int[][] Cuadros =
        {
            new[] { 0 },              // Guardia
            new[] { 2, 3, 3, 2 },     // Puno
            new[] { 4, 5, 5, 4 },     // Patada
            new[] { 6 },              // Salto
            new[] { 8 },              // Defensa
            new[] { 9 },              // Golpeado
            new[] { 10 },             // Caido
            new[] { 11 },             // Victoria
            new[] { 1 },              // Agachado
            new[] { 14, 15, 15, 14 }, // Barrida
            new[] { 16, 17, 18, 19 }, // Gancho
            new[] { 21, 22, 22, 20 }, // Remate
            new[] { 0, 4, 12, 4 },    // Caminar
            new[] { 7 },              // PatadaAerea
            new[] { 23 }              // Volando
        };

        private static readonly int[] Paso = { 24, 25, 26, 27, 28, 29 };

        public static Sprite Cuadro(Sprite[] hoja, PosePelea pose, float avance)
        {
            int[] c = pose == PosePelea.Caminar && hoja.Length > Columnas * Filas ? Paso : Cuadros[(int)pose];
            return hoja[c[Mathf.Clamp((int)(avance * c.Length), 0, c.Length - 1)]];
        }

        public static string Ruta(string id, CharacterOutfit traje) =>
            $"Characters/Pelea/{id}_{(traje == CharacterOutfit.Normal ? "normal" : traje == CharacterOutfit.ChefWhite ? "blanco" : "negro")}";

        public static void VaciarCache() => Cargadas.Clear();

        public static Sprite[] Cargar(string id, CharacterOutfit traje)
        {
            string ruta = Ruta(id, traje);
            if (Cargadas.TryGetValue(ruta, out var hoja)) return hoja;
            var textura = Resources.Load<Texture2D>(ruta);
            // Hasta que esté disponible la ropa normal se conserva el uniforme blanco anterior.
            if (textura == null && traje == CharacterOutfit.Normal)
                textura = Resources.Load<Texture2D>(Ruta(id, CharacterOutfit.ChefWhite));
            if (textura == null) textura = Resources.Load<Texture2D>(Ruta(id, traje == CharacterOutfit.ChefBlack ? CharacterOutfit.ChefWhite : CharacterOutfit.ChefBlack));
            // La de caminar tiene que ser del mismo traje que se está usando.
            var paso = textura == null ? null : Resources.Load<Texture2D>($"Characters/Pelea/{textura.name}_paso");
            if (paso != null && (paso.width != Celda * Paso.Length || paso.height != Celda)) paso = null;
            if (textura != null && textura.width == Celda * Columnas && textura.height == Celda * Filas)
            {
                textura.filterMode = FilterMode.Point;
                hoja = new Sprite[Filas * Columnas + (paso == null ? 0 : Paso.Length)];
                for (int i = 0; i < Filas * Columnas; i++)
                    hoja[i] = Sprite.Create(textura, new Rect(i % Columnas * Celda, (Filas - 1 - i / Columnas) * Celda, Celda, Celda), new Vector2(0.5f, 0f), 16f, 0, SpriteMeshType.FullRect);
                for (int i = Filas * Columnas; i < hoja.Length; i++)
                    hoja[i] = Sprite.Create(paso, new Rect((i - Filas * Columnas) * Celda, 0f, Celda, Celda), new Vector2(0.5f, 0f), 16f, 0, SpriteMeshType.FullRect);
            }
            else if (textura != null) Debug.LogWarning($"[HojaPelea] {ruta} debe medir 1280x1920 y mide {textura.width}x{textura.height}");
            Cargadas[ruta] = hoja;
            return hoja;
        }
    }

    /// <summary>Muestra en la interfaz a un personaje con sus animaciones del juego.</summary>
    public sealed class Junta3Chef : MonoBehaviour
    {
        private static int _creados;
        private Image _imagen;
        private SpriteRenderer _origen;
        private Animator _animator;
        private Vector2 _mirada;
        private Sprite[] _hojaPelea;
        private Sprite _cuadroPelea;
        private Image[] _copias;
        private int _accion = -1;
        private bool _transformado, _anda;

        private static readonly int Zona = Shader.PropertyToID("_Zona"), Cuadros = Shader.PropertyToID("_Cuadros"), Blanco = Shader.PropertyToID("_Blanco");
        private static Shader _sombreador;
        private Material _mezcla;
        private int _cuadros;
        private float _blanco;

        public RectTransform Rect => (RectTransform)transform;
        public Image Imagen => _imagen;
        public bool TieneHojaPelea => _hojaPelea != null;

        /// <summary>Desde que le cae el rayo usa solo los dibujos de pelea, también al correr y al estar quieto.</summary>
        public bool Transformado
        {
            get => _transformado;
            set
            {
                _transformado = value;
                if (value) Pose(PosePelea.Guardia, 0f);
            }
        }

        public static Junta3Chef Crear(Transform padre, string id, CharacterOutfit traje, Vector2 mirada, float medida)
        {
            var go = new GameObject("Chef_" + id, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(padre, false);
            var chef = go.AddComponent<Junta3Chef>();
            chef._imagen = go.GetComponent<Image>();
            chef._imagen.preserveAspect = true;
            chef._imagen.raycastTarget = false;
            chef._imagen.enabled = false;
            chef.Rect.sizeDelta = new Vector2(medida, medida);
            // Algunos uniformes negros traen zonas medio transparentes: dos copias encima dejan el cuerpo sólido.
            chef._copias = new Image[2];
            for (int i = 0; i < 2; i++)
            {
                chef._copias[i] = Junta3UI.Imagen("Cuerpo", go.transform, null, Color.white, Vector2.zero, Vector2.zero);
                chef._copias[i].preserveAspect = true;
                chef._copias[i].enabled = false;
                Junta3UI.Estirar(chef._copias[i].rectTransform);
            }
            chef._mirada = mirada;
            chef._hojaPelea = HojaPelea.Cargar(id, traje);

            // El Animator solo sabe mover un SpriteRenderer: se anima lejos de la cámara y se copia el dibujo.
            var fuente = new GameObject("Junta3_FuenteAnimacion", typeof(SpriteRenderer), typeof(Animator), typeof(CharacterAppearanceController));
            fuente.transform.position = new Vector3(-900f - 20f * (_creados++ % 8), -900f, 0f);
            chef._origen = fuente.GetComponent<SpriteRenderer>();
            chef._animator = fuente.GetComponent<Animator>();
            chef._animator.updateMode = AnimatorUpdateMode.UnscaledTime;
            chef._animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            var so = CharacterCatalog.Load(id);
            if (so == null) so = CharacterCatalog.Load("camilo");
            if (so != null) fuente.GetComponent<CharacterAppearanceController>().ApplyCharacter(so, traje);
            // Don Voltio y otros rivales de historia no tienen hoja de caminar: usan siempre la de pelea.
            if (CharacterCatalog.Load(id) == null && chef._hojaPelea != null) chef._transformado = true;
            chef.Quieto();
            return chef;
        }

        public void Mirar(Vector2 mirada) => _mirada = mirada;
        public void Quieto() => Poner(0f, false);
        public void Correr() => Poner(1f, false);
        public void Golpear() => Poner(0f, true);

        /// <summary>Para llamar en cada cuadro de la pelea: cambia la animación solo si hace falta.</summary>
        public void Actuar(int mira, bool corre, bool manos)
        {
            int accion = (mira < 0 ? 4 : 0) + (corre ? 1 : 0) + (manos ? 2 : 0);
            if (accion == _accion) return;
            _mirada = mira < 0 ? Vector2.left : Vector2.right;
            Poner(corre ? 1f : 0f, manos);
            _accion = accion;
        }

        public void Celebrar()
        {
            Quieto();
            if (Listo) _animator.SetTrigger("Celebrate");
        }

        /// <summary>Cuadro de la hoja de pelea según el avance del golpe (0 a 1). Sin hoja no hace nada.</summary>
        public void Pose(PosePelea pose, float avance)
        {
            if (_hojaPelea == null) return;
            _cuadroPelea = HojaPelea.Cuadro(_hojaPelea, pose, avance);
        }

        /// <summary>Pinta al chef de blanco: 0 es normal y 1 es pura silueta.</summary>
        public void Blanquear(float cuanto) => Efecto(_cuadros, cuanto);

        /// <summary>Junta el dibujo en esta cantidad de cuadros a lo ancho; con 0 vuelve a verse nítido.</summary>
        public void Pixelar(int cuadros) => Efecto(cuadros, _blanco);

        private void Efecto(int cuadros, float blanco)
        {
            _cuadros = cuadros;
            _blanco = blanco;
            bool hace = cuadros > 0 || blanco > 0f;
            if (hace && _mezcla == null)
            {
                if (_sombreador == null) _sombreador = Resources.Load<Shader>("UI/VS/VsPixelado");
                if (_sombreador == null) return;
                _mezcla = new Material(_sombreador) { hideFlags = HideFlags.DontSave };
            }
            var material = hace ? _mezcla : null;
            _imagen.material = material;
            foreach (var copia in _copias) copia.material = material;
        }

        /// <summary>Le dice al efecto qué parte de la textura es el dibujo de este momento.</summary>
        private void AjustarEfecto()
        {
            var dibujo = _imagen.sprite;
            if (_mezcla == null || dibujo == null || (_cuadros <= 0 && _blanco <= 0f)) return;
            Vector4 zona = UnityEngine.Sprites.DataUtility.GetOuterUV(dibujo);
            // Los dibujos vienen recortados: el cuadro mide lo mismo en los antiguos y en los de pelea.
            float ancho = (zona.z - zona.x) * dibujo.texture.width / dibujo.rect.width, alto = (zona.w - zona.y) * dibujo.texture.height / dibujo.rect.height;
            float cuadros = _cuadros > 0 ? _cuadros : dibujo.rect.width;
            _mezcla.SetVector(Zona, zona);
            _mezcla.SetVector(Cuadros, new Vector4(Mathf.Max(1f, Mathf.Round(cuadros * ancho)), Mathf.Max(1f, Mathf.Round(cuadros * alto)), 0f, 0f));
            _mezcla.SetFloat(Blanco, _blanco);
        }

        private bool Listo => _animator != null && _animator.runtimeAnimatorController != null;

        private void Poner(float velocidad, bool manos)
        {
            _cuadroPelea = null;
            _accion = -1;
            _anda = velocidad > 0f;
            if (_transformado) Pose(PosePelea.Guardia, 0f);
            if (!Listo) return;
            _animator.SetFloat("MoveX", Mathf.Abs(_mirada.x)); // de lado siempre se anima el perfil derecho
            _animator.SetFloat("MoveY", _mirada.y);
            _animator.SetFloat("Speed", velocidad);
            _animator.SetBool("IsCooking", manos);
        }

        private void LateUpdate()
        {
            if (_origen == null) return;
            if (_transformado && _anda) Pose(PosePelea.Caminar, Mathf.Repeat(Time.unscaledTime * 2.2f, 1f));
            bool pelea = _cuadroPelea != null;
            _imagen.sprite = pelea ? _cuadroPelea : _origen.sprite;
            _imagen.enabled = _imagen.sprite != null;
            // El que mira a la izquierda es el espejo del derecho: así siempre se le ve la cara.
            Vector3 escala = Rect.localScale;
            escala.x = Mathf.Abs(escala.x) * (_mirada.x < 0f ? -1f : 1f);
            Rect.localScale = escala;
            foreach (var copia in _copias)
            {
                copia.sprite = _imagen.sprite;
                copia.enabled = _imagen.enabled;
                copia.color = _imagen.color;
            }
            AjustarEfecto();
        }

        private void OnDestroy()
        {
            if (_origen != null) Destroy(_origen.gameObject);
            if (_mezcla != null) Destroy(_mezcla);
        }
    }
}
