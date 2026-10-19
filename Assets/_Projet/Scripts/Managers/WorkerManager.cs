using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.ScriptableObjects;
using VillaDelChef.Workers;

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

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                ValidateHelperPosition();
            }
            else
            {
                Destroy(gameObject);
            }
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
                wObj = new GameObject("Worker_" + workerData.workerName);
                SpriteRenderer sr = wObj.AddComponent<SpriteRenderer>();
                sr.sortingOrder = 5;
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

            activeWorkers.Add(controller);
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
        }
    }
}
