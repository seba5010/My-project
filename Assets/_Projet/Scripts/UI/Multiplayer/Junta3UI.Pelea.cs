using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using VillaDelChef.Network.Modes;
using VillaDelChef.Network.Protocol;

namespace VillaDelChef.UI.Multiplayer
{
    /// <summary>Cinemática previa a la pelea: los chefs rompen los tableros. La pelea está en Junta3UI.Combate.cs.</summary>
    public sealed partial class Junta3UI
    {
        // ---------- Cinemática: rompen el tablero ----------

        private struct Trozo
        {
            public RectTransform Rect;
            public Image Dibujo;
            public Vector2 Desde, Velocidad;
            public float Giro, Acerca; // Acerca: cuánto crece por venirse hacia quien mira
        }

        private const float LadoMesa = Lado * Paso + 56f;
        private static readonly Vector2[] Impactos = { new Vector2(-154f, 142f), new Vector2(137f, -131f), new Vector2(0f, 12f) };

        /// <summary>
        /// Dos golpes que agrietan los tableros, una carga con las grietas encendidas, la patada que los revienta en cámara lenta
        /// y un choque de puños que quiebra la pantalla entera. Detrás del vidrio aparece la presentación de la pelea.
        /// </summary>
        private IEnumerator RomperTableros()
        {
            _aviso.text = "";
            _marca.gameObject.SetActive(false);
            var titulo = Texto("Empate", _raiz, $"¡EMPATE {_vs.RondasLocal} A {_vs.RondasRival}!", 96, Dorado, new Vector2(0f, 330f), new Vector2(1700f, 140f));
            Contorno(titulo, 5f);
            Sonido(0.7f);

            // Todo lo que se mueve va dentro de una cámara, para poder acercarla y sacudirla.
            var camara = Vacio("Camara", _raiz);
            camara.SetAsFirstSibling();
            var fondo = _raiz.Find("Fondo");
            foreach (var pieza in new[]
            {
                fondo,
                _sombraYo != null ? _sombraYo.transform : null,
                _luzYo != null ? _luzYo.transform : null,
                _sombraRival != null ? _sombraRival.transform : null,
                _luzRival != null ? _luzRival.transform : null,
                _mesa,
                _mesaRival,
                _chefYo.transform,
                _chefRival.transform
            })
            {
                if (pieza != null) pieza.SetParent(camara, false);
            }
            var oscuro = Imagen("Oscuro", camara, null, Color.clear, Vector2.zero, new Vector2(5200f, 3200f));
            oscuro.transform.SetSiblingIndex(fondo.GetSiblingIndex() + 1);

            StartCoroutine(Animar(0.45f, t => { if (titulo != null) titulo.rectTransform.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, t); }));
            _chefYo.Mirar(Vector2.right);
            _chefRival.Mirar(Vector2.left);
            _chefYo.Quieto();
            _chefRival.Quieto();
            yield return Transformar(camara, _chefYo.transform, _chefYo, _chefRival, 350f);

            foreach (var adorno in _adornos) adorno.SetActive(false);
            if (_botonSalir != null) _botonSalir.SetActive(false);
            var arriba = Imagen("Franja", _raiz, null, Color.black, new Vector2(0f, 800f), new Vector2(5200f, 400f)).rectTransform;
            var abajo = Imagen("Franja", _raiz, null, Color.black, new Vector2(0f, -800f), new Vector2(5200f, 400f)).rectTransform;

