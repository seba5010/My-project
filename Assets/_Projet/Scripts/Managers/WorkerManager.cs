using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;
using VillaDelChef.Save;

namespace VillaDelChef.Managers
{
    public class WorkerManager : MonoBehaviour
    {
        public static WorkerManager Instance { get; private set; }

        [Header("Worker Roster")]
        public List<WorkerSO> availableWorkerTypes = new List<WorkerSO>();
        public List<WorkerController> activeWorkers = new List<WorkerController>();
        public GameObject workerPrefab;

        [Header("Default Helper Position")]
        public Vector2Int initialWorkerGrid = new Vector2Int(16, 4);

        public static event Action OnWorkersChanged;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                ValidateHelperPosition();
                
                // Registrar callbacks de guardado/carga
                if (SaveManager.Instance != null)
                {
                    SaveManager.Instance.OnLoadGame += OnLoadGame;
                }
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private void OnDestroy()
        {
            if (SaveManager.ExistingInstance != null)
            {
                SaveManager.ExistingInstance.OnLoadGame -= OnLoadGame;
            }
            if (Instance == this) Instance = null;
        }

        private void ValidateHelperPosition()
        {
            // La cocina se ubica en x: 8..23, y: 1..6. Cualquier valor fuera se corrige a (16, 4)
            if (initialWorkerGrid.x < 8 || initialWorkerGrid.x > 23 || initialWorkerGrid.y < 1 || initialWorkerGrid.y > 6)
            {
                initialWorkerGrid = new Vector2Int(16, 4);
            }
        }

        public void SpawnWorker(WorkerSO workerData, Vector2Int gridPos)
        {
            if (gridPos.x < 8 || gridPos.x > 23 || gridPos.y < 1 || gridPos.y > 6)
            {
                gridPos = new Vector2Int(16, 4);
            }
            GameObject wObj;
            if (workerPrefab != null)
            {
                wObj = Instantiate(workerPrefab);
            }
            else
            {
                // Nombre canónico para que RestaurantBootstrap y QA puedan localizarlo.
                wObj = new GameObject("Worker_Helper");
                SpriteRenderer sr = wObj.AddComponent<SpriteRenderer>();
                sr.sortingLayerName = "Default";
                sr.sortingOrder = 5;
                // El Animator es requerido por CharacterAppearanceController para animar
                wObj.AddComponent<Animator>();
            }

            WorkerController controller = wObj.GetComponent<WorkerController>();
            if (controller == null)
            {
                controller = wObj.AddComponent<WorkerController>();
            }

            controller.workerData = workerData;
            controller.idleGridPos = gridPos;
            if (GridManager.Instance != null)
            {
                wObj.transform.position = GridManager.Instance.GridToWorld(gridPos);
            }

            // Aplicar política guardada si existe
            ApplySavedPolicy(controller);

            activeWorkers.Add(controller);
            RaiseWorkersChanged();
        }

        public void DespawnWorker(WorkerController worker)
        {
            if (worker == null) return;
            activeWorkers.Remove(worker);
            if (Application.isPlaying)
            {
                Destroy(worker.gameObject);
            }
            else
            {
                DestroyImmediate(worker.gameObject);
            }
            RaiseWorkersChanged();
        }

        private static void RaiseWorkersChanged()
        {
            Action handlers = OnWorkersChanged;
            if (handlers == null) return;
            Delegate[] listeners = handlers.GetInvocationList();
            for (int i = 0; i < listeners.Length; i++)
            {
                Delegate d = listeners[i];
                if (d == null) continue;
                try
                {
                    if (d.Target is UnityEngine.Object unityObj && unityObj == null) continue;
                    ((Action)d)();
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[WorkerManager] Excepcion aislada en OnWorkersChanged: {ex.Message}");
                }
            }
        }

        /// <summary>
        /// Aplica la política guardada en SaveData al trabajador.
        /// </summary>
        private void ApplySavedPolicy(WorkerController worker)
        {
            if (worker?.workerData == null) return;
            
            var save = SaveManager.Instance?.CurrentSave;
            if (save != null && save.workerPolicies != null && save.workerPolicies.TryGetValue(worker.workerData.workerID, out string policyName))
            {
                var policy = FindPolicyByName(policyName);
                if (policy != null)
                {
                    worker.ApplyPolicy(policy);
                }
            }
        }

        /// <summary>
        /// Busca una WorkerPolicySO por nombre en Resources.
        /// </summary>
        private WorkerPolicySO FindPolicyByName(string policyName)
        {
            if (string.IsNullOrEmpty(policyName)) return null;
            
            var policies = Resources.LoadAll<WorkerPolicySO>("Policies");
            foreach (var p in policies)
            {
                if (p.policyName == policyName || p.name == policyName)
                    return p;
            }
            return null;
        }

        /// <summary>
        /// Restaura políticas para todos los trabajadores activos (llamado tras carga).
        /// </summary>
        private void OnLoadGame(SaveData data)
        {
            if (data == null) return;
            
            foreach (var worker in activeWorkers)
            {
                ApplySavedPolicy(worker);
            }
        }
    }
}
