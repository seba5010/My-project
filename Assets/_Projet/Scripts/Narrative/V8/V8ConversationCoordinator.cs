// Villa del Chef V8 — coordinador de conversaciones vivas.
// Cola priorizada, una sola burbuja activa, 0.5-1 s entre turnos, cancelación
// por desaparición/pausa/menú/teléfono/build/misión y fallback silencioso.
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using VillaDelChef.Customers;
using VillaDelChef.Managers;
using VillaDelChef.Save;
using VillaDelChef.URBAN;

namespace VillaDelChef.Narrative.V8
{
    public sealed class V8ConversationCoordinator : MonoBehaviour
    {
        private const float MinTurnInterval = 0.5f;
        private const float MaxTurnInterval = 1.0f;
        private const float SoloCooldownSeconds = 45f;
        private const float PartyCooldownSeconds = 45f;
        private const float AmbientSpeakerCooldownSeconds = 90f;
        private const float AmbientPairCooldownSeconds = 150f;
        private const int MaxQueueDepth = 12;
        private const int MaxCompletedTokens = 256;

        private static V8ConversationCoordinator _instance;
        private static int _ambientSequence;

        public static V8ConversationCoordinator Instance => EnsureInstance();

        /// <summary>
        /// Devuelve una instancia ya existente sin crear coordinadores durante
        /// el desmontaje de escena o el cierre de la aplicación.
        /// </summary>
        public static V8ConversationCoordinator GetExistingInstance()
        {
            if (_instance != null) return _instance;
            var existing = UnityEngine.Object.FindAnyObjectByType<V8ConversationCoordinator>(
                FindObjectsInactive.Include);
            if (existing != null) _instance = existing;
            return existing;
        }

