using System;
using UnityEngine;
using VillaDelChef.Network.Protocol;

namespace VillaDelChef.Network.Modes
{
    public enum ModoVs
    {
        Completo = 0,
        SoloConecta3 = 1,
        SoloPelea = 2
    }

    public enum ChefVsChefState
    {
        Idle,
        WaitingForOpponent,
        Countdown,
        InMatch,
        RoundEnded,
        MatchEnded
    }

    /// <summary>
    /// Controlador del modo de competencia "Chef VS Chef" (GDD Sección 22.4 y 33).
    /// Son 3 rondas: en las 2 primeras gana la ronda quien vende más. Si quedan iguales, la tercera es una pelea.
    /// El tablero y la pelea de desempate están en Junta3UI.
    /// </summary>
    public class ChefVsChefController : MonoBehaviour
    {
        public const float MatchDuration = 90f;
        public const int RondasDeTablero = 2;
        private const float EsperaFinalRival = 4f;

        /// <summary>
        /// DIRECTIVA EXPRESA DEL USUARIO:
        /// "cuando sea un vs la idea es que sea un modo de atender clientes en si el que venda mas gana en eso
        /// pero ese vs no se podra implementar hasta que la jugabilidad del juego sea 100% coherente en si porfavor"
        /// El modo VS está condicionado a la certificación total de coherencia de la jugabilidad base.
        /// </summary>
        public static bool CanPlaytestVs => Application.isEditor || Debug.isDebugBuild || PedidoPorArgumento;
        // Permite probar el VS en el ejecutable sin abrirlo al público: VillaDelChef.exe -probar-vs
        private static bool PedidoPorArgumento =>
            !Application.isMobilePlatform && Array.IndexOf(System.Environment.GetCommandLineArgs(), "-probar-vs") >= 0;
        private static bool qaPlaytestUnlockEnabled;
        public static bool QaPlaytestUnlockEnabled
        {
            get => CanPlaytestVs && qaPlaytestUnlockEnabled;
            set => qaPlaytestUnlockEnabled = value && CanPlaytestVs;
        }
        public static bool IsVsModeUnlocked => QaPlaytestUnlockEnabled;
        public const string VsLockedReason = "El modo competitivo VS (Batalla de Ventas) requiere certificación 100% de la jugabilidad base antes de su habilitación.";

        public static ChefVsChefController Instance { get; private set; }

        public ModoVs Modo { get; set; } = ModoVs.Completo;
        public int TotalRondas => Modo == ModoVs.SoloConecta3 ? 3 : Modo == ModoVs.Completo ? RondasDeTablero : 0;
        public ChefVsChefState State { get; private set; } = ChefVsChefState.Idle;
        public float RemainingTime { get; private set; }
        /// <summary>Segundos de presentación que faltan: el reloj de la ronda todavía no corre.</summary>
        public float Arranque { get; private set; }
        public void EsperarInicio(float segundos) => Arranque = Mathf.Max(0f, segundos);

        /// <summary>Hay una partida en curso, también en la pausa entre rondas.</summary>
        public bool EnPartida => State == ChefVsChefState.InMatch || State == ChefVsChefState.RoundEnded;

        /// <summary>Ronda de tablero en juego, desde 1.</summary>
        public int Ronda { get; private set; } = 1;
        public int RondasLocal { get; private set; }
        public int RondasRival { get; private set; }
        private readonly System.Collections.Generic.List<int> _ventasLocal = new System.Collections.Generic.List<int>();
        private readonly System.Collections.Generic.List<int> _ventasRival = new System.Collections.Generic.List<int>();
        /// <summary>Lo que vendió cada uno en las rondas ya cerradas.</summary>
        public int[] VentasPorRondaLocal => _ventasLocal.ToArray();
        public int[] VentasPorRondaRival => _ventasRival.ToArray();

        // Ventas de la ronda en juego: el que venda más la gana (GDD Secciones 22.4 y 33)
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
        public event Action<int> OnRoundEnded; // 1 = la gané, -1 = la ganó el rival, 0 = pareja
        public event Action<string, bool> OnMatchEnded; // winnerName, isLocalWinner

