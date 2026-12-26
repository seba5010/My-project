using System;
using System.Collections.Concurrent;
using System.Threading;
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
        private static int _hiloPrincipal;

        /// <summary>
        /// Se crea al arrancar el juego. Si se deja para el primer mensaje de red, ese mensaje llega
        /// en otro hilo, Unity no permite crear objetos ahí y la conexión se cae.
        /// </summary>
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void CrearAlArrancar()
        {
            _hiloPrincipal = Thread.CurrentThread.ManagedThreadId;
            _ = Instance;
        }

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

            // Solo el hilo principal puede volver a crearla; desde otro hilo la acción espera en la cola.
            if (Thread.CurrentThread.ManagedThreadId == _hiloPrincipal && _instance == null && Application.isPlaying)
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
