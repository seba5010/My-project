using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Managers;
using VillaDelChef.UI;

namespace VillaDelChef.Restaurant
{
    [Serializable]
    public sealed class ShiftReview
    {
        public string reviewId;
        public string author;
        public string text;
    }

    [Serializable]
    public sealed class ShiftSummary
    {
        public int shiftSequence;
        public float openedAt;
        public float closedAt;
        public int servedOrders;
        public int abandonedOrders;
        public float averageWaitSeconds;
        public List<string> servedRecipeIds = new List<string>();
        public List<ShiftReview> reviews = new List<ShiftReview>();
        public int TotalOrders => servedOrders + abandonedOrders;
    }

    public sealed class ShiftSummaryService : MonoBehaviour
    {
        public static ShiftSummaryService Instance { get; private set; }
        public static event Action<ShiftSummary> OnSummaryReady;

        private readonly List<OrderBoardService.OrderOutcome> outcomes = new List<OrderBoardService.OrderOutcome>();
        private readonly HashSet<string> recordedOutcomeIds = new HashSet<string>();
        private RestaurantOperatingManager operatingManager;
        private bool shiftOpen;
        private int shiftSequence;
        private Coroutine pendingCloseRoutine;
        private float pendingCloseTime;

        public ShiftSummary LatestSummary { get; private set; }

        /// <summary>
        /// Devuelve el último resumen cerrado o, si el turno sigue abierto/cerrándose al final del frame,
        /// una instantánea con los pedidos atendidos y la espera promedio acumulada hasta el momento.
        /// </summary>
        public ShiftSummary GetCurrentSummarySnapshot()
        {
            if (!shiftOpen && LatestSummary != null)
            {
                return LatestSummary;
            }

            if (!shiftOpen && outcomes.Count == 0)
            {
                return LatestSummary;
            }

            int servedCount = 0;
            float waitSum = 0f;
            for (int i = 0; i < outcomes.Count; i++)
            {
                OrderBoardService.OrderOutcome outcome = outcomes[i];
                if (outcome == null) continue;
                if (outcome.served) servedCount++;
                waitSum += Mathf.Max(0f, outcome.waitSeconds);
            }

            return new ShiftSummary
            {
                shiftSequence = shiftSequence,
                openedAt = currentOpenedAt,
                closedAt = currentOpenedAt,
                servedOrders = servedCount,
                abandonedOrders = outcomes.Count - servedCount,
                averageWaitSeconds = outcomes.Count == 0 ? 0f : waitSum / outcomes.Count
            };
        }

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                if (Application.isPlaying)
                    DontDestroyOnLoad(gameObject);
            }
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        private void OnEnable()
        {
            if (Instance != this) return;
            OrderBoardService.OnOrderFinalized -= RecordOutcome;
            OrderBoardService.OnOrderFinalized += RecordOutcome;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            SceneManager.sceneLoaded += HandleSceneLoaded;
            AttachOperatingManager();
        }

        private void Start()
        {
            if (Instance == this) AttachOperatingManager();
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            if (this == null) return;
            AttachOperatingManager();
        }

        private void OnDisable()
        {
            OrderBoardService.OnOrderFinalized -= RecordOutcome;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            DetachOperatingManager();
            CancelPendingClose(finalize: true);
        }

        private void OnDestroy()
        {
            OrderBoardService.OnOrderFinalized -= RecordOutcome;
            SceneManager.sceneLoaded -= HandleSceneLoaded;
            DetachOperatingManager();
            CancelPendingClose(finalize: false);
            if (Instance == this) Instance = null;
        }

        public void BeginShift(float openedAt)
        {
            CancelPendingClose(finalize: true);
            if (shiftOpen) return;
            shiftOpen = true;
            shiftSequence++;
            outcomes.Clear();
            recordedOutcomeIds.Clear();
            LatestSummary = null;
            currentOpenedAt = Mathf.Max(0f, openedAt);
        }

        public void RecordOutcome(OrderBoardService.OrderOutcome outcome)
        {
            if ((!shiftOpen && pendingCloseRoutine == null) || outcome == null || string.IsNullOrWhiteSpace(outcome.outcomeId)) return;
            if (!recordedOutcomeIds.Add(outcome.outcomeId)) return;
            outcomes.Add(new OrderBoardService.OrderOutcome
            {
                outcomeId = outcome.outcomeId,
                recipeId = outcome.recipeId,
                served = outcome.served,
                waitSeconds = Mathf.Max(0f, outcome.waitSeconds),
                wasPartyOrder = outcome.wasPartyOrder
            });
        }

        public ShiftSummary CloseShift(float closedAt)
        {
            CancelPendingClose(finalize: false);
            return CloseShiftImmediate(closedAt);
        }