        private float _localSatisfactionSum;
        private bool _rivalSeFue;
        private bool _terminoLocal;
        private bool _terminoRival;
        private float _esperaRival;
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
            if (Modo == ModoVs.SoloPelea)
            {
                RemainingTime = 0f;
                State = ChefVsChefState.MatchEnded;
                WinnerId = "Empate";
                OnMatchStarted?.Invoke();
                Debug.Log("[ChefVsChefController] ¡Partida Chef VS Chef (Solo Pelea) iniciada!");
                return;
            }
            RemainingTime = MatchDuration;
            State = ChefVsChefState.InMatch;
            OnMatchStarted?.Invoke();
            Debug.Log($"[ChefVsChefController] ¡Partida Chef VS Chef iniciada! Duración: {MatchDuration} segundos");
        }

        public void ResetMatch()
        {
            State = ChefVsChefState.Idle;
            Ronda = 1;
            RondasLocal = 0;
            RondasRival = 0;
            _ventasLocal.Clear();
            _ventasRival.Clear();
            WinnerId = "";
            _rivalSeFue = false;
            LimpiarRonda();
        }

        private void LimpiarRonda()
        {
            Arranque = 0f;
            RemainingTime = MatchDuration;
            LocalSalesCoins = 0;
            OpponentSalesCoins = 0;
            LocalScore = 0;
            LocalDishesCompleted = 0;
            _localSatisfactionSum = 0f;
            OpponentScore = 0;
            OpponentDishesCompleted = 0;
            OpponentSatisfactionAverage = 1.0f;
            _terminoLocal = false;
            _terminoRival = false;
        }

        /// <summary>Empieza la ronda que sigue. Los dos equipos esperan lo mismo entre rondas.</summary>
        public void SiguienteRonda()
        {
            if (State != ChefVsChefState.RoundEnded) return;
            Ronda++;
            LimpiarRonda();
            State = ChefVsChefState.InMatch;
            OnScoresUpdated?.Invoke(0, 0);
        }

        /// <summary>
        /// Registra la venta de un plato con sus ingresos por precio y propina (el que venda más gana).
        /// </summary>
        public void RecordLocalDishSale(int dishPrice, int tip, float satisfactionRatio)
        {
            if (State != ChefVsChefState.InMatch || _terminoLocal) return;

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
            if (payload == null || State != ChefVsChefState.InMatch || _terminoRival) return;
            if (payload.round != 0 && payload.round != Ronda) return;

            OpponentSalesCoins = payload.totalSalesCoins > 0 ? payload.totalSalesCoins : payload.score;
            OpponentScore = OpponentSalesCoins;
            OpponentDishesCompleted = payload.dishesCompleted;
            OpponentSatisfactionAverage = payload.satisfactionAverage;

            OnScoresUpdated?.Invoke(LocalScore, OpponentScore);

            if (!payload.isMatchOver) return;
            // Cada equipo decide con las ventas finales de los dos: el "Local" que manda el rival es él mismo.
            _terminoRival = true;
            CerrarVentas();
            CerrarRonda();
        }

        private void Update()
        {
            if (State != ChefVsChefState.InMatch) return;

            // Tiempo real: el restaurante queda en pausa mientras se juega.
            if (_terminoLocal)
            {
                _esperaRival -= Time.unscaledDeltaTime;
                if (_esperaRival <= 0f) CerrarRonda();
                return;
            }

            if (Arranque > 0f)
            {
                Arranque -= Mathf.Min(Time.unscaledDeltaTime, 0.25f);
                return;
            }

            RemainingTime = Mathf.Max(0f, RemainingTime - Mathf.Min(Time.unscaledDeltaTime, 0.25f));
            OnTimeUpdated?.Invoke(RemainingTime);

            // Sincronización periódica de puntuación (cada 0.8s)
            if (Time.unscaledTime - _lastSyncTime > 0.8f)
            {
                _lastSyncTime = Time.unscaledTime;
                SyncScore(forceImmediate: false);
            }

            if (RemainingTime <= 0f)
            {
                CerrarVentas();
                if (_packetSender == null) CerrarRonda();
            }
        }

        private void SyncScore(bool forceImmediate)
        {
            if (_packetSender == null) return;

            var payload = new ChefVsChefPayload
            {
                round = Ronda,
                remainingTimeSeconds = RemainingTime,
                score = LocalScore,
                totalSalesCoins = LocalSalesCoins,
                dishesCompleted = LocalDishesCompleted,
                satisfactionAverage = LocalSatisfactionAverage,
                isMatchOver = _terminoLocal,
                winnerId = WinnerId
            };

            var packet = new NetworkPacket(NetworkPacketType.ChefVsChefScoreSync, "Local", payload);
            _packetSender(packet);
        }