        public static V8ConversationCoordinator EnsureInstance()
        {
            V8ConversationCoordinator existing = GetExistingInstance();
            if (existing != null) return existing;
            var go = new GameObject("[V8ConversationCoordinator]");
            _instance = go.AddComponent<V8ConversationCoordinator>();
            return _instance;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void BootstrapScene()
        {
            if (!Application.isPlaying) return;
            if (UnityEngine.Object.FindAnyObjectByType<CustomerManager>() == null &&
                UnityEngine.Object.FindAnyObjectByType<VicunaPedestrianSpawner>() == null &&
                !string.Equals(SceneManager.GetActiveScene().name, "02_Restaurant",
                    StringComparison.Ordinal)) return;
            EnsureInstance();
        }

        private readonly V8ConversationBank _bank = new V8ConversationBank();
        private readonly V8LegacyDialogueBank _legacy = new V8LegacyDialogueBank();
        private readonly List<Request> _queue = new List<Request>();
        private readonly HashSet<string> _pendingTokens = new HashSet<string>(StringComparer.Ordinal);
        private readonly HashSet<string> _completedTokens = new HashSet<string>(StringComparer.Ordinal);
        private readonly Queue<string> _completedOrder = new Queue<string>();
        private readonly Dictionary<string, float> _cooldownMap =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> _ambientSpeakerCooldown =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, float> _ambientPairCooldown =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

        private V8ConversationBubbleUI _ui;
        private Coroutine _pump;
        private Request _active;
        private bool _activeCompleted;
        private int _requestSequence;
        private int _ambientDay = -1;
        private VicunaPedestrianSpawner _cachedPedestrianSpawner;

        public bool IsBusy => _active != null || _queue.Count > 0;
        public int PendingCount => _queue.Count + (_active != null ? 1 : 0);
        public V8ConversationBubbleUI BubbleUI => _ui != null ? _ui : EnsureUi();
        public bool HasActiveExplicitDialogue => _active != null && !_active.Cancelled && _active.IsExplicitPlayerInteraction;

        public bool IsOwnerBusy(Component owner) => HasOwnerRequest(owner);

        private void Awake()
        {
            if (_instance != null && _instance != this)
            {
                Destroy(gameObject);
                return;
            }
            _instance = this;
            _ui = V8ConversationBubbleUI.EnsureInstalled(transform);
            StartCoroutine(AmbientLoop());
        }

        private void OnDestroy()
        {
            if (_instance == this) _instance = null;
            if (_pump != null) StopCoroutine(_pump);
            _pump = null;
            _queue.Clear();
            _pendingTokens.Clear();
            _active = null;
            if (_ui != null) _ui.Hide();
        }

        // ── API de cliente solo ─────────────────────────────────────────────

        public bool TryRequestSolo(string characterId, string soloKey, V8DialogueContext ctx,
            Component owner, int priority, out V8SpokenTurn turn, Action<string> onLine = null,
            bool isExplicitPlayerInteraction = false)
        {
            turn = null;
            if (!CanAccept(ctx)) return false;
            if (string.IsNullOrWhiteSpace(characterId) || string.IsNullOrWhiteSpace(soloKey)) return false;
            if (V8GameplayState.IsBlocked) return false;
            if (onLine == null && EnsureUi() == null) return false;

            if (isExplicitPlayerInteraction)
            {
                // Limpiar cualquier diálogo previo en cola (tanto modales previos para evitar acumulación
                // o cascadas, como solicitudes de fondo del mismo propietario para que el toque del jugador
                // tenga prioridad absoluta y nunca sea bloqueado).
                for (int i = _queue.Count - 1; i >= 0; i--)
                {
                    if (_queue[i].IsExplicitPlayerInteraction || (owner != null && _queue[i].Owner == owner))
                    {
                        _pendingTokens.Remove(_queue[i].Token);
                        _queue.RemoveAt(i);
                    }
                }

                // Si hay una conversación activa, si es modal o de fondo, cancelarla de inmediato
                // para que el diálogo explícito del jugador aparezca al instante sin esperar retardos.
                if (_active != null)
                {
                    CancelCurrent();
                }
            }
            else if (priority >= 85 && owner != null)
            {
                // Urgencia o enojo tienen prioridad sobre una charla de fondo del mismo cliente.
                for (int i = _queue.Count - 1; i >= 0; i--)
                {
                    if (_queue[i].Owner == owner && !_queue[i].IsExplicitPlayerInteraction && _queue[i].Priority < priority)
                    {
                        _pendingTokens.Remove(_queue[i].Token);
                        _queue.RemoveAt(i);
                    }
                }
                if (_active != null && _active.Owner == owner && !_active.IsExplicitPlayerInteraction && _active.Priority < priority)
                {
                    CancelCurrent();
                }
            }

            if (HasOwnerRequest(owner)) return false;
            if (!isExplicitPlayerInteraction && IsOnCooldown(characterId, soloKey)) return false;

            // Conservar el selector V8 para eventos/autorización y alternar con la
            // voz V7 corregida. Cada sesión obtiene una variante estable.
            bool hasV8 = _bank.TryResolveSolo(characterId, soloKey, ctx, out turn);
            if (_legacy.TryResolveSolo(characterId, soloKey, ctx, out var legacyTurn) &&
                (!hasV8 || V8LegacyDialogueBank.PositiveHash(
                    ctx.EventSessionId + "|" + characterId + "|" + soloKey) % 4 != 0))
                turn = legacyTurn;
            if (turn == null) return false;
            string token = V8ConversationBank.BuildEventToken(ctx, soloKey, new[] { characterId });
            if (!CanUseToken(token, isExplicitPlayerInteraction)) { turn = null; return false; }

            var request = new Request
            {
                Kind = ConversationKind.Solo,
                CharacterId = characterId,
                Topic = soloKey,
                Context = ctx,
                Turns = new[] { turn },
                Owner = owner,
                Priority = priority,
                Token = token,
                Actors = new List<string> { characterId },
                CooldownKey = characterId,
                CooldownSeconds = SoloCooldownSeconds,
                IsExplicitPlayerInteraction = isExplicitPlayerInteraction,
                OnTurn = onLine == null ? null : (speaker, text) => onLine(text),
                Validity = owner is CustomerController customer
                    ? (Func<bool>)(() => IsSoloOwnerValid(customer, soloKey))
                    : null,
                ReplyKey = ResolveReplyKey(soloKey, isExplicitPlayerInteraction, onLine != null)
            };

            if (!Enqueue(request))
            {
                turn = null;
                return false;
            }
            return true;
        }

        public void RequestSolo(string characterId, string soloKey, V8DialogueContext ctx,
            Action<string> onLine)
        {
            TryRequestSolo(characterId, soloKey, ctx, null, 50, out _, onLine);
        }

        // ── API de grupo / plaza ────────────────────────────────────────────

        public bool TryRequestParty(CustomerPartyController party, string topic, string eventKey,
            IList<CustomerController> speakers, int priority, out V8SpokenTurn[] turns,
            bool isExplicitPlayerInteraction = false)
        {
            turns = null;
            if (party == null || !party.gameObject.activeInHierarchy || V8GameplayState.IsBlocked) return false;
            if (party.members == null || party.members.Count < 2) return false;
            if (party.targetTable == null || party.targetTable.currentParty != party) return false;
            if (topic != "group" && !party.isSeated) return false;
            if (topic == "served" && party.dishesServedCount < party.PartySize) return false;
            if (topic == "menu" && HasPendingOrders(party)) return false;
            if (topic == "wait" && !HasPendingOrders(party)) return false;

            var ids = new List<string>();
            var validSpeakers = new List<CustomerController>();
            if (speakers != null)
            {
                foreach (var speaker in speakers)
                {
                    if (speaker == null || !party.members.Contains(speaker)) continue;
                    if (!speaker.gameObject.activeInHierarchy) continue;
                    if (speaker.currentState == CustomerState.Leaving) continue;
                    if (speaker.characterAppearance == null) continue;
                    string id = V8IdentityResolver.NormalizeId(speaker.characterAppearance.characterID);
                    if (string.IsNullOrEmpty(id)) continue;
                    if (V8IdentityResolver.IsPlayerOrHelper(id)) continue;
                    if (ids.Contains(id)) continue;
                    ids.Add(id);
                    validSpeakers.Add(speaker);
                    if (ids.Count >= 3) break;
                }
            }
            if (ids.Count < 2) return false;
            if (topic == "group" && ids.Count < 3) return false;

            string sessionId = string.IsNullOrWhiteSpace(party.PartySessionId)
                ? "party_" + party.GetEntityId()
                : party.PartySessionId;
            var ctx = new V8DialogueContext
            {
                Topic = topic,
                EventKey = eventKey,
                Location = "restaurant",
                PartySize = party.PartySize,
                RelationshipLevel = GetLowestFamiliarity(ids),
                OwningSystemValidatedEvent = true,
                AllSpeakersShareParty = true,
                SpeakersAreNearAndVisible = false,
                IsGameplayBlocked = V8GameplayState.IsBlocked,
                EventSessionId = sessionId,
                PlayerCharacterId = V8IdentityResolver.PlayerCharacterId,
                HelperCharacterId = V8IdentityResolver.HelperCharacterId
            };

            Func<bool> validity = () => IsPartyOwnerValid(party, validSpeakers, topic);
            return TryRequestCompose(topic, ids, ctx, party, priority, validity, out turns, null, isExplicitPlayerInteraction);
        }

        public bool TryRequestAmbient(IList<PedestrianWalker> walkers, string topic, string eventKey,
            int priority, out V8SpokenTurn[] turns)
        {
            turns = null;
            if (walkers == null || walkers.Count < 2 || walkers.Count > 3) return false;
            if (V8GameplayState.IsBlocked) return false;
            if (string.Equals(topic, "festival", StringComparison.Ordinal) && !IsFestivalActive())
                return false;

            var ids = new List<string>();
            var validWalkers = new List<PedestrianWalker>();
            foreach (var walker in walkers)
            {
                if (walker == null || !walker.gameObject.activeInHierarchy || walker.Character == null) continue;
                string id = V8IdentityResolver.NormalizeId(walker.Character.characterID);
                if (string.IsNullOrEmpty(id) || ids.Contains(id)) continue;
                if (V8IdentityResolver.IsPlayerOrHelper(id)) continue;
                if (!V8PlazaNPCBridge.IsVisibleFromCamera(walker.transform.position)) continue;
                ids.Add(id);
                validWalkers.Add(walker);
            }
            if (ids.Count < 2) return false;
            if (IsAmbientOnCooldown(ids)) return false;

            int day = V8IdentityResolver.CurrentDay();
            string sessionId = "plaza_" + day + "_" + (++_ambientSequence);
            var ctx = new V8DialogueContext
            {
                Topic = topic,
                EventKey = eventKey,
                Location = "plaza",
                PartySize = ids.Count,
                RelationshipLevel = GetLowestFamiliarity(ids),
                OwningSystemValidatedEvent = true,
                AllSpeakersShareParty = false,
                SpeakersAreNearAndVisible = true,
                IsGameplayBlocked = V8GameplayState.IsBlocked,
                EventSessionId = sessionId,
                PlayerCharacterId = V8IdentityResolver.PlayerCharacterId,
                HelperCharacterId = V8IdentityResolver.HelperCharacterId
            };

            Func<bool> validity = () => IsAmbientOwnerValid(validWalkers);
            return TryRequestCompose(topic, ids, ctx, null, priority, validity, out turns, null);
        }

        private static int GetLowestFamiliarity(IList<string> characterIds)
        {
            if (characterIds == null || characterIds.Count == 0) return 0;
            int minimum = 10;
            foreach (string id in characterIds)
                minimum = Mathf.Min(minimum, V8SocialMemory.GetFamiliarity(id));
            return minimum;
        }

        public bool TryRequestCompose(string topic, IList<string> participants, V8DialogueContext ctx,
            Component owner, int priority, Func<bool> validity, out V8SpokenTurn[] turns,
            Action<string, string> onTurn, bool isExplicitPlayerInteraction = false)
        {
            turns = null;
            if (!CanAccept(ctx) || participants == null) return false;
            if (participants.Count < 2 || participants.Count > 4) return false;
            if (V8GameplayState.IsBlocked) return false;
            if (onTurn == null && EnsureUi() == null) return false;

            if (isExplicitPlayerInteraction)
            {
                for (int i = _queue.Count - 1; i >= 0; i--)
                {
                    if (_queue[i].IsExplicitPlayerInteraction || (owner != null && _queue[i].Owner == owner))
                    {
                        _pendingTokens.Remove(_queue[i].Token);
                        _queue.RemoveAt(i);
                    }
                }
                if (_active != null)
                {
                    CancelCurrent();
                }
            }
            else if (priority >= 85 && owner != null)
            {
                // Urgencia o enojo tienen prioridad sobre una charla de fondo del mismo cliente.
                for (int i = _queue.Count - 1; i >= 0; i--)
                {
                    if (_queue[i].Owner == owner && !_queue[i].IsExplicitPlayerInteraction && _queue[i].Priority < priority)
                    {
                        _pendingTokens.Remove(_queue[i].Token);
                        _queue.RemoveAt(i);
                    }
                }
                if (_active != null && _active.Owner == owner && !_active.IsExplicitPlayerInteraction && _active.Priority < priority)
                {
                    CancelCurrent();
                }
            }

            if (HasOwnerRequest(owner)) return false;
            if (!isExplicitPlayerInteraction && IsOnCooldown(string.Join(",", participants), topic)) return false;

            if (!_bank.TryCompose(topic, participants, ctx, out turns)) return false;
            string token = V8ConversationBank.BuildEventToken(ctx, topic, participants);
            if (!CanUseToken(token, isExplicitPlayerInteraction)) { turns = null; return false; }

            bool ambient = string.Equals(topic, "plaza", StringComparison.Ordinal) ||
                           string.Equals(topic, "festival", StringComparison.Ordinal) ||
                           string.Equals(topic, "ambient", StringComparison.Ordinal);
            var request = new Request
            {
                Kind = ConversationKind.Compose,
                Topic = topic,
                Context = ctx,
                Participants = new List<string>(participants),
                Turns = turns,
                Owner = owner,
                Priority = priority,
                Token = token,
                Actors = new List<string>(participants),
                CooldownKey = string.Join(",", participants),
                CooldownSeconds = ambient ? AmbientPairCooldownSeconds : PartyCooldownSeconds,
                IsAmbient = ambient,
                IsExplicitPlayerInteraction = isExplicitPlayerInteraction,
                OnTurn = onTurn,
                Validity = validity
            };

            if (!Enqueue(request))
            {
                turns = null;
                return false;
            }
            return true;
        }

        public void RequestCompose(string topic, IList<string> participants, V8DialogueContext ctx,
            Action<string, string> onTurn)
        {
            TryRequestCompose(topic, participants, ctx, null, 50, null, out _, onTurn);
        }

        // ── Cancelación / espera ────────────────────────────────────────────

        public void CancelCurrent()
        {
            if (_active != null) _active.Cancelled = true;
            if (_ui != null) _ui.Hide();
        }

        public void CancelForOwner(Component owner)
        {
            if (owner == null) return;
            if (_active != null && _active.Owner == owner)
            {
                _active.Cancelled = true;
                if (_ui != null) _ui.Hide();
            }
            for (int i = _queue.Count - 1; i >= 0; i--)
            {
                if (_queue[i].Owner != owner) continue;
                _pendingTokens.Remove(_queue[i].Token);
                _queue.RemoveAt(i);
            }
        }

        public IEnumerator WaitForOwner(Component owner)
        {
            if (owner == null) yield break;
            while (this != null && HasOwnerRequest(owner))
                yield return null;
        }

        public void ClearTemporary()
        {
            CancelCurrent();
            _queue.Clear();
            _pendingTokens.Clear();
            _completedTokens.Clear();
            _completedOrder.Clear();
            _cooldownMap.Clear();
            _ambientSpeakerCooldown.Clear();
            _ambientPairCooldown.Clear();
            _ambientDay = -1;
            _bank.ClearTemporaryCache();
            _legacy.ClearCache();
        }

        // ── Internals ───────────────────────────────────────────────────────

        private V8ConversationBubbleUI EnsureUi()
        {
            if (_ui != null) return _ui;
            _ui = V8ConversationBubbleUI.EnsureInstalled(transform);
            return _ui;
        }

        private static bool CanAccept(V8DialogueContext ctx)
        {
            return ctx != null && ctx.OwningSystemValidatedEvent &&
                   !ctx.IsGameplayBlocked && !string.IsNullOrWhiteSpace(ctx.EventSessionId);
        }

        private bool CanUseToken(string token, bool isExplicit = false)
        {
            if (string.IsNullOrEmpty(token) || _pendingTokens.Contains(token))
                return false;
            if (!isExplicit && _completedTokens.Contains(token))
                return false;
            return true;
        }

        private bool Enqueue(Request request)
        {
            if (request == null) return false;
            int occupied = _queue.Count + (_active != null ? 1 : 0);
            if (occupied >= MaxQueueDepth) return false;
            request.Sequence = ++_requestSequence;
            _queue.Add(request);
            _pendingTokens.Add(request.Token);
            if (_pump == null) _pump = StartCoroutine(PumpQueue());
            return true;
        }

        private IEnumerator PumpQueue()
        {
            while (_queue.Count > 0)
            {
                int best = 0;
                for (int i = 1; i < _queue.Count; i++)
                {
                    if (_queue[i].Priority > _queue[best].Priority ||
                        (_queue[i].Priority == _queue[best].Priority &&
                         _queue[i].Sequence < _queue[best].Sequence))
                        best = i;
                }

                _active = _queue[best];
                _queue.RemoveAt(best);
                _activeCompleted = false;
                yield return RunConversation(_active);

                Request finished = _active;
                bool completed = _activeCompleted;
                _active = null;
                _pendingTokens.Remove(finished.Token);

                if (completed)
                {
                    RememberCompleted(finished.Token);
                    _bank.TryMarkEmitted(finished.Context, finished.Topic, finished.Actors);
                    RegisterCooldown(finished.CooldownKey, finished.Topic, finished.CooldownSeconds);
                    if (finished.IsAmbient) RegisterAmbientCooldown(finished.Actors);
                    V8SocialMemory.RecordCompleted(finished.Actors, finished.Topic);
                }
            }
            _pump = null;
        }

        private IEnumerator RunConversation(Request request)
        {
            if (request == null || request.Turns == null || request.Turns.Length == 0) yield break;

            V8ConversationBubbleUI ui = null;
            bool shouldShowModalUI = false;

            // Directiva expresa R1: Restricción absoluta del cuadro de diálogo / modal de chat en pantalla.
            // Los cuadros de chat interactivos y controles modales (V8ConversationBubbleUI con botones Cerrar, Omitir, Siguiente)
            // SOLO se abren en respuesta a una interacción explícita del jugador (ej. clic directo en un NPC o cliente).
            // Acciones de fondo, aproximación de NPCs, ejecución de tareas del ayudante, llegadas de clientes,
            // consumo (eating), partidas (departures) y eventos de comanda/cocina NUNCA deben desplegar
            // ventanas de diálogo interactivas o controles de chat modales en pantalla.
            if (!request.IsAmbient && request.IsExplicitPlayerInteraction)
            {
                shouldShowModalUI = true;
            }

            if (request.OnTurn == null && shouldShowModalUI)
            {
                ui = EnsureUi();
                if (ui == null) yield break;
                ui.BeginSequence();
            }

            for (int i = 0; i < request.Turns.Length; i++)
            {
                if (!CanContinue(request))
                {
                    if (ui != null) ui.Hide();
                    yield break;
                }

                V8SpokenTurn turn = request.Turns[i];
                if (request.OnTurn != null)
                {
                    request.OnTurn(turn.SpeakerId, turn.Text);
                    float callbackWait = 0f;
                    while (callbackWait < 2.2f)
                    {
                        if (!CanContinue(request)) yield break;
                        callbackWait += Time.unscaledDeltaTime;
                        yield return null;
                    }
                }
                else if (ui != null && request.ReplyKey != null && i == request.Turns.Length - 1)
                {
                    // Chat interactivo: línea del personaje → respuesta del jugador → reacción.
                    yield return RunReplyExchange(request, ui, turn);
                    if (request.Cancelled || !CanContinue(request))
                    {
                        ui.Hide();
                        yield break;
                    }
                }
                else if (ui != null)
                {
                    ui.ShowLine(V8IdentityResolver.GetDisplayName(turn.SpeakerId), turn.Text,
                        V8IdentityResolver.GetPortrait(turn.SpeakerId), i + 1, request.Turns.Length);

                    float duration = ComputeLineDuration(turn.Text);
                    float elapsed = 0f;
                    while (elapsed < duration && !ui.AdvanceRequested && !ui.CancelRequested)
                    {
                        if (!CanContinue(request))
                        {
                            ui.Hide();
                            yield break;
                        }
                        elapsed += Time.unscaledDeltaTime;
                        yield return null;
                    }

                    bool cancelledByUser = ui.CancelRequested;
                    ui.Hide();
                    if (cancelledByUser)
                    {
                        request.Cancelled = true;
                        // Si el usuario canceló explícitamente el modal de chat (Cerrar / Omitir),
                        // purgar cualquier diálogo explícito adicional que hubiera quedado en cola
                        // para que no sigan apareciendo modales no deseados.
                        for (int j = _queue.Count - 1; j >= 0; j--)
                        {
                            if (_queue[j].IsExplicitPlayerInteraction)
                            {
                                _pendingTokens.Remove(_queue[j].Token);
                                _queue.RemoveAt(j);
                            }
                        }
                        yield break;
                    }
                }
                else
                {
                    // Diálogo de fondo sin foco o directo: mostrar en burbuja flotante del mundo si corresponde
                    if (request.Owner is CustomerController singleCust)
                    {
                        singleCust.ShowInWorldSpeech(turn.Text, 2.2f);
                    }
                    else if (request.Owner is CustomerPartyController partyCust && partyCust.members != null)
                    {
                        foreach (var m in partyCust.members)
                        {
                            if (m != null && m.characterAppearance != null &&
                                string.Equals(V8IdentityResolver.NormalizeId(m.characterAppearance.characterID), turn.SpeakerId, StringComparison.OrdinalIgnoreCase))
                            {
                                m.ShowInWorldSpeech(turn.Text, 2.2f);
                                break;
                            }
                        }
                    }

                    float bgWait = 0f;
                    while (bgWait < 2.2f)
                    {
                        if (!CanContinue(request)) yield break;
                        bgWait += Time.unscaledDeltaTime;
                        yield return null;
                    }
                }

                if (i < request.Turns.Length - 1)
                {
                    float gap = UnityEngine.Random.Range(MinTurnInterval, MaxTurnInterval);
                    float waited = 0f;
                    while (waited < gap)
                    {
                        if (!CanContinue(request)) yield break;
                        waited += Time.unscaledDeltaTime;
                        yield return null;
                    }
                }
            }

            if (CanContinue(request)) _activeCompleted = true;
        }

        /// <summary>Solo los chats explícitos con UI modal tienen respuestas del jugador.</summary>
        public static string ResolveReplyKey(string soloKey, bool isExplicitPlayerInteraction, bool hasLineCallback)
        {
            if (!isExplicitPlayerInteraction || hasLineCallback) return null;
            return V8ChatReplies.HasReplies(soloKey) ? soloKey : null;
        }

        public const float ReplyChoiceTimeoutSeconds = 20f;

        private IEnumerator RunReplyExchange(Request request, V8ConversationBubbleUI ui, V8SpokenTurn turn)
        {
            string characterId = turn.SpeakerId;
            string dish = request.Context != null ? request.Context.DishName : null;
            string session = request.Context != null ? request.Context.EventSessionId : null;
            IReadOnlyList<V8ChatReplyOption> options = V8ChatReplies.GetOptions(request.ReplyKey);
            const int lineCount = 3;

            // 1) Línea del personaje, escrita letra a letra.
            ui.ShowLine(V8IdentityResolver.GetDisplayName(characterId), turn.Text,
                V8IdentityResolver.GetPortrait(characterId), 1, lineCount);
            while (ui.IsTyping && !ui.CancelRequested)
            {
                if (!CanContinue(request)) yield break;
                yield return null;
            }
            if (ui.CancelRequested) { CancelByUser(request); yield break; }

            // 2) Respuestas del jugador.
            var labels = new List<string>(options.Count);
            for (int k = 0; k < options.Count; k++) labels.Add(options[k].Label);
            ui.ShowChoices(labels);
            float waited = 0f;
            while (ui.SelectedChoice < 0 && !ui.CancelRequested && waited < ReplyChoiceTimeoutSeconds)
            {
                if (!CanContinue(request)) yield break;
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            if (ui.CancelRequested) { CancelByUser(request); yield break; }
            int choice = ui.SelectedChoice;
            ui.HideChoices();
            if (choice < 0 || choice >= options.Count)
            {
                ui.Hide(); // sin respuesta: se cierra en silencio, sin quedar tapando la cocina
                yield break;
            }

            V8ChatReplyOption option = options[choice];
            string playerId = V8IdentityResolver.PlayerCharacterId;

            // 3) Línea del jugador y 4) reacción del personaje.
            string playerLine = V8ChatReplies.FillDish(option.PlayerLine, dish);
            string reaction = V8ChatReplies.PickReaction(option, characterId, session, dish);
            string playerName = string.IsNullOrEmpty(playerId) ? "Chef" : V8IdentityResolver.GetDisplayName(playerId);
            Sprite playerPortrait = string.IsNullOrEmpty(playerId) ? null : V8IdentityResolver.GetPortrait(playerId);

            for (int step = 0; step < 2; step++)
            {
                bool isPlayer = step == 0;
                string text = isPlayer ? playerLine : reaction;
                if (string.IsNullOrEmpty(text)) continue;
                ui.ShowLine(isPlayer ? playerName : V8IdentityResolver.GetDisplayName(characterId), text,
                    isPlayer ? playerPortrait : V8IdentityResolver.GetPortrait(characterId), step + 2, lineCount);
                float duration = ComputeLineDuration(text) + 0.6f;
                float elapsed = 0f;
                while (elapsed < duration && !ui.AdvanceRequested && !ui.CancelRequested)
                {
                    if (!CanContinue(request)) yield break;
                    elapsed += Time.unscaledDeltaTime;
                    yield return null;
                }
                if (ui.CancelRequested) { CancelByUser(request); yield break; }
            }

            if (option.AffinityDelta != 0 && !string.IsNullOrEmpty(playerId) &&
                !string.Equals(playerId, characterId, StringComparison.OrdinalIgnoreCase) &&
                CharacterAffinityService.Instance != null)
            {
                CharacterAffinityService.Instance.ModifyAffinity(playerId, characterId, option.AffinityDelta);
            }
            ui.Hide();
        }

        private void CancelByUser(Request request)
        {
            request.Cancelled = true;
            for (int j = _queue.Count - 1; j >= 0; j--)
            {
                if (_queue[j].IsExplicitPlayerInteraction)
                {
                    _pendingTokens.Remove(_queue[j].Token);
                    _queue.RemoveAt(j);
                }
            }
        }

        private static bool CanContinue(Request request)
        {
            if (request == null || request.Cancelled) return false;
            if (request.Validity != null && !request.Validity()) return false;
            return !V8GameplayState.IsBlocked;
        }

        private static float ComputeLineDuration(string text)
        {
            int length = text != null ? text.Length : 0;
            return Mathf.Clamp(2.2f + length * 0.035f, 2.8f, 6.5f);
        }

        private static bool IsSoloOwnerValid(CustomerController customer, string scenario)
        {
            if (customer == null || !customer.gameObject.activeInHierarchy) return false;

            // Directiva expresa del usuario: Si el cliente está siendo atendido o visto por el usuario,
            // proteger la conversación activa para que no se cierre ni se corte el cuadro de chat.
            if (customer.HasPlayerFocus)
            {
                return customer.currentState != CustomerState.Leaving;
            }

            // La conversación en cola sólo puede mostrarse si el estado real que
            // la originó sigue vigente. Si el cliente avanzó, se cancela y el
            // sistema propietario conserva su flujo normal.
            switch (scenario)
            {
                case "solo_arrival":
                    return customer.currentState == CustomerState.DecidingOrder ||
                           customer.currentState == CustomerState.WaitingForOrderTaking;
                case "solo_order":
                    return (customer.currentState == CustomerState.WaitingForFood ||
                            customer.currentState == CustomerState.WaitingForOrderTaking) &&
                           customer.orderedDish != null;
                case "solo_wait":
                case "solo_wait30":
                case "solo_urgent":
                    return customer.currentState == CustomerState.WaitingForFood &&
                           customer.maxPatience > 0.0001f;
                case "solo_served":
                    return customer.currentState == CustomerState.Eating ||
                           customer.currentState == CustomerState.Paying;
                case "solo_farewell":
                    return customer.currentState == CustomerState.Paying ||
                           customer.currentState == CustomerState.Leaving;
                case "solo_failed":
                    return (customer.currentState == CustomerState.Leaving ||
                            customer.currentState == CustomerState.WaitingForFood) &&
                           customer.orderedDish != null;
                case "solo_idle":
                    return customer.currentState == CustomerState.WaitingForFood;
                default:
                    return false;
            }
        }

        private static bool IsPartyOwnerValid(CustomerPartyController party,
            IList<CustomerController> speakers, string topic)
        {
            if (party == null || !party.gameObject.activeInHierarchy || party.hasFinishedEating)
                return false;
            if (party.targetTable == null || party.targetTable.currentParty != party) return false;
            if (party.members == null || party.members.Count < 2) return false;
            if (topic != "group" && !party.isSeated) return false;
            if (topic == "served" && party.dishesServedCount < party.PartySize) return false;
            if (topic == "menu" && HasPendingOrders(party)) return false;
            if (topic == "wait" && !HasPendingOrders(party)) return false;
            foreach (var member in party.members)
            {
                if (member == null || !member.gameObject.activeInHierarchy) return false;
                if (member.currentState == CustomerState.Leaving) return false;
            }
            if (speakers != null)
            {
                foreach (var speaker in speakers)
                    if (speaker == null || !party.members.Contains(speaker)) return false;
            }
            return true;
        }

        private static bool IsAmbientOwnerValid(IList<PedestrianWalker> walkers)
        {
            if (walkers == null || walkers.Count < 2) return false;
            Vector3 first = Vector3.zero;
            for (int i = 0; i < walkers.Count; i++)
            {
                var walker = walkers[i];
                if (walker == null || !walker.gameObject.activeInHierarchy || walker.Character == null)
                    return false;
                if (!V8PlazaNPCBridge.IsVisibleFromCamera(walker.transform.position)) return false;
                if (i == 0) first = walker.transform.position;
                else if (Vector3.Distance(first, walker.transform.position) > 6f) return false;
            }
            return true;
        }

        private static bool HasPendingOrders(CustomerPartyController party)
        {
            return party != null && party.targetTable != null &&
                   party.targetTable.pendingDinerOrders != null &&
                   party.targetTable.pendingDinerOrders.Count > 0;
        }

        private bool HasOwnerRequest(Component owner)
        {
            if (owner == null) return false;
            if (_active != null && _active.Owner == owner && !_active.Cancelled) return true;
            foreach (var request in _queue)
                if (request.Owner == owner) return true;
            return false;
        }

        private bool IsOnCooldown(string key, string topic)
        {
            if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(topic)) return false;
            string token = key + ":" + topic;
            return _cooldownMap.TryGetValue(token, out float until) &&
                   Time.realtimeSinceStartup < until;
        }

        private void RegisterCooldown(string key, string topic, float seconds)
        {
            if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(topic)) return;
            _cooldownMap[key + ":" + topic] = Time.realtimeSinceStartup + seconds;
        }

