using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Environment;
using VillaDelChef.PlayerInput;
using VillaDelChef.UI;
using Debug = UnityEngine.Debug;

namespace VillaDelChef.URBAN
{
    /// <summary>
    /// PARTE C: Cargador aditivo de secciones de Vicuna Centro.
    /// Vive en <c>Ciudad_Base</c>, revisa la posicion del jugador ~4 veces por segundo,
    /// carga vecinas a <= 22 casillas y descarga lejanas a > 34 casillas de a una por vez.
    /// </summary>
    public sealed class CiudadSeccionLoader : MonoBehaviour
    {
        public static CiudadSeccionLoader Instance { get; private set; }

        [Header("Parametros de Carga")]
        [SerializeField, Min(0.05f)] private float checkInterval = 0.25f;
        [SerializeField] private Transform playerTransform;

        private readonly HashSet<string> _loadedSections = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private bool _operationInProgress;
        private float _nextCheckTime;
        private string _currentPlayerSectionId;
        private Vector3 _lastSafePosition;
        private bool _hasSafePosition;
        private ThreadPriority _previousLoadingPriority;
        private bool _priorityOverridden;
        private GameObject _outerBoundsRoot;
        private GameObject _loadingOverlay;
        private bool _initialLoadPending;

        public IReadOnlyCollection<string> LoadedSections => _loadedSections;
        public string CurrentSectionId => _currentPlayerSectionId;
        public bool IsOperationInProgress => _operationInProgress;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            if (Application.isPlaying && !TryGetComponent<CiudadEnLinea>(out _))
                gameObject.AddComponent<CiudadEnLinea>();

            _previousLoadingPriority = Application.backgroundLoadingPriority;
            Application.backgroundLoadingPriority = ThreadPriority.Low;
            _priorityOverridden = true;
        }

        private const float SegundosReserva = 15f;
        /// <summary>Lo que alcanza a verse desde el jugador; el viaje espera a oscuras hasta tenerlo cargado.</summary>
        private const float AlcanceVisible = 18f;
        private string _destinoReservado;
        private readonly HashSet<string> _seccionesReservadas = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private float _reservaHasta;

        private void Start()
        {
            BuildOuterCenterBounds();
            ApplyCameraBounds();
            ResolvePlayer();
            if (playerTransform != null)
            {
                _lastSafePosition = playerTransform.position;
                _hasSafePosition = true;
            }
            Vector2 startPos = playerTransform != null
                ? new Vector2(playerTransform.position.x, playerTransform.position.y)
                : (VillaDelChef.NPC.ShopTransitionManager.HasReturnPosition &&
                   CiudadSecciones.EsEscenaCiudad(VillaDelChef.NPC.ShopTransitionManager.ReturnSceneName)
                    ? new Vector2(VillaDelChef.NPC.ShopTransitionManager.ReturnPosition.x,
                        VillaDelChef.NPC.ShopTransitionManager.ReturnPosition.y)
                    : new Vector2(56f, -4f));
            CiudadSecciones.SeccionInfo initialSec = CiudadSecciones.SeccionEn(startPos) ?? CiudadSecciones.ObtenerPorId("S14");
            if (initialSec != null && !_loadedSections.Contains(initialSec.Id))
            {
                StartCoroutine(LoadInitialSectionUnderScreen(initialSec));
            }
            else
            {
                EvaluateStreamingNow();
            }
        }

        private IEnumerator LoadInitialSectionUnderScreen(CiudadSecciones.SeccionInfo initialSec)
        {
            _initialLoadPending = true;
            ShowLoadingOverlay();
            yield return LoadSectionCoroutine(initialSec);
            HideLoadingOverlay();
            _initialLoadPending = false;
            EvaluateStreamingNow();
        }

        private void ShowLoadingOverlay()
        {
            if (_loadingOverlay != null)
            {
                _loadingOverlay.SetActive(true);
                return;
            }

            _loadingOverlay = new GameObject("CiudadLoadingOverlay", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster));
            _loadingOverlay.transform.SetParent(transform, false);
            var c = _loadingOverlay.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay;
            c.sortingOrder = 9999;

            var scaler = _loadingOverlay.GetComponent<UnityEngine.UI.CanvasScaler>();
            scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = UnityEngine.UI.CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            var bgGo = new GameObject("Backdrop", typeof(RectTransform), typeof(UnityEngine.UI.Image));
            bgGo.transform.SetParent(_loadingOverlay.transform, false);
            var bgRt = bgGo.GetComponent<RectTransform>();
            bgRt.anchorMin = Vector2.zero;
            bgRt.anchorMax = Vector2.one;
            bgRt.offsetMin = Vector2.zero;
            bgRt.offsetMax = Vector2.zero;

            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                    tex.SetPixel(x, y, Color.white);
            tex.Apply(false, true);
            var bgImg = bgGo.GetComponent<UnityEngine.UI.Image>();
            bgImg.sprite = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
            bgImg.color = new Color(0.10f, 0.08f, 0.06f, 1f);
            bgImg.raycastTarget = true;

