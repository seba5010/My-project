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
        [Range(0, 1439)] public int openAtMinute = 370;  // 06:10
        [Range(0, 1439)] public int closeAtMinute = 1200; // 20:00
        [Header("Walkway endpoints (scene references)")]
        public Transform shopEntrance;
        public Transform homeEntrance;
        [Header("Appearance")]
        public Sprite openStallSprite;
        public Sprite closedStallSprite;
        [Range(0.5f, 5f)] public float travelSpeed = 2.2f;

        public ScheduleState State { get; private set; } = ScheduleState.Working;
        private bool _tradingOpen = true;
        public bool IsTradingOpen
        {
            get => (WorldClockManager.Instance != null) ? IsWithinHours(WorldClockManager.Instance.CurrentMinutesOfDay) : _tradingOpen;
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
            if (shouldOpen != IsTradingOpen)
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
                Sprite sprite = open ? openStallSprite : closedStallSprite;
                if (sprite != null) building.stallRenderer.sprite = sprite;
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
            yield return WalkTo(homeEntrance.position);
            vendor.gameObject.SetActive(false);
            State = ScheduleState.AtHome;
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
                yield return WalkTo(shopEntrance.position);
            }
            else
            {
                vendor.gameObject.SetActive(true);
            }
            State = ScheduleState.Working;
            travel = null;
        }

        private IEnumerator WalkTo(Vector3 worldPosition)
        {
            GridManager grid = GridManager.Instance;
            if (vendor == null || grid == null) yield break;
            Vector2Int start = grid.WorldToGrid(vendor.transform.position);
            Vector2Int end = grid.WorldToGrid(worldPosition);
            List<Vector2Int> path = GridPathfinding.FindPath(start, end);
            if (path == null)
            {
                Debug.LogWarning("[VendorSchedule] No valid pedestrian path to " + end + " for " + building.shopID);
                yield break;
            }
            Animator animator = vendor.GetComponent<Animator>();
            foreach (Vector2Int cell in path)
            {
                if (!grid.IsWalkable(cell.x, cell.y)) yield break;
                Vector3 destination = grid.GridToWorld(cell);
                float timeout = 0f;
                while (vendor != null && Vector2.Distance(vendor.transform.position, destination) > 0.06f)
                {
                    if (!grid.IsWalkable(cell.x, cell.y) || timeout >= 8f) yield break;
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
            }
            if (animator != null && HasFloat(animator, "Speed"))
                animator.SetFloat("Speed", 0f);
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