            // Los dos tableros quedan del mismo porte, uno para cada chef, y ellos toman distancia.
            Vector2 mesaYo = _mesa.anchoredPosition, mesaOtro = _mesaRival.anchoredPosition;
            Vector2 lugarYo = new Vector2(-445f, 0f), lugarOtro = new Vector2(445f, 0f);
            Vector2 yo = _chefYo.Rect.anchoredPosition, otro = _chefRival.Rect.anchoredPosition;
            float igualar = LadoMesa / _mesaRival.sizeDelta.x;
            _chefYo.Correr();
            _chefRival.Correr();
            Efecto("aire", 0.7f);
            yield return Animar(0.5f, t =>
            {
                float s = Mathf.SmoothStep(0f, 1f, t);
                _mesa.anchoredPosition = Vector2.Lerp(mesaYo, lugarYo, s);
                _mesaRival.anchoredPosition = Vector2.Lerp(mesaOtro, lugarOtro, s);
                _mesaRival.localScale = Vector3.one * Mathf.Lerp(1f, igualar, s);
                _chefYo.Rect.anchoredPosition = Vector2.Lerp(yo, new Vector2(-1180f, -150f), s);
                _chefRival.Rect.anchoredPosition = Vector2.Lerp(otro, new Vector2(1180f, -150f), s);
                _chefYo.Rect.localScale = new Vector3(1f, 1f, 1f) * (1f + 0.3f * s);
                _chefRival.Rect.localScale = new Vector3(-1f, 1f, 1f) * (1f + 0.3f * s);
                camara.localScale = Vector3.one * (1f + 0.05f * s);
                arriba.anchoredPosition = Vector2.up * Mathf.Lerp(800f, 660f, s);
                abajo.anchoredPosition = Vector2.down * Mathf.Lerp(800f, 660f, s);
            });