        /// <summary>El rival se desconectó: quien sigue en la cocina gana.</summary>
        public void OpponentLeft()
        {
            bool enPeleaDirecta = Modo == ModoVs.SoloPelea && State == ChefVsChefState.MatchEnded && WinnerId == "Empate" && !_rivalSeFue;
            if (!EnPartida && !enPeleaDirecta) return;
            _rivalSeFue = true;
            EndMatch("Local");
        }

        /// <summary>Se acabó el tiempo aquí: manda la venta final y espera la del rival.</summary>
        private void CerrarVentas()
        {
            if (_terminoLocal) return;
            RemainingTime = 0f;
            _terminoLocal = true;
            _esperaRival = EsperaFinalRival;
            SyncScore(forceImmediate: true);
        }

        /// <summary>True si vendieron tan parejo (5 % o menos) que nadie gana la ronda. El servidor aplica la misma cuenta en salas.rs.</summary>
        public static bool EsEmpate(int ventasA, int ventasB) =>
            Math.Abs((long)ventasA - ventasB) * 20 <= Math.Max(ventasA, ventasB);

        /// <summary>Ganaron las mismas rondas de tablero: la tercera es la pelea (nunca en SoloConecta3).</summary>
        public bool HayDesempate => State == ChefVsChefState.MatchEnded && !_rivalSeFue && Modo != ModoVs.SoloConecta3 && RondasLocal == RondasRival;

        /// <summary>La partida terminó empatada sin abandono (habilita el menú de empate / Ronda 4).</summary>
        public bool HayEmpateDePartida => State == ChefVsChefState.MatchEnded && !_rivalSeFue && WinnerId == "Empate";

        /// <summary>La pelea decide el empate.</summary>
        /// <summary>Acorta la ronda en curso. Solo lo usa la revisión automática.</summary>
        internal void AcortarRonda(float segundos) => RemainingTime = Mathf.Min(RemainingTime, segundos);

        public void ResolverDesempate(bool ganaLocal)
        {
            if (State == ChefVsChefState.MatchEnded) WinnerId = ganaLocal ? "Local" : "Opponent";
        }

        public void ResolverResultadoFinal(ResultadoAsalto resultado)
        {
            if (State != ChefVsChefState.MatchEnded) return;
            WinnerId = resultado == ResultadoAsalto.GanaLocal ? "Local"
                : resultado == ResultadoAsalto.GanaRival ? "Opponent"
                : "Empate";
        }

        private void CerrarRonda()
        {
            _ventasLocal.Add(LocalSalesCoins);
            _ventasRival.Add(OpponentSalesCoins);
            int resultado = EsEmpate(LocalSalesCoins, OpponentSalesCoins) ? 0 : LocalSalesCoins > OpponentSalesCoins ? 1 : -1;
            if (resultado > 0) RondasLocal++;
            else if (resultado < 0) RondasRival++;

            bool ventajaInalcanzable = Modo == ModoVs.SoloConecta3 && Math.Abs(RondasLocal - RondasRival) > (TotalRondas - Ronda);
            if (Ronda >= TotalRondas || ventajaInalcanzable)
            {
                string ganador;
                if (Modo == ModoVs.SoloConecta3)
                {
                    int totalLocal = 0, totalRival = 0;
                    for (int i = 0; i < _ventasLocal.Count; i++) totalLocal += _ventasLocal[i];
                    for (int i = 0; i < _ventasRival.Count; i++) totalRival += _ventasRival[i];
                    ganador = DesempateVs.ResolverSoloConecta3(RondasLocal, RondasRival, totalLocal, totalRival);
                }
                else if (RondasLocal != RondasRival)
                {
                    ganador = RondasLocal > RondasRival ? "Local" : "Opponent";
                }
                else
                {
                    ganador = "Empate";
                }
                EndMatch(ganador);
                return;
            }
            State = ChefVsChefState.RoundEnded;
            OnRoundEnded?.Invoke(resultado);
        }

        private void EndMatch(string winner)
        {
            State = ChefVsChefState.MatchEnded;
            WinnerId = winner;

            bool isLocal = winner == "Local";
            string winnerName = isLocal ? "¡Tú ganaste!" : (winner == "Empate" ? "¡Empate técnico!" : "¡Ganó tu oponente!");
            OnMatchEnded?.Invoke(winnerName, isLocal);

            Debug.Log($"[ChefVsChefController] Fin de la partida. Ganador: {winnerName} (rondas {RondasLocal} a {RondasRival})");
        }
    }
}
