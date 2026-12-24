using System;
using UnityEngine;
using VillaDelChef.Network.Protocol;

namespace VillaDelChef.Network.Modes
{
    public enum ChefVsChefState
    {
        Idle,
        WaitingForOpponent,
        Countdown,
        InMatch,
        MatchEnded
    }

    /// <summary>
    /// Controlador del modo de competencia "Chef VS Chef" (GDD Sección 22.4 y 33).
    /// Partida cronometrada de 3 minutos (180 segundos) con puntuación normalizada:
    /// Platos completados, rapidez y satisfacción.
    /// </summary>
    public class ChefVsChefController : MonoBehaviour
    {
        public const float MatchDuration = 180f; // 3 minutos

        /// <summary>
        /// DIRECTIVA EXPRESA DEL USUARIO:
        /// "cuando sea un vs la idea es que sea un modo de atender clientes en si el que venda mas gana en eso
        /// pero ese vs no se podra implementar hasta que la jugabilidad del juego sea 100% coherente en si porfavor"
        /// El modo VS está condicionado a la certificación total de coherencia de la jugabilidad base.
        /// </summary>
        public static bool CanPlaytestVs => Application.isEditor || Debug.isDebugBuild;
        private static bool qaPlaytestUnlockEnabled;
        public static bool QaPlaytestUnlockEnabled
        {
            get => CanPlaytestVs && qaPlaytestUnlockEnabled;
            set => qaPlaytestUnlockEnabled = value && CanPlaytestVs;
        }
        public static bool IsVsModeUnlocked => QaPlaytestUnlockEnabled;
        public const string VsLockedReason = "El modo competitivo VS (Batalla de Ventas) requiere certificación 100% de la jugabilidad base antes de su habilitación.";

        public static ChefVsChefController Instance { get; private set; }

        public ChefVsChefState State { get; private set; } = ChefVsChefState.Idle;
        public float RemainingTime { get; private set; }

        // El que venda más gana (GDD Secciones 22.4 y 33, confirmado por directiva de usuario)
        public int LocalSalesCoins { get; private set; }
        public int OpponentSalesCoins { get; private set; }

        public int LocalScore { get; private set; }
        public int LocalDishesCompleted { get; private set; }
        public float LocalSatisfactionAverage => LocalDishesCompleted > 0 ? _localSatisfactionSum / LocalDishesCompleted : 1.0f;

        public int OpponentScore { get; private set; }
        public int OpponentDishesCompleted { get; private set; }
        public float OpponentSatisfactionAverage { get; private set; } = 1.0f;

        public string WinnerId { get; private set; } = "";
        public bool IsLocalWinner => WinnerId == "Local";

        public event Action OnMatchStarted;
        public event Action<float> OnTimeUpdated;
        public event Action<int, int> OnScoresUpdated; // localScore, opponentScore
        public event Action<string, bool> OnMatchEnded; // winnerName, isLocalWinner

        private float _localSatisfactionSum;
        private float _lastSyncTime;
        private Action<NetworkPacket> _packetSender;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public void Initialize(Action<NetworkPacket> packetSender)
        {
            _packetSender = packetSender;
            ResetMatch();
        }

        public bool TryStartMatch(out string reason)
        {
            if (!IsVsModeUnlocked)
            {
                reason = VsLockedReason;
                Debug.LogWarning($"[ChefVsChefController] Intento de iniciar VS bloqueado: {reason}");
                return false;
            }
            reason = "";
            StartMatch();
            return true;
        }

        public void StartMatch()
        {
            ResetMatch();
            RemainingTime = MatchDuration;
            State = ChefVsChefState.InMatch;
            OnMatchStarted?.Invoke();
            Debug.Log("[ChefVsChefController] ¡Partida Chef VS Chef (Batalla de Ventas) iniciada! Duración: 180 segundos");
        }

        public void ResetMatch()
        {
            State = ChefVsChefState.Idle;
            RemainingTime = MatchDuration;
            LocalSalesCoins = 0;
            OpponentSalesCoins = 0;
            LocalScore = 0;
            LocalDishesCompleted = 0;
            _localSatisfactionSum = 0f;
            OpponentScore = 0;
            OpponentDishesCompleted = 0;
            OpponentSatisfactionAverage = 1.0f;
            WinnerId = "";
        }