            var grietas = new[] { Rotura(_mesa, false), Rotura(_mesaRival, true) };
            var brasas = new[] { Rotura(_mesa, false, "_luz"), Rotura(_mesaRival, true, "_luz") };
            string[] palabras = { "¡PUM!", "¡CRAC!" };
            PosePelea[] poses = { PosePelea.Puno, PosePelea.Gancho };
            for (int golpe = 0; golpe < 2; golpe++)
            {
                Vector2 desdeYo = _chefYo.Rect.anchoredPosition, desdeOtro = _chefRival.Rect.anchoredPosition;
                Vector2 donde = Impactos[golpe], espejo = new Vector2(-donde.x, donde.y), brazo = new Vector2(-190f, -70f);
                Vector2 hastaYo = lugarYo + donde + brazo, hastaOtro = lugarOtro + espejo + new Vector2(-brazo.x, brazo.y);
                var pose = poses[golpe];
                float silueta = 0f;
                Efecto("aire", 0.5f);
                yield return Animar(0.2f, t =>
                {
                    float s = t * t;
                    _chefYo.Pose(pose, t * 0.6f);
                    _chefRival.Pose(pose, t * 0.6f);
                    _chefYo.Rect.anchoredPosition = Vector2.Lerp(desdeYo, hastaYo, s);
                    _chefRival.Rect.anchoredPosition = Vector2.Lerp(desdeOtro, hastaOtro, s);
                    if (t < silueta) return;
                    silueta = t + 0.2f;
                    StartCoroutine(Silueta(camara, _chefYo, RojoVs));
                    StartCoroutine(Silueta(camara, _chefRival, AzulVs));
                });
                Efecto(golpe == 0 ? "puno" : "patada");
                Efecto("bloqueo", 0.5f);
                Agrietar(grietas, golpe);
                Reventon(camara, lugarYo + donde, 1f, palabras[golpe], 460f);
                Reventon(camara, lugarOtro + espejo, -1f, palabras[golpe], 460f);
                Desprender(_mesa, donde, 200f, 1f);
                Desprender(_mesaRival, espejo / igualar, 200f / igualar, 1f / igualar);
                yield return new WaitForSecondsRealtime(0.07f); // el golpe se siente porque todo se detiene un instante

                float antes = golpe == 0 ? 0f : -3f, ahora = golpe == 0 ? -3f : 4f;
                yield return Animar(0.42f, t =>
                {
                    float queda = 1f - t;
                    Vector2 temblor = Random.insideUnitCircle * (34f * queda * queda);
                    camara.anchoredPosition = temblor;
                    camara.localScale = Vector3.one * (1.05f + 0.10f * queda * queda);
                    float giro = Mathf.Lerp(antes, ahora, Mathf.Sqrt(t)) + 5f * queda * Mathf.Sin(t * 34f);
                    _mesa.localRotation = Quaternion.Euler(0f, 0f, giro);
                    _mesaRival.localRotation = Quaternion.Euler(0f, 0f, -giro);
                    _chefYo.Pose(t < 0.35f ? pose : PosePelea.Guardia, 0.6f);
                    _chefRival.Pose(t < 0.35f ? pose : PosePelea.Guardia, 0.6f);
                    float atras = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t * 1.5f - 0.5f));
                    _chefYo.Rect.anchoredPosition = Vector2.Lerp(hastaYo, new Vector2(-1000f, -240f), atras);
                    _chefRival.Rect.anchoredPosition = Vector2.Lerp(hastaOtro, new Vector2(1000f, -240f), atras);
                });
            }

            // La carga: se apaga la cocina y las grietas se encienden.
            Efecto("carga", 0.9f);
            _chefYo.Pose(PosePelea.Agachado, 0f);
            _chefRival.Pose(PosePelea.Agachado, 0f);
            Vector2 cargaYo = _chefYo.Rect.anchoredPosition, cargaOtro = _chefRival.Rect.anchoredPosition;
            yield return Animar(0.75f, t =>
            {
                oscuro.color = new Color(0.04f, 0.01f, 0.05f, 0.74f * Mathf.Clamp01(t * 2f));
                foreach (var brasa in brasas) brasa.color = new Color(1f, 1f, 1f, t * (0.72f + 0.28f * Mathf.Sin(t * 46f)));
                titulo.color = new Color(Dorado.r, Dorado.g, Dorado.b, 1f - t * 2f);
                camara.localScale = Vector3.one * (1.05f + 0.07f * t * t);
                _mesa.anchoredPosition = lugarYo + Random.insideUnitCircle * (9f * t);
                _mesaRival.anchoredPosition = lugarOtro + Random.insideUnitCircle * (9f * t);
                _chefYo.Rect.anchoredPosition = cargaYo + Random.insideUnitCircle * (6f * t);
                _chefRival.Rect.anchoredPosition = cargaOtro + Random.insideUnitCircle * (6f * t);
            });

            // La patada voladora.
            var lineas = Imagen("Lineas", _raiz, VsPiezas.Una("fx_lineas"), new Color(1f, 0.96f, 0.86f, 0.8f), Vector2.zero, Vector2.zero);
            Estirar(lineas.rectTransform);
            Vector2 patadaYo = lugarYo + new Vector2(-150f, 40f), patadaOtro = lugarOtro + new Vector2(150f, 40f);
            float sombra = 0f;
            Efecto("aire");
            yield return Animar(0.34f, t =>
            {
                float s = t * t, salto = Mathf.Sin(t * Mathf.PI) * 300f;
                _chefYo.Pose(t < 0.3f ? PosePelea.Salto : PosePelea.PatadaAerea, 0f);
                _chefRival.Pose(t < 0.3f ? PosePelea.Salto : PosePelea.PatadaAerea, 0f);
                _chefYo.Rect.anchoredPosition = Vector2.Lerp(cargaYo, patadaYo, s) + Vector2.up * salto;
                _chefRival.Rect.anchoredPosition = Vector2.Lerp(cargaOtro, patadaOtro, s) + Vector2.up * salto;
                lineas.rectTransform.localScale = Vector3.one * (1.05f + 0.08f * Mathf.Sin(t * 60f));
                if (t < sombra) return;
                sombra = t + 0.12f;
                StartCoroutine(Silueta(camara, _chefYo, RojoVs));
                StartCoroutine(Silueta(camara, _chefRival, AzulVs));
            });

            // Un cuadro de dibujo animado: fondo de color y los dos en negro.
            Agrietar(grietas, 2);
            foreach (var brasa in brasas) Mostrar(brasa, "fx_rotura_luz", 2);
            Efecto("choque");
            var plano = Imagen("Plano", camara, null, new Color(1f, 0.90f, 0.62f), Vector2.zero, new Vector2(5200f, 3200f));
            plano.transform.SetSiblingIndex(_chefYo.transform.GetSiblingIndex());
            _chefYo.Imagen.color = _chefRival.Imagen.color = Color.black;
            yield return new WaitForSecondsRealtime(0.11f);
            _chefYo.Imagen.color = _chefRival.Imagen.color = Color.white;
            Destroy(plano.gameObject);
            Destroy(lineas.gameObject);

            // Revientan: primero en cámara lenta y después de golpe.
            Efecto("nocaut");
            var trozos = new List<Trozo>();
            Despedazar(_mesa, 1f, trozos);
            Despedazar(_mesaRival, 1f / igualar, trozos);
            foreach (var lugar in new[] { lugarYo, lugarOtro })
            {
                Nube(camara, lugar);
                StartCoroutine(Resplandor(camara, lugar));
                StartCoroutine(Onda(camara, lugar, 1500f));
                StartCoroutine(Tirita(camara, "fx_fuerte", 112, lugar, Vector2.one * 980f, 0.42f, lugar.x));
                ArenaPelea.Lanzar(this, camara, lugar, 22, Mathf.Sign(lugar.x), i => VsPiezas.Tira("fx_astilla", 40)[i % 4], Color.white, 92f);
            }
            StartCoroutine(Onomatopeya(camara, new Vector2(0f, 300f), "¡KABOOM!"));
            const float vuelo = 1.45f;
            float tiempo = 0f;
            _chefYo.transform.SetAsLastSibling();
            _chefRival.transform.SetAsLastSibling();
            yield return Animar(vuelo, t =>
            {
                float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
                tiempo += dt * (t < 0.34f ? 0.20f : 1f);
                oscuro.color = new Color(0.04f, 0.01f, 0.05f, 0.74f * Mathf.Clamp01(1.4f - t * 2f));
                float queda = 1f - t;
                camara.anchoredPosition = Random.insideUnitCircle * (46f * queda * queda);
                camara.localScale = Vector3.one * (t < 0.34f ? 1.12f + 0.05f * t : Mathf.Lerp(1.137f, 1.04f, (t - 0.34f) * 1.5f));
                foreach (var trozo in trozos)
                {
                    trozo.Rect.anchoredPosition = trozo.Desde + trozo.Velocidad * tiempo + Vector2.down * (1500f * tiempo * tiempo);
                    trozo.Rect.localRotation = Quaternion.Euler(0f, 0f, trozo.Giro * tiempo);
                    trozo.Rect.localScale = Vector3.one * (1f + trozo.Acerca * tiempo);
                    if (trozo.Acerca <= 1f || trozo.Dibujo == null) continue;
                    var c = trozo.Dibujo.color;
                    trozo.Dibujo.color = new Color(c.r, c.g, c.b, Mathf.Clamp01(2.4f - tiempo * 2.6f));
                }
                // Los chefs atraviesan los pedazos y caen frente a frente.
                float cae = Mathf.Clamp01((t - 0.2f) * 1.6f);
                Vector2 pieYo = new Vector2(-330f, -190f), pieOtro = new Vector2(330f, -190f);
                float vuela = Mathf.Sin(cae * Mathf.PI) * 170f;
                _chefYo.Rect.anchoredPosition = Vector2.Lerp(patadaYo, pieYo, cae) + Vector2.up * vuela;
                _chefRival.Rect.anchoredPosition = Vector2.Lerp(patadaOtro, pieOtro, cae) + Vector2.up * vuela;
                if (cae < 1f) return;
                _chefYo.Pose(PosePelea.Guardia, 0f);
                _chefRival.Pose(PosePelea.Guardia, 0f);
            });
            _mesa.gameObject.SetActive(false);
            _mesaRival.gameObject.SetActive(false);

            // Un puño contra el otro, y se quiebra hasta la pantalla.
            Vector2 anteYo = _chefYo.Rect.anchoredPosition, anteOtro = _chefRival.Rect.anchoredPosition;
            Efecto("aire", 0.8f);
            yield return Animar(0.16f, t =>
            {
                float s = t * t * t;
                _chefYo.Pose(PosePelea.Puno, t * 0.6f);
                _chefRival.Pose(PosePelea.Puno, t * 0.6f);
                _chefYo.Rect.anchoredPosition = Vector2.Lerp(anteYo, new Vector2(-185f, -150f), s);
                _chefRival.Rect.anchoredPosition = Vector2.Lerp(anteOtro, new Vector2(185f, -150f), s);
            });
            Efecto("choque");
            Efecto("bloqueo");
            Vector2 centro = new Vector2(0f, -120f);
            StartCoroutine(Tirita(camara, "fx_fuerte", 112, centro, Vector2.one * 760f, 0.5f, 1f));
            StartCoroutine(Onda(camara, centro, 1100f));
            PantallaRota rota = null;
            yield return PantallaRota.Quebrar(_raiz, centro, r => rota = r);
            Vector2 quieta = rota.rectTransform.anchoredPosition;
            yield return Animar(0.32f, t => { if (rota != null) rota.rectTransform.anchoredPosition = quieta + Random.insideUnitCircle * (22f * (1f - t)); });
            if (rota != null)
            {
                rota.rectTransform.anchoredPosition = quieta;
                StartCoroutine(rota.Soltar());
            }

            // Detrás del vidrio todo vuelve a su lugar.
            foreach (var chef in new[] { _chefYo, _chefRival })
            {
                chef.Quieto();
                chef.transform.SetParent(_raiz, false);
            }
            RestaurarChefs();
            _mesa.SetParent(_raiz, false);
            _mesaRival.SetParent(_raiz, false);
            fondo.SetParent(_raiz, false);
            fondo.SetAsFirstSibling();
            Destroy(camara.gameObject);
            Destroy(arriba.gameObject);
            Destroy(abajo.gameObject);
            Destroy(titulo.gameObject);
            if (_botonSalir != null) _botonSalir.SetActive(true);
        }

        private static Image Rotura(RectTransform mesa, bool espejo, string luz = "")
        {
            var grieta = Imagen("Rotura" + luz, mesa, null, Color.clear, Vector2.zero, Vector2.one * mesa.sizeDelta.x);
            if (espejo) grieta.rectTransform.localScale = new Vector3(-1f, 1f, 1f);
            if (luz.Length > 0) Mostrar(grieta, "fx_rotura" + luz, 1, 0f);
            return grieta;
        }

        private static void Mostrar(Image grieta, string tira, int cuadro, float alfa = 1f)
        {
            var cuadros = VsPiezas.Tira(tira, 288);
            if (cuadro >= cuadros.Length) return;
            grieta.sprite = cuadros[cuadro];
            grieta.color = new Color(1f, 1f, 1f, alfa);
        }

        private static void Agrietar(Image[] grietas, int cuadro)
        {
            foreach (var grieta in grietas) Mostrar(grieta, "fx_rotura", cuadro);
        }

        /// <summary>Estallido, onda, palabra y astillas donde pega el golpe.</summary>
        private void Reventon(RectTransform capa, Vector2 lugar, float sentido, string palabra, float medida)
        {
            StartCoroutine(Tirita(capa, "fx_fuerte", 112, lugar, Vector2.one * medida, 0.32f, sentido));
            StartCoroutine(Onda(capa, lugar, medida * 1.3f));
            StartCoroutine(Onomatopeya(capa, lugar + new Vector2(sentido * 40f, 190f), palabra));
            var astillas = VsPiezas.Tira("fx_astilla", 40);
            if (astillas.Length > 0) ArenaPelea.Lanzar(this, capa, lugar, 12, -sentido, i => astillas[i % astillas.Length], Color.white, 78f);
        }

        /// <summary>Los platillos cercanos al golpe se sueltan y caen.</summary>
        private void Desprender(RectTransform mesa, Vector2 punto, float radio, float fuerza)
        {
            int quedan = 5;
            foreach (Transform hijo in mesa)
            {
                if (quedan == 0) return;
                var rt = (RectTransform)hijo;
                if (hijo.name != "Ficha" || (rt.anchoredPosition - punto).magnitude > radio) continue;
                hijo.name = "FichaSuelta";
                quedan--;
                StartCoroutine(Descolgar(rt, fuerza));
            }
        }

        private static IEnumerator Descolgar(RectTransform ficha, float fuerza)
        {
            Vector2 desde = ficha.anchoredPosition, velocidad = new Vector2(Random.Range(-260f, 260f), Random.Range(260f, 620f)) * fuerza;
            float giro = Random.Range(-420f, 420f);
            for (float t = 0f; t < 1.1f && ficha != null; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
            {
                ficha.anchoredPosition = desde + velocidad * t + Vector2.down * (1500f * fuerza * t * t);
                ficha.localRotation = Quaternion.Euler(0f, 0f, giro * t);
                yield return null;
            }
            if (ficha != null) ficha.gameObject.SetActive(false);
        }

        private static IEnumerator Resplandor(RectTransform capa, Vector2 lugar)
        {
            var luz = Imagen("Resplandor", capa, VsEfectos.Brillo, Color.clear, lugar, Vector2.one * 1700f);
            yield return Animar(0.9f, t =>
            {
                if (luz == null) return;
                luz.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1.2f, Mathf.Sqrt(t));
                luz.color = new Color(1f, Mathf.Lerp(0.92f, 0.42f, t), Mathf.Lerp(0.6f, 0.1f, t), 0.95f * (1f - t));
            });
            if (luz != null) Destroy(luz.gameObject);
        }

        /// <summary>Copia que queda atrás cuando el chef se lanza.</summary>
        private static IEnumerator Silueta(RectTransform capa, Junta3Chef chef, Color lado)
        {
            if (chef.Imagen.sprite == null) yield break;
            var copia = Imagen("Silueta", capa, chef.Imagen.sprite, Color.clear, chef.Rect.anchoredPosition, chef.Rect.sizeDelta);
            copia.preserveAspect = true;
            copia.rectTransform.localScale = chef.Rect.localScale;
            copia.transform.SetSiblingIndex(chef.transform.GetSiblingIndex());
            Color color = Color.Lerp(lado, Color.white, 0.4f);
            yield return Animar(0.3f, t => { if (copia != null) copia.color = new Color(color.r, color.g, color.b, 0.6f * (1f - t)); });
            if (copia != null) Destroy(copia.gameObject);
        }

        /// <summary>Suelta las casillas, los platillos y las tablas del marco para que salgan volando.</summary>
        private static void Despedazar(RectTransform mesa, float fuerza, List<Trozo> trozos)
        {
            float medio = mesa.sizeDelta.x * 0.5f;
            mesa.GetComponent<Image>().enabled = false;
            var tablas = VsPiezas.Tira("fx_tabla", 96);
            for (int i = 0; i < 16 && tablas.Length > 0; i++)
            {
                int cara = i % 4;
                float a = (i / 4 - 1.5f) * medio * 0.5f, borde = cara < 2 ? medio : -medio;
                bool acostada = cara % 2 == 0;
                var tabla = Imagen("Tabla", mesa, tablas[i % tablas.Length], Color.white, acostada ? new Vector2(a, borde) : new Vector2(borde, a), new Vector2(medio * 0.62f, medio * 0.168f));
                if (!acostada) tabla.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }
            foreach (Transform hijo in mesa)
            {
                if (hijo.name.StartsWith("Rotura")) { hijo.gameObject.SetActive(false); continue; }
                if (!hijo.gameObject.activeSelf || hijo.name == "FichaSuelta") continue;
                var rt = (RectTransform)hijo;
                Vector2 rumbo = rt.anchoredPosition / medio;
                bool alFrente = Random.value < 0.16f;
                trozos.Add(new Trozo
                {
                    Rect = rt,
                    Dibujo = rt.GetComponent<Image>(),
                    Desde = rt.anchoredPosition,
                    Velocidad = (rumbo * Random.Range(480f, 1150f) + Random.insideUnitCircle * 160f + Vector2.up * Random.Range(250f, 950f)) * fuerza,
                    Giro = Random.Range(-560f, 560f),
                    Acerca = alFrente ? Random.Range(1.6f, 3.4f) : Random.Range(-0.35f, 0.4f)
                });
            }
        }

        // ---------- Golpes ----------

        internal static IEnumerator Onomatopeya(RectTransform escena, Vector2 lugar, string palabra)
        {
            var texto = Texto("Golpe", escena, palabra, 88, Dorado, lugar, new Vector2(700f, 140f));
            Contorno(texto, 5f);
            texto.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-14f, 14f));
            yield return Animar(0.65f, t =>
            {
                texto.rectTransform.localScale = Vector3.one * (t < 0.2f ? Mathf.Lerp(0.3f, 1.25f, t * 5f) : Mathf.Lerp(1.25f, 1f, (t - 0.2f) * 3f));
                texto.color = new Color(Dorado.r, Dorado.g, Dorado.b, Mathf.Clamp01((1f - t) * 3f));
            });
            Destroy(texto.gameObject);
        }

        internal static void Contorno(Text texto, float grosor)
        {
            var borde = texto.gameObject.AddComponent<Outline>();
            borde.effectColor = Tinta;
            borde.effectDistance = new Vector2(grosor, -grosor);
        }

        internal static IEnumerator Chispa(RectTransform mundo, Vector2 lugar, float medida, Color color)
        {
            var chispa = Imagen("Chispa", mundo, VsEfectos.Chispa, color, lugar, Vector2.one * medida);
            float giro = Random.Range(0f, 90f);
            yield return Animar(0.2f, t =>
            {
                if (chispa == null) return;
                chispa.rectTransform.localScale = Vector3.one * (t < 0.3f ? Mathf.Lerp(0.3f, 1.1f, t / 0.3f) : Mathf.Lerp(1.1f, 0.5f, (t - 0.3f) / 0.7f));
                chispa.rectTransform.localRotation = Quaternion.Euler(0f, 0f, giro + 40f * t);
                chispa.color = new Color(color.r, color.g, color.b, Mathf.Clamp01(2f - 2f * t));
            });
            if (chispa != null) Destroy(chispa.gameObject);
        }

        /// <summary>Cara del chef en un marco con el color de su lado, para la ronda de tableros.</summary>
        private static GameObject Retrato(RectTransform padre, int lado, string id, ScriptableObjects.CharacterOutfit traje, Vector2 lugar, float medida)
        {
            var marco = Placa("Retrato", padre, Dorado, lugar, Vector2.one * medida);
            var ventana = Imagen("Ventana", marco.rectTransform, null, lado < 0 ? RojoVs : AzulVs, Vector2.zero, Vector2.one * (medida - 18f));
            ventana.gameObject.AddComponent<RectMask2D>();
            var cara = Junta3Chef.Crear(ventana.rectTransform, id, traje, new Vector2(-lado, 0f), medida * 2.2f);
            cara.Rect.anchoredPosition = new Vector2(0f, -medida * 0.46f);
            cara.Pose(PosePelea.Guardia, 0f);
            return marco.gameObject;
        }

        private static RectTransform Franja(RectTransform padre, int lado, Color color, float largo, float alto, float y)
        {
            var rt = Imagen("Franja", padre, null, color, Vector2.zero, new Vector2(largo, alto)).rectTransform;
            rt.pivot = new Vector2(lado < 0 ? 1f : 0f, 0.5f);
            rt.anchoredPosition = new Vector2(-lado * largo * 0.5f, y);
            return rt;
        }

        /// <summary>Nube de harina con estrellas.</summary>
        private void Nube(RectTransform escena, Vector2 lugar)
        {
            var humo = Resources.Load<Sprite>("Decorations/fx_light_halo_soft_radial");
            var estrella = Resources.Load<Sprite>("UI/Icons/ui_icon_star_3d");
            for (int i = 0; i < 11; i++)
            {
                bool esEstrella = i % 3 == 0;
                var trozo = Imagen("Nube", escena, esEstrella ? estrella : humo, esEstrella ? Color.white : Crema, lugar, Vector2.one * (esEstrella ? 60f : Random.Range(130f, 220f)));
                if (trozo.sprite == null) { Destroy(trozo.gameObject); continue; }
                Vector2 rumbo = Quaternion.Euler(0f, 0f, i * 360f / 11f) * Vector2.right * Random.Range(90f, 190f);
                StartCoroutine(Esparcir(trozo, lugar, rumbo));
            }
        }

        private static IEnumerator Esparcir(Image trozo, Vector2 desde, Vector2 rumbo)
        {
            Color color = trozo.color;
            yield return Animar(0.55f, t =>
            {
                if (trozo == null) return;
                trozo.rectTransform.anchoredPosition = desde + rumbo * Mathf.Sqrt(t);
                trozo.color = new Color(color.r, color.g, color.b, 1f - t);
            });
            if (trozo != null) Destroy(trozo.gameObject);
        }
    }
}
