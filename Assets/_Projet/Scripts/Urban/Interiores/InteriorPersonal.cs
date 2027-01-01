using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.URBAN.Interiores
{
    /// <summary>
    /// Anima un personaje propio de un local a partir de una hoja 4x1 (512x128, cuatro cuadros de 128x128):
    /// 0 = normal, 1 = pestaneo, 2 = saludo, 3 = trabajando.
    /// No asigna memoria por cuadro y busca al jugador como maximo una vez por segundo.
    /// </summary>
    public sealed class InteriorPersonal : MonoBehaviour
    {
        public const int CuadroNormal = 0;
        public const int CuadroPestaneo = 1;
        public const int CuadroSaludo = 2;
        public const int CuadroTrabajando = 3;
        public const int TotalCuadros = 4;

        private const float DuracionPestaneo = 0.12f;
        private const float IntervaloPestaneoMin = 3f;
        private const float IntervaloPestaneoMax = 6f;
        private const float DuracionTrabajoMin = 2f;
        private const float DuracionTrabajoMax = 4f;
        private const float IntervaloTrabajoMin = 8f;
        private const float IntervaloTrabajoMax = 14f;
        private const float DuracionSaludo = 1.5f;
        private const float DistanciaSaludoSq = 2.5f * 2.5f;
        private const float DistanciaRearmeSq = 4f * 4f;
        private const float IntervaloBusquedaJugador = 1f;

        private static readonly Dictionary<Texture2D, Sprite[]> CacheCuadros = new Dictionary<Texture2D, Sprite[]>();

        private SpriteRenderer spriteRenderer;
        private Sprite[] cuadros;
        private Transform jugadorCache;
        private float proximaBusquedaJugador;

        private float finSaludo = -1f;
        private bool saludoArmado = true;
        private float proximoPestaneo;
        private float finPestaneo;
        private float proximoTrabajo;
        private float finTrabajo;
        private int ultimoCuadro = -1;

        public static void VaciarCache() => CacheCuadros.Clear();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            CacheCuadros.Clear();
        }

        public void Configurar(Texture2D hoja, SpriteRenderer target = null)
        {
            spriteRenderer = target != null ? target : GetComponent<SpriteRenderer>();
            cuadros = hoja != null ? ObtenerOCortarCuadros(hoja) : null;
            InicializarCiclo(Time.time);
            AplicarCuadro(CuadroNormal);
        }

        public void Configurar(Sprite hojaUnica, SpriteRenderer target = null)
        {
            spriteRenderer = target != null ? target : GetComponent<SpriteRenderer>();
            cuadros = hojaUnica != null && hojaUnica.texture != null
                ? ObtenerOCortarCuadros(hojaUnica.texture)
                : null;
            InicializarCiclo(Time.time);
            AplicarCuadro(CuadroNormal);
        }

        /// <summary>
        /// Metodo puro para determinar el indice de cuadro (0..3) en un instante dado.
        /// </summary>
        public static int CuadroPara(
            float tiempo,
            float finSaludoTiempo,
            float proximoPestaneoTiempo,
            float finPestaneoTiempo,
            float proximoTrabajoTiempo,
            float finTrabajoTiempo)
        {
            if (tiempo < finSaludoTiempo)
            {
                return CuadroSaludo;
            }

            if (tiempo >= proximoPestaneoTiempo && tiempo < finPestaneoTiempo)
            {
                return CuadroPestaneo;
            }

            if (tiempo >= proximoTrabajoTiempo && tiempo < finTrabajoTiempo)
            {
                return CuadroTrabajando;
            }

            return CuadroNormal;
        }

        private void Awake()
        {
            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }
            InicializarCiclo(Time.time);
        }

        private void Update()
        {
            if (cuadros == null || spriteRenderer == null) return;

            float ahora = Time.time;
            ActualizarJugador(ahora);

            if (ahora >= finPestaneo)
            {
                proximoPestaneo = ahora + Random.Range(IntervaloPestaneoMin, IntervaloPestaneoMax);
                finPestaneo = proximoPestaneo + DuracionPestaneo;
            }

            if (ahora >= finTrabajo)
            {
                proximoTrabajo = ahora + Random.Range(IntervaloTrabajoMin, IntervaloTrabajoMax);
                finTrabajo = proximoTrabajo + Random.Range(DuracionTrabajoMin, DuracionTrabajoMax);
            }

            int cuadro = CuadroPara(ahora, finSaludo, proximoPestaneo, finPestaneo, proximoTrabajo, finTrabajo);
            if (cuadro != ultimoCuadro)
            {
                AplicarCuadro(cuadro);
            }
        }

        private void InicializarCiclo(float ahora)
        {
            finSaludo = -1f;
            saludoArmado = true;
            proximoPestaneo = ahora + Random.Range(IntervaloPestaneoMin, IntervaloPestaneoMax);
            finPestaneo = proximoPestaneo + DuracionPestaneo;
            proximoTrabajo = ahora + Random.Range(IntervaloTrabajoMin, IntervaloTrabajoMax);
            finTrabajo = proximoTrabajo + Random.Range(DuracionTrabajoMin, DuracionTrabajoMax);
            ultimoCuadro = -1;
            proximaBusquedaJugador = 0f;
        }

        private void ActualizarJugador(float ahora)
        {
            if (jugadorCache == null)
            {
                if (ahora < proximaBusquedaJugador) return;
                proximaBusquedaJugador = ahora + IntervaloBusquedaJugador;
                GameObject tagged = GameObject.FindWithTag("Player");
                if (tagged != null)
                {
                    jugadorCache = tagged.transform;
                }
                else
                {
                    return;
                }
            }

            Vector2 posYo = transform.position;
            Vector2 posJugador = jugadorCache.position;
            float dx = posJugador.x - posYo.x;
            float dy = posJugador.y - posYo.y;
            float distSq = dx * dx + dy * dy;

            if (saludoArmado && distSq < DistanciaSaludoSq)
            {
                finSaludo = ahora + DuracionSaludo;
                saludoArmado = false;
            }
            else if (!saludoArmado && distSq > DistanciaRearmeSq)
            {
                saludoArmado = true;
            }
        }

        private void AplicarCuadro(int cuadro)
        {
            if (cuadros == null || spriteRenderer == null) return;
            if (cuadro < 0 || cuadro >= cuadros.Length) cuadro = CuadroNormal;
            ultimoCuadro = cuadro;
            spriteRenderer.sprite = cuadros[cuadro];
        }

        private static Sprite[] ObtenerOCortarCuadros(Texture2D hoja)
        {
            if (CacheCuadros.TryGetValue(hoja, out Sprite[] cacheados) &&
                cacheados != null &&
                cacheados.Length == TotalCuadros &&
                cacheados[0] != null)
            {
                return cacheados;
            }

            float anchoCuadro = Mathf.Max(1f, hoja.width / (float)TotalCuadros);
            float altoCuadro = Mathf.Max(1f, hoja.height);
            var pivote = new Vector2(0.5f, 0f);
            var resultado = new Sprite[TotalCuadros];

            for (int i = 0; i < TotalCuadros; i++)
            {
                var rect = new Rect(i * anchoCuadro, 0f, anchoCuadro, altoCuadro);
                Sprite s = Sprite.Create(hoja, rect, pivote, 100f, 0, SpriteMeshType.FullRect);
                s.name = $"{hoja.name}_{i}";
                resultado[i] = s;
            }

            CacheCuadros[hoja] = resultado;
            return resultado;
        }
    }
}
