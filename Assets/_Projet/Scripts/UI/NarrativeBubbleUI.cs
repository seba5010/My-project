using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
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
        public float lineSpacing = 1.15f;
        public int baseFontSize = 28;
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
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            StopAllCoroutines();
            _messageQueue.Clear();
            _activeBubbles.Clear();
            _pool.Clear();
            _pooledBubbles.Clear();
            if (Instance == this) Instance = null;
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
            bg.sprite = Resources.Load<Sprite>("UI/HUD/bubble_thought_customer") 
                       ?? Resources.Load<Sprite>("UI/Phone/ui_chat_bubble_in_9slice");
            bg.color = backgroundColor;
            bg.sortingOrder = 30;

            // TextMesh para el diálogo
            GameObject textGO = new GameObject("NarrativeText");
            textGO.transform.SetParent(bubbleGO.transform, false);
            var textMesh = textGO.AddComponent<TextMesh>();
            textMesh.font = spanishFont ?? Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            textMesh.fontSize = baseFontSize;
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

            float finalDuration = duration > 0 ? duration : CalculateDuration(dialogueText);
            
            var message = new NarrativeMessage
            {
                customer = customer,
                text = dialogueText,
                duration = finalDuration,
                moment = moment,
                timestamp = Time.time
            };

            _messageQueue.Enqueue(message);
            
            if (!_isProcessingQueue)
            {
                StartCoroutine(ProcessQueue());
            }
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

            _messageQueue.Enqueue(message);
            
            if (!_isProcessingQueue)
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
            GameObject bubbleGO = GetPooledBubble();
            if (bubbleGO == null) yield break;

            // Configurar texto
            var textMesh = bubbleGO.GetComponentInChildren<TextMesh>();
            if (textMesh != null)
            {
                textMesh.text = message.text;
                AutoSizeBubble(bubbleGO, textMesh);
            }

            // Configurar icono según momento
            SetupIconForMoment(bubbleGO, message.moment);

            // Posicionar
            Vector3 targetPosition;
            if (message.useWorldPosition)
            {
                targetPosition = message.worldPosition;
            }
            else if (message.customer != null)
            {
                targetPosition = message.customer.transform.position + offsetFromCustomer;
            }
            else
            {
                targetPosition = Vector3.zero;
            }

            // Ajustar posición vertical para evitar overlap con burbujas activas
            targetPosition.y += _activeBubbles.Count * verticalSpacing;

            bubbleGO.transform.position = targetPosition;
            bubbleGO.transform.rotation = Quaternion.identity;
            bubbleGO.SetActive(true);
            SetBubbleAlpha(bubbleGO, 0f);

            // Registrar burbuja activa
            var activeBubble = new ActiveBubble
            {
                gameObject = bubbleGO,
                customer = message.customer,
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
                    elapsed += Time.unscaledDeltaTime;
                    float alpha = Mathf.Lerp(0f, 1f, elapsed / fadeInDuration);
                    canvasGroup.alpha = alpha;
                    SetBubbleAlpha(bubbleGO, alpha);
                    yield return null;
                }
                canvasGroup.alpha = 1f;
                SetBubbleAlpha(bubbleGO, 1f);
            }
            else
            {
                SetBubbleAlpha(bubbleGO, 1f);
            }

            // Esperar duración
            float timer = 0f;
            while (timer < message.duration)
            {
                timer += Time.unscaledDeltaTime;
                
                // Seguir al cliente si se movió
                if (!message.useWorldPosition && message.customer != null)
                {
                    Vector3 newPos = message.customer.transform.position + offsetFromCustomer;
                    newPos.y += _activeBubbles.IndexOf(activeBubble) * verticalSpacing;
                    bubbleGO.transform.position = Vector3.Lerp(bubbleGO.transform.position, newPos, Time.unscaledDeltaTime * 5f);
                }
                
                yield return null;
            }

            // Fade out
            if (canvasGroup != null)
            {
                float elapsed = 0f;
                while (elapsed < fadeOutDuration)
                {
                    elapsed += Time.unscaledDeltaTime;
                    float alpha = Mathf.Lerp(1f, 0f, elapsed / fadeOutDuration);
                    canvasGroup.alpha = alpha;
                    SetBubbleAlpha(bubbleGO, alpha);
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

        private void AutoSizeBubble(GameObject bubbleGO, TextMesh textMesh)
        {
            if (textMesh == null) return;

            float textWidth = textMesh.GetComponent<Renderer>().bounds.size.x;
            float textHeight = textMesh.GetComponent<Renderer>().bounds.size.y;

            // Limitar ancho máximo
            float clampedWidth = Mathf.Min(textWidth, maxWidth);
            
            // Escalar burbuja background
            var bgRenderer = bubbleGO.GetComponent<SpriteRenderer>();
            if (bgRenderer != null && bgRenderer.sprite != null)
            {
                float padding = 0.6f;
                float bubbleWidth = clampedWidth + padding;
                float bubbleHeight = textHeight + padding;
                
                bgRenderer.transform.localScale = new Vector3(bubbleWidth, bubbleHeight, 1f);
            }

            // Centrar texto
            var textTransform = textMesh.transform;
            textTransform.localPosition = new Vector3(0f, 0f, -0.1f);
        }

        private void SetupIconForMoment(GameObject bubbleGO, DialogueMoment moment)
        {
            var iconRenderer = bubbleGO.transform.Find("NarrativeIcon")?.GetComponent<SpriteRenderer>();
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
                iconRenderer.transform.localPosition = new Vector3(0f, 0.9f, -0.2f);
                iconRenderer.transform.localScale = Vector3.one * 0.5f;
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
            public float startTime;
            public float duration;
            public Vector3 targetPosition;
        }
    }
}
