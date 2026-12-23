using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.Core
{
    /// <summary>
    /// Administrador central de Object Pooling para optimización móvil (60 FPS estables).
    /// Elimina las llamadas continuas a Instantiate y Destroy para entidades frecuentes
    /// (comensales, textos flotantes, monedas, efectos de partículas) reduciendo a cero los picos de GC.
    /// </summary>
    public class ObjectPoolManager : MonoBehaviour
    {
        public static ObjectPoolManager Instance { get; private set; }

        private readonly Dictionary<string, Queue<GameObject>> pools = new Dictionary<string, Queue<GameObject>>();
        private readonly Dictionary<string, GameObject> prefabTemplates = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Transform> poolContainers = new Dictionary<string, Transform>();
        private readonly Dictionary<GameObject, string> instanceToPoolKey = new Dictionary<GameObject, string>();
        private readonly HashSet<GameObject> pooledInstances = new HashSet<GameObject>();

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                if (Application.isPlaying)
                    DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>
        /// Precalienta el pool instanciando previamente objetos inactivos para evitar caídas de frames durante el juego.
        /// </summary>
        public void Prewarm(string poolKey, GameObject prefab, int initialCount)
        {
            if (prefab == null || string.IsNullOrEmpty(poolKey)) return;

            if (!prefabTemplates.ContainsKey(poolKey))
            {
                prefabTemplates[poolKey] = prefab;
            }

            Queue<GameObject> queue = GetOrCreateQueue(poolKey);
            Transform container = GetOrCreateContainer(poolKey);

            int missing = Mathf.Max(0, initialCount - GetAvailableCount(poolKey));
            for (int i = 0; i < missing; i++)
            {
                GameObject obj = Instantiate(prefab, container);
                obj.name = $"{prefab.name}_Pooled_{queue.Count + i}";
                obj.SetActive(false);
                instanceToPoolKey[obj] = poolKey;
                pooledInstances.Add(obj);
                queue.Enqueue(obj);
            }
        }

        public bool CanSpawn(string poolKey, GameObject fallbackPrefab = null)
        {
            if (string.IsNullOrEmpty(poolKey)) return false;
            return GetAvailableCount(poolKey) > 0 || prefabTemplates.ContainsKey(poolKey) || fallbackPrefab != null;
        }

        public int GetAvailableCount(string poolKey)
        {
            if (string.IsNullOrEmpty(poolKey) || !pools.TryGetValue(poolKey, out Queue<GameObject> queue)) return 0;
            while (queue.Count > 0 && queue.Peek() == null)
            {
                pooledInstances.Remove(queue.Dequeue());
            }
            return queue.Count;
        }

        /// <summary>
        /// Obtiene un objeto reciclado del pool o instancia uno nuevo si la cola está vacía.
        /// </summary>
        public GameObject Spawn(string poolKey, Vector3 position, Quaternion rotation, GameObject fallbackPrefab = null)
        {
            if (string.IsNullOrEmpty(poolKey)) return null;

            Queue<GameObject> queue = GetOrCreateQueue(poolKey);
            GameObject obj = null;

            while (queue.Count > 0)
            {
                obj = queue.Dequeue();
                pooledInstances.Remove(obj);
                if (obj != null) break;
            }

            if (obj == null)
            {
                GameObject template = null;
                if (prefabTemplates.TryGetValue(poolKey, out GameObject t))
                {
                    template = t;
                }
                else if (fallbackPrefab != null)
                {
                    template = fallbackPrefab;
                    prefabTemplates[poolKey] = fallbackPrefab;
                }

                if (template != null)
                {
                    Transform container = GetOrCreateContainer(poolKey);
                    obj = Instantiate(template, position, rotation, container);
                    obj.name = $"{template.name}_Pooled";
                }
                else
                {
                    Debug.LogWarning($"[ObjectPoolManager] No hay prefab registrado para la clave de pool '{poolKey}'.");
                    return null;
                }
            }
            else
            {
                obj.transform.position = position;
                obj.transform.rotation = rotation;
            }

            instanceToPoolKey[obj] = poolKey;
            obj.SetActive(true);

            // Notificar a componentes que implementen IPoolable
            IPoolable[] poolables = obj.GetComponentsInChildren<IPoolable>(true);
            for (int i = 0; i < poolables.Length; i++)
            {
                poolables[i].OnSpawnFromPool();
            }

            return obj;
        }

        /// <summary>
        /// Devuelve un objeto al pool correspondiente, desactivándolo y limpiando su estado.
        /// </summary>
        public void Despawn(string poolKey, GameObject instance)
        {
            if (instance == null) return;

            if (instanceToPoolKey.TryGetValue(instance, out string registeredKey))
            {
                poolKey = registeredKey;
            }
            else if (!string.IsNullOrEmpty(poolKey))
            {
                instanceToPoolKey[instance] = poolKey;
            }

            if (string.IsNullOrEmpty(poolKey))
            {
                instance.SetActive(false);
                return;
            }

            // A double return must not enqueue the same GameObject twice. Otherwise
            // two customers can receive the very same instance on consecutive spawns.
            if (!pooledInstances.Add(instance)) return;

            // Notificar retorno a componentes IPoolable
            IPoolable[] poolables = instance.GetComponentsInChildren<IPoolable>(true);
            for (int i = 0; i < poolables.Length; i++)
            {
                poolables[i].OnReturnToPool();
            }

            instance.SetActive(false);

            // Durante la salida de PlayMode el contenedor persistente también se
            // está destruyendo; mover el objeto a esa jerarquía dispara la
            // aserción de Unity ('t.GetParent() == nullptr').
            if (!RuntimeLifecycle.IsQuitting)
            {
                Transform container = GetOrCreateContainer(poolKey);
                instance.transform.SetParent(container);
            }

            Queue<GameObject> queue = GetOrCreateQueue(poolKey);
            queue.Enqueue(instance);
        }

        /// <summary>
        /// Devuelve un objeto al pool deduciendo automáticamente su clave registrada.
        /// </summary>
        public void Despawn(GameObject instance)
        {
            if (instance == null) return;

            if (instanceToPoolKey.TryGetValue(instance, out string poolKey))
            {
                Despawn(poolKey, instance);
            }
            else
            {
                instance.SetActive(false);
            }
        }

        private Queue<GameObject> GetOrCreateQueue(string poolKey)
        {
            if (!pools.TryGetValue(poolKey, out Queue<GameObject> queue))
            {
                queue = new Queue<GameObject>();
                pools[poolKey] = queue;
            }
            return queue;
        }

        private Transform GetOrCreateContainer(string poolKey)
        {
            if (!poolContainers.TryGetValue(poolKey, out Transform container) || container == null)
            {
                GameObject containerObj = new GameObject($"-- Pool [{poolKey}] --");
                // Durante la salida de PlayMode el manager se está destruyendo:
                // no se reemparenta el contenedor nuevo a su jerarquía.
                if (!RuntimeLifecycle.IsQuitting)
                    containerObj.transform.SetParent(transform);
                container = containerObj.transform;
                poolContainers[poolKey] = container;
            }
            return container;
        }
    }
}
