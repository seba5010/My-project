using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif
using VillaDelChef.Interaction;
using VillaDelChef.UI;

namespace VillaDelChef.URBAN.Interiores
{
    /// <summary>
    /// Punto interactivo dentro de un interior. Muestra un aviso legible sobre placa crema con
    /// borde de madera cuando el jugador entra en su radio, segun <see cref="EntradaActual"/>,
    /// y dispara <see cref="AccionPedida"/> al accionar.
    /// </summary>
    public sealed class InteriorLocalInteraccion : MonoBehaviour, IInteractable
    {
        public static event Action<string, string> AccionPedida;
        public static event Action<string, string> PasoPedido;

        private static readonly List<InteriorLocalInteraccion> Activas = new List<InteriorLocalInteraccion>();
        private static InteriorLocalInteraccion focoActual;
        private static Transform jugadorCache;
        private static float proximaBusquedaJugador;

        private static Canvas avisoCanvas;
        private static GameObject placaRoot;
        private static Text placaTexto;
        private static Button placaBoton;
        private static GameObject globoRoot;
        private static Text globoTexto;
        private static InteriorLocalInteraccion globoOrigen;
        private static float globoFinTiempo;
        private static int ultimoFrameAccion = -1;

        [SerializeField] private string idLocal;
        [SerializeField] private string idPunto;
        [SerializeField] private string textoBase = "Interactuar";
        [SerializeField] private string accion = string.Empty;
        [SerializeField] private string dice = string.Empty;
        [SerializeField] private float radioMundo = 26f / InteriorLocalCatalogo.PxPorCasilla;

        private string cacheTextoTeclado;
        private string cacheTextoMando;
        private string cacheTextoPantalla;
        private TipoEntrada? ultimoTipoMostrado;

        public string InteractionPrompt => TextoParaEntrada(EntradaActual.Tipo);
        public bool CanInteract => isActiveAndEnabled;
        public static bool GloboAbierto => globoRoot != null && globoRoot.activeSelf;
        public static string TextoGloboActual => globoTexto != null ? globoTexto.text : string.Empty;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            AccionPedida = null;
            PasoPedido = null;
            Activas.Clear();
            focoActual = null;
            jugadorCache = null;
            proximaBusquedaJugador = 0f;
            avisoCanvas = null;
            placaRoot = null;
            placaTexto = null;
            placaBoton = null;
            globoRoot = null;
            globoTexto = null;
            globoOrigen = null;
            globoFinTiempo = 0f;
            ultimoFrameAccion = -1;
        }

        public void Configurar(string localId, string puntoId, string texto, string accionId, float radio, string diceTexto = null)
        {
            idLocal = localId ?? string.Empty;
            idPunto = puntoId ?? string.Empty;
            textoBase = string.IsNullOrWhiteSpace(texto) ? "Interactuar" : texto.Trim();
            accion = accionId ?? string.Empty;
            dice = diceTexto ?? string.Empty;
            radioMundo = Mathf.Max(0.1f, radio);
            ReconstruirTextosCacheados();
        }

        private void Awake()
        {
            ReconstruirTextosCacheados();
        }

        private void OnEnable()
        {
            if (!Activas.Contains(this))
            {
                Activas.Add(this);
            }
        }

        private void OnDisable()
        {
            Activas.Remove(this);
            if (focoActual == this)
            {
                focoActual = null;
                OcultarPlaca();
            }
            if (globoOrigen == this)
            {
                OcultarGlobo();
            }
        }

        private void Update()
        {
            // Solo la primera instancia activa evalua la proximidad por cuadro (sin asignar memoria).
            if (Activas.Count == 0 || Activas[0] != this) return;

            Transform jugador = ResolverJugador();
            if (jugador == null)
            {
                if (focoActual != null)
                {
                    focoActual = null;
                    OcultarPlaca();
                }
                return;
            }

            Vector2 posJugador = jugador.position;
            InteriorLocalInteraccion mejor = null;
            float mejorDistSq = float.MaxValue;

            for (int i = 0; i < Activas.Count; i++)
            {
                InteriorLocalInteraccion item = Activas[i];
                if (item == null || !item.isActiveAndEnabled) continue;

                Vector2 posPunto = item.transform.position;
                float dx = posJugador.x - posPunto.x;
                float dy = posJugador.y - posPunto.y;
                float distSq = dx * dx + dy * dy;
                float rSq = item.radioMundo * item.radioMundo;
                if (distSq <= rSq && distSq < mejorDistSq)
                {
                    mejorDistSq = distSq;
                    mejor = item;
                }
            }

            if (mejor != focoActual)
            {
                focoActual = mejor;
                if (focoActual != null)
                {
                    focoActual.ultimoTipoMostrado = null;
                }
            }

            if (focoActual != null)
            {
                TipoEntrada tipo = EntradaActual.Tipo;
                if (!focoActual.ultimoTipoMostrado.HasValue || focoActual.ultimoTipoMostrado.Value != tipo)
                {
                    focoActual.ultimoTipoMostrado = tipo;
                    MostrarPlaca(focoActual.TextoParaEntrada(tipo));
                }

                if (SePulsoAccion())
                {
                    focoActual.Interact();
                }
            }
            else
            {
                OcultarPlaca();
            }

            if (globoRoot != null && globoRoot.activeSelf)
            {
                if (globoOrigen != null && (focoActual != globoOrigen || !globoOrigen.isActiveAndEnabled))
                {
                    OcultarGlobo();
                }
                else
                {
                    ActualizarGloboPorTiempo(Time.unscaledTime);
                }
            }
        }