        /// <summary>
        /// Registra la venta de un plato con sus ingresos por precio y propina (el que venda más gana).
        /// </summary>
        public void RecordLocalDishSale(int dishPrice, int tip, float satisfactionRatio)
        {
            if (State != ChefVsChefState.InMatch) return;

            LocalDishesCompleted++;
            _localSatisfactionSum += satisfactionRatio;

            int saleIncome = Mathf.Max(0, dishPrice) + Mathf.Max(0, tip);
            LocalSalesCoins += saleIncome;
            LocalScore = LocalSalesCoins; // La puntuación oficial de la competencia es el dinero recaudado

            OnScoresUpdated?.Invoke(LocalScore, OpponentScore);
            SyncScore(forceImmediate: true);
        }

        public void RecordLocalDishCompleted(int dishBasePrice, float satisfactionRatio)
        {
            int tipBonus = satisfactionRatio >= 0.9f ? Mathf.RoundToInt(dishBasePrice * 0.2f) : 0;
            RecordLocalDishSale(dishBasePrice, tipBonus, satisfactionRatio);
        }

        public void ApplyOpponentScoreSync(ChefVsChefPayload payload)
        {
            if (payload == null) return;

            OpponentSalesCoins = payload.totalSalesCoins > 0 ? payload.totalSalesCoins : payload.score;
            OpponentScore = OpponentSalesCoins;
            OpponentDishesCompleted = payload.dishesCompleted;
            OpponentSatisfactionAverage = payload.satisfactionAverage;

            OnScoresUpdated?.Invoke(LocalScore, OpponentScore);

            if (payload.isMatchOver && State == ChefVsChefState.InMatch)
            {
                EndMatch(payload.winnerId);
            }
        }

        private void Update()
        {
            if (State != ChefVsChefState.InMatch) return;

            RemainingTime -= Time.deltaTime;
            OnTimeUpdated?.Invoke(RemainingTime);

            // Sincronización periódica de puntuación (cada 0.8s)
            if (Time.time - _lastSyncTime > 0.8f)
            {
                _lastSyncTime = Time.time;
                SyncScore(forceImmediate: false);
            }

            if (RemainingTime <= 0f)
            {
                RemainingTime = 0f;
                ResolveMatchWinner();
            }
        }

        private void SyncScore(bool forceImmediate)
        {
            if (_packetSender == null) return;

            var payload = new ChefVsChefPayload
            {
                remainingTimeSeconds = RemainingTime,
                score = LocalScore,
                totalSalesCoins = LocalSalesCoins,
                dishesCompleted = LocalDishesCompleted,
                satisfactionAverage = LocalSatisfactionAverage,
                isMatchOver = State == ChefVsChefState.MatchEnded,
                winnerId = WinnerId
            };

            var packet = new NetworkPacket(NetworkPacketType.ChefVsChefScoreSync, "Local", payload);
            _packetSender(packet);
        }

        private void ResolveMatchWinner()
        {
            string winner;
            // Criterio Canónico: El chef que venda más dinero gana
            if (LocalSalesCoins > OpponentSalesCoins)
            {
                winner = "Local";
            }
            else if (OpponentSalesCoins > LocalSalesCoins)
            {
                winner = "Opponent";
            }
            else
            {
                // Desempate: mayor número de comensales atendidos / platos completados
                if (LocalDishesCompleted > OpponentDishesCompleted) winner = "Local";
                else if (OpponentDishesCompleted > LocalDishesCompleted) winner = "Opponent";
                else winner = "Empate";
            }

            EndMatch(winner);
        }

        private void EndMatch(string winner)
        {
            State = ChefVsChefState.MatchEnded;
            WinnerId = winner;
            SyncScore(forceImmediate: true);

            bool isLocal = winner == "Local";
            string winnerName = isLocal ? "¡Tú ganaste!" : (winner == "Empate" ? "¡Empate técnico!" : "¡Ganó tu oponente!");
            OnMatchEnded?.Invoke(winnerName, isLocal);

            Debug.Log($"[ChefVsChefController] Fin de la partida. Ganador: {winnerName} (Local: {LocalScore} pts vs Oponente: {OpponentScore} pts)");
        }
    }
}
