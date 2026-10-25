using System.Collections;
using UnityEngine;
using VillaDelChef.Utilities;

namespace VillaDelChef.Restaurant
{
    /// <summary>
    /// Controla la animación física y sonido de las puertas de vaivén del restaurante.
    /// Detecta comensales, avatar y trabajadores cuando cruzan el umbral, cambiando el sprite
    /// a puertas abiertas y reproduciendo los efectos de sonido de apertura y cierre.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class DoorController : MonoBehaviour
    {
        [Header("Sprites")]
        public Sprite spriteClosed;
        public Sprite spriteOpen;

        [Header("Audio SFX")]
        public AudioClip sfxDoorOpen;
        public AudioClip sfxDoorClose;

        [Header("Settings")]
        [Tooltip("Tiempo en segundos que las puertas permanecen abiertas tras salir el último personaje")]
        public float autoCloseDelay = 0.4f;

        private SpriteRenderer _sr;
        private AudioSource _audioSource;
        private WorldObjectJuice _juice;
        private int _occupantCount = 0;
        private Coroutine _closeCoroutine;
        private bool _isOpen = false;

        public bool IsOpen => _isOpen;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            _juice = GetComponent<WorldObjectJuice>();
            if (_juice == null) _juice = gameObject.AddComponent<WorldObjectJuice>();

            _audioSource = GetComponent<AudioSource>();
            if (_audioSource == null)
            {
                _audioSource = gameObject.AddComponent<AudioSource>();
                _audioSource.playOnAwake = false;
                _audioSource.spatialBlend = 0f; // 2D sound
                _audioSource.volume = 0.85f;
            }

            // Auto-resolución de sprites si no fueron asignados en el Inspector
            if (spriteClosed == null)
            {
                spriteClosed = _sr.sprite ?? Resources.Load<Sprite>("Decorations/door_restaurant_double");
            }
            if (spriteOpen == null)
            {
                string closedName = (spriteClosed != null ? spriteClosed.name : (_sr.sprite != null ? _sr.sprite.name : "")).ToLowerInvariant();
                string openName = closedName.Replace("_closed", "_open");
                if (!openName.EndsWith("_open")) openName += "_open";

                spriteOpen = Resources.Load<Sprite>($"Decorations/{openName}") ?? Resources.Load<Sprite>(openName);
#if UNITY_EDITOR
                if (spriteOpen == null)
                {
                    spriteOpen = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Projet/Art/Construction/Doors/{openName}.png")
                                 ?? UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>($"Assets/_Projet/Art/Environment/Decorations/{openName}.png");
                }
#endif
                if (spriteOpen == null)
                {
                    spriteOpen = Resources.Load<Sprite>("Decorations/door_restaurant_double_open");
#if UNITY_EDITOR
                    if (spriteOpen == null)
                    {
                        spriteOpen = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/door_restaurant_double_open.png");
                    }
#endif
                }
            }

            // Auto-resolución de audios
            if (sfxDoorOpen == null)
            {
                sfxDoorOpen = Resources.Load<AudioClip>("SFX/door_open");
#if UNITY_EDITOR
                if (sfxDoorOpen == null)
                {
                    sfxDoorOpen = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/SFX/door_open.wav");
                }
#endif
            }
            if (sfxDoorClose == null)
            {
                sfxDoorClose = Resources.Load<AudioClip>("SFX/door_close");
#if UNITY_EDITOR
                if (sfxDoorClose == null)
                {
                    sfxDoorClose = UnityEditor.AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Projet/Audio/SFX/door_close.wav");
                }
#endif
            }

            // Asegurar Rigidbody2D cinemático para que los triggers 2D de Unity funcionen con cualquier collider
            Rigidbody2D rb = GetComponent<Rigidbody2D>();
            if (rb == null)
            {
                rb = gameObject.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.simulated = true;
            }

            // Configurar BoxCollider2D trigger si no existe
            BoxCollider2D col = GetComponent<BoxCollider2D>();
            if (col == null)
            {
                col = gameObject.AddComponent<BoxCollider2D>();
                col.isTrigger = true;
                col.size = new Vector2(3.5f, 2.0f);
                col.offset = new Vector2(0f, -0.2f);
            }
            else
            {
                col.isTrigger = true;
            }
        }

        [Header("Proximity Fail-Safe")]
        public float proximityDetectionRadius = 2.2f;
        private float _proximityScanTimer = 0f;
        private bool _proximityOccupant = false;

