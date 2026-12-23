using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using VillaDelChef.Building;
using VillaDelChef.Core;
using VillaDelChef.Managers;
using VillaDelChef.Utilities;

namespace VillaDelChef.NPC
{
    // Restaurant vendors follow the SAME world clock and walkable grid as customers.
    // Home entrance markers must be placed in the scene; never invent a house location.
    [DisallowMultipleComponent]
    [RequireComponent(typeof(VendorBuilding))]
    public sealed class VendorScheduleController : MonoBehaviour
    {
        public enum ScheduleState
        {
            AtHome,
            Opening,
            ReturningToWork,
            Working,
            Closing,
            WalkingHome,
            RouteBlockedRecovery
        }

        [Header("Business hours (game clock)")]
        [Range(0, 1439)] public int openAtMinute = 360;  // 06:00
        [Range(0, 1439)] public int closeAtMinute = 1230; // 20:30
        [Header("Walkway endpoints (scene references)")]
        public Transform shopEntrance;
        public Transform homeEntrance;
        [Header("Appearance")]
        public Sprite openStallSprite;
        public Sprite closedStallSprite;
        [Range(0.5f, 5f)] public float travelSpeed = 2.2f;

        public ScheduleState State { get; private set; } = ScheduleState.Working;
        [SerializeField] private bool _tradingOpen = true;

        public bool IsTradingOpen
        {
            get => _tradingOpen && State == ScheduleState.Working;
            set => SetTrading(value);
        }

        public bool IsPhysicallyAtStall => State == ScheduleState.Working && (vendor == null || vendor.gameObject.activeInHierarchy);
        public bool IsTraveling => State == ScheduleState.ReturningToWork || State == ScheduleState.WalkingHome;
        public bool HasHomeRoute => homeEntrance != null && shopEntrance != null;
        public int RouteRetryCount { get; private set; } = 0;

        private VendorBuilding building;
        private NPCController vendor;
        private Coroutine travel;
        private bool initialized;
        private bool missingHomeLogged;

        private void Awake() { building = GetComponent<VendorBuilding>(); }
        private void OnEnable()
        {
            GameEvents.OnClockTick += ClockTick;
            StartCoroutine(InitializeWhenReady());
        }

        private void OnDisable()
        {
            GameEvents.OnClockTick -= ClockTick;
            if (travel != null) StopCoroutine(travel);
            travel = null;
        }

        private IEnumerator InitializeWhenReady()
        {
            // Setup may spawn a vendor after this component's OnEnable.
            yield return null;
            vendor = building != null ? building.associatedNPC : null;
            while (WorldClockManager.Instance == null) yield return null;
            var clock = WorldClockManager.Instance;
            bool shouldOpen = IsWithinHours(clock.CurrentMinutesOfDay);
            initialized = true;

            if (shouldOpen)
            {
                State = ScheduleState.Working;
                SetTrading(true);
                if (vendor != null) vendor.gameObject.SetActive(true);
            }
            else
            {
                State = ScheduleState.AtHome;
                SetTrading(false);
                if (vendor != null) vendor.gameObject.SetActive(false);
            }
        }

        public bool IsWithinHours(int minute)
        {
            if (openAtMinute == closeAtMinute) return true;
            if (openAtMinute < closeAtMinute)
                return minute >= openAtMinute && minute < closeAtMinute;
            return minute >= openAtMinute || minute < closeAtMinute;
        }

        private void ClockTick(int hour, int minute, string interval)
        {
            if (!initialized) return;
            bool shouldOpen = IsWithinHours(hour * 60 + minute);

            if (shouldOpen)
            {
                // Debe estar trabajando
                if (State == ScheduleState.Working) return; // ya está trabajando
                if (State == ScheduleState.Opening || State == ScheduleState.ReturningToWork) return; // ya en tránsito al puesto

                if (travel != null) { StopCoroutine(travel); travel = null; }
                travel = StartCoroutine(ReturnToWork());
            }
            else
            {
                // Debe estar en casa
                if (State == ScheduleState.AtHome) return; // ya en casa
                if (State == ScheduleState.WalkingHome) return; // ya en tránsito a casa

                if (travel != null) { StopCoroutine(travel); travel = null; }
                travel = StartCoroutine(GoHome());
            }
        }

