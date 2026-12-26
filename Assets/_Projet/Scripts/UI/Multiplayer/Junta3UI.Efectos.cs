using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Network.Modes;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>Escenario, público y efectos de la pelea. Nada de aquí cambia las reglas.</summary>
    public sealed partial class Junta3UI
    {
        private const float Suelo = CentroEnPiso - 208f; // donde se apoyan los pies
        private static readonly string[] Comida =
        {
            "ing_tomate", "ing_cebolla", "ing_palta", "ing_choclo", "ing_egg", "ing_vienesa", "ing_bread", "ing_cheese", "ing_banana", "ing_apple"
        };

        private readonly List<Hincha> _publico = new List<Hincha>();
        private float _euforia;
        private Image _penumbra, _lineas, _peligro;
        private float _sombra, _rayas;

        private sealed class Hincha
        {
            public Junta3Chef Dibujo;
            public Vector2 Lugar;
            public float Ritmo;
        }

        // ---------- Escenario ----------

        private void Escenario(RectTransform mundo)
        {
            _publico.Clear();
            _euforia = _sombra = _rayas = 0f;
            Imagen("Cocina", mundo, VsPiezas.Una("fondo_cocina"), Color.white, new Vector2(0f, -40f), new Vector2(3200f, 1520f));
            // El horno del fondo respira con luz propia, siempre detrás de los chefs.
            Imagen("Brasas", mundo, VsEfectos.Brillo, new Color(1f, 0.60f, 0.22f, 0.20f), new Vector2(0f, 40f), new Vector2(620f, 460f));
            Publico(mundo);
            _penumbra = Imagen("Penumbra", mundo, null, Color.clear, new Vector2(0f, -40f), new Vector2(3600f, 1900f));
        }

        /// <summary>Los demás personajes miran la pelea desde el fondo de la cocina.</summary>
        private void Publico(RectTransform mundo)
        {
            var ids = CharacterCatalog.GetIds(CharacterFilter.Customer);
            ids.Remove(_miPersonaje);
            ids.Remove(_rival.Personaje);
            float[] lugares = { -1230f, -730f, -545f, 545f, 700f, 1000f };
            var azar = new System.Random(_semilla);
            foreach (float x in lugares)
            {
                if (ids.Count == 0) return;
                int cual = azar.Next(ids.Count);
                var lugar = new Vector2(x, -78f);
                Imagen("SombraPublico", mundo, VsEfectos.Brillo, new Color(0f, 0f, 0f, 0.55f), new Vector2(x, -222f), new Vector2(210f, 46f));
                var dibujo = Junta3Chef.Crear(mundo, ids[cual], CharacterOutfit.Normal, x < 0f ? Vector2.right : Vector2.left, 330f);
                if (Mathf.Abs(x) < 720f) dibujo.Mirar(Vector2.down);
                dibujo.Quieto();
                dibujo.Rect.anchoredPosition = lugar;
                dibujo.Imagen.color = new Color(0.66f, 0.58f, 0.62f);
                _publico.Add(new Hincha { Dibujo = dibujo, Lugar = lugar, Ritmo = 5f + (float)azar.NextDouble() * 3f });
                ids.RemoveAt(cual);
            }
        }

        private void PintarAmbiente(Luchador yo, float dt)
        {
            _euforia = Mathf.Max(0f, _euforia - dt * 0.9f);
            foreach (var h in _publico)
            {
                float alto = 5f + 46f * Mathf.Clamp01(_euforia);
                h.Dibujo.Rect.anchoredPosition = h.Lugar + Vector2.up * (alto * Mathf.Abs(Mathf.Sin(Time.unscaledTime * h.Ritmo + h.Lugar.x)));
            }
            _sombra = Mathf.Max(0f, _sombra - dt * 1.6f);
            _rayas = Mathf.Max(0f, _rayas - dt * 3.4f);
            _penumbra.color = new Color(0.05f, 0.02f, 0.06f, 0.62f * Mathf.Clamp01(_sombra));
            _lineas.color = new Color(1f, 0.96f, 0.86f, 0.75f * Mathf.Clamp01(_rayas));
            _lineas.rectTransform.localScale = Vector3.one * (1.05f + 0.06f * Mathf.Sin(Time.unscaledTime * 60f));
            float vida = yo.Reglas.Vida / (float)Peleador.VidaMaxima;
            float alerta = vida > 0.25f || _tiempoPelea <= 0f ? 0f : 0.32f + 0.26f * Mathf.Sin(Time.unscaledTime * 7f);
            _peligro.color = new Color(0.90f, 0.08f, 0.05f, Mathf.MoveTowards(_peligro.color.a, Mathf.Max(alerta, 0.6f * Mathf.Clamp01(yo.Rojo / 0.22f)), dt * 4f));
        }

        private void CrearPantalla(RectTransform escena)
        {
            _lineas = Imagen("Lineas", escena, VsPiezas.Una("fx_lineas"), Color.clear, Vector2.zero, Vector2.zero);
            Estirar(_lineas.rectTransform);
            _peligro = Imagen("Peligro", escena, VsPiezas.Una("fx_borde"), Color.clear, Vector2.zero, Vector2.zero);
            Estirar(_peligro.rectTransform);
        }

        // ---------- Golpes en pantalla ----------

        private void Impacto(RectTransform mundo, Luchador pega, Luchador recibe, GolpePelea g, ResultadoGolpe r, ref float congelado, ref float sacudida)
        {
            if (r == ResultadoGolpe.Nada) return;
            float sentido = recibe.Reglas.X >= pega.Reglas.X ? 1f : -1f;
            Vector2 lugar = new Vector2(recibe.Reglas.X * Px - sentido * 70f, CentroEnPiso + recibe.Reglas.Y * Px + AlturaGolpe(pega.Reglas.Estado));
            if (r == ResultadoGolpe.Bloqueado)
            {
                Efecto("bloqueo", 0.8f);
                StartCoroutine(Tirita(mundo, "fx_bloqueo", 112, lugar, Vector2.one * 330f, 0.24f, sentido));
                StartCoroutine(Polvo(mundo, new Vector2(recibe.Reglas.X * Px - sentido * 50f, Suelo), 170f, sentido));
                recibe.Vida.Temblor = Mathf.Max(recibe.Vida.Temblor, 0.3f);
                congelado = Mathf.Max(congelado, 0.04f);
                sacudida = Mathf.Max(sacudida, 0.15f);
                return;
            }
            bool remate = r == ResultadoGolpe.Nocaut || pega.Reglas.Estado == EstadoPelea.Remate;
            bool fuerte = r != ResultadoGolpe.Golpe || g.Dano >= 9;
            Efecto(fuerte ? "patada" : "puno", fuerte ? 1f : 0.85f);
            StartCoroutine(Tirita(mundo, fuerte ? "fx_fuerte" : "fx_golpe", 112, lugar, Vector2.one * (remate ? 660f : fuerte ? 520f : 330f), fuerte ? 0.34f : 0.24f, sentido));
            StartCoroutine(Onda(mundo, lugar, fuerte ? 560f : 260f));
            StartCoroutine(Onomatopeya(mundo, lugar + new Vector2(sentido * 60f, fuerte ? 200f : 140f), Palabra(pega.Reglas.Estado, r, fuerte)));
            if (fuerte) Lanzar(mundo, lugar, 5, sentido, i => Resources.Load<Sprite>("UI/Icons/ui_icon_star_3d"), Color.white, 58f);
            if (r == ResultadoGolpe.RompeGuardia)
            {
                Efecto("choque", 0.8f);
                Lanzar(mundo, lugar, 14, sentido, i => VsPiezas.Una("fx_vidrio"), new Color(0.72f, 0.92f, 1f), 46f);
            }
            if (r == ResultadoGolpe.Derribo || r == ResultadoGolpe.Nocaut)
                Lanzar(mundo, lugar, remate ? 12 : 7, sentido, i => IconoComida(i), Color.white, 74f);
            if (fuerte) _rayas = 1f;
            if (remate) _sombra = 1.2f;
            _euforia = Mathf.Max(_euforia, remate ? 1.6f : fuerte ? 1f : 0.35f);
            congelado = Mathf.Max(congelado, remate ? 0.17f : fuerte ? 0.10f : 0.05f);
            sacudida = Mathf.Max(sacudida, remate ? 0.85f : fuerte ? 0.6f : 0.25f);
            recibe.Rojo = 0.22f;
            recibe.Vida.Temblor = fuerte ? 1f : 0.55f;
            pega.UltimoGolpe = Time.unscaledTime;
            recibe.UltimoGolpe = -9f; // le cortaron el suyo
        }

        private static string Palabra(EstadoPelea ataque, ResultadoGolpe r, bool fuerte)
        {
            if (r == ResultadoGolpe.RompeGuardia) return "¡CRACK!";
            if (r == ResultadoGolpe.Nocaut) return "¡KABOOM!";
            switch (ataque)
            {
                case EstadoPelea.Gancho: return "¡ZAS!";
                case EstadoPelea.Remate: return "¡POOM!";
                case EstadoPelea.Barrida: return "¡FIUUU!";
                case EstadoPelea.Patada: case EstadoPelea.PatadaAerea: return "¡TOMA!";
                default: return fuerte ? "¡POOM!" : "¡PAF!";
            }
        }

        private static float AlturaGolpe(EstadoPelea ataque) =>
            ataque == EstadoPelea.Barrida ? -150f : ataque == EstadoPelea.Patada ? -20f : ataque == EstadoPelea.Gancho || ataque == EstadoPelea.Remate ? 100f : 45f;

        private static Sprite IconoComida(int i)
        {
            var dato = Resources.Load<IngredientSO>("Ingredients/" + Comida[i % Comida.Length]);
            return dato != null ? dato.icon : null;
        }

        // ---------- Efectos sueltos ----------

        /// <summary>Pasa una animación una vez y se borra.</summary>
        private static IEnumerator Tirita(RectTransform mundo, string nombre, int ancho, Vector2 lugar, Vector2 medida, float segundos, float sentido)
        {
            var cuadros = VsPiezas.Tira(nombre, ancho);
            if (cuadros.Length == 0) yield break;
            var dibujo = Imagen(nombre, mundo, cuadros[0], Color.white, lugar, medida);
            dibujo.rectTransform.localScale = new Vector3(sentido < 0f ? -1f : 1f, 1f, 1f);
            yield return Animar(segundos, t => { if (dibujo != null) dibujo.sprite = cuadros[Mathf.Min((int)(t * cuadros.Length), cuadros.Length - 1)]; });
            if (dibujo != null) Destroy(dibujo.gameObject);
        }

        /// <summary>Polvo a ras de piso. El lugar es donde pisa.</summary>
        private static IEnumerator Polvo(RectTransform mundo, Vector2 pie, float ancho, float sentido) =>
            Tirita(mundo, "fx_polvo", 96, pie + Vector2.up * (ancho * 0.28f), new Vector2(ancho, ancho * 0.667f), 0.36f, sentido);

        /// <summary>Suelta trozos que saltan, caen y rebotan en el piso.</summary>
        private void Lanzar(RectTransform mundo, Vector2 desde, int cuantos, float sentido, System.Func<int, Sprite> dibujo, Color color, float medida)
        {
            int primero = Random.Range(0, 10);
            for (int i = 0; i < cuantos; i++)
            {
                var sprite = dibujo(primero + i);
                if (sprite == null) continue;
                var trozo = Imagen("Trozo", mundo, sprite, color, desde, Vector2.one * medida * Random.Range(0.75f, 1.2f));
                trozo.preserveAspect = true;
                StartCoroutine(Volar(trozo, desde, new Vector2(sentido * Random.Range(-160f, 620f), Random.Range(420f, 1050f)), Random.Range(-620f, 620f)));
            }
        }

        private static IEnumerator Volar(Image trozo, Vector2 lugar, Vector2 velocidad, float giro)
        {
            Color color = trozo.color;
            float angulo = 0f, piso = Suelo + Random.Range(-70f, 25f);
            for (float t = 0f; t < 1.3f && trozo != null; t += Time.unscaledDeltaTime)
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                velocidad.y -= 2500f * dt;
                lugar += velocidad * dt;
                angulo += giro * dt;
                if (lugar.y < piso && velocidad.y < 0f)
                {
                    lugar.y = piso;
                    velocidad = new Vector2(velocidad.x * 0.55f, -velocidad.y * 0.38f);
                    giro *= 0.5f;
                }
                trozo.rectTransform.anchoredPosition = lugar;
                trozo.rectTransform.localRotation = Quaternion.Euler(0f, 0f, angulo);
                trozo.color = new Color(color.r, color.g, color.b, Mathf.Clamp01((1.3f - t) * 3f));
                yield return null;
            }
            if (trozo != null) Destroy(trozo.gameObject);
        }

        /// <summary>Caída al suelo: grieta, polvo a los dos lados y golpe seco.</summary>
        private void Azotar(RectTransform mundo, Luchador l)
        {
            var pie = new Vector2(l.Reglas.X * Px, Suelo);
            StartCoroutine(Grieta(mundo, l, pie));
            StartCoroutine(Polvo(mundo, pie + Vector2.right * 130f, 330f, 1f));
            StartCoroutine(Polvo(mundo, pie + Vector2.left * 130f, 330f, -1f));
            Efecto("choque", 0.45f);
            _euforia = Mathf.Max(_euforia, 0.8f);
        }

        private static IEnumerator Grieta(RectTransform mundo, Luchador l, Vector2 pie)
        {
            var grieta = Imagen("GrietaPiso", mundo, VsPiezas.Una("fx_grieta"), Color.white, pie + Vector2.down * 12f, new Vector2(430f, 134f));
            grieta.transform.SetSiblingIndex(l.Sombra.GetSiblingIndex()); // debajo de los chefs
            yield return Animar(1.6f, t =>
            {
                if (grieta == null) return;
                grieta.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(t * 9f));
                grieta.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - t) * 2.5f));
            });
            if (grieta != null) Destroy(grieta.gameObject);
        }

        /// <summary>Silueta que queda atrás en los movimientos rápidos.</summary>
        private static IEnumerator Fantasma(RectTransform mundo, Luchador l)
        {
            var origen = l.Dibujo.Rect;
            var copia = Imagen("Silueta", mundo, l.Dibujo.Imagen.sprite, Color.clear, origen.anchoredPosition, origen.sizeDelta);
            copia.preserveAspect = true;
            copia.rectTransform.localRotation = origen.localRotation;
            copia.rectTransform.localScale = origen.localScale;
            copia.transform.SetSiblingIndex(l.Dibujo.transform.GetSiblingIndex());
            Color color = Color.Lerp(l.Vida.Lado, Color.white, 0.35f);
            yield return Animar(0.26f, t => { if (copia != null) copia.color = new Color(color.r, color.g, color.b, 0.55f * (1f - t)); });
            if (copia != null) Destroy(copia.gameObject);
        }

        /// <summary>Polvo, siluetas y fuego que acompañan al chef según lo que esté haciendo.</summary>
        private void PintarRastro(RectTransform mundo, Luchador l, bool cambio, float dt)
        {
            var p = l.Reglas;
            var pie = new Vector2(p.X * Px, Suelo);
            bool aire = p.EnElAire;
            if (aire != l.EnAireAntes)
            {
                if (p.Estado != EstadoPelea.Caido) StartCoroutine(Polvo(mundo, pie, aire ? 210f : 270f, p.Mira));
                l.EnAireAntes = aire;
            }
            if (cambio && p.Estado == EstadoPelea.Caido) Azotar(mundo, l);
            if (cambio && (p.Estado == EstadoPelea.Carrera || p.Estado == EstadoPelea.Barrida))
                StartCoroutine(Polvo(mundo, pie - Vector2.right * (Mathf.Sign(p.VelX) * 60f), 260f, p.VelX < 0f ? 1f : -1f));

            l.ProximoFantasma -= dt;
            bool veloz = p.Estado == EstadoPelea.Carrera || p.Estado == EstadoPelea.Remate || p.Estado == EstadoPelea.Gancho || p.Estado == EstadoPelea.PatadaAerea;
            if (veloz && l.ProximoFantasma <= 0f && l.Dibujo.Imagen.sprite != null)
            {
                StartCoroutine(Fantasma(mundo, l));
                l.ProximoFantasma = 0.045f;
            }

            // Desde el tercer golpe seguido el chef arde; desde el quinto, más alto.
            bool arde = p.Combo >= 3 && Time.unscaledTime - l.UltimoGolpe < 1.1f;
            var cuadros = VsPiezas.Tira("fx_fuego", 96);
            float alfa = Mathf.MoveTowards(l.Fuego.color.a, arde && cuadros.Length > 0 ? 0.9f : 0f, dt * 5f);
            l.Fuego.color = new Color(1f, 1f, 1f, alfa);
            l.Fuego.rectTransform.localScale = Vector3.one * (p.Combo >= 5 ? 1.25f : 1f);
            if (alfa <= 0f) return;
            l.Fuego.sprite = cuadros[(int)(Time.unscaledTime * 13f) % cuadros.Length];
            l.Fuego.rectTransform.anchoredPosition = new Vector2(p.X * Px, CentroEnPiso + p.Y * Px + (p.Combo >= 5 ? 105f : 40f));
        }
    }
}