        public void Interact()
        {
            if (Application.isPlaying && Time.frameCount == ultimoFrameAccion) return;
            ultimoFrameAccion = Time.frameCount;

            if (string.Equals(accion, "decir", StringComparison.OrdinalIgnoreCase))
            {
                if (GloboAbierto && globoOrigen == this)
                {
                    OcultarGlobo();
                }
                else if (!string.IsNullOrWhiteSpace(dice))
                {
                    MostrarGlobo(this, dice);
                }
            }

            if (string.Equals(accion, "paso", StringComparison.OrdinalIgnoreCase))
            {
                PasoPedido?.Invoke(idLocal, idPunto);
            }

            EjecutarAccion(accion, idLocal);
        }

        public static void EjecutarAccion(string accionSolicitada, string localId)
        {
            if (accionSolicitada == "gimnasio") UI.Multiplayer.GimnasioUI.Abrir();
            else if (string.Equals(accionSolicitada, "abrir_banco", StringComparison.OrdinalIgnoreCase))
            {
                PhoneUIController phone = PhoneUIController.EnsureInstalled();
                if (phone != null)
                {
                    phone.OpenToView(PhoneUIController.View.Banco);
                }
            }
            else if (string.Equals(accionSolicitada, "tragamonedas", StringComparison.OrdinalIgnoreCase))
            {
                VillaDelChef.UI.Casino.TragamonedasUI.Abrir();
            }
            else if (string.Equals(accionSolicitada, "junta_gana", StringComparison.OrdinalIgnoreCase))
            {
                VillaDelChef.UI.Casino.JuntaYGanaUI.Abrir();
            }
            else if (string.Equals(accionSolicitada, "pichanga", StringComparison.OrdinalIgnoreCase))
            {
                VillaDelChef.UI.Casino.SuperPichangaUI.Abrir();
            }
            else if (string.Equals(accionSolicitada, "pool", StringComparison.OrdinalIgnoreCase))
            {
                VillaDelChef.UI.Pool.PoolUI.Abrir();
            }
            else if (string.Equals(accionSolicitada, "tienda_tacos", StringComparison.OrdinalIgnoreCase))
            {
                VillaDelChef.UI.Pool.TiendaTacosUI.Abrir();
            }
            else if (string.Equals(accionSolicitada, "abrir_ejecutivos", StringComparison.OrdinalIgnoreCase))
            {
                EjecutivosBancoUI.Abrir();
            }

            AccionPedida?.Invoke(accionSolicitada, localId);
        }

        private void ReconstruirTextosCacheados()
        {
            string limpio = string.IsNullOrWhiteSpace(textoBase) ? "Interactuar" : textoBase;
            cacheTextoTeclado = string.Concat("Pulsa E · ", limpio);
            cacheTextoMando = string.Concat("Botón A · ", limpio);
            cacheTextoPantalla = string.Concat("Toca · ", limpio);
        }

        private string TextoParaEntrada(TipoEntrada tipo)
        {
            if (cacheTextoTeclado == null) ReconstruirTextosCacheados();
            switch (tipo)
            {
                case TipoEntrada.Mando: return cacheTextoMando;
                case TipoEntrada.Pantalla: return cacheTextoPantalla;
                default: return cacheTextoTeclado;
            }
        }

        private static Transform ResolverJugador()
        {
            if (jugadorCache != null) return jugadorCache;
            if (Time.unscaledTime < proximaBusquedaJugador) return null;
            proximaBusquedaJugador = Time.unscaledTime + 0.5f;

            GameObject tagged = GameObject.FindWithTag("Player");
            if (tagged != null)
            {
                jugadorCache = tagged.transform;
            }
            return jugadorCache;
        }