        public void SetTrading(bool open)
        {
            _tradingOpen = open;
            if (open && State != ScheduleState.Working)
            {
                if (State != ScheduleState.ReturningToWork && State != ScheduleState.WalkingHome)
                {
                    State = ScheduleState.Working;
                }
            }
            else if (!open && State == ScheduleState.Working)
            {
                State = ScheduleState.Closing;
            }

            if (building == null) building = GetComponent<VendorBuilding>();
            if (building == null) return;
            if (building.stallRenderer != null)
            {
                var visualCtrl = building.stallRenderer.GetComponent<VillaDelChef.URBAN.StallVisualStateController>();
                if (visualCtrl != null)
                {
                    visualCtrl.UpdateStallState();
                }
                else
                {
                    Sprite sprite = open ? openStallSprite : closedStallSprite;
                    if (sprite != null) building.stallRenderer.sprite = sprite;
                }
            }
            building.RefreshUnlockState();
        }

        private IEnumerator GoHome()
        {
            State = ScheduleState.Closing;
            SetTrading(false); // Cierre inmediato de la atención comercial
            RouteRetryCount = 0;

            vendor = building != null ? building.associatedNPC : null;
            if (vendor == null)
            {
                State = ScheduleState.AtHome;
                travel = null;
                yield break;
            }

            if (!Application.isPlaying)
            {
                vendor.gameObject.SetActive(false);
                State = ScheduleState.AtHome;
                travel = null;
                yield break;
            }

            if (!HasHomeRoute)
            {
                if (!missingHomeLogged)
                {
                    Debug.LogWarning("[VendorSchedule] Falta ruta de casona/puesto para " + (building != null ? building.shopID : "unknown") + ". Ocultando vendedor en horario nocturno.");
                    missingHomeLogged = true;
                }
                vendor.gameObject.SetActive(false);
                State = ScheduleState.AtHome;
                travel = null;
                yield break;
            }

            GridManager grid = GridManager.Instance;
            bool canPath = false;
            if (grid != null)
            {
                Vector2Int start = grid.WorldToGrid(shopEntrance.position);
                Vector2Int end = grid.WorldToGrid(homeEntrance.position);
                canPath = grid.IsInsideGrid(start.x, start.y) && grid.IsInsideGrid(end.x, end.y);
            }

            if (!canPath)
            {
                if (!missingHomeLogged)
                {
                    Debug.LogWarning($"[VendorSchedule] {(building != null ? building.shopID : null)}: Ruta de regreso a casona fuera de cuadrícula. Ocultando actor en casona en cierre comercial.");
                    missingHomeLogged = true;
                }
                vendor.gameObject.SetActive(false);
                State = ScheduleState.AtHome;
                travel = null;
                yield break;
            }

            State = ScheduleState.WalkingHome;
            bool reached = false;
            yield return WalkTo(homeEntrance.position, success => reached = success);

            if (reached)
            {
                vendor.gameObject.SetActive(false);
                State = ScheduleState.AtHome;
                RouteRetryCount = 0;
            }
            else
            {
                Debug.LogWarning($"[VendorSchedule] {(building != null ? building.shopID : null)} no pudo llegar a casa (recorrido fallido). Permaneciendo en recuperación controlada.");
                State = ScheduleState.RouteBlockedRecovery;
                travel = StartCoroutine(RecoverAndRetryRoute(false));
                yield break;
            }

            travel = null;
        }