        private void ResetAmbientCooldownIfNeeded()
        {
            int day = V8IdentityResolver.CurrentDay();
            if (day == _ambientDay) return;
            _ambientDay = day;
            _ambientSpeakerCooldown.Clear();
            _ambientPairCooldown.Clear();
        }

        private bool IsAmbientOnCooldown(IList<string> ids)
        {
            ResetAmbientCooldownIfNeeded();
            float now = Time.realtimeSinceStartup;
            foreach (string id in ids)
                if (_ambientSpeakerCooldown.TryGetValue(id, out float until) && now < until)
                    return true;
            string pair = AmbientPairKey(ids);
            return _ambientPairCooldown.TryGetValue(pair, out float pairUntil) && now < pairUntil;
        }

        private void RegisterAmbientCooldown(IList<string> ids)
        {
            ResetAmbientCooldownIfNeeded();
            float now = Time.realtimeSinceStartup;
            foreach (string id in ids)
                _ambientSpeakerCooldown[id] = now + AmbientSpeakerCooldownSeconds;
            _ambientPairCooldown[AmbientPairKey(ids)] = now + AmbientPairCooldownSeconds;
        }

        private static string AmbientPairKey(IList<string> ids)
        {
            var sorted = new List<string>(ids);
            sorted.Sort(StringComparer.OrdinalIgnoreCase);
            return string.Join(",", sorted);
        }

