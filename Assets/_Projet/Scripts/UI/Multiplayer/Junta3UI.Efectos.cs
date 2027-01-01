using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Economy;
using VillaDelChef.Network.Modes;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>Escenario, público y efectos compartidos entre la pelea y la escuela de pelea.</summary>
    internal sealed class ArenaPelea
    {
        private const float Px = Junta3UI.Px;
        private const float CentroEnPiso = Junta3UI.CentroEnPiso;
        private const float Suelo = Junta3UI.Suelo;
        private const float Zancada = 2.1f;
        internal static readonly int[] Billetes = { 1000, 5000, 10000, 20000 };
        internal static readonly int[] Monedas = { 500, 100, 50, 10 };

        private readonly MonoBehaviour _host;
        private readonly int _semilla;
        private readonly string _miPersonaje;
        private readonly string _rivalPersonaje;
        private readonly EscenarioVs _escenario;
        private readonly bool _esDeDia;
        private readonly Sprite _fondoExtra;
        private readonly bool _conPublico;
        private readonly List<Hincha> _publico = new List<Hincha>();
        private CieloCerro _cieloCerro;
        private float _euforia;
        private Image _penumbra, _lineas, _peligro;
        private float _sombra, _rayas;

        private sealed class Hincha
        {
            public Junta3Chef Dibujo;
            public Vector2 Lugar;
            public float Ritmo;
        }

        public ArenaPelea(MonoBehaviour host, int semilla, string miPersonaje, string rivalPersonaje, EscenarioVs escenario = EscenarioVs.Cocina, bool? esDeDia = null,
            Sprite fondoExtra = null, bool conPublico = true)
        {
            _host = host;
            _semilla = semilla;
            _miPersonaje = miPersonaje;
            _rivalPersonaje = rivalPersonaje;
            _escenario = escenario;
            _fondoExtra = fondoExtra;
            _conPublico = conPublico;
            _esDeDia = esDeDia ?? EscenarioPelea.EsDeDia(semilla);
        }

        public void SubirEuforia(float valor, bool sombra = false, bool rayas = false)
        {
            _euforia = Mathf.Max(_euforia, valor);
            if (sombra) _sombra = 1.6f;
            if (rayas) _rayas = 1.4f;
        }

        public void Escenario(RectTransform mundo, int ronda = 1)
        {
            _publico.Clear();
            _euforia = _sombra = _rayas = 0f;
            _cieloCerro = _escenario == EscenarioVs.Cerro ? CieloCerro.IntentarCrear(mundo, _semilla, _esDeDia, ronda) : null;
            if (_cieloCerro == null)
            {
                var spriteFondo = _fondoExtra != null ? _fondoExtra : Junta3UI.SpriteEscenario(_escenario);
                var fondo = Junta3UI.Imagen("Cocina", mundo, spriteFondo, spriteFondo != null ? Color.white : Color.clear, new Vector2(0f, -40f), new Vector2(3200f, 1520f));
                if (spriteFondo == null) fondo.enabled = false;
            }
            if (_escenario == EscenarioVs.Cocina && _fondoExtra == null)
                Junta3UI.Imagen("Brasas", mundo, VsEfectos.Brillo, new Color(1f, 0.60f, 0.22f, 0.20f), new Vector2(0f, 40f), new Vector2(620f, 460f));
            else if (_escenario == EscenarioVs.Comedor)
                Junta3UI.Imagen("Brasas", mundo, VsEfectos.Brillo, new Color(1f, 0.72f, 0.36f, 0.10f), new Vector2(0f, 40f), new Vector2(620f, 460f));
            else if (_escenario == EscenarioVs.Casino)
                Junta3UI.Imagen("Brasas", mundo, VsEfectos.Brillo, new Color(1f, 0.84f, 0.42f, 0.14f), new Vector2(0f, 40f), new Vector2(620f, 460f));
            else if (_escenario == EscenarioVs.Terminal)
                Junta3UI.Imagen("Brasas", mundo, VsEfectos.Brillo, new Color(0.82f, 0.90f, 1f, 0.09f), new Vector2(0f, 40f), new Vector2(620f, 460f));
            else if (_escenario == EscenarioVs.Rio)
                Junta3UI.Imagen("Brasas", mundo, VsEfectos.Brillo, new Color(1f, 0.56f, 0.24f, 0.18f), new Vector2(0f, 40f), new Vector2(620f, 460f));
            if (_conPublico) Publico(mundo);
            _penumbra = Junta3UI.Imagen("Penumbra", mundo, null, Color.clear, new Vector2(0f, -40f), new Vector2(3600f, 1900f));
        }

        public void CambiarRonda(int ronda) => _cieloCerro?.CambiarRonda(ronda);

        private static Color TintePublico(EscenarioVs escenario, bool esDeDia)
        {
            switch (escenario)
            {
                case EscenarioVs.Plaza: return new Color(0.86f, 0.86f, 0.88f);
                case EscenarioVs.Cerro: return esDeDia ? new Color(0.84f, 0.84f, 0.86f) : new Color(0.70f, 0.60f, 0.72f);
                case EscenarioVs.Comedor: return new Color(0.74f, 0.64f, 0.58f);
                case EscenarioVs.Casino: return new Color(0.80f, 0.68f, 0.70f);
                case EscenarioVs.Rio: return new Color(0.86f, 0.70f, 0.66f);
                case EscenarioVs.Terminal: return new Color(0.66f, 0.68f, 0.80f);
                default: return new Color(0.66f, 0.58f, 0.62f);
            }
        }

        private void Publico(RectTransform mundo)
        {
            var ids = CharacterCatalog.GetIds(CharacterFilter.Customer);
            ids.Remove(_miPersonaje);
            ids.Remove(_rivalPersonaje);
            float[] lugares = { -1230f, -730f, -545f, 545f, 700f, 1000f };
            var azar = new System.Random(_semilla);
            foreach (float x in lugares)
            {
                if (ids.Count == 0) return;
                int cual = azar.Next(ids.Count);
                var lugar = new Vector2(x, -78f);
                Junta3UI.Imagen("SombraPublico", mundo, VsEfectos.Brillo, new Color(0f, 0f, 0f, 0.55f), new Vector2(x, -222f), new Vector2(210f, 46f));
                var dibujo = Junta3Chef.Crear(mundo, ids[cual], CharacterOutfit.Normal, x < 0f ? Vector2.right : Vector2.left, 330f);
                if (Mathf.Abs(x) < 720f) dibujo.Mirar(Vector2.down);
                dibujo.Quieto();
                dibujo.Rect.anchoredPosition = lugar;
                dibujo.Imagen.color = _fondoExtra == null ? TintePublico(_escenario, _esDeDia)
                    : _esDeDia ? new Color(0.86f, 0.86f, 0.88f) : new Color(0.66f, 0.68f, 0.80f);
                _publico.Add(new Hincha { Dibujo = dibujo, Lugar = lugar, Ritmo = 5f + (float)azar.NextDouble() * 3f });
                ids.RemoveAt(cual);
            }
        }

        public void CrearPantalla(RectTransform escena)
        {
            _lineas = Junta3UI.Imagen("Lineas", escena, VsPiezas.Una("fx_lineas"), Color.clear, Vector2.zero, Vector2.zero);
            Junta3UI.Estirar(_lineas.rectTransform);
            _peligro = Junta3UI.Imagen("Peligro", escena, VsPiezas.Una("fx_borde"), Color.clear, Vector2.zero, Vector2.zero);
            Junta3UI.Estirar(_peligro.rectTransform);
        }

        public void PintarAmbiente(Junta3UI.Luchador yo, float dt, float tiempoPelea)
        {
            BilletePapel.Ritmo = dt / Mathf.Clamp(Time.unscaledDeltaTime, 0.0001f, 0.05f);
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
            float alerta = vida > 0.25f || tiempoPelea <= 0f ? 0f : 0.32f + 0.26f * Mathf.Sin(Time.unscaledTime * 7f);
            _peligro.color = new Color(0.90f, 0.08f, 0.05f, Mathf.MoveTowards(_peligro.color.a, Mathf.Max(alerta, 0.6f * Mathf.Clamp01(yo.Rojo / 0.22f)), dt * 4f));
        }

        public void Impacto(RectTransform mundo, Junta3UI.Luchador pega, Junta3UI.Luchador recibe, GolpePelea g, ResultadoGolpe r, ref float congelado, ref float sacudida)
        {
            if (r == ResultadoGolpe.Nada) return;
            float sentido = recibe.Reglas.X >= pega.Reglas.X ? 1f : -1f;
            Vector2 lugar = new Vector2(recibe.Reglas.X * Px - sentido * 70f, CentroEnPiso + recibe.Reglas.Y * Px + AlturaGolpe(pega.Reglas.Estado));
            if (r == ResultadoGolpe.Bloqueado)
            {
                Junta3UI.Efecto("bloqueo", 0.8f);
                _host.StartCoroutine(Junta3UI.Tirita(mundo, "fx_bloqueo", 112, lugar, Vector2.one * 330f, 0.24f, sentido));
                _host.StartCoroutine(Polvo(mundo, new Vector2(recibe.Reglas.X * Px - sentido * 50f, Suelo), 170f, sentido));
                if (recibe.Vida != null) recibe.Vida.Temblor = Mathf.Max(recibe.Vida.Temblor, 0.3f);
                congelado = Mathf.Max(congelado, 0.04f);
                sacudida = Mathf.Max(sacudida, 0.15f);
                return;
            }
            bool remate = r == ResultadoGolpe.Nocaut || pega.Reglas.Estado == EstadoPelea.Remate;
            bool fuerte = r != ResultadoGolpe.Golpe || g.Dano >= 9;
            Junta3UI.Efecto(fuerte ? "patada" : "puno", fuerte ? 1f : 0.85f);
            _host.StartCoroutine(Junta3UI.Tirita(mundo, fuerte ? "fx_fuerte" : "fx_golpe", 112, lugar, Vector2.one * (remate ? 660f : fuerte ? 520f : 330f), fuerte ? 0.34f : 0.24f, sentido));
            _host.StartCoroutine(Junta3UI.Onda(mundo, lugar, fuerte ? 560f : 260f));
            _host.StartCoroutine(Junta3UI.Onomatopeya(mundo, lugar + new Vector2(sentido * 60f, fuerte ? 200f : 140f), Palabra(pega.Reglas.Estado, r, fuerte)));
            if (fuerte) Lanzar(_host, mundo, lugar, 5, sentido, i => Resources.Load<Sprite>("UI/Icons/ui_icon_star_3d"), Color.white, 58f);
            if (r == ResultadoGolpe.RompeGuardia)
            {
                Junta3UI.Efecto("choque", 0.8f);
                Lanzar(_host, mundo, lugar, 14, sentido, i => VsPiezas.Una("fx_vidrio"), new Color(0.72f, 0.92f, 1f), 46f);
            }
            if (r == ResultadoGolpe.Derribo || r == ResultadoGolpe.Nocaut)
                BotarBilletes(mundo, recibe.Sombra, lugar, remate ? 14 : 8, sentido);
            else if (fuerte)
                BotarBilletes(mundo, recibe.Sombra, lugar, 3, sentido);
            if (r == ResultadoGolpe.Nocaut) LloverBilletes(mundo, recibe.Sombra, lugar.x);
            if (fuerte) BilletePapel.Soplar(lugar.x, 260f, 0.6f);
            if (fuerte) _rayas = 1f;
            if (remate) _sombra = 1.2f;
            _euforia = Mathf.Max(_euforia, remate ? 1.6f : fuerte ? 1f : 0.35f);
            congelado = Mathf.Max(congelado, remate ? 0.17f : fuerte ? 0.10f : 0.05f);
            sacudida = Mathf.Max(sacudida, remate ? 0.85f : fuerte ? 0.6f : 0.25f);
            recibe.Rojo = 0.22f;
            if (recibe.Vida != null) recibe.Vida.Temblor = fuerte ? 1f : 0.55f;
            pega.UltimoGolpe = Time.unscaledTime;
            recibe.UltimoGolpe = -9f;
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

        private static void BotarBilletes(RectTransform mundo, Transform capa, Vector2 desde, int cuantos, float sentido)
        {
            int primero = Random.Range(0, Billetes.Length);
            for (int i = 0; i < cuantos; i++)
                BilletePapel.Soltar(mundo, DineroChileno.Dibujo(Billetes[(primero + i) % Billetes.Length]), desde + Random.insideUnitCircle * 40f,
                    new Vector2(sentido * Random.Range(-320f, 760f), Random.Range(620f, 1380f)), Suelo + Random.Range(-90f, 34f), capa);
        }

        private static void LloverBilletes(RectTransform mundo, Transform capa, float x)
        {
            for (int i = 0; i < 16; i++)
                BilletePapel.Soltar(mundo, DineroChileno.Dibujo(Billetes[i % Billetes.Length]), new Vector2(x + Random.Range(-720f, 720f), Random.Range(560f, 700f)),
                    Vector2.down * 60f, Suelo + Random.Range(-90f, 34f), capa, Random.Range(0f, 0.6f), 1.9f);
        }

        internal static IEnumerator Polvo(RectTransform mundo, Vector2 pie, float ancho, float sentido) =>
            Junta3UI.Tirita(mundo, "fx_polvo", 96, pie + Vector2.up * (ancho * 0.28f), new Vector2(ancho, ancho * 0.667f), 0.36f, sentido);

        internal static void Lanzar(MonoBehaviour host, RectTransform mundo, Vector2 desde, int cuantos, float sentido, System.Func<int, Sprite> dibujo, Color color, float medida)
        {
            int primero = Random.Range(0, 10);
            for (int i = 0; i < cuantos; i++)
            {
                var sprite = dibujo(primero + i);
                if (sprite == null) continue;
                var trozo = Junta3UI.Imagen("Trozo", mundo, sprite, color, desde, Vector2.one * medida * Random.Range(0.75f, 1.2f));
                trozo.preserveAspect = true;
                host.StartCoroutine(Volar(trozo, desde, new Vector2(sentido * Random.Range(-160f, 620f), Random.Range(420f, 1050f)), Random.Range(-620f, 620f)));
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
            if (trozo != null) Object.Destroy(trozo.gameObject);
        }

        private void Azotar(RectTransform mundo, Junta3UI.Luchador l)
        {
            var pie = new Vector2(l.Reglas.X * Px, Suelo);
            _host.StartCoroutine(Grieta(mundo, l.Sombra, pie));
            _host.StartCoroutine(Polvo(mundo, pie + Vector2.right * 130f, 330f, 1f));
            _host.StartCoroutine(Polvo(mundo, pie + Vector2.left * 130f, 330f, -1f));
            BilletePapel.Soplar(pie.x, 480f, 1f);
            Junta3UI.Efecto("choque", 0.45f);
            _euforia = Mathf.Max(_euforia, 0.8f);
        }

        internal static IEnumerator Grieta(RectTransform mundo, Transform delante, Vector2 pie)
        {
            var grieta = Junta3UI.Imagen("GrietaPiso", mundo, VsPiezas.Una("fx_grieta"), Color.white, pie + Vector2.down * 12f, new Vector2(430f, 134f));
            grieta.transform.SetSiblingIndex(delante.GetSiblingIndex());
            yield return Junta3UI.Animar(1.6f, t =>
            {
                if (grieta == null) return;
                grieta.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(t * 9f));
                grieta.color = new Color(1f, 1f, 1f, Mathf.Clamp01((1f - t) * 2.5f));
            });
            if (grieta != null) Object.Destroy(grieta.gameObject);
        }

        private static IEnumerator Fantasma(RectTransform mundo, Junta3UI.Luchador l)
        {
            var origen = l.Dibujo.Rect;
            var copia = Junta3UI.Imagen("Silueta", mundo, l.Dibujo.Imagen.sprite, Color.clear, origen.anchoredPosition, origen.sizeDelta);
            copia.preserveAspect = true;
            copia.rectTransform.localRotation = origen.localRotation;
            copia.rectTransform.localScale = origen.localScale;
            copia.transform.SetSiblingIndex(l.Dibujo.transform.GetSiblingIndex());
            Color color = Color.Lerp(l.Vida != null ? l.Vida.Lado : Junta3UI.RojoVs, Color.white, 0.35f);
            yield return Junta3UI.Animar(0.26f, t => { if (copia != null) copia.color = new Color(color.r, color.g, color.b, 0.55f * (1f - t)); });
            if (copia != null) Object.Destroy(copia.gameObject);
        }

        private static IEnumerator Estela(RectTransform mundo, Junta3UI.Luchador l, float medida, Vector2 desde, Vector2 hasta, float giro)
        {
            float mira = l.Reglas.Mira;
            var estela = Junta3UI.Imagen("Estela", mundo, VsEfectos.Estela, Color.white, Vector2.zero, Vector2.one * medida);
            estela.rectTransform.localScale = new Vector3(mira, 1f, 1f);
            yield return Junta3UI.Animar(0.17f, t =>
            {
                if (estela == null || l.Dibujo == null) return;
                Vector2 lugar = Vector2.Lerp(desde, hasta, t);
                estela.rectTransform.anchoredPosition = l.Dibujo.Rect.anchoredPosition + new Vector2(lugar.x * mira, lugar.y);
                estela.rectTransform.localRotation = Quaternion.Euler(0f, 0f, mira * Mathf.Lerp(giro, -giro * 0.4f, t));
                estela.color = new Color(1f, 1f, 1f, t < 0.25f ? t * 4f : (1f - t) / 0.75f);
            });
            if (estela != null) Object.Destroy(estela.gameObject);
        }

        public void Pintar(RectTransform mundo, Junta3UI.Luchador l, float dt)
        {
            var p = l.Reglas;
            float duracion = Peleador.Duracion(p.Estado, p.Cadena), avance = Mathf.Clamp01(p.Tiempo / duracion);
            bool cambio = p.Estado != l.EstadoAntes || p.Cadena != l.CadenaAntes;
            if (cambio)
            {
                if (p.Atacando)
                {
                    Junta3UI.Efecto("aire", 0.7f);
                    if (p.Estado == EstadoPelea.Puno) _host.StartCoroutine(Estela(mundo, l, p.Cadena >= 3 ? 300f : 200f, new Vector2(40f, 20f), new Vector2(190f, 40f), p.Cadena == 2 ? -50f : 50f));
                    else if (p.Estado == EstadoPelea.Barrida) _host.StartCoroutine(Estela(mundo, l, 340f, new Vector2(20f, -165f), new Vector2(230f, -165f), 12f));
                    else if (p.Estado == EstadoPelea.Gancho) _host.StartCoroutine(Estela(mundo, l, 340f, new Vector2(90f, -90f), new Vector2(120f, 190f), 95f));
                    else if (p.Estado == EstadoPelea.Remate) _host.StartCoroutine(Estela(mundo, l, 430f, new Vector2(-60f, 40f), new Vector2(240f, 70f), 60f));
                    else if (p.Estado == EstadoPelea.Patada) _host.StartCoroutine(Estela(mundo, l, 320f, new Vector2(20f, -120f), new Vector2(210f, 0f), -70f));
                    else _host.StartCoroutine(Estela(mundo, l, 320f, new Vector2(30f, 40f), new Vector2(180f, -90f), 60f));
                }
                l.EstadoAntes = p.Estado;
                l.CadenaAntes = p.Cadena;
            }

            float mira = p.Mira, giro = 0f, ancho = 1f, alto = 1f;
            Vector2 corre = Vector2.zero;
            bool camina = false;
            PosePelea pose = PosePelea.Guardia;
            float cuadro = avance;
            float golpe = Mathf.Sin(Mathf.Clamp01(p.Tiempo / Mathf.Min(duracion, 0.28f)) * Mathf.PI);
            switch (p.Estado)
            {
                case EstadoPelea.Guardia:
                    cuadro = Mathf.Repeat(Time.unscaledTime * 1.6f, 1f);
                    float respira = Mathf.Sin(Time.unscaledTime * 8f + mira);
                    alto = 1f + 0.018f * respira;
                    ancho = 1f - 0.012f * respira;
                    break;
                case EstadoPelea.Caminar:
                    camina = true;
                    cuadro = Mathf.Repeat(p.X * mira / Zancada, 1f);
                    giro = p.VelX * mira > 0f ? -5f : 5f;
                    break;
                case EstadoPelea.Carrera:
                    camina = true;
                    cuadro = Mathf.Repeat(p.X * mira / (Zancada * 1.6f), 1f);
                    giro = p.VelX * mira > 0f ? -16f : 12f;
                    break;
                case EstadoPelea.Agachado:
                    pose = PosePelea.Agachado;
                    cuadro = Mathf.Repeat(Time.unscaledTime * 1.6f, 1f);
                    alto = 0.74f;
                    ancho = 1.08f;
                    corre.y = -54f;
                    break;
                case EstadoPelea.Barrida:
                    pose = PosePelea.Barrida;
                    alto = 0.72f;
                    giro = 34f * golpe;
                    corre = new Vector2(70f * golpe, -58f);
                    break;
                case EstadoPelea.Gancho:
                    pose = PosePelea.Gancho;
                    giro = 14f * golpe;
                    alto = 1f + 0.16f * golpe;
                    corre = new Vector2(40f, 60f) * golpe;
                    break;
                case EstadoPelea.Remate:
                    pose = PosePelea.Remate;
                    giro = 26f * golpe;
                    ancho = Mathf.Max(0.15f, Mathf.Abs(Mathf.Cos(avance * Mathf.PI * 2f)));
                    corre = new Vector2(80f, 40f) * golpe;
                    break;
                case EstadoPelea.Salto:
                    pose = PosePelea.Salto;
                    cuadro = p.VelY > 4f ? 0.3f : p.VelY > -4f ? 0.6f : 0.9f;
                    alto = 1f + 0.10f * Mathf.Clamp01(Mathf.Abs(p.VelY) / 10f);
                    ancho = 2f - alto;
                    giro = -6f;
                    break;
                case EstadoPelea.Puno:
                    pose = PosePelea.Puno;
                    giro = -(p.Cadena >= 3 ? 26f : 15f) * golpe;
                    corre.x = (p.Cadena >= 3 ? 75f : 48f) * golpe;
                    ancho = 1f + 0.08f * golpe;
                    break;
                case EstadoPelea.Patada:
                    pose = PosePelea.Patada;
                    giro = 30f * Mathf.Sin(avance * Mathf.PI);
                    corre = new Vector2(65f, 22f) * Mathf.Sin(avance * Mathf.PI);
                    break;
                case EstadoPelea.PatadaAerea:
                    pose = PosePelea.PatadaAerea;
                    giro = Mathf.Lerp(0f, 52f, Mathf.Clamp01(p.Tiempo * 9f));
                    break;
                case EstadoPelea.Defensa:
                    pose = PosePelea.Defensa;
                    cuadro = Mathf.Clamp01(p.Tiempo * 5f) * 0.7f;
                    alto = 0.93f;
                    ancho = 1.03f;
                    corre = new Vector2(-14f, -14f);
                    giro = 5f;
                    break;
                case EstadoPelea.Golpeado:
                    pose = p.EnElAire && p.Tiempo > 0.06f ? PosePelea.Volando : PosePelea.Golpeado;
                    giro = p.EnElAire ? Mathf.Lerp(20f, 88f, Mathf.Clamp01(p.Tiempo * 2.4f)) : 20f * (1f - Mathf.Clamp01(p.Tiempo / 0.5f));
                    corre.x = -20f;
                    break;
                case EstadoPelea.Caido:
                    pose = PosePelea.Caido;
                    cuadro = Mathf.Clamp(p.Tiempo * 2f, 0.5f, 0.99f);
                    giro = 88f;
                    corre.y = -120f;
                    break;
                case EstadoPelea.Victoria:
                    pose = PosePelea.Victoria;
                    corre.y = 26f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f));
                    break;
            }
            if (l.Dibujo.TieneHojaPelea)
            {
                if (camina) pose = PosePelea.Caminar;
                giro = p.Estado == EstadoPelea.Carrera ? giro * 0.6f : 0f;
                if (p.Estado != EstadoPelea.Guardia && p.Estado != EstadoPelea.Agachado) ancho = alto = 1f;
                else if (p.Estado == EstadoPelea.Agachado) { ancho = 1f; alto = 1f + 0.012f * Mathf.Sin(Time.unscaledTime * 8f); }
                corre = p.Estado == EstadoPelea.Victoria ? corre : camina ? new Vector2(0f, 9f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 15f))) : Vector2.zero;
                camina = false;
            }
            if (p.Estado != EstadoPelea.Victoria) l.Dibujo.Actuar(p.Mira, camina, false);
            if (!camina) l.Dibujo.Pose(pose, cuadro);
            l.Giro = Mathf.Lerp(l.Giro, giro, 1f - Mathf.Exp(-34f * dt));
            var rt = l.Dibujo.Rect;
            rt.anchoredPosition = new Vector2(p.X * Px + corre.x * mira, CentroEnPiso + p.Y * Px + corre.y);
            rt.localRotation = Quaternion.Euler(0f, 0f, l.Giro * mira);
            rt.localScale = new Vector3(ancho, alto, 1f);

            l.Rojo = Mathf.Max(0f, l.Rojo - dt);
            var tinte = Color.Lerp(Color.white, new Color(1f, 0.42f, 0.36f), l.Rojo / 0.22f);
            tinte.a = p.Protegido && p.Estado != EstadoPelea.Caido && p.Estado != EstadoPelea.Victoria && Mathf.Repeat(Time.unscaledTime, 0.16f) < 0.07f ? 0.25f : 1f;
            l.Dibujo.Imagen.color = tinte;

            l.Sombra.anchoredPosition = new Vector2(p.X * Px, Suelo);
            l.Sombra.localScale = Vector3.one * Mathf.Lerp(1f, 0.55f, p.Y / 2.5f);
            float escudo = p.Estado == EstadoPelea.Defensa ? 0.20f + 0.28f * p.Guardia / Peleador.GuardiaMaxima : 0f;
            l.Escudo.color = new Color(0.45f, 0.80f, 1f, Mathf.MoveTowards(l.Escudo.color.a, escudo, dt * 6f));
            l.Escudo.rectTransform.anchoredPosition = rt.anchoredPosition + new Vector2(105f * mira, -10f);

            PintarRastro(mundo, l, cambio, dt);
            Junta3UI.PintarBarra(l, dt);
            Junta3UI.PintarCombo(l.Combo, l);
        }

        private void PintarRastro(RectTransform mundo, Junta3UI.Luchador l, bool cambio, float dt)
        {
            var p = l.Reglas;
            var pie = new Vector2(p.X * Px, Suelo);
            bool aire = p.EnElAire;
            if (aire != l.EnAireAntes)
            {
                if (p.Estado != EstadoPelea.Caido) _host.StartCoroutine(Polvo(mundo, pie, aire ? 210f : 270f, p.Mira));
                if (!aire) BilletePapel.Soplar(pie.x, 210f, 0.45f);
                l.EnAireAntes = aire;
            }
            if (cambio && p.Estado == EstadoPelea.Caido) Azotar(mundo, l);
            if (cambio && (p.Estado == EstadoPelea.Carrera || p.Estado == EstadoPelea.Barrida))
            {
                _host.StartCoroutine(Polvo(mundo, pie - Vector2.right * (Mathf.Sign(p.VelX) * 60f), 260f, p.VelX < 0f ? 1f : -1f));
                BilletePapel.Soplar(pie.x + Mathf.Sign(p.VelX) * 120f, 240f, 0.5f);
            }

            l.ProximoFantasma -= dt;
            bool veloz = p.Estado == EstadoPelea.Carrera || p.Estado == EstadoPelea.Remate || p.Estado == EstadoPelea.Gancho || p.Estado == EstadoPelea.PatadaAerea;
            if (veloz && l.ProximoFantasma <= 0f && l.Dibujo.Imagen.sprite != null)
            {
                _host.StartCoroutine(Fantasma(mundo, l));
                l.ProximoFantasma = 0.045f;
            }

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

    /// <summary>Escenario, público y efectos de la pelea. Nada de aquí cambia las reglas.</summary>
    public sealed partial class Junta3UI
    {
        internal const float Suelo = CentroEnPiso - 208f; // donde se apoyan los pies

        private void Escenario(RectTransform mundo, int ronda = 1) => _arena.Escenario(mundo, ronda);
        private void PintarAmbiente(Luchador yo, float dt) => _arena.PintarAmbiente(yo, dt, _tiempoPelea);
        private void CrearPantalla(RectTransform escena) => _arena.CrearPantalla(escena);
        private void Impacto(RectTransform mundo, Luchador pega, Luchador recibe, GolpePelea g, ResultadoGolpe r, ref float congelado, ref float sacudida) =>
            _arena.Impacto(mundo, pega, recibe, g, r, ref congelado, ref sacudida);

        internal static IEnumerator Tirita(RectTransform mundo, string nombre, int ancho, Vector2 lugar, Vector2 medida, float segundos, float sentido)
        {
            var cuadros = VsPiezas.Tira(nombre, ancho);
            if (cuadros.Length == 0) yield break;
            var dibujo = Imagen(nombre, mundo, cuadros[0], Color.white, lugar, medida);
            dibujo.rectTransform.localScale = new Vector3(sentido < 0f ? -1f : 1f, 1f, 1f);
            yield return Animar(segundos, t => { if (dibujo != null) dibujo.sprite = cuadros[Mathf.Min((int)(t * cuadros.Length), cuadros.Length - 1)]; });
            if (dibujo != null) Destroy(dibujo.gameObject);
        }
    }
}
