using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VillaDelChef.Core;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Administrador central de textos flotantes e indicadores numéricos (oro, XP, reputación, éxito).
    /// Altamente optimizado mediante ObjectPoolManager para garantizar cero asignaciones de memoria (0 GC allocs).
    /// </summary>
    public class FloatingTextManager : MonoBehaviour
    {
        public static FloatingTextManager Instance { get; private set; }

        private const int MaxActiveTexts = 16;
        private const float StackVerticalStep = 0.48f;

        public GameObject floatingTextPrefab;
        private Canvas worldCanvas;
        private readonly List<FloatingText> activeTexts = new List<FloatingText>();
        private readonly Queue<FloatingText> localPool = new Queue<FloatingText>();
        private bool wasPaused = false;

        public int ActiveCount => activeTexts.Count;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                if (Application.isPlaying) DontDestroyOnLoad(gameObject);
                SceneManager.sceneLoaded -= HandleSceneLoaded;
                SceneManager.sceneLoaded += HandleSceneLoaded;
                SetupWorldCanvas();
                PrewarmPool();
            }
            else
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
            }
        }

        private void OnDestroy()
        {
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            if (Instance == this) Instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ClearAllActive();
        }

        private void Update()
        {
            bool isPaused = PauseMenuUI.IsPaused || Time.timeScale <= 0.001f;
            if (isPaused && !wasPaused && activeTexts.Count > 0)
            {
                ClearAllActive();
            }
            wasPaused = isPaused;
        }

        public void ClearAllActive()
        {
            for (int i = activeTexts.Count - 1; i >= 0; i--)
            {
                FloatingText ft = activeTexts[i];
                if (ft != null && ft.gameObject.activeSelf)
                {
                    ft.DespawnNow();
                }
            }
            activeTexts.Clear();
        }

        internal void NotifyReturned(FloatingText ft)
        {
            if (ft != null) activeTexts.Remove(ft);
        }

        internal void ReturnToLocalPool(FloatingText ft)
        {
            if (ft == null) return;
            activeTexts.Remove(ft);
            ft.OnReturnToPool();
            ft.gameObject.SetActive(false);
            if (worldCanvas != null)
            {
                ft.transform.SetParent(worldCanvas.transform, false);
            }
            if (!localPool.Contains(ft))
            {
                localPool.Enqueue(ft);
            }
        }

        private void SetupWorldCanvas()
        {
            GameObject canvasObj = new GameObject("WorldFloatingCanvas");
            canvasObj.transform.SetParent(transform);
            worldCanvas = canvasObj.AddComponent<Canvas>();
            worldCanvas.renderMode = RenderMode.WorldSpace;
            worldCanvas.sortingOrder = 60; // Por encima de muebles y sprites de personajes

            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.dynamicPixelsPerUnit = 16;
        }

        private void PrewarmPool()
        {
            if (floatingTextPrefab == null)
            {
                floatingTextPrefab = CreateDefaultFloatingTextPrefab();
            }

            if (ObjectPoolManager.Instance != null && floatingTextPrefab != null)
            {
                ObjectPoolManager.Instance.Prewarm("FloatingText", floatingTextPrefab, 15);
            }
        }

        private GameObject CreateDefaultFloatingTextPrefab()
        {
            GameObject go = new GameObject("DefaultFloatingText");
            go.transform.SetParent(transform);

            RectTransform rt = go.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(3f, 1f);

            Text txt = go.AddComponent<Text>();
            UIFontHelper.ApplyCozyStyle(txt, 20, Color.white, true);
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Overflow;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;

            FloatingText ft = go.AddComponent<FloatingText>();
            ft.textComponent = txt;
            ft.moveSpeed = 0.8f;
            ft.duration = 1.0f;

            go.SetActive(false);
            return go;
        }

        /// <summary>
        /// Muestra un texto flotante en la posición de mundo especificada con el color indicado.
        /// </summary>
        public void Show(string text, Vector3 worldPosition, Color color)
        {
            // Durante la salida de PlayMode la jerarquía se está destruyendo:
            // crear o reparentar un texto flotante dispara la aserción de Unity
            // ('t.GetParent() == nullptr').
            if (RuntimeLifecycle.IsQuitting) return;

            if (floatingTextPrefab == null)
            {
                floatingTextPrefab = CreateDefaultFloatingTextPrefab();
            }

            if (worldCanvas == null)
            {
                SetupWorldCanvas();
            }

            PruneInactiveTexts();
            if (activeTexts.Count >= MaxActiveTexts && activeTexts[0] != null)
            {
                activeTexts[0].DespawnNow();
                PruneInactiveTexts();
            }

            Vector2 half = FloatingText.MeasureHalf(text);
            Vector3 spawnPos = new Vector3(worldPosition.x, worldPosition.y + 0.3f, 0f);
            // El texto sube mientras se ve: se deja ese espacio para que no termine detrás de la barra superior.
            Vector3 rise = Vector3.up * FloatingText.RiseFor(text);
            spawnPos = Customers.CustomerSpeechPanel.AvoidPanels(Camera.main, spawnPos, half);
            Vector3 topmost = Customers.CustomerSpeechPanel.KeepInView(Camera.main, spawnPos + rise, half, spawnPos) - rise;
            spawnPos = Customers.CustomerSpeechPanel.KeepInView(Camera.main, new Vector3(topmost.x, Mathf.Min(spawnPos.y, topmost.y), spawnPos.z), half, spawnPos);
            spawnPos = ResolveNonOverlappingPosition(spawnPos, half, rise.y);
            GameObject obj = null;

            if (ObjectPoolManager.Instance != null)
            {
                obj = ObjectPoolManager.Instance.Spawn("FloatingText", spawnPos, Quaternion.identity, floatingTextPrefab);
            }
            else
            {
                while (localPool.Count > 0)
                {
                    FloatingText pooled = localPool.Dequeue();
                    if (pooled != null)
                    {
                        obj = pooled.gameObject;
                        obj.transform.position = spawnPos;
                        obj.transform.rotation = Quaternion.identity;
                        obj.SetActive(true);
                        break;
                    }
                }
                if (obj == null)
                {
                    obj = Instantiate(floatingTextPrefab, spawnPos, Quaternion.identity);
                    obj.SetActive(true);
                }
            }

            if (obj != null)
            {
                if (worldCanvas != null)
                {
                    obj.transform.SetParent(worldCanvas.transform, true);
                }

                FloatingText ft = obj.GetComponent<FloatingText>();
                if (ft != null)
                {
                    ft.Setup(text, color);
                    if (!activeTexts.Contains(ft)) activeTexts.Add(ft);
                }
            }
        }

        /// <summary>Un cliente empezó a hablar: los avisos que quedarían encima de su globo bajan juntos.</summary>
        public void MakeRoomForSpeech(Vector3 centre, Vector2 halfPanel)
        {
            float bottom = centre.y - halfPanel.y, top = centre.y + halfPanel.y, drop = 0f;
            foreach (FloatingText ft in activeTexts)
            {
                if (!SharesColumn(ft, centre.x, halfPanel.x)) continue;
                float y = ft.transform.position.y, reach = y + ft.RemainingRise + ft.HalfSize.y;
                if (y - ft.HalfSize.y < top && reach > bottom) drop = Mathf.Max(drop, reach - bottom + 0.05f);
            }
            if (drop <= 0f) return;
            foreach (FloatingText ft in activeTexts)
                if (SharesColumn(ft, centre.x, halfPanel.x) && ft.transform.position.y - ft.HalfSize.y < top)
                    ft.transform.position += Vector3.down * drop;
        }

        private static bool SharesColumn(FloatingText ft, float x, float halfWidth) =>
            ft != null && ft.gameObject.activeInHierarchy && Mathf.Abs(ft.transform.position.x - x) < halfWidth + ft.HalfSize.x;

        private void PruneInactiveTexts()
        {
            for (int i = activeTexts.Count - 1; i >= 0; i--)
            {
                if (activeTexts[i] == null || !activeTexts[i].gameObject.activeInHierarchy)
                {
                    activeTexts.RemoveAt(i);
                }
            }
        }

        private Vector3 ResolveNonOverlappingPosition(Vector3 basePos, Vector2 half, float rise)
        {
            // Se busca el lugar libre más cercano: arriba, abajo, más arriba… sin tapar otro aviso ni lo que dice un cliente.
            for (int step = 0; step < 16; step++)
            {
                Vector3 candidate = basePos + Vector3.up * (StackVerticalStep * ((step + 1) / 2) * (step % 2 == 1 ? 1 : -1));
                Vector3 top = candidate + Vector3.up * rise;
                if (step > 0 && (Customers.CustomerSpeechPanel.KeepInView(Camera.main, top, half, basePos).y < top.y - 0.01f ||
                    Customers.CustomerSpeechPanel.KeepInView(Camera.main, candidate, half, basePos).y > candidate.y + 0.01f)) continue;
                bool overlaps = Customers.CustomerSpeechPanel.CoversSpeech(candidate, half, rise);
                for (int i = 0; i < activeTexts.Count; i++)
                {
                    FloatingText other = activeTexts[i];
                    if (other == null || !other.gameObject.activeInHierarchy) continue;
                    Vector3 pos = other.transform.position;
                    if (Mathf.Abs(pos.x - candidate.x) < half.x + other.HalfSize.x &&
                        Mathf.Abs(pos.y - candidate.y) < half.y + other.HalfSize.y)
                    {
                        overlaps = true;
                        break;
                    }
                }

                if (!overlaps) return candidate;
            }
            return basePos;
        }

        public void ShowGold(int amount, Vector3 position)
        {
            Show(Economy.ChileanCurrency.FormatGain(amount), position, new Color(1f, 0.84f, 0.15f));
        }

        public void ShowReputation(int amount, Vector3 position)
        {
            string sign = amount >= 0 ? "+" : "";
            Color c = amount >= 0 ? new Color(0.4f, 0.9f, 1f) : new Color(1f, 0.3f, 0.3f);
            Show($"{sign}{amount} ★", position, c);
        }

        public void ShowXP(int amount, Vector3 position)
        {
            Show($"+{amount} XP", position, new Color(0.35f, 0.85f, 1f));
        }

        public void ShowSuccess(string text, Vector3 position)
        {
            Show(text, position, new Color(0.3f, 1f, 0.5f));
        }

        public void ShowWarning(string text, Vector3 position)
        {
            Show(text, position, new Color(1f, 0.45f, 0.3f));
        }
    }
}