        private void RememberCompleted(string token)
        {
            if (string.IsNullOrEmpty(token) || !_completedTokens.Add(token)) return;
            _completedOrder.Enqueue(token);
            while (_completedOrder.Count > MaxCompletedTokens)
                _completedTokens.Remove(_completedOrder.Dequeue());
        }

        private static bool IsFestivalActive()
        {
            SeasonManager seasons = SeasonManager.Instance;
            return seasons != null && seasons.ActiveEvents != null && seasons.ActiveEvents.Count > 0;
        }

        private IEnumerator AmbientLoop()
        {
            yield return new WaitForSecondsRealtime(12f);
            while (true)
            {
                yield return new WaitForSecondsRealtime(UnityEngine.Random.Range(18f, 28f));
                if (!Application.isPlaying) yield break;
                if (V8GameplayState.IsBlocked || IsBusy) continue;
                if (GetPedestrianSpawner() == null) continue;
                TryStartAmbientConversation();
            }
        }

        private VicunaPedestrianSpawner GetPedestrianSpawner()
        {
            // La búsqueda en escena se hacía en cada vuelta del bucle ambiental.
            // Se cachea y, si el objeto fue destruido, == null fuerza a buscarlo de nuevo.
            if (_cachedPedestrianSpawner == null)
                _cachedPedestrianSpawner = UnityEngine.Object.FindAnyObjectByType<VicunaPedestrianSpawner>();
            return _cachedPedestrianSpawner;
        }