        private ShiftSummary CloseShiftImmediate(float closedAt)
        {
            if (!shiftOpen) return LatestSummary;
            shiftOpen = false;

            List<OrderBoardService.OrderOutcome> served = outcomes.Where(outcome => outcome.served).ToList();
            LatestSummary = new ShiftSummary
            {
                shiftSequence = shiftSequence,
                openedAt = currentOpenedAt,
                closedAt = Mathf.Max(currentOpenedAt, closedAt),
                servedOrders = served.Count,
                abandonedOrders = outcomes.Count - served.Count,
                averageWaitSeconds = outcomes.Count == 0 ? 0f : outcomes.Average(outcome => outcome.waitSeconds),
                servedRecipeIds = served
                    .Select(outcome => outcome.recipeId)
                    .Where(recipeId => !string.IsNullOrWhiteSpace(recipeId))
                    .ToList()
            };
            LatestSummary.reviews = BuildReviews(LatestSummary);
            VillaDelChef.Core.GameEvents.SafeInvokeAction(OnSummaryReady, LatestSummary, nameof(OnSummaryReady));
            return LatestSummary;
        }

        private void ScheduleClose(float closedAt)
        {
            if (!shiftOpen || pendingCloseRoutine != null) return;
            pendingCloseTime = Mathf.Max(0f, closedAt);
            if (isActiveAndEnabled)
            {
                pendingCloseRoutine = StartCoroutine(CloseAfterFrame());
            }
            else
            {
                CloseShiftImmediate(pendingCloseTime);
            }
        }

        private IEnumerator CloseAfterFrame()
        {
            yield return new WaitForEndOfFrame();
            pendingCloseRoutine = null;
            if (shiftOpen) CloseShiftImmediate(pendingCloseTime);
        }

        private void CancelPendingClose(bool finalize)
        {
            if (pendingCloseRoutine == null) return;
            StopCoroutine(pendingCloseRoutine);
            pendingCloseRoutine = null;
            if (finalize && shiftOpen) CloseShiftImmediate(pendingCloseTime);
        }

        private float currentOpenedAt;

        internal void AttachOperatingManager()
        {
            var current = RestaurantOperatingManager.Instance;
            if (!isActiveAndEnabled || ReferenceEquals(operatingManager, current)) return;
            DetachOperatingManager();
            if (current == null) return;

            operatingManager = current;
            operatingManager.OnOperatingPhaseChanged += HandleOperatingPhaseChanged;
            if (current.IsOpen || current.State == RestaurantOperatingState.Closing)
                HandleOperatingPhaseChanged(current.State);
        }

        private void DetachOperatingManager()
        {
            if (operatingManager != null) operatingManager.OnOperatingPhaseChanged -= HandleOperatingPhaseChanged;
            operatingManager = null;
        }

        private void HandleOperatingPhaseChanged(RestaurantOperatingState state)
        {
            if (state == RestaurantOperatingState.Open)
            {
                CancelPendingClose(finalize: true);
                BeginShift(Time.time);
            }
            else if (state == RestaurantOperatingState.Closing)
            {
                CancelPendingClose(finalize: false);
                if (!shiftOpen) BeginShift(Time.time);
            }
            else if (state == RestaurantOperatingState.Closed)
            {
                ScheduleClose(Time.time);
            }
        }

        private static List<ShiftReview> BuildReviews(ShiftSummary summary)
        {
            List<ShiftReview> reviews = new List<ShiftReview>();
            if (summary.TotalOrders == 0)
            {
                reviews.Add(NewReview("vc_review_01", "Un pasante del pasaje (ficticio)", "La cocina estaba abierta y se veía tranquila; pasé de largo nomás."));
                return reviews;
            }

            if (summary.servedRecipeIds.Contains("rec_completo_italiano"))
                reviews.Add(NewReview("vc_review_08", "Turista ficticio", "Dicen que el italiano de la casa es cosa seria. Confirmo."));
            if (summary.servedRecipeIds.Contains("rec_charquican"))
                reviews.Add(NewReview("vc_review_09", "Vecino de cuchara larga (ficticio)", "Se nota que el guiso lleva su tiempo: quedó con sabor a casa."));
            if (summary.servedRecipeIds.GroupBy(recipeId => recipeId).Any(group => group.Count() >= 2))
                reviews.Add(NewReview("vc_review_12", "Dos mesas al mismo tiempo (ficticio)", "Dos mesas pidieron lo mismo y ambas quedaron contentas; orden impecable."));

            if (summary.abandonedOrders > 0 && summary.servedOrders > 0)
                reviews.Add(NewReview("vc_review_04", "Cliente de paso (ficticio)", "La comida llegó bien, aunque alguien se cansó de esperar. Ojo con las horas peak."));
            else if (summary.abandonedOrders > 0)
                reviews.Add(NewReview("vc_review_05", "Alguien con paciencia corta (ficticio)", "No me alcanzó la espera. Voy a volver con más tiempo."));
            else if (summary.servedOrders >= 4)
                reviews.Add(NewReview("vc_review_03", "Trabajador de la esquina (ficticio)", "Full el local al mediodía y igual me atendieron al tiro."));
            else
                reviews.Add(NewReview("vc_review_02", "Vecina del barrio (ficticia)", "Poco movimiento, pero salí con la guata llena. Bien rico el almuerzo."));

            return reviews.Take(3).ToList();
        }

        private static ShiftReview NewReview(string id, string author, string text)
        {
            return new ShiftReview { reviewId = id, author = author, text = text };
        }
    }
}