        private static bool SePulsoAccion()
        {
            if (UIInputFocusGuard.BlocksWorldMovementAndCamera) return false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && kb.eKey.wasPressedThisFrame) return true;
            var pad = Gamepad.current;
            if (pad != null && pad.buttonSouth.wasPressedThisFrame) return true;
            return false;
#else
            return Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.JoystickButton0);
#endif
        }

        public static void ActualizarGloboPorTiempo(float tiempoActual)
        {
            if (globoRoot != null && globoRoot.activeSelf && tiempoActual >= globoFinTiempo)
            {
                OcultarGlobo();
            }
        }

        public static void OcultarGlobo()
        {
            globoOrigen = null;
            if (globoRoot != null && globoRoot.activeSelf)
            {
                globoRoot.SetActive(false);
            }
        }

        /// <summary>
        /// Muestra un globo de diálogo reutilizando el sistema existente (para puntos externos como el terminal).
        /// </summary>
        public static void MostrarGloboExterno(string mensaje, float duracion = 4f)
        {
            if (string.IsNullOrWhiteSpace(mensaje)) return;
            AsegurarPlacaUI();
            AsegurarGloboUI();
            if (globoRoot == null || globoTexto == null) return;

            globoOrigen = null;
            globoTexto.text = mensaje;
            globoFinTiempo = Time.unscaledTime + Mathf.Max(1f, duracion);
            if (!globoRoot.activeSelf)
            {
                globoRoot.SetActive(true);
            }
        }

        private static void MostrarGlobo(InteriorLocalInteraccion origen, string mensaje)
        {
            AsegurarPlacaUI();
            AsegurarGloboUI();
            if (globoRoot == null || globoTexto == null) return;

            globoOrigen = origen;
            globoTexto.text = mensaje;
            globoFinTiempo = Time.unscaledTime + 4f;
            if (!globoRoot.activeSelf)
            {
                globoRoot.SetActive(true);
            }
        }

        private static void AsegurarGloboUI()
        {
            if (globoRoot != null || avisoCanvas == null) return;

            globoRoot = new GameObject("GloboDialogo", typeof(RectTransform), typeof(Image));
            globoRoot.transform.SetParent(avisoCanvas.transform, false);
            var rt = globoRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 186f);
            rt.sizeDelta = new Vector2(520f, 112f);

            var bordeImg = globoRoot.GetComponent<Image>();
            bordeImg.color = new Color(0.45f, 0.27f, 0.13f, 1f);
            bordeImg.raycastTarget = false;

            var cremaGo = new GameObject("FondoCrema", typeof(RectTransform), typeof(Image));
            cremaGo.transform.SetParent(globoRoot.transform, false);
            var cremaRt = cremaGo.GetComponent<RectTransform>();
            cremaRt.anchorMin = Vector2.zero;
            cremaRt.anchorMax = Vector2.one;
            cremaRt.offsetMin = new Vector2(6f, 6f);
            cremaRt.offsetMax = new Vector2(-6f, -6f);

            var cremaImg = cremaGo.GetComponent<Image>();
            cremaImg.color = new Color(0.98f, 0.95f, 0.87f, 0.98f);
            cremaImg.raycastTarget = false;

            var txtGo = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(cremaGo.transform, false);
            var txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(18f, 10f);
            txtRt.offsetMax = new Vector2(-18f, -10f);

            globoTexto = txtGo.GetComponent<Text>();
            globoTexto.alignment = TextAnchor.MiddleCenter;
            globoTexto.horizontalOverflow = HorizontalWrapMode.Wrap;
            globoTexto.verticalOverflow = VerticalWrapMode.Truncate;
            globoTexto.raycastTarget = false;
            UIFontHelper.ApplyCozyStyle(globoTexto, 20, new Color(0.20f, 0.12f, 0.08f, 1f), false);
            if (globoTexto.fontSize < 18) globoTexto.fontSize = 18;

            globoRoot.SetActive(false);
        }

        private static void MostrarPlaca(string mensaje)
        {
            AsegurarPlacaUI();
            if (placaRoot == null || placaTexto == null) return;
            placaTexto.text = mensaje;
            if (!placaRoot.activeSelf)
            {
                placaRoot.SetActive(true);
            }
        }

        private static void OcultarPlaca()
        {
            if (placaRoot != null && placaRoot.activeSelf)
            {
                placaRoot.SetActive(false);
            }
        }

        private static void AsegurarPlacaUI()
        {
            if (placaRoot != null) return;

            var canvasGo = new GameObject("InteriorInteraccion_Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            avisoCanvas = canvasGo.GetComponent<Canvas>();
            avisoCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            avisoCanvas.sortingOrder = 600;

            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            // Borde de madera exterior
            placaRoot = new GameObject("PlacaAviso", typeof(RectTransform), typeof(Image), typeof(Button));
            placaRoot.transform.SetParent(canvasGo.transform, false);
            var rt = placaRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0f);
            rt.anchorMax = new Vector2(0.5f, 0f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0f, 110f);
            rt.sizeDelta = new Vector2(420f, 64f);

            var bordeImg = placaRoot.GetComponent<Image>();
            bordeImg.color = new Color(0.45f, 0.27f, 0.13f, 1f);

            // Placa crema interior
            var cremaGo = new GameObject("FondoCrema", typeof(RectTransform), typeof(Image));
            cremaGo.transform.SetParent(placaRoot.transform, false);
            var cremaRt = cremaGo.GetComponent<RectTransform>();
            cremaRt.anchorMin = Vector2.zero;
            cremaRt.anchorMax = Vector2.one;
            cremaRt.offsetMin = new Vector2(6f, 6f);
            cremaRt.offsetMax = new Vector2(-6f, -6f);
            var cremaImg = cremaGo.GetComponent<Image>();
            cremaImg.color = new Color(0.98f, 0.95f, 0.87f, 0.98f);
            cremaImg.raycastTarget = false;

            // Texto legible >= 16 pt
            var txtGo = new GameObject("Texto", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(cremaGo.transform, false);
            var txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = new Vector2(14f, 4f);
            txtRt.offsetMax = new Vector2(-14f, -4f);

            placaTexto = txtGo.GetComponent<Text>();
            placaTexto.alignment = TextAnchor.MiddleCenter;
            UIFontHelper.ApplyCozyStyle(placaTexto, 18, new Color(0.20f, 0.12f, 0.08f, 1f), true);
            if (placaTexto.fontSize < 16) placaTexto.fontSize = 16;

            placaBoton = placaRoot.GetComponent<Button>();
            placaBoton.targetGraphic = bordeImg;
            placaBoton.onClick.AddListener(() =>
            {
                if (focoActual != null)
                {
                    focoActual.Interact();
                }
            });

            placaRoot.SetActive(false);
        }
    }

    /// <summary>
    /// Disparador automatico en la zona de salida del interior.
    /// Solo se arma despues de que el jugador haya estado fuera de la zona para evitar
    /// salir inmediatamente al aparecer en la entrada.
    /// </summary>
    public sealed class InteriorLocalSalidaTrigger : MonoBehaviour
    {
        [SerializeField] private string idLocal;
        private BoxCollider2D zonaCollider;
        private Transform jugadorCache;
        private bool armada;

        public bool EstaArmada => armada;

        public void Configurar(string localId)
        {
            idLocal = localId ?? string.Empty;
            armada = false;
            zonaCollider = GetComponent<BoxCollider2D>();
        }

        private void Awake()
        {
            zonaCollider = GetComponent<BoxCollider2D>();
            armada = false;
        }

        private void Start()
        {
            EvaluarJugadorEnEscena();
        }

        private void Update()
        {
            if (!armada)
            {
                EvaluarJugadorEnEscena();
            }
        }

        public void EvaluarEstadoConJugador(Vector2 posicionJugador)
        {
            if (armada) return;
            if (!ContienePunto(posicionJugador))
            {
                armada = true;
            }
        }

        public bool IntentarDispararSalida(Collider2D other)
        {
            if (other == null || !other.CompareTag("Player")) return false;
            if (!armada) return false;
            InteriorLocalInteraccion.EjecutarAccion("salir", idLocal);
            return true;
        }

        private void EvaluarJugadorEnEscena()
        {
            if (jugadorCache == null)
            {
                GameObject tagged = GameObject.FindWithTag("Player");
                if (tagged != null) jugadorCache = tagged.transform;
            }

            if (jugadorCache != null)
            {
                EvaluarEstadoConJugador(jugadorCache.position);
            }
        }

        private bool ContienePunto(Vector2 punto)
        {
            if (zonaCollider == null) zonaCollider = GetComponent<BoxCollider2D>();
            if (zonaCollider == null) return false;

            Vector2 centro = (Vector2)transform.position + Vector2.Scale(zonaCollider.offset, transform.lossyScale);
            Vector2 mitad = Vector2.Scale(zonaCollider.size, transform.lossyScale) * 0.5f;
            const float margen = 0.15f;
            return punto.x >= centro.x - mitad.x - margen &&
                   punto.x <= centro.x + mitad.x + margen &&
                   punto.y >= centro.y - mitad.y - margen &&
                   punto.y <= centro.y + mitad.y + margen;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other != null && other.CompareTag("Player"))
            {
                armada = true;
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            IntentarDispararSalida(other);
        }
    }
}