        private void TryStartAmbientConversation()
        {
            PedestrianWalker[] walkers = UnityEngine.Object.FindObjectsByType<PedestrianWalker>(
                FindObjectsInactive.Exclude);
            if (walkers == null || walkers.Length < 2) return;

            bool festival = IsFestivalActive();
            for (int attempt = 0; attempt < 10; attempt++)
            {
                if (!V8PlazaNPCBridge.TryFindGroup(walkers, out var group)) return;
                string topic = festival
                    ? "festival"
                    : (group.Count >= 3 && UnityEngine.Random.value < 0.5f ? "ambient" : "plaza");
                string eventKey = topic == "festival"
                    ? "npc_festival"
                    : (topic == "ambient" ? "npc_world_chatter" : "npc_plaza_encounter");
                if (TryRequestAmbient(group, topic, eventKey, 20, out _)) return;
            }
        }

        private enum ConversationKind { Solo, Compose }

        private sealed class Request
        {
            public ConversationKind Kind;
            public string CharacterId;
            public string Topic;
            public V8DialogueContext Context;
            public IList<string> Participants;
            public V8SpokenTurn[] Turns;
            public Component Owner;
            public Func<bool> Validity;
            public Action<string, string> OnTurn;
            public string Token;
            public IList<string> Actors;
            public string CooldownKey;
            public float CooldownSeconds;
            public int Priority;
            public int Sequence;
            public bool IsAmbient;
            public bool IsExplicitPlayerInteraction;
            public bool Cancelled;
            public string ReplyKey; // chat explícito con respuestas del jugador (V8ChatReplies)
        }
    }
}
