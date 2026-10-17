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
                spriteOpen = Resources.Load<Sprite>("Decorations/door_restaurant_double_open");
#if UNITY_EDITOR
                if (spriteOpen == null)
                {
                    spriteOpen = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Projet/Art/Environment/Decorations/door_restaurant_double_open.png");
                }
#endif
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
                if (_occupantCount == 0 && _isOpen)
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