            var txtGo = new GameObject("LoadingLabel", typeof(RectTransform), typeof(UnityEngine.UI.Text));
            txtGo.transform.SetParent(_loadingOverlay.transform, false);
            var txtRt = txtGo.GetComponent<RectTransform>();
            txtRt.anchorMin = Vector2.zero;
            txtRt.anchorMax = Vector2.one;
            txtRt.offsetMin = Vector2.zero;
            txtRt.offsetMax = Vector2.zero;
            var txt = txtGo.GetComponent<UnityEngine.UI.Text>();
            txt.font = UIFontHelper.GetCozyFont();
            txt.text = "Cargando Vicuña...";
            txt.fontSize = 24;
            txt.fontStyle = FontStyle.Bold;
            txt.color = new Color(0.98f, 0.94f, 0.82f, 1f);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.raycastTarget = false;
        }

        private void HideLoadingOverlay()
        {
            if (_loadingOverlay != null)
            {
                Destroy(_loadingOverlay);
                _loadingOverlay = null;
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            if (_priorityOverridden)
            {
                Application.backgroundLoadingPriority = _previousLoadingPriority;
                _priorityOverridden = false;
            }
        }

        private void Update()
        {
            if (playerTransform == null)
            {
                ResolvePlayer();
                if (playerTransform == null) return;
            }

            if (_initialLoadPending) return;

            EnforceSectionBorderAndBanner();

            if (!_operationInProgress && Time.unscaledTime >= _nextCheckTime)
            {
                _nextCheckTime = Time.unscaledTime + checkInterval;
                EvaluateStreamingNow();
            }
        }

        private void ResolvePlayer()
        {
            if (playerTransform != null) return;
            GameObject tagged = GameObject.FindGameObjectWithTag("Player");
            if (tagged != null)
            {
                playerTransform = tagged.transform;
                return;
            }

            var cam = CameraController2D.Instance;
            if (cam != null && cam.targetToFollow != null)
                playerTransform = cam.targetToFollow;
        }

        private void EnforceSectionBorderAndBanner()
        {
            Vector3 pos = playerTransform.position;
            CiudadSecciones.SeccionInfo sec = CiudadSecciones.SeccionEn(new Vector2(pos.x, pos.y));

            if (sec == null)
            {
                // Fuera de Vicuna Centro: devolver al ultimo punto seguro dentro de los limites
                RectInt lim = CiudadSecciones.LimitesCentro;
                Vector3 clamped = new Vector3(
                    Mathf.Clamp(pos.x, lim.xMin + 0.5f, lim.xMax - 0.5f),
                    Mathf.Clamp(pos.y, lim.yMin + 0.5f, lim.yMax - 0.5f),
                    pos.z);
                MovePlayerSafely(_hasSafePosition ? _lastSafePosition : clamped);
                return;
            }

            if (!_loadedSections.Contains(sec.Id))
            {
                // La seccion de llegada aun no esta lista: frenar en el borde hasta que termine de cargar
                if (_hasSafePosition)
                    MovePlayerSafely(_lastSafePosition);
                return;
            }

            _lastSafePosition = pos;
            _hasSafePosition = true;
            if (string.Equals(_destinoReservado, sec.Id, StringComparison.OrdinalIgnoreCase))
            {
                _destinoReservado = null;
                _seccionesReservadas.Clear();
            }

            if (!string.Equals(_currentPlayerSectionId, sec.Id, StringComparison.OrdinalIgnoreCase))
            {
                _currentPlayerSectionId = sec.Id;
                ShowSectionBanner(sec);
            }
        }

        private void MovePlayerSafely(Vector3 targetPos)
        {
            MoverCuerpo(playerTransform, targetPos);
        }

        /// <summary>
        /// Mueve al jugador de golpe. Con interpolacion no basta con el transform: la fisica lo devolveria.
        /// </summary>
        public static void MoverCuerpo(Transform cuerpo, Vector2 destino)
        {
            if (cuerpo == null) return;
            cuerpo.position = new Vector3(destino.x, destino.y, cuerpo.position.z);
            if (cuerpo.TryGetComponent(out Rigidbody2D rb))
            {
                rb.linearVelocity = Vector2.zero;
                rb.position = destino;
            }
        }

        private bool EstaReservada(string id)
        {
            if (_seccionesReservadas.Count == 0) return false;
            if (Time.unscaledTime > _reservaHasta)
            {
                _seccionesReservadas.Clear();
                return false;
            }
            return _seccionesReservadas.Contains(id);
        }

        private void ShowSectionBanner(CiudadSecciones.SeccionInfo sec)
        {
            if (sec == null) return;
            if (QuestHUDTrackerUI.Instance != null)
                QuestHUDTrackerUI.Instance.ShowMilestoneToast(sec.NombreVisible);
        }

        private void EvaluateStreamingNow()
        {
            if (_operationInProgress) return;
            if (VillaDelChef.NPC.ShopTransitionManager.IsTransitioning) return;

            Vector2 playerPos = playerTransform != null
                ? new Vector2(playerTransform.position.x, playerTransform.position.y)
                : new Vector2(56f, -4f);

            HashSet<string> desired = CiudadSecciones.DebenEstarCargadas(playerPos, _loadedSections);

            // 1. Priorizar la seccion donde esta parado el jugador si falta
            CiudadSecciones.SeccionInfo current = CiudadSecciones.SeccionEn(playerPos);
            if (current != null && !_loadedSections.Contains(current.Id))
            {
                StartCoroutine(LoadSectionCoroutine(current));
                return;
            }

            // 2. Cargar la vecina deseada mas cercana (de a una por vez)
            CiudadSecciones.SeccionInfo nextToLoad = null;
            float bestDist = float.MaxValue;
            foreach (string id in desired)
            {
                if (_loadedSections.Contains(id)) continue;
                var info = CiudadSecciones.ObtenerPorId(id);
                if (info == null) continue;
                float d = CiudadSecciones.DistanciaARect(playerPos, info.Rect);
                if (d < bestDist)
                {
                    bestDist = d;
                    nextToLoad = info;
                }
            }

            if (nextToLoad != null)
            {
                StartCoroutine(LoadSectionCoroutine(nextToLoad));
                return;
            }

            // 3. Descargar una seccion lejana (nunca la seccion actual del jugador)
            foreach (string loadedId in _loadedSections)
            {
                if (string.Equals(loadedId, _currentPlayerSectionId, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (current != null && string.Equals(loadedId, current.Id, StringComparison.OrdinalIgnoreCase))
                    continue;
                if (EstaReservada(loadedId))
                    continue;

                if (!desired.Contains(loadedId))
                {
                    var info = CiudadSecciones.ObtenerPorId(loadedId);
                    if (info != null)
                    {
                        StartCoroutine(UnloadSectionCoroutine(info));
                        return;
                    }
                }
            }
        }

        private IEnumerator LoadSectionCoroutine(CiudadSecciones.SeccionInfo info)
        {
            _operationInProgress = true;
            var sw = Stopwatch.StartNew();
            float worstFrameMs = 0f;

            Scene existing = SceneManager.GetSceneByName(info.NombreEscena);
            if (existing.IsValid() && existing.isLoaded)
            {
                _loadedSections.Add(info.Id);
                _operationInProgress = false;
                yield break;
            }

            AsyncOperation op = SceneManager.LoadSceneAsync(info.NombreEscena, LoadSceneMode.Additive);
            if (op == null)
            {
                Debug.LogWarning($"[CiudadSeccionLoader] No se pudo iniciar carga aditiva de {info.NombreEscena}.");
                _operationInProgress = false;
                yield break;
            }

            while (!op.isDone)
            {
                worstFrameMs = Mathf.Max(worstFrameMs, Time.unscaledDeltaTime * 1000f);
                yield return null;
            }

            sw.Stop();
            _loadedSections.Add(info.Id);

            StreetLampRuntimeSpawner.EnsureLampsForSection(SceneManager.GetSceneByName(info.NombreEscena), info);
            CalleDetalleSpawner.EnsureForSection(SceneManager.GetSceneByName(info.NombreEscena), info);

            // Re-registrar objetos dinamicos en ciclo dia/noche
            if (DayNightVisualController.Instance != null)
                DayNightVisualController.Instance.RefreshLoadedObjects();

            // Si el jugador estaba guardado dentro de un muro de esta seccion, reubicarlo en la vereda libre mas cercana
            if (playerTransform != null)
            {
                var pSec = CiudadSecciones.SeccionEn(new Vector2(playerTransform.position.x, playerTransform.position.y));
                if (pSec != null && string.Equals(pSec.Id, info.Id, StringComparison.OrdinalIgnoreCase))
                {
                    if (VillaDelChef.Core.RestaurantBootstrap.RelocatePlayerIfInsideSolidWall(playerTransform.gameObject, evitarCalzada: true))
                    {
                        _lastSafePosition = playerTransform.position;
                        _hasSafePosition = true;
                    }
                }
            }

            Debug.Log($"[CiudadSeccionLoader] Carga {info.Id} ({info.NombreEscena}) completada en {sw.ElapsedMilliseconds} ms (peor cuadro: {worstFrameMs:F2} ms).");
            _operationInProgress = false;
        }

        /// <summary>
        /// Garantiza que la sección que contiene <paramref name="posicion"/> quede cargada antes de
        /// ubicar al jugador tras un viaje en taxi o colectivo.
        /// </summary>
        public IEnumerator AsegurarSeccionCargadaEn(Vector2 posicion, Action<bool> onDone = null)
        {
            CiudadSecciones.SeccionInfo target = CiudadSecciones.SeccionEn(posicion);
            if (target == null)
            {
                onDone?.Invoke(true);
                yield break;
            }

            // Reservarla: si no, el jugador sigue lejos y la seccion se descarga antes de que llegue.
            List<CiudadSecciones.SeccionInfo> visibles = CiudadSecciones.VecinasCerca(posicion, AlcanceVisible);
            _seccionesReservadas.Clear();
            _destinoReservado = target.Id;
            _seccionesReservadas.Add(target.Id);
            foreach (var info in visibles) _seccionesReservadas.Add(info.Id);
            _reservaHasta = Time.unscaledTime + SegundosReserva;

            while (_operationInProgress)
                yield return null;

            if (!_loadedSections.Contains(target.Id))
                yield return LoadSectionCoroutine(target);

            foreach (var info in visibles)
            {
                while (_operationInProgress)
                    yield return null;
                _reservaHasta = Time.unscaledTime + SegundosReserva;
                if (!_loadedSections.Contains(info.Id))
                    yield return LoadSectionCoroutine(info);
            }

            _reservaHasta = Time.unscaledTime + SegundosReserva;
            onDone?.Invoke(_loadedSections.Contains(target.Id));
        }

        private IEnumerator UnloadSectionCoroutine(CiudadSecciones.SeccionInfo info)
        {
            _operationInProgress = true;
            var sw = Stopwatch.StartNew();
            float worstFrameMs = 0f;

            Scene loaded = SceneManager.GetSceneByName(info.NombreEscena);
            if (!loaded.IsValid() || !loaded.isLoaded)
            {
                _loadedSections.Remove(info.Id);
                _operationInProgress = false;
                yield break;
            }

            AsyncOperation op = SceneManager.UnloadSceneAsync(loaded);
            if (op == null)
            {
                _loadedSections.Remove(info.Id);
                _operationInProgress = false;
                yield break;
            }

            while (!op.isDone)
            {
                worstFrameMs = Mathf.Max(worstFrameMs, Time.unscaledDeltaTime * 1000f);
                yield return null;
            }

            sw.Stop();
            _loadedSections.Remove(info.Id);

            if (DayNightVisualController.Instance != null)
                DayNightVisualController.Instance.RefreshLoadedObjects();

            Debug.Log($"[CiudadSeccionLoader] Descarga {info.Id} ({info.NombreEscena}) completada en {sw.ElapsedMilliseconds} ms (peor cuadro: {worstFrameMs:F2} ms).");
            _operationInProgress = false;
        }

        private void BuildOuterCenterBounds()
        {
            if (_outerBoundsRoot != null) return;
            _outerBoundsRoot = new GameObject("[BordesCentroVicuna]");
            _outerBoundsRoot.transform.SetParent(transform, false);

            RectInt r = CiudadSecciones.LimitesCentro;
            const float thickness = 4f;
            float cx = r.xMin + r.width * 0.5f;
            float cy = r.yMin + r.height * 0.5f;

            CreateBoundWall("BordeCentro_Norte", new Vector2(cx, r.yMax + thickness * 0.5f), new Vector2(r.width + thickness * 2f, thickness));
            CreateBoundWall("BordeCentro_Sur",   new Vector2(cx, r.yMin - thickness * 0.5f), new Vector2(r.width + thickness * 2f, thickness));
            CreateBoundWall("BordeCentro_Este",  new Vector2(r.xMax + thickness * 0.5f, cy), new Vector2(thickness, r.height + thickness * 2f));
            CreateBoundWall("BordeCentro_Oeste", new Vector2(r.xMin - thickness * 0.5f, cy), new Vector2(thickness, r.height + thickness * 2f));
        }

        private void CreateBoundWall(string wallName, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(wallName);
            go.transform.SetParent(_outerBoundsRoot.transform, false);
            go.transform.position = new Vector3(pos.x, pos.y, 0f);
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = false;
            box.size = size;
        }

        private void ApplyCameraBounds()
        {
            CameraController2D cam = CameraController2D.Instance;
            if (cam == null) return;

            RectInt r = CiudadSecciones.LimitesCentro;
            cam.useCustomBounds = true;
            cam.minBounds = new Vector2(r.xMin, r.yMin);
            cam.maxBounds = new Vector2(r.xMax, r.yMax);
        }
    }
}
