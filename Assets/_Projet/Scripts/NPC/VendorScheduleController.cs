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
        public enum ScheduleState { Opening, Working, Closing, WalkingHome, AtHome, ReturningToWork }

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
            get => _tradingOpen;
            set => SetTrading(value);
        }
        public bool HasHomeRoute => homeEntrance != null && shopEntrance != null;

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
            SetTrading(shouldOpen);
            State = shouldOpen ? ScheduleState.Working : ScheduleState.AtHome;
            if (vendor != null && !shouldOpen)
            {
                // Restoring a nighttime save: the actor is already at home (not shown
                // teleporting through the map). A configured waypoint is used at dawn.
                vendor.gameObject.SetActive(false);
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
            if (shouldOpen != _tradingOpen)
            {
                if (travel != null) { StopCoroutine(travel); travel = null; }
                SetTrading(shouldOpen);
                travel = StartCoroutine(shouldOpen ? ReturnToWork() : GoHome());
            }
        }

        public void SetTrading(bool open)
        {
            _tradingOpen = open;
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
            vendor = building != null ? building.associatedNPC : null;
            if (vendor == null) { State = ScheduleState.AtHome; yield break; }
            if (!HasHomeRoute)
            {
                if (!missingHomeLogged)
                {
                    Debug.LogWarning("[VendorSchedule] Missing home/shop entrance markers for " + building.shopID +
                                     ". Vendor hidden at closing; assign real entrances to enable walking.");
                    missingHomeLogged = true;
                }
                vendor.gameObject.SetActive(false);
                State = ScheduleState.AtHome;
                yield break;
            }
            State = ScheduleState.WalkingHome;
            // Existing vendors are children of their shop: preserve world position.
            bool reached = false;
            yield return WalkTo(homeEntrance.position, success => reached = success);
            if (reached)
            {
                vendor.gameObject.SetActive(false);
                State = ScheduleState.AtHome;
            }
            else
            {
                Debug.LogWarning($"[VendorSchedule] {building.shopID} no pudo llegar a casa (recorrido fallido). Permaneciendo en recuperación controlada.");
                State = ScheduleState.Closing;
            }
            travel = null;
        }

        private IEnumerator ReturnToWork()
        {
            State = ScheduleState.Opening;
            vendor = building != null ? building.associatedNPC : null;
            if (vendor == null) { State = ScheduleState.Working; yield break; }
            if (HasHomeRoute)
            {
                vendor.transform.position = homeEntrance.position;
                vendor.gameObject.SetActive(true);
                State = ScheduleState.ReturningToWork;
                bool reached = false;
                yield return WalkTo(shopEntrance.position, success => reached = success);
                if (reached)
                {
                    State = ScheduleState.Working;
                }
                else
                {
                    Debug.LogWarning($"[VendorSchedule] {building.shopID} no pudo llegar al puesto (recorrido fallido). Permaneciendo en recuperación controlada.");
                    State = ScheduleState.Opening;
                }
            }
            else
            {
                vendor.gameObject.SetActive(true);
                State = ScheduleState.Working;
            }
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
                    // Controlled recovery: wait briefly for dynamic obstruction
                    float waitTimer = 0f;
                    while (waitTimer < 1.0f && !grid.IsWalkable(cell.x, cell.y))
                    {
                        waitTimer += Time.deltaTime;
                        yield return null;
                    }

                    if (!grid.IsWalkable(cell.x, cell.y))
                    {
                        // Path blocked: attempt single replan from current cell to destination
                        Vector2Int currentGrid = grid.WorldToGrid(vendor.transform.position);
                        List<Vector2Int> newPath = GridPathfinding.FindPath(currentGrid, end);
                        if (newPath != null && newPath.Count > 0)
                        {
                            path = newPath;
                            i = -1; // restart loop with new path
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
            foreach (AnimatorControllerParameter parameter in animator.parameters)
                if (parameter.name == name && parameter.type == AnimatorControllerParameterType.Float) return true;
            return false;
        }
    }
}
