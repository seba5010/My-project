using System.Collections.Generic;
using UnityEngine;

namespace VillaDelChef.Utilities
{
    /// <summary>
    /// Resultado de la evaluación anti-atasco para un personaje en movimiento.
    /// </summary>
    public enum StuckDecision
    {
        None,
        Recalculate,
        GiveUp
    }

    /// <summary>
    /// Muestra inmutable de posición en mundo y tiempo de juego acumulado.
    /// </summary>
    public readonly struct PositionTimeSample
    {
        public readonly Vector2 Position;
        public readonly float Time;

        public PositionTimeSample(Vector2 position, float time)
        {
            Position = position;
            Time = time;
        }
    }

    /// <summary>
    /// Lógica pura y testeable de detección de atascos basada en historial de posiciones y tiempo de juego.
    /// </summary>
    public static class MovementStuckDetector
    {
        public const float DefaultWindowSeconds = 6f;
        public const float DefaultMinProgressDistance = 0.2f;
        public const int DefaultMaxRecalculations = 1;

        /// <summary>
        /// Evalúa un historial cronológico de posiciones y tiempos de juego para decidir si el personaje
        /// sigue avanzando, debe recalcular su ruta o debe rendirse.
        /// </summary>
        public static StuckDecision EvaluateHistory(
            IReadOnlyList<PositionTimeSample> history,
            int recalculationsUsed,
            float windowSeconds = DefaultWindowSeconds,
            float minProgressDistance = DefaultMinProgressDistance,
            int maxRecalculations = DefaultMaxRecalculations)
        {
            if (history == null || history.Count < 2 || windowSeconds <= 0f)
            {
                return StuckDecision.None;
            }

            PositionTimeSample latest = history[history.Count - 1];
            PositionTimeSample earliest = history[0];
            if (latest.Time - earliest.Time < windowSeconds)
            {
                return StuckDecision.None;
            }

            float windowStart = latest.Time - windowSeconds;
            PositionTimeSample anchor = earliest;
            for (int i = history.Count - 2; i >= 0; i--)
            {
                if (history[i].Time <= windowStart)
                {
                    anchor = history[i];
                    break;
                }
            }

            float distance = Vector2.Distance(anchor.Position, latest.Position);
            if (distance > minProgressDistance)
            {
                return StuckDecision.None;
            }

            return recalculationsUsed < maxRecalculations
                ? StuckDecision.Recalculate
                : StuckDecision.GiveUp;
        }
    }

    /// <summary>
    /// Vigilante incremental de atascos para corrutinas de caminata, respetando el tiempo de juego (pausa).
    /// </summary>
    public sealed class MovementStuckTracker
    {
        private readonly float _windowSeconds;
        private readonly float _minProgressDistance;
        private readonly int _maxRecalculations;
        private readonly float _minSampleInterval;
        private readonly List<PositionTimeSample> _samples = new List<PositionTimeSample>(80);

        private float _elapsedGameTime;
        private float _lastSampleTime;
        private int _recalculationsUsed;

        public int RecalculationsUsed => _recalculationsUsed;
        public float ElapsedGameTime => _elapsedGameTime;

        public MovementStuckTracker(
            float windowSeconds = MovementStuckDetector.DefaultWindowSeconds,
            float minProgressDistance = MovementStuckDetector.DefaultMinProgressDistance,
            int maxRecalculations = MovementStuckDetector.DefaultMaxRecalculations,
            float minSampleInterval = 0.1f)
        {
            _windowSeconds = windowSeconds;
            _minProgressDistance = minProgressDistance;
            _maxRecalculations = maxRecalculations;
            _minSampleInterval = Mathf.Max(0f, minSampleInterval);
        }

        public void Reset()
        {
            _samples.Clear();
            _elapsedGameTime = 0f;
            _lastSampleTime = 0f;
            _recalculationsUsed = 0;
        }

        public StuckDecision Step(Vector2 currentPosition, float deltaGameTime)
        {
            if (deltaGameTime <= 0f)
            {
                return StuckDecision.None;
            }

            _elapsedGameTime += deltaGameTime;
            if (_samples.Count == 0)
            {
                _samples.Add(new PositionTimeSample(currentPosition, _elapsedGameTime));
                _lastSampleTime = _elapsedGameTime;
                return StuckDecision.None;
            }

            if (_elapsedGameTime - _lastSampleTime < _minSampleInterval)
            {
                return StuckDecision.None;
            }

            _samples.Add(new PositionTimeSample(currentPosition, _elapsedGameTime));
            _lastSampleTime = _elapsedGameTime;

            float pruneThreshold = _elapsedGameTime - _windowSeconds;
            while (_samples.Count > 2 && _samples[1].Time <= pruneThreshold)
            {
                _samples.RemoveAt(0);
            }

            StuckDecision decision = MovementStuckDetector.EvaluateHistory(
                _samples,
                _recalculationsUsed,
                _windowSeconds,
                _minProgressDistance,
                _maxRecalculations);

            if (decision == StuckDecision.Recalculate)
            {
                _recalculationsUsed++;
                _samples.Clear();
                _samples.Add(new PositionTimeSample(currentPosition, _elapsedGameTime));
                _lastSampleTime = _elapsedGameTime;
            }

            return decision;
        }
    }
}
