// Villa del Chef V8 — comentarios del ayudante por la app de Mensajes del teléfono.
// Escucha eventos reales del restaurante y deja mensajes de texto del ayudante
// contratado en VillageMessageService (solo no leídos, sin ventanas ni sonidos).
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Core;
using VillaDelChef.Discovery;
using VillaDelChef.Economy;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.ScriptableObjects;

namespace VillaDelChef.Narrative.V8
{
    [DisallowMultipleComponent]
    public sealed class V8HelperComments : MonoBehaviour
    {
        public static V8HelperComments Instance { get; private set; }

        public const int MaxMessagesPerDay = 3;
        public const float MinIntervalSeconds = 90f;
        private const float MissingCheckIntervalSeconds = 2.0f;

        private readonly V8LegacyDialogueBank _legacy = new V8LegacyDialogueBank();
        private readonly HashSet<string> _sentEventsToday = new HashSet<string>(StringComparer.Ordinal);

        private int _trackedDay = -1;
        private int _sentToday;
        private float _lastSentRealtime = -1f;
        private float _nextMissingCheckAt;
        private string _lastMissingSignature = string.Empty;

        private RestaurantOperatingManager _boundOperatingManager;
        private RestaurantOperatingState _lastOperatingState;
        private bool _hasOperatingState;
        private bool _subscribed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                if (Application.isPlaying) Destroy(gameObject);
                else DestroyImmediate(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnEnable()
        {
            if (_subscribed) return;
            _subscribed = true;

            SceneManager.sceneLoaded += HandleSceneLoaded;
            GameEvents.OnFrenzyModeChanged += HandleFrenzyModeChanged;
            GameEvents.OnDishReheated += HandleDishReheated;
            GameEvents.OnDishStoredInCold += HandleDishStoredInCold;
            GameEvents.OnClockTick += HandleClockTick;
            RecipeExperimentService.OnExperimentResolved += HandleExperimentResolved;

            RebindOperatingManager();
        }

        private void OnDisable()
        {
            if (!_subscribed) return;
            _subscribed = false;

            SceneManager.sceneLoaded -= HandleSceneLoaded;
            GameEvents.OnFrenzyModeChanged -= HandleFrenzyModeChanged;
            GameEvents.OnDishReheated -= HandleDishReheated;
            GameEvents.OnDishStoredInCold -= HandleDishStoredInCold;
            GameEvents.OnClockTick -= HandleClockTick;
            RecipeExperimentService.OnExperimentResolved -= HandleExperimentResolved;

            UnbindOperatingManager();
        }

        private void OnDestroy()
        {
            OnDisable();
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!Application.isPlaying) return;
            if (Time.unscaledTime < _nextMissingCheckAt) return;
            _nextMissingCheckAt = Time.unscaledTime + MissingCheckIntervalSeconds;

            if (_boundOperatingManager == null) RebindOperatingManager();
            if (_boundOperatingManager == null || !_boundOperatingManager.IsOpen)
            {
                _lastMissingSignature = string.Empty;
                return;
            }

            OrderShopping.Plan plan = OrderShopping.Current;
            string signature = plan != null ? plan.Signature : string.Empty;
            if (string.IsNullOrEmpty(signature))
            {
                _lastMissingSignature = string.Empty;
                return;
            }
            if (signature != _lastMissingSignature &&
                (plan.items.Count > 0 || plan.unavailable.Count > 0))
            {
                _lastMissingSignature = signature;
                TryEmitComment("ingredient_missing");
            }
        }

        private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            RebindOperatingManager();
        }

        private void RebindOperatingManager()
        {
            RestaurantOperatingManager current = RestaurantOperatingManager.Instance;
            if (_boundOperatingManager == current) return;

            UnbindOperatingManager();
            _boundOperatingManager = current;
            if (_boundOperatingManager != null)
            {
                _lastOperatingState = _boundOperatingManager.State;
                _hasOperatingState = true;
                _boundOperatingManager.OnOperatingPhaseChanged += HandleOperatingPhaseChanged;
            }
        }

        private void UnbindOperatingManager()
        {
            if (_boundOperatingManager != null)
            {
                _boundOperatingManager.OnOperatingPhaseChanged -= HandleOperatingPhaseChanged;
                _boundOperatingManager = null;
            }
            _hasOperatingState = false;
        }

        private void HandleOperatingPhaseChanged(RestaurantOperatingState nextState)
        {
            RestaurantOperatingState prev = _hasOperatingState ? _lastOperatingState : nextState;
            _lastOperatingState = nextState;
            _hasOperatingState = true;
            if (prev == nextState) return;

            if (nextState == RestaurantOperatingState.Open &&
                (prev == RestaurantOperatingState.Opening || prev == RestaurantOperatingState.Closed))
            {
                TryEmitComment("opening");
            }
            else if (nextState == RestaurantOperatingState.Closed &&
                     (prev == RestaurantOperatingState.Open || prev == RestaurantOperatingState.Closing))
            {
                TryEmitComment("closing");
            }
        }

