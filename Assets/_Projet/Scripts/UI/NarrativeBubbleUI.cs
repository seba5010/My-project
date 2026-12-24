using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.StoryEpisodes;
using VillaDelChef.Customers;

namespace VillaDelChef.UI
{
    /// <summary>
    /// Burbuja narrativa extendida para mostrar diálogos de episodios narrativos.
    /// Extiende la burbuja del cliente: muestra diálogo narrativo (intro/preparación/éxito/fallo).
    /// Tipografía es-CL, auto-size, duración configurable, queue de mensajes (anti-overlap).
    /// </summary>
    public class NarrativeBubbleUI : MonoBehaviour
    {
        public static NarrativeBubbleUI Instance { get; private set; }

        [Header("Prefab & Pooling")]
        public GameObject narrativeBubblePrefab;    // Prefab NarrativeBubble
        public int initialPoolSize = 5;

        [Header("Visual Config")]
        public Font spanishFont;                    // Fuente con soporte es-CL (ñ, acentos)
        public float defaultDuration = 3.5f;
        public float minDuration = 2.0f;
        public float maxDuration = 8.0f;
        public float fadeInDuration = 0.15f;
        public float fadeOutDuration = 0.2f;
        public float maxWidth = 4.5f;               // Ancho máximo en unidades de mundo
        public float maxHeight = 2.6f;              // Alto máximo para no tapar la cocina
        public float lineSpacing = 1.15f;
        public int baseFontSize = 28;
        public const float MaxBubbleTextScale = 1.20f;
        public const int MaxWorldFontSize = 36;
        public const int MaxQueueSize = 12;
        public Color textColor = new Color(0.12f, 0.08f, 0.04f, 1f);
        public Color backgroundColor = new Color(0.98f, 0.95f, 0.88f, 0.95f); // Pergamino
        public Color borderColor = new Color(0.35f, 0.22f, 0.12f, 1f);        // Madera

        [Header("Positioning")]
        public Vector3 offsetFromCustomer = new Vector3(0f, 2.2f, 0f);
        public float verticalSpacing = 0.5f;        // Espacio entre burbujas en cola