        private void Update()
        {
            _proximityScanTimer -= Time.deltaTime;
            if (_proximityScanTimer <= 0f)
            {
                _proximityScanTimer = 0.12f;
                CheckProximityCharacters();
            }
        }

        private void CheckProximityCharacters()
        {
            Vector3 pos = transform.position;
            bool anyNear = false;

            // 1. Jugador
            var player = Characters.PlayerController.Instance ?? FindAnyObjectByType<Characters.PlayerController>();
            if (player != null && Vector2.Distance(pos, player.transform.position) <= proximityDetectionRadius)
            {
                anyNear = true;
            }

            // 2. Comensales / Clientes
            if (!anyNear)
            {
                var customers = VillaDelChef.Managers.CustomerManager.Instance != null 
                    ? VillaDelChef.Managers.CustomerManager.Instance.activeCustomers 
                    : null;
                if (customers != null)
                {
                    for (int i = 0; i < customers.Count; i++)
                    {
                        var c = customers[i];
                        if (c != null && Vector2.Distance(pos, c.transform.position) <= proximityDetectionRadius)
                        {
                            anyNear = true;
                            break;
                        }
                    }
                }
            }

            // 3. Trabajadores / Ayudantes
            if (!anyNear)
            {
                var workers = VillaDelChef.Managers.WorkerManager.Instance != null 
                    ? VillaDelChef.Managers.WorkerManager.Instance.activeWorkers 
                    : null;
                if (workers != null)
                {
                    for (int i = 0; i < workers.Count; i++)
                    {
                        var w = workers[i];
                        if (w != null && Vector2.Distance(pos, w.transform.position) <= proximityDetectionRadius)
                        {
                            anyNear = true;
                            break;
                        }
                    }
                }
            }

            if (anyNear)
            {
                _proximityOccupant = true;
                if (_closeCoroutine != null)
                {
                    StopCoroutine(_closeCoroutine);
                    _closeCoroutine = null;
                }
                if (!_isOpen)
                {
                    OpenDoor();
                }
            }
            else if (_proximityOccupant)
            {
                _proximityOccupant = false;
                if (_occupantCount == 0 && _isOpen && _closeCoroutine == null)
                {
                    _closeCoroutine = StartCoroutine(DelayedClose());
                }
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsCharacter(other))
            {
                _occupantCount++;
                if (_closeCoroutine != null)
                {
                    StopCoroutine(_closeCoroutine);
                    _closeCoroutine = null;
                }

                if (!_isOpen)
                {
                    OpenDoor();
                }
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (IsCharacter(other))
            {
                _occupantCount = Mathf.Max(0, _occupantCount - 1);
                if (_occupantCount == 0 && !_proximityOccupant && _isOpen)
                {
                    if (_closeCoroutine != null) StopCoroutine(_closeCoroutine);
                    _closeCoroutine = StartCoroutine(DelayedClose());
                }
            }
        }

        private bool IsCharacter(Collider2D col)
        {
            if (col == null) return false;
            if (col.CompareTag("Player")) return true;
            if (col.GetComponentInParent<Characters.PlayerController>() != null) return true;
            if (col.GetComponentInParent<Customers.CustomerController>() != null) return true;
            if (col.GetComponentInParent<Workers.WorkerController>() != null) return true;
            if (col.GetComponentInParent<NPC.NPCController>() != null) return true;
            return false;
        }

        public void OpenDoor()
        {
            _isOpen = true;
            if (spriteOpen != null && _sr != null)
            {
                _sr.sprite = spriteOpen;
            }

            if (_juice != null)
            {
                _juice.Punch(0.08f, 0.25f);
            }

            if (sfxDoorOpen != null && _audioSource != null)
            {
                _audioSource.pitch = Random.Range(0.96f, 1.04f);
                _audioSource.PlayOneShot(sfxDoorOpen, 0.9f);
            }
        }

        public void CloseDoor()
        {
            _isOpen = false;
            if (spriteClosed != null && _sr != null)
            {
                _sr.sprite = spriteClosed;
            }

            if (_juice != null)
            {
                _juice.Punch(0.05f, 0.20f);
            }

            if (sfxDoorClose != null && _audioSource != null)
            {
                _audioSource.pitch = Random.Range(0.96f, 1.04f);
                _audioSource.PlayOneShot(sfxDoorClose, 0.85f);
            }
        }

        private IEnumerator DelayedClose()
        {
            yield return new WaitForSeconds(autoCloseDelay);
            if (_occupantCount == 0 && _isOpen)
            {
                CloseDoor();
            }
            _closeCoroutine = null;
        }
    }
}