        private IEnumerator ReturnToWork()
        {
            State = ScheduleState.Opening;
            SetTrading(false); // CERRADO hasta que llegue físicamente al puesto
            RouteRetryCount = 0;

            vendor = building != null ? building.associatedNPC : null;
            if (vendor == null)
            {
                State = ScheduleState.Working;
                SetTrading(true);
                travel = null;
                yield break;
            }

            if (!Application.isPlaying)
            {
                vendor.gameObject.SetActive(true);
                State = ScheduleState.Working;
                SetTrading(true);
                travel = null;
                yield break;
            }

            if (HasHomeRoute)
            {
                GridManager grid = GridManager.Instance;
                bool canPath = false;
                if (grid != null)
                {
                    Vector2Int start = grid.WorldToGrid(homeEntrance.position);
                    Vector2Int end = grid.WorldToGrid(shopEntrance.position);
                    canPath = grid.IsInsideGrid(start.x, start.y) && grid.IsInsideGrid(end.x, end.y);
                }

                if (!canPath)
                {
                    if (!missingHomeLogged)
                    {
                        Debug.LogWarning($"[VendorSchedule] {(building != null ? building.shopID : null)}: Ruta residencial a {homeEntrance.position} fuera de cuadrícula navegable o pendiente de diseño. Operando en puesto sin simulación falsa.");
                        missingHomeLogged = true;
                    }
                    vendor.gameObject.SetActive(true);
                    State = ScheduleState.Working;
                    SetTrading(true);
                    travel = null;
                    yield break;
                }

                vendor.transform.position = homeEntrance.position;
                vendor.gameObject.SetActive(true);
                State = ScheduleState.ReturningToWork;

                bool reached = false;
                yield return WalkTo(shopEntrance.position, success => reached = success);

                if (reached)
                {
                    State = ScheduleState.Working;
                    SetTrading(true); // ¡AQUÍ Y SOLO AQUÍ SE HABILITA EL COMERCIO!
                    RouteRetryCount = 0;
                }
                else
                {
                    Debug.LogWarning($"[VendorSchedule] {(building != null ? building.shopID : null)} no pudo llegar al puesto (recorrido fallido). Iniciando recuperación controlada sin abrir comercio.");
                    State = ScheduleState.RouteBlockedRecovery;
                    SetTrading(false);
                    travel = StartCoroutine(RecoverAndRetryRoute(true));
                    yield break;
                }
            }
            else
            {
                vendor.gameObject.SetActive(true);
                State = ScheduleState.Working;
                SetTrading(true);
            }

            travel = null;
        }

        private IEnumerator RecoverAndRetryRoute(bool returningToWork)
        {
            const int maxRetries = 3;
            while (RouteRetryCount < maxRetries)
            {
                RouteRetryCount++;
                Debug.Log($"[VendorSchedule] {(building != null ? building.shopID : null)} reintento de ruta {RouteRetryCount}/{maxRetries} en 5 segundos...");
                yield return new WaitForSeconds(5f);

                if (WorldClockManager.Instance != null)
                {
                    bool stillShouldOpen = IsWithinHours(WorldClockManager.Instance.CurrentMinutesOfDay);
                    if (stillShouldOpen != returningToWork)
                    {
                        travel = StartCoroutine(stillShouldOpen ? ReturnToWork() : GoHome());
                        yield break;
                    }
                }

                Transform target = returningToWork ? shopEntrance : homeEntrance;
                if (target == null) yield break;

                bool reached = false;
                yield return WalkTo(target.position, success => reached = success);
                if (reached)
                {
                    if (returningToWork)
                    {
                        State = ScheduleState.Working;
                        SetTrading(true);
                    }
                    else
                    {
                        if (vendor != null) vendor.gameObject.SetActive(false);
                        State = ScheduleState.AtHome;
                    }
                    RouteRetryCount = 0;
                    travel = null;
                    yield break;
                }
            }

            Debug.LogWarning($"[VendorSchedule] {(building != null ? building.shopID : null)}: Límite de reintentos ({maxRetries}) agotado. Permaneciendo cerrado en estado seguro.");
            State = returningToWork ? ScheduleState.RouteBlockedRecovery : ScheduleState.AtHome;
            SetTrading(false);
            travel = null;
        }

