using System;
using System.Collections.Concurrent;
using UnityEngine;

namespace VillaDelChef.Network.Core
{
    /// <summary>
    /// Despachador seguro hacia el hilo principal de Unity.
    /// Resuelve el error clásico de red: "get_transform can only be called from the main thread".
    /// Utiliza una ConcurrentQueue thread-safe procesada en Update().
    /// </summary>
    public class UnityMainThreadDispatcher : MonoBehaviour
    {
        private static UnityMainThreadDispatcher _instance;
        private static readonly ConcurrentQueue<Action> ExecutionQueue = new ConcurrentQueue<Action>();

        public static UnityMainThreadDispatcher Instance
        {
            get
            {
                if (_instance == null && Application.isPlaying)
                {
                    var go = new GameObject("UnityMainThreadDispatcher");
                    _instance = go.AddComponent<UnityMainThreadDispatcher>();
                    DontDestroyOnLoad(go);
                }
                return _instance;
            }
        }

        private void Awake()
        {
            if (_instance == null)
            {
                _instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else if (_instance != this)
            {
                Destroy(gameObject);
            }
        }

        public static void Enqueue(Action action)
        {
            if (action == null) return;
            ExecutionQueue.Enqueue(action);

            // Asegurar que exista la instancia en runtime
            if (_instance == null && Application.isPlaying)
            {
                _ = Instance;
            }
        }

        private void Update()
        {
            DrainQueue();
        }

        /// <summary>
        /// Procesa todas las acciones acumuladas en la cola. Accesible para tests.
        /// </summary>
        public static void DrainQueue()
        {
            while (ExecutionQueue.TryDequeue(out var action))
            {
                try
                {
                    action?.Invoke();
                }
                catch (Exception ex)
                {
                    Debug.LogError($"[UnityMainThreadDispatcher] Error ejecutando acción en hilo principal: {ex}");
                }
            }
        }

        public static int PendingCount => ExecutionQueue.Count;
    }
}