        private void HandleFrenzyModeChanged(bool isActive, float duration)
        {
            if (isActive) TryEmitComment("frenzy");
        }

        private void HandleDishReheated(RecipeSO recipe, bool fromFrozen)
        {
            TryEmitComment("dish_reheated");
        }

        private void HandleDishStoredInCold(StoredPreparedDishEntry entry)
        {
            TryEmitComment("preservation");
        }

        private void HandleClockTick(int hour, int minute, string intervalName)
        {
            if (_boundOperatingManager == null) RebindOperatingManager();
            if (_boundOperatingManager == null || !_boundOperatingManager.IsOpen) return;
            if (hour > 20 || (hour == 20 && minute >= 30))
            {
                TryEmitComment("night");
            }
        }

        private void HandleExperimentResolved(ExperimentEvaluation evaluated)
        {
            if (evaluated == null) return;
            switch (evaluated.outcome)
            {
                case ExperimentOutcome.Descubierta:
                    TryEmitComment("recipe_discovered");
                    break;
                case ExperimentOutcome.YaConocida:
                    TryEmitComment("experiment_success");
                    break;
                case ExperimentOutcome.MezclaExtrana:
                case ExperimentOutcome.MasaAmorfa:
                case ExperimentOutcome.Crudo:
                case ExperimentOutcome.Quemado:
                case ExperimentOutcome.Podrido:
                case ExperimentOutcome.PlatoImperfecto:
                    TryEmitComment("experiment_failure");
                    break;
            }
        }

        /// <summary>
        /// Intenta enviar un comentario del ayudante activo para el momento indicado.
        /// Respeta el tope de 3 mensajes por día de juego, 90 s reales entre envíos
        /// y una sola vez por momento al día.
        /// </summary>
        public bool TryEmitComment(
            string eventName,
            string helperIdOverride = null,
            string playerIdOverride = null,
            int? dayOverride = null,
            float? nowSecondsOverride = null,
            bool enqueueToService = true)
        {
            if (string.IsNullOrWhiteSpace(eventName)) return false;

            string rawHelperId = helperIdOverride ?? V8IdentityResolver.HelperCharacterId;
            string helperId = V8IdentityResolver.NormalizeId(rawHelperId);
            if (string.IsNullOrEmpty(helperId)) return false;

            int day = dayOverride ?? V8IdentityResolver.CurrentDay();
            if (day != _trackedDay)
            {
                _trackedDay = day;
                _sentToday = 0;
                _sentEventsToday.Clear();
            }

            if (_sentToday >= MaxMessagesPerDay) return false;
            if (_sentEventsToday.Contains(eventName)) return false;

            float now = nowSecondsOverride ?? Time.realtimeSinceStartup;
            if (_lastSentRealtime >= 0f && (now - _lastSentRealtime) < MinIntervalSeconds)
                return false;

            string playerId = V8IdentityResolver.NormalizeId(
                playerIdOverride ?? V8IdentityResolver.PlayerCharacterId);

            var context = new V8DialogueContext
            {
                Topic = eventName,
                EventKey = eventName,
                Location = "restaurant",
                PartySize = 1,
                RelationshipLevel = V8SocialMemory.GetFamiliarity(helperId),
                OwningSystemValidatedEvent = true,
                AllSpeakersShareParty = false,
                SpeakersAreNearAndVisible = true,
                IsGameplayBlocked = false,
                EventSessionId = $"helper_{helperId}_{day}_{eventName}",
                PlayerCharacterId = playerId,
                HelperCharacterId = helperId
            };

            if (!_legacy.TryResolveHelperEvent(helperId, eventName, context, out V8SpokenTurn turn) ||
                turn == null || string.IsNullOrWhiteSpace(turn.Text))
            {
                return false;
            }

            if (enqueueToService && VillageMessageService.Instance != null)
            {
                var msg = new VillageMessage
                {
                    messageId = $"msg_helper_{helperId}_{eventName}_d{day}",
                    senderFictionalName = V8IdentityResolver.GetDisplayName(helperId),
                    senderRole = SenderRole.Friend,
                    text = turn.Text,
                    triggerCondition = eventName,
                    dayGenerated = day,
                    isRead = false,
                    linkedQuestId = string.Empty,
                    rewardClaimed = false
                };
                VillageMessageService.Instance.QueueMessage(msg);
            }

            _sentToday++;
            _sentEventsToday.Add(eventName);
            _lastSentRealtime = now;
            return true;
        }

        public void ResetLimitsForTests()
        {
            _trackedDay = -1;
            _sentToday = 0;
            _sentEventsToday.Clear();
            _lastSentRealtime = -1f;
            _lastMissingSignature = string.Empty;
        }
    }
}