        private IEnumerator WalkTo(Vector3 worldPosition, System.Action<bool> onComplete = null)
        {
            GridManager grid = GridManager.Instance;
            if (vendor == null || grid == null)
            {
                onComplete?.Invoke(false);
                yield break;
            }
            Vector2Int start = grid.WorldToGrid(vendor.transform.position);
            Vector2Int end = grid.WorldToGrid(worldPosition);
            List<Vector2Int> path = GridPathfinding.FindPath(start, end);
            if (path == null)
            {
                Debug.LogWarning("[VendorSchedule] No valid pedestrian path to " + end + " for " + (building != null ? building.shopID : "unknown"));
                onComplete?.Invoke(false);
                yield break;
            }
            Animator animator = vendor.GetComponent<Animator>();
            bool reachedAll = true;

            for (int i = 0; i < path.Count; i++)
            {
                Vector2Int cell = path[i];
                if (!grid.IsWalkable(cell.x, cell.y))
                {
                    float waitTimer = 0f;
                    while (waitTimer < 1.0f && !grid.IsWalkable(cell.x, cell.y))
                    {
                        waitTimer += Time.deltaTime;
                        yield return null;
                    }

                    if (!grid.IsWalkable(cell.x, cell.y))
                    {
                        Vector2Int currentGrid = grid.WorldToGrid(vendor.transform.position);
                        List<Vector2Int> newPath = GridPathfinding.FindPath(currentGrid, end);
                        if (newPath != null && newPath.Count > 0)
                        {
                            path = newPath;
                            i = -1;
                            continue;
                        }
                        reachedAll = false;
                        break;
                    }
                }

                Vector3 destination = grid.GridToWorld(cell);
                float timeout = 0f;
                while (vendor != null && Vector2.Distance(vendor.transform.position, destination) > 0.08f)
                {
                    if (!grid.IsWalkable(cell.x, cell.y) || timeout >= 8f)
                    {
                        reachedAll = false;
                        break;
                    }
                    Vector3 direction = (destination - vendor.transform.position).normalized;
                    if (animator != null && animator.runtimeAnimatorController != null)
                    {
                        bool horizontal = Mathf.Abs(direction.x) > Mathf.Abs(direction.y);
                        if (HasFloat(animator, "MoveX")) animator.SetFloat("MoveX", horizontal ? Mathf.Sign(direction.x) : 0f);
                        if (HasFloat(animator, "MoveY")) animator.SetFloat("MoveY", horizontal ? 0f : Mathf.Sign(direction.y));
                        if (HasFloat(animator, "Speed")) animator.SetFloat("Speed", 1f);
                    }
                    vendor.transform.position = Vector3.MoveTowards(vendor.transform.position, destination,
                        travelSpeed * Time.deltaTime);
                    timeout += Time.deltaTime;
                    yield return null;
                }

                if (!reachedAll) break;
            }
            if (animator != null && HasFloat(animator, "Speed"))
                animator.SetFloat("Speed", 0f);

            bool reachedFinal = reachedAll && vendor != null && Vector2.Distance(vendor.transform.position, worldPosition) <= 0.35f;
            onComplete?.Invoke(reachedFinal);
        }

        private static bool HasFloat(Animator animator, string name)
        {
            if (animator == null || animator.runtimeAnimatorController == null) return false;
            int hash = Animator.StringToHash(name);
            int count = animator.parameterCount;
            for (int i = 0; i < count; i++)
            {
                AnimatorControllerParameter p = animator.GetParameter(i);
                if (p.nameHash == hash && p.type == AnimatorControllerParameterType.Float) return true;
            }
            return false;
        }
    }
}
