using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using VillaDelChef.Characters;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.UI;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// Orquestador único de viaje urbano para taxi y colectivo.
    /// Cobra una sola vez, bloquea controles solo durante el traslado, funde a oscuro (0.5 s),
    /// asegura la sección de destino, deja al jugador en vereda caminable (nunca calzada ni edificio),
    /// funde a claro y muestra "Llegaste a ...". Si falla la carga, devuelve la plata.
    /// </summary>
    public sealed class ViajeCiudad : MonoBehaviour
    {
        public const float DuracionFundido = 0.5f;

        private static ViajeCiudad _instance;
        private static bool _viajeEnCurso;

        private Canvas _fadeCanvas;
        private Image _fadeImage;

        public static bool ViajeEnCurso => _viajeEnCurso;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _instance = null;
            _viajeEnCurso = false;
        }

        public static ViajeCiudad EnsureInstalled()
        {
            if (_instance != null) return _instance;
            var existing = FindAnyObjectByType<ViajeCiudad>(FindObjectsInactive.Include);
            if (existing != null)
            {
                _instance = existing;
                return existing;
            }

            var go = new GameObject("[ViajeCiudad]");
            if (Application.isPlaying) DontDestroyOnLoad(go);
            _instance = go.AddComponent<ViajeCiudad>();
            return _instance;
        }

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            if (Application.isPlaying) DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (_instance == this)
            {
                _instance = null;
                _viajeEnCurso = false;
            }
        }

        /// <summary>
        /// Valida desbloqueo por tutorial y saldo suficiente, descontando la tarifa una sola vez.
        /// </summary>
        public static bool TryCobrarYValidarViaje(
            int tarifaClp,
            EconomyManager economyOverride,
            bool? tutorialUnlockedOverride,
            out string failureReason)
        {
            failureReason = string.Empty;

            if (_viajeEnCurso)
            {
                failureReason = "Ya hay un viaje en curso.";
                return false;
            }

            bool unlocked = tutorialUnlockedOverride.HasValue
                ? tutorialUnlockedOverride.Value
                : FastTravelStop.IsUnlockedByTutorial();
            if (!unlocked)
            {
                failureReason = FastTravelStop.TutorialLockedMessage;
                return false;
            }

            EconomyManager economy = economyOverride != null ? economyOverride : EconomyManager.Instance;
            if (economy != null && tarifaClp > 0 && !economy.SpendCoins(tarifaClp, CoinSpendSource.Viaje))
            {
                failureReason = $"Necesitas {ChileanCurrency.Format(tarifaClp)} CLP para viajar.";
                return false;
            }

            return true;
        }

        /// <summary>
        /// Devuelve true si la posición está dentro de los límites jugables de Vicuña Centro.
        /// </summary>
        public static bool EstaDentroDeLimitesCentro(Vector2 posicion)
        {
            RectInt lim = CiudadSecciones.LimitesCentro;
            return posicion.x >= lim.xMin && posicion.x < lim.xMax &&
                   posicion.y >= lim.yMin && posicion.y < lim.yMax;
        }

        /// <summary>
        /// Inicia un viaje completo (taxi o colectivo) hacia <paramref name="posicionDestino"/>.
        /// </summary>
        public static bool IniciarViaje(
            string nombreDestino,
            Vector2 posicionDestino,
            int tarifaClp,
            EconomyManager economyOverride = null,
            bool? tutorialUnlockedOverride = null,
            Action onComplete = null)
        {
            if (!EstaDentroDeLimitesCentro(posicionDestino))
            {
                MostrarAviso("Ese destino está fuera de la ciudad.");
                return false;
            }

            if (!TryCobrarYValidarViaje(tarifaClp, economyOverride, tutorialUnlockedOverride, out string error))
            {
                if (!string.IsNullOrEmpty(error))
                    MostrarAviso(error);
                return false;
            }

            ViajeCiudad host = EnsureInstalled();
            host.StartCoroutine(host.EjecutarViajeCoroutine(
                string.IsNullOrWhiteSpace(nombreDestino) ? "tu destino" : nombreDestino,
                posicionDestino,
                tarifaClp,
                economyOverride != null ? economyOverride : EconomyManager.Instance,
                onComplete));
            return true;
        }

        private IEnumerator EjecutarViajeCoroutine(
            string nombreDestino,
            Vector2 posicionDestino,
            int tarifaCobrada,
            EconomyManager economy,
            Action onComplete)
        {
            _viajeEnCurso = true;
            try
            {
                EnsureFadeOverlay();

                // 1. Fundido a oscuro en medio segundo
                yield return FadeOverlayCoroutine(0f, 1f, DuracionFundido);

                // 2. Cargar la sección de destino si aplica
                bool cargaOk = true;
                CiudadSeccionLoader loader = CiudadSeccionLoader.Instance;
                if (loader != null)
                {
                    yield return loader.AsegurarSeccionCargadaEn(posicionDestino, ok => cargaOk = ok);
                }

                if (!cargaOk)
                {
                    // Reembolsar la tarifa si falló la carga de la sección
                    if (economy != null && tarifaCobrada > 0)
                        economy.AddCoins(tarifaCobrada, CoinSource.Reembolso);

                    yield return FadeOverlayCoroutine(1f, 0f, DuracionFundido);
                    MostrarAviso("No se pudo completar el viaje. Se devolvió tu dinero.");
                    yield break;
                }

                // 3. Ubicar al jugador en vereda caminable del destino (nunca en calzada ni edificio)
                Vector2 llegada = RedVialCiudad.PuntoDeVeredaCaminableMasCercano(posicionDestino);
                Transform playerTransform = ResolverTransformJugador();
                if (playerTransform != null)
                {
                    CiudadSeccionLoader.MoverCuerpo(playerTransform, llegada);
                }

                if (VillaDelChef.PlayerInput.CameraController2D.Instance != null && playerTransform != null)
                    VillaDelChef.PlayerInput.CameraController2D.Instance.SetTarget(playerTransform, snapImmediately: true);

                VicunaChunkCuller culler = FindAnyObjectByType<VicunaChunkCuller>();
                if (culler != null)
                    culler.UpdateCulling(llegada);

                if (SaveManager.ExistingInstance != null && SaveManager.ExistingInstance.CurrentSave != null)
                {
                    SaveData save = SaveManager.ExistingInstance.CurrentSave;
                    save.hasExteriorPosition = true;
                    save.exteriorPosX = llegada.x;
                    save.exteriorPosY = llegada.y;
                    save.exteriorPosZ = 0f;
                }

                if (AudioManager.Instance != null && tarifaCobrada > 0)
                    AudioManager.Instance.PlayCoin();

                // 4. Fundido a claro en medio segundo
                yield return FadeOverlayCoroutine(1f, 0f, DuracionFundido);

                MostrarAviso($"Llegaste a {nombreDestino}");
                onComplete?.Invoke();
            }
            finally
            {
                _viajeEnCurso = false;
                if (_fadeImage != null)
                {
                    Color c = _fadeImage.color;
                    c.a = 0f;
                    _fadeImage.color = c;
                    _fadeImage.raycastTarget = false;
                }
                if (_fadeCanvas != null)
                    _fadeCanvas.gameObject.SetActive(false);
            }
        }

        private static Transform ResolverTransformJugador()
        {
            if (PlayerController.Instance != null)
                return PlayerController.Instance.transform;
            GameObject tagged = GameObject.FindWithTag("Player");
            return tagged != null ? tagged.transform : null;
        }

        private static void MostrarAviso(string mensaje)
        {
            if (string.IsNullOrEmpty(mensaje)) return;
            if (HUDController.Instance != null)
                HUDController.Instance.ShowNotification(mensaje, 3f);
            else if (FloatingTextManager.Instance != null && PlayerController.Instance != null)
                FloatingTextManager.Instance.Show(mensaje, PlayerController.Instance.transform.position + Vector3.up * 1.4f, Color.white);
        }

        private void EnsureFadeOverlay()
        {
            if (_fadeCanvas == null)
            {
                var canvasGo = new GameObject("ViajeFadeCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
                canvasGo.transform.SetParent(transform, false);
                _fadeCanvas = canvasGo.GetComponent<Canvas>();
                _fadeCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _fadeCanvas.sortingOrder = 9998;

                var scaler = canvasGo.GetComponent<CanvasScaler>();
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920f, 1080f);

                var imgGo = new GameObject("FadeBackdrop", typeof(RectTransform), typeof(Image));
                imgGo.transform.SetParent(canvasGo.transform, false);
                var rt = imgGo.GetComponent<RectTransform>();
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = Vector2.zero;
                rt.offsetMax = Vector2.zero;

                _fadeImage = imgGo.GetComponent<Image>();
                var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
                for (int y = 0; y < 2; y++)
                    for (int x = 0; x < 2; x++)
                        tex.SetPixel(x, y, Color.white);
                tex.Apply(false, true);
                _fadeImage.sprite = Sprite.Create(tex, new Rect(0, 0, 2, 2), new Vector2(0.5f, 0.5f), 2f);
                _fadeImage.color = new Color(0.04f, 0.04f, 0.05f, 0f);
                _fadeImage.raycastTarget = true;
            }

            _fadeCanvas.gameObject.SetActive(true);
            _fadeImage.raycastTarget = true;
        }

        private IEnumerator FadeOverlayCoroutine(float fromAlpha, float toAlpha, float duration)
        {
            if (_fadeImage == null) yield break;
            float elapsed = 0f;
            Color c = _fadeImage.color;
            while (elapsed < duration)
            {
                elapsed += Time.unscaledDeltaTime;
                c.a = Mathf.Lerp(fromAlpha, toAlpha, Mathf.Clamp01(elapsed / Mathf.Max(0.01f, duration)));
                _fadeImage.color = c;
                yield return null;
            }
            c.a = toAlpha;
            _fadeImage.color = c;
        }
    }
}