        // Pool y cola
        private readonly Queue<GameObject> _pool = new Queue<GameObject>();
        private readonly HashSet<GameObject> _pooledBubbles = new HashSet<GameObject>();
        private readonly Queue<NarrativeMessage> _messageQueue = new Queue<NarrativeMessage>();
        private readonly List<ActiveBubble> _activeBubbles = new List<ActiveBubble>();
        private bool _isProcessingQueue = false;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                if (Application.isPlaying) DontDestroyOnLoad(gameObject);
                InitializePool();
                SceneManager.sceneLoaded -= HandleSceneLoaded;
                SceneManager.sceneLoaded += HandleSceneLoaded;
                UIFontHelper.OnTextScaleChanged -= HandleTextScaleChanged;
                UIFontHelper.OnTextScaleChanged += HandleTextScaleChanged;
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                SceneManager.sceneLoaded -= HandleSceneLoaded;
                UIFontHelper.OnTextScaleChanged -= HandleTextScaleChanged;
            }
            StopAllCoroutines();
            _messageQueue.Clear();
            _activeBubbles.Clear();
            _pool.Clear();
            _pooledBubbles.Clear();
            if (Instance == this) Instance = null;
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            ClearAll();
        }

        private void InitializePool()
        {
            for (int i = 0; i < initialPoolSize; i++)
            {
                CreatePooledBubble();
            }
        }

        private GameObject CreatePooledBubble(bool enqueue = true)
        {
            GameObject bubbleGO;
            
            if (narrativeBubblePrefab != null)
            {
                bubbleGO = Instantiate(narrativeBubblePrefab);
            }
            else
            {
                bubbleGO = CreateBubbleFromCode();
            }

            bubbleGO.SetActive(false);
            bubbleGO.transform.SetParent(transform);
            if (enqueue)
            {
                _pool.Enqueue(bubbleGO);
                _pooledBubbles.Add(bubbleGO);
            }
            return bubbleGO;
        }

        private GameObject CreateBubbleFromCode()
        {
            GameObject bubbleGO = new GameObject("NarrativeBubble_Pooled");
            
            // Background con 9-slice
            var bg = bubbleGO.AddComponent<SpriteRenderer>();
            bg.sprite = (Resources.Load<Sprite>("UI/HUD/bubble_thought_customer") is var spriteRef && spriteRef != null ? spriteRef 
                       : Resources.Load<Sprite>("UI/Phone/ui_chat_bubble_in_9slice"));
            bg.color = backgroundColor;
            bg.sortingOrder = 30;

            // TextMesh para el diálogo
            GameObject textGO = new GameObject("NarrativeText");
            textGO.transform.SetParent(bubbleGO.transform, false);
            var textMesh = textGO.AddComponent<TextMesh>();
            textMesh.font = (spanishFont != null ? spanishFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            textMesh.fontSize = GetScaledWorldFontSize();
            textMesh.characterSize = 0.055f;
            textMesh.fontStyle = FontStyle.Normal;
            textMesh.alignment = TextAlignment.Center;
            textMesh.anchor = TextAnchor.MiddleCenter;
            textMesh.color = textColor;
            textMesh.richText = true;
            textMesh.lineSpacing = lineSpacing;

            var meshRenderer = textGO.GetComponent<MeshRenderer>();
            meshRenderer.sortingOrder = 31;

            // Icono opcional (emoji/indicador de tipo)
            GameObject iconGO = new GameObject("NarrativeIcon");
            iconGO.transform.SetParent(bubbleGO.transform, false);
            var iconRenderer = iconGO.AddComponent<SpriteRenderer>();
            iconRenderer.sortingOrder = 32;

            // CanvasGroup para fade (si usamos UI en vez de SpriteRenderer)
            var canvasGroup = bubbleGO.AddComponent<CanvasGroup>();
            canvasGroup.alpha = 0f;

            return bubbleGO;
        }

        /// <summary>
        /// Muestra un diálogo narrativo para un cliente específico.
        /// Se encola si ya hay burbujas activas (anti-overlap).
        /// </summary>
        public void ShowNarrativeDialogue(CustomerController customer, string dialogueText, float duration = -1f, DialogueMoment moment = DialogueMoment.Introduction)
        {
            if (customer == null || string.IsNullOrEmpty(dialogueText)) return;

            foreach (var queued in _messageQueue)
            {
                if (queued.customer == customer && string.Equals(queued.text, dialogueText, StringComparison.Ordinal))
                    return;
            }
            foreach (var active in _activeBubbles)
            {
                if (active.customer == customer && active.gameObject != null && active.gameObject.activeSelf &&
                    string.Equals(active.text, dialogueText, StringComparison.Ordinal))
                    return;
            }

            float finalDuration = duration > 0 ? duration : CalculateDuration(dialogueText);
            
            var message = new NarrativeMessage
            {
                customer = customer,
                text = dialogueText,
                duration = finalDuration,
                moment = moment,
                timestamp = Time.time
            };

            EnqueueMessage(message);
        }

        /// <summary>
        /// Muestra diálogo narrativo en posición mundial específica (sin cliente).
        /// </summary>
        public void ShowNarrativeAtPosition(Vector3 worldPosition, string dialogueText, float duration = -1f, DialogueMoment moment = DialogueMoment.Introduction)
        {
            if (string.IsNullOrEmpty(dialogueText)) return;

            float finalDuration = duration > 0 ? duration : CalculateDuration(dialogueText);
            
            var message = new NarrativeMessage
            {
                worldPosition = worldPosition,
                useWorldPosition = true,
                text = dialogueText,
                duration = finalDuration,
                moment = moment,
                timestamp = Time.time
            };

            EnqueueMessage(message);
        }

        private void EnqueueMessage(NarrativeMessage message)
        {
            while (_messageQueue.Count >= MaxQueueSize)
            {
                _messageQueue.Dequeue();
            }

            _messageQueue.Enqueue(message);

            if (!_isProcessingQueue && Application.isPlaying && isActiveAndEnabled)
            {
                StartCoroutine(ProcessQueue());
            }
        }

        private IEnumerator ProcessQueue()
        {
            _isProcessingQueue = true;

            while (_messageQueue.Count > 0)
            {
                var message = _messageQueue.Dequeue();
                yield return StartCoroutine(DisplayMessage(message));
                
                // Pequeña pausa entre mensajes
                yield return new WaitForSeconds(0.15f);
            }

            _isProcessingQueue = false;
        }

        private IEnumerator DisplayMessage(NarrativeMessage message)
        {
            if (!message.useWorldPosition && (message.customer == null || !message.customer.gameObject.activeInHierarchy))
            {
                yield break;
            }

            GameObject bubbleGO = GetPooledBubble();
            if (bubbleGO == null) yield break;

            // Configurar texto
            var textMesh = bubbleGO.GetComponentInChildren<TextMesh>(true);
            if (textMesh != null)
            {
                textMesh.fontSize = GetScaledWorldFontSize();
                textMesh.text = WrapTextForBubble(message.text, 34);
                AutoSizeBubble(bubbleGO, textMesh);
            }

            // Configurar icono según momento
            SetupIconForMoment(bubbleGO, message.moment);
            SyncBubbleSorting(bubbleGO, message.customer);

            // Posicionar
            Vector3 targetPosition = ResolveBubbleTargetPosition(message);

            // Ajustar posición vertical para evitar overlap con burbujas activas
            targetPosition.y += _activeBubbles.Count * Mathf.Max(verticalSpacing, 1.05f);

            bubbleGO.transform.position = targetPosition;
            bubbleGO.transform.rotation = Quaternion.identity;
            bubbleGO.SetActive(true);
            SetBubbleAlpha(bubbleGO, 0f);

            // Registrar burbuja activa
            var activeBubble = new ActiveBubble
            {
                gameObject = bubbleGO,
                customer = message.customer,
                text = message.text,
                startTime = Time.time,
                duration = message.duration,
                targetPosition = targetPosition
            };
            _activeBubbles.Add(activeBubble);

            // Fade in
            var canvasGroup = bubbleGO.GetComponent<CanvasGroup>();
            if (canvasGroup != null)
            {
                float elapsed = 0f;
                while (elapsed < fadeInDuration)
                {
                    if (!PauseMenuUI.IsPaused && Time.timeScale > 0.001f)
                    {
                        elapsed += Time.unscaledDeltaTime;
                        float alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInDuration);
                        canvasGroup.alpha = alpha;
                        SetBubbleAlpha(bubbleGO, alpha);
                    }
                    yield return null;
                }
                canvasGroup.alpha = 1f;
                SetBubbleAlpha(bubbleGO, 1f);
            }
            else
            {
                SetBubbleAlpha(bubbleGO, 1f);
            }

            // Esperar duración (abortar si el cliente se fue o volvió al pool)
            float timer = 0f;
            while (timer < message.duration)
            {
                if (!message.useWorldPosition && (message.customer == null || !message.customer.gameObject.activeInHierarchy))
                {
                    break;
                }

                if (!PauseMenuUI.IsPaused && Time.timeScale > 0.001f)
                {
                    timer += Time.unscaledDeltaTime;

                    // Seguir al cliente si se movió
                    if (!message.useWorldPosition && message.customer != null)
                    {
                        Vector3 newPos = ResolveBubbleTargetPosition(message);
                        int activeIdx = _activeBubbles.IndexOf(activeBubble);
                        if (activeIdx > 0) newPos.y += activeIdx * Mathf.Max(verticalSpacing, 1.05f);
                        bubbleGO.transform.position = Vector3.Lerp(bubbleGO.transform.position, newPos, Time.unscaledDeltaTime * 5f);
                    }
                }
                
                yield return null;
            }

            // Fade out
            if (canvasGroup != null)
            {
                float elapsed = 0f;
                while (elapsed < fadeOutDuration)
                {
                    if (!PauseMenuUI.IsPaused && Time.timeScale > 0.001f)
                    {
                        elapsed += Time.unscaledDeltaTime;
                        float alpha = Mathf.Lerp(1f, 0f, elapsed / fadeOutDuration);
                        canvasGroup.alpha = alpha;
                        SetBubbleAlpha(bubbleGO, alpha);
                    }
                    yield return null;
                }
                canvasGroup.alpha = 0f;
                SetBubbleAlpha(bubbleGO, 0f);
            }
            else
            {
                SetBubbleAlpha(bubbleGO, 0f);
            }

            // Retornar al pool
            ReturnToPool(bubbleGO);
            _activeBubbles.Remove(activeBubble);

            // Reposicionar burbujas restantes
            RepositionActiveBubbles();
        }

        private Vector3 ResolveBubbleTargetPosition(NarrativeMessage message)
        {
            if (message.useWorldPosition) return message.worldPosition;
            if (message.customer == null) return Vector3.zero;

            Vector3 pos = message.customer.transform.position + offsetFromCustomer;
            if (message.customer.orderBubble != null && message.customer.orderBubble.activeInHierarchy)
            {
                pos.y = Mathf.Max(pos.y, message.customer.orderBubble.transform.position.y + 1.05f);
            }
            return pos;
        }

        private void SyncBubbleSorting(GameObject bubbleGO, CustomerController customer)
        {
            if (bubbleGO == null) return;
            int baseOrder = 30;
            int layerId = 0;
            bool hasLayer = false;
            if (customer != null && customer.characterRenderer != null)
            {
                baseOrder = Mathf.Clamp(Mathf.Max(30, customer.characterRenderer.sortingOrder + 18), 30, 175);
                layerId = customer.characterRenderer.sortingLayerID;
                hasLayer = true;
            }

            var bg = bubbleGO.GetComponent<SpriteRenderer>();
            if (bg != null)
            {
                if (hasLayer) bg.sortingLayerID = layerId;
                bg.sortingOrder = baseOrder;
            }
            var textMesh = bubbleGO.GetComponentInChildren<TextMesh>(true);
            if (textMesh != null)
            {
                var mr = textMesh.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    if (hasLayer) mr.sortingLayerID = layerId;
                    mr.sortingOrder = baseOrder + 1;
                }
            }
            Transform iconT = bubbleGO.transform.Find("NarrativeIcon");
            if (iconT != null)
            {
                var iconSr = iconT.GetComponent<SpriteRenderer>();
                if (iconSr != null)
                {
                    if (hasLayer) iconSr.sortingLayerID = layerId;
                    iconSr.sortingOrder = baseOrder + 2;
                }
            }
        }

        private static string WrapTextForBubble(string text, int maxCharsPerLine)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxCharsPerLine || text.Contains("\n"))
                return text;

            string[] words = text.Split(' ');
            var sb = new System.Text.StringBuilder(text.Length + 8);
            int lineLen = 0;
            for (int i = 0; i < words.Length; i++)
            {
                string word = words[i];
                if (lineLen > 0 && lineLen + 1 + word.Length > maxCharsPerLine)
                {
                    sb.Append('\n');
                    lineLen = 0;
                }
                else if (lineLen > 0)
                {
                    sb.Append(' ');
                    lineLen++;
                }
                sb.Append(word);
                lineLen += word.Length;
            }
            return sb.ToString();
        }

        private void AutoSizeBubble(GameObject bubbleGO, TextMesh textMesh)
        {
            if (textMesh == null) return;

            bubbleGO.transform.localScale = Vector3.one;
            textMesh.transform.localScale = Vector3.one;

            var textRenderer = textMesh.GetComponent<Renderer>();
            float textWidth = textRenderer != null ? textRenderer.bounds.size.x : 1.5f;
            float textHeight = textRenderer != null ? textRenderer.bounds.size.y : 0.6f;

            // Limitar ancho máximo
            float clampedWidth = Mathf.Min(Mathf.Max(textWidth, 0.8f), maxWidth);
            
            // Escalar burbuja background compensando el tamaño real del sprite y preservando escala de hijos
            float sx = 1f;
            float sy = 1f;
            var bgRenderer = bubbleGO.GetComponent<SpriteRenderer>();
            if (bgRenderer != null)
            {
                bgRenderer.enabled = bgRenderer.sprite != null;
                if (bgRenderer.sprite != null)
                {
                    float padding = 0.6f;
                    float bubbleWidth = clampedWidth + padding;
                    float clampedHeight = Mathf.Min(Mathf.Max(textHeight, 0.45f), maxHeight);
                    float bubbleHeight = clampedHeight + padding;
                    float spriteW = Mathf.Max(0.1f, bgRenderer.sprite.bounds.size.x);
                    float spriteH = Mathf.Max(0.1f, bgRenderer.sprite.bounds.size.y);
                    sx = bubbleWidth / spriteW;
                    sy = bubbleHeight / spriteH;
                    bgRenderer.transform.localScale = new Vector3(sx, sy, 1f);
                }
            }

            // Centrar texto sin distorsión no-uniforme
            var textTransform = textMesh.transform;
            textTransform.localScale = new Vector3(1f / Mathf.Max(0.01f, sx), 1f / Mathf.Max(0.01f, sy), 1f);
            textTransform.localPosition = new Vector3(0f, 0f, -0.1f);
        }

        private void SetupIconForMoment(GameObject bubbleGO, DialogueMoment moment)
        {
            var iconRenderer = (bubbleGO.transform.Find("NarrativeIcon") is var transformRef && transformRef != null ? transformRef.GetComponent<SpriteRenderer>() : null);
            if (iconRenderer == null) return;

            // Iconos según momento narrativo
            Sprite iconSprite = null;
            Color iconColor = Color.white;

            switch (moment)
            {
                case DialogueMoment.Introduction:
                    iconSprite = Resources.Load<Sprite>("UI/Icons/icon_story_intro");
                    iconColor = new Color(0.2f, 0.6f, 0.9f, 1f); // Azul
                    break;
                case DialogueMoment.Preparation60:
                case DialogueMoment.Preparation30:
                case DialogueMoment.Preparation10:
                    iconSprite = Resources.Load<Sprite>("UI/Icons/icon_story_cooking");
                    iconColor = new Color(0.95f, 0.6f, 0.15f, 1f); // Naranja
                    break;
                case DialogueMoment.Success:
                    iconSprite = Resources.Load<Sprite>("UI/Icons/icon_story_success");
                    iconColor = new Color(0.2f, 0.8f, 0.35f, 1f); // Verde
                    break;
                case DialogueMoment.Failure:
                    iconSprite = Resources.Load<Sprite>("UI/Icons/icon_story_failure");
                    iconColor = new Color(0.85f, 0.25f, 0.2f, 1f); // Rojo
                    break;
                case DialogueMoment.Recovery:
                    iconSprite = Resources.Load<Sprite>("UI/Icons/icon_story_recovery");
                    iconColor = new Color(0.6f, 0.4f, 0.8f, 1f); // Púrpura
                    break;
            }

            if (iconSprite != null)
            {
                iconRenderer.sprite = iconSprite;
                iconRenderer.color = iconColor;
                iconRenderer.enabled = true;
                float parentScaleX = Mathf.Max(0.01f, Mathf.Abs(bubbleGO.transform.localScale.x));
                float parentScaleY = Mathf.Max(0.01f, Mathf.Abs(bubbleGO.transform.localScale.y));
                iconRenderer.transform.localPosition = new Vector3(0f, 0.9f / parentScaleY, -0.2f);
                iconRenderer.transform.localScale = new Vector3(0.5f / parentScaleX, 0.5f / parentScaleY, 1f);
            }
            else
            {
                iconRenderer.enabled = false;
            }
        }

        private float CalculateDuration(string text)
        {
            // ~15 caracteres por segundo para lectura cómoda en es-CL
            int charCount = text.Length;
            float duration = charCount / 15f;
            return Mathf.Clamp(duration, minDuration, maxDuration);
        }

        private GameObject GetPooledBubble()
        {
            if (_pool.Count > 0)
            {
                GameObject pooled = _pool.Dequeue();
                _pooledBubbles.Remove(pooled);
                return pooled;
            }
            
            // Pool vacío, crear uno nuevo
            return CreatePooledBubble(false);
        }

        private void ReturnToPool(GameObject bubbleGO)
        {
            if (bubbleGO == null) return;
            
            bubbleGO.SetActive(false);
            bubbleGO.transform.SetParent(transform);
            bubbleGO.transform.localPosition = Vector3.zero;
            bubbleGO.transform.localScale = Vector3.one;
            
            var canvasGroup = bubbleGO.GetComponent<CanvasGroup>();
            if (canvasGroup != null) canvasGroup.alpha = 0f;
            SetBubbleAlpha(bubbleGO, 0f);

            if (_pooledBubbles.Add(bubbleGO)) _pool.Enqueue(bubbleGO);
        }

        private void SetBubbleAlpha(GameObject bubbleGO, float alpha)
        {
            if (bubbleGO == null) return;
            alpha = Mathf.Clamp01(alpha);
            foreach (SpriteRenderer renderer in bubbleGO.GetComponentsInChildren<SpriteRenderer>(true))
            {
                Color color = renderer.color;
                float baseAlpha = renderer.gameObject == bubbleGO ? backgroundColor.a : 1f;
                color.a = baseAlpha * alpha;
                renderer.color = color;
            }
            foreach (TextMesh textMesh in bubbleGO.GetComponentsInChildren<TextMesh>(true))
            {
                Color color = textMesh.color;
                color.a = textColor.a * alpha;
                textMesh.color = color;
            }
        }

        private void RepositionActiveBubbles()
        {
            for (int i = 0; i < _activeBubbles.Count; i++)
            {
                var bubble = _activeBubbles[i];
                if (bubble.gameObject != null && bubble.gameObject.activeSelf)
                {
                    Vector3 newPos = bubble.targetPosition;
                    newPos.y += i * verticalSpacing;
                    bubble.gameObject.transform.position = Vector3.Lerp(
                        bubble.gameObject.transform.position, newPos, Time.unscaledDeltaTime * 8f);
                }
            }
        }

        /// <summary>
        /// Limpia todas las burbujas activas y la cola.
        /// </summary>
        public void ClearAll()
        {
            StopAllCoroutines();
            _messageQueue.Clear();
            
            foreach (var bubble in _activeBubbles)
            {
                if (bubble.gameObject != null)
                {
                    ReturnToPool(bubble.gameObject);
                }
            }
            _activeBubbles.Clear();
            _isProcessingQueue = false;
        }

        /// <summary>
        /// Calcula el tamaño de fuente en mundo aplicando <c>VDC_TextScale</c> con tope
        /// para evitar que la burbuja tape la cocina o mesas adyacentes.
        /// </summary>
        public int GetScaledWorldFontSize()
        {
            int minBase = Mathf.Max(1, baseFontSize);
            float cappedScale = Mathf.Min(UIFontHelper.GetTextScale(), MaxBubbleTextScale);
            int scaled = Mathf.RoundToInt(minBase * cappedScale);
            return Mathf.Clamp(scaled, minBase, Mathf.Max(minBase, MaxWorldFontSize));
        }

        private void HandleTextScaleChanged(float _)
        {
            int scaledSize = GetScaledWorldFontSize();
            for (int i = 0; i < _activeBubbles.Count; i++)
            {
                GameObject bubbleGO = _activeBubbles[i].gameObject;
                if (bubbleGO == null) continue;
                TextMesh textMesh = bubbleGO.GetComponentInChildren<TextMesh>(true);
                if (textMesh != null)
                {
                    textMesh.fontSize = scaledSize;
                    AutoSizeBubble(bubbleGO, textMesh);
                }
            }
        }

        public int PendingMessageCount => _messageQueue.Count;
        public int ActiveBubbleCount => _activeBubbles.Count;
        public int PooledBubbleCount => _pool.Count;

        // ==================== DATA STRUCTURES ====================

        private class NarrativeMessage
        {
            public CustomerController customer;
            public Vector3 worldPosition;
            public bool useWorldPosition = false;
            public string text;
            public float duration;
            public DialogueMoment moment;
            public float timestamp;
        }

        private class ActiveBubble
        {
            public GameObject gameObject;
            public CustomerController customer;
            public string text;
            public float startTime;
            public float duration;
            public Vector3 targetPosition;
        }
    }
}
