using System;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Characters;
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

        private SaveManager subscribedSave;
        private RestaurantOperatingManager subscribedOperatingManager;
        private WorkerSO runtimeHelperData;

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

        private void Start()
        {
            if (Instance != this) return;
            subscribedOperatingManager = RestaurantOperatingManager.Instance;
            if (subscribedOperatingManager != null)
            {
                subscribedOperatingManager.OnOperatingPhaseChanged -= HandleOperatingPhaseChanged;
                subscribedOperatingManager.OnOperatingPhaseChanged += HandleOperatingPhaseChanged;
            }
            // SaveManager puede haber cargado en Awake, incluso antes de entrar al restaurante.
            subscribedSave = SaveManager.Instance;
            if (subscribedSave == null) return;
            subscribedSave.OnLoadGame += OnLoadGame;
            subscribedSave.OnSaveGame += OnSaveGame;
            ReconcileHelper(subscribedSave.CurrentSave);
        }

        private void OnDestroy()
        {
            if (subscribedOperatingManager != null)
            {
                subscribedOperatingManager.OnOperatingPhaseChanged -= HandleOperatingPhaseChanged;
                subscribedOperatingManager = null;
            }
            if (subscribedSave != null)
            {
                subscribedSave.OnLoadGame -= OnLoadGame;
                subscribedSave.OnSaveGame -= OnSaveGame;
            }
            ReleaseHelperData();
            if (Instance == this) Instance = null;
        }

        public void HandleOperatingPhaseChanged(RestaurantOperatingState phase)
        {
            if (phase == RestaurantOperatingState.Closed)
            {
                ReleaseAllWorkerReservations();
            }
        }

        public void ReleaseAllWorkerReservations()
        {
            for (int i = 0; i < activeWorkers.Count; i++)
            {
                if (activeWorkers[i] != null)
                    activeWorkers[i].ReleaseReservations();
            }
        }

        private void ReleaseHelperData()
        {
            if (runtimeHelperData == null) return;
            if (Application.isPlaying) Destroy(runtimeHelperData);
            else DestroyImmediate(runtimeHelperData);
            runtimeHelperData = null;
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
            // Un WorkerSO suelto no acredita un contrato ni la apariencia de un Friend.
            var save = SaveManager.ExistingInstance;
            var data = save != null ? save.CurrentSave : null;
            var helper = data?.ResolveHelper();
            if (helper == null || workerData == null || workerData.workerID != $"worker_{helper.characterID}") return;
            ReconcileHelper(data, gridPos);
        }

        private WorkerController CreateWorker(WorkerSO workerData, Vector2Int gridPos)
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

            activeWorkers.Add(controller);
            return controller;
        }

        public void DespawnWorker(WorkerController worker)
        {
            if (worker == null) return;
            // Devolver el plato de reparto antes de desactivar al trabajador y sus hijos.
            worker.ReleaseReservations();
            activeWorkers.Remove(worker);
            if (worker.workerData == runtimeHelperData) ReleaseHelperData();
            if (Application.isPlaying)
            {
                worker.gameObject.SetActive(false);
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
        private void ApplySavedPolicy(WorkerController worker, SaveData save)
        {
            if (worker == null || worker.workerData == null) return;
            string id = worker.workerData.workerID;
            WorkerPolicySO policy = null;
            if (!string.IsNullOrEmpty(id) && save?.workerPolicies != null &&
                save.workerPolicies.TryGetValue(id, out string policyName))
                policy = FindPolicyByName(policyName);

            // Otra partida puede tener al mismo Friend sin política asignada.
            if (worker.workerPolicy != policy) worker.ApplyPolicy(policy);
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

        // El restaurante tiene una única plaza de ayudante (AGENTS 4.5).
        public WorkerController GetActiveHelper(SaveData data)
        {
            var helper = data?.ResolveHelper();
            if (helper == null) return null;
            string id = $"worker_{helper.characterID}";
            return activeWorkers.Find(w => w != null && w.isActiveAndEnabled &&
                w.workerData != null && w.workerData.workerID == id);
        }

        public void ReconcileHelper(SaveData data) => ReconcileHelper(data, initialWorkerGrid);

        private void ReconcileHelper(SaveData data, Vector2Int gridPos)
        {
            var helper = data?.ResolveHelper();
            if (helper == null && !string.IsNullOrWhiteSpace(data?.selectedHelperCharacterID))
                Debug.LogWarning($"[WorkerManager] Ayudante guardado no válido: '{data.selectedHelperCharacterID}'.");

            var outfit = data?.helperChefOutfit ?? CharacterOutfit.ChefWhite;
            if (helper != null && ((outfit != CharacterOutfit.ChefWhite && outfit != CharacterOutfit.ChefBlack)
                                   || !helper.HasCompleteOutfit(outfit)))
                outfit = helper.HasCompleteOutfit(CharacterOutfit.ChefWhite)
                    ? CharacterOutfit.ChefWhite : CharacterOutfit.ChefBlack;
            ApplyHelper(helper, outfit, data, gridPos);
        }

        internal void ApplyHelper(CharacterSO helper, CharacterOutfit outfit, SaveData data)
        {
            // La entrada de QA tampoco puede sustituir el contrato de la partida.
            if (helper != null && helper == data?.ResolveHelper()) ReconcileHelper(data);
        }

        private void ApplyHelper(CharacterSO helper, CharacterOutfit outfit, SaveData data, Vector2Int gridPos)
        {
            string id = helper != null ? $"worker_{helper.characterID}" : null;
            WorkerController current = null;
            for (int i = activeWorkers.Count - 1; i >= 0; i--)
            {
                var worker = activeWorkers[i];
                // Dos referencias al mismo objeto no son dos NPC que debamos destruir.
                if (worker == null || activeWorkers.IndexOf(worker) != i)
                    activeWorkers.RemoveAt(i);
                else if (id != null && current == null && worker.isActiveAndEnabled &&
                    worker.workerData != null && worker.workerData.workerID == id)
                    current = worker;
                else
                    DespawnWorker(worker);
            }
            if (helper == null) return;

            WorkerController.ShowHelperBubbles = false;
            bool created = current == null;
            if (created)
            {
                ReleaseHelperData();
                runtimeHelperData = ScriptableObject.CreateInstance<WorkerSO>();
                runtimeHelperData.workerID = id;
                runtimeHelperData.workerName = helper.displayName;
                runtimeHelperData.movementSpeed = 3.5f;
                runtimeHelperData.carryCapacity = 1;
                runtimeHelperData.canCleanTables = true;
                runtimeHelperData.canCollectDishes = true;
                current = CreateWorker(runtimeHelperData, gridPos);
            }

            var appearance = current.GetComponent<CharacterAppearanceController>();
            if (appearance == null) appearance = current.gameObject.AddComponent<CharacterAppearanceController>();
            if (appearance.CurrentCharacter != helper || appearance.CurrentOutfit != outfit)
                appearance.ApplyCharacter(helper, outfit);
            ApplySavedPolicy(current, data);
            if (created) RaiseWorkersChanged();
        }

        private void OnLoadGame(SaveData data)
        {
            // Las reservas apuntan a la sesión anterior, incluso si se contrató al mismo Friend.
            // Una segunda llamada del bootstrap a ReconcileHelper no interrumpe tareas válidas.
            GetActiveHelper(data)?.ReleaseReservations();
            ReconcileHelper(data);
        }

        private void OnSaveGame(SaveData data)
        {
            SyncWorkerBlockReasonsToSave(data, activeWorkers);
        }

        /// <summary>
        /// H13: persiste el motivo de bloqueo activo por workerID en SaveData.workerBlockReasons.
        /// El motivo en tiempo real lo reporta WorkerController.ReportBlockReason(); aquí solo se
        /// sincroniza al guardar para que el campo serializado no quede muerto.
        /// </summary>
        public static void SyncWorkerBlockReasonsToSave(SaveData data, IList<WorkerController> workers)
        {
            if (data == null) return;
            if (data.workerBlockReasons == null) data.workerBlockReasons = new Dictionary<string, int>();

            data.workerBlockReasons.Clear();
            if (workers == null) return;

            for (int i = 0; i < workers.Count; i++)
            {
                WorkerController worker = workers[i];
                if (worker == null) continue;
                WorkerSO workerData = worker.workerData;
                if (workerData == null || string.IsNullOrEmpty(workerData.workerID)) continue;

                data.workerBlockReasons[workerData.workerID] = (int)worker.currentBlockReason;
            }
        }
    }
}
