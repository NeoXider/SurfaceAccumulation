using System;
using UnityEngine;

namespace SurfaceTool.GameSession.Presentation.Input
{
    /// <summary>
    /// Converts timestamped performed/cancelled edges into allocation-free 120 Hz simulation steps.
    /// </summary>
    public sealed class FixedStepScheduler
    {
        public const double FixedStepSeconds = 1d / 120d;
        public const int MaxCatchUpStepsPerAdvance = 240;

        private const double TimeEpsilon = 1e-10d;
        private readonly TimestampedInputEvent[] _events;
        private int _head;
        private int _count;
        private double _lastEnqueuedTimestamp = double.NegativeInfinity;
        private double _lastFrameTimestamp;
        private double _simulationTime;
        private Vector2 _movement;
        private bool _accumulationHeld;

        /// <summary>Creates a scheduler with a fixed-size timestamped ring buffer.</summary>
        public FixedStepScheduler(int inputCapacity = 128)
        {
            if (inputCapacity < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(inputCapacity), "Input capacity must be positive.");
            }

            _events = new TimestampedInputEvent[inputCapacity];
        }

        public int Capacity => _events.Length;
        public int BufferedInputCount => _count;
        public long DroppedInputCount { get; private set; }
        public long RebaseCount { get; private set; }
        public long StepCount { get; private set; }
        public double SimulationTime => _simulationTime;
        public double LastFrameTimestamp => _lastFrameTimestamp;

        /// <summary>Clears timing, held state, queued edges, and diagnostics for a new input timeline.</summary>
        public void Reset()
        {
            _head = 0;
            _count = 0;
            _lastEnqueuedTimestamp = double.NegativeInfinity;
            _lastFrameTimestamp = 0d;
            _simulationTime = 0d;
            _movement = Vector2.zero;
            _accumulationHeld = false;
            DroppedInputCount = 0L;
            RebaseCount = 0L;
            StepCount = 0L;
        }

        /// <summary>Starts a fresh input segment at the supplied timestamp without replaying stale state.</summary>
        public void Rebase(double timestamp)
        {
            ValidateTimestamp(timestamp);
            if (timestamp + TimeEpsilon < _lastFrameTimestamp)
            {
                throw new ArgumentException("A rebase timestamp cannot precede the last frame.", nameof(timestamp));
            }

            _head = 0;
            _count = 0;
            _lastEnqueuedTimestamp = timestamp;
            _lastFrameTimestamp = timestamp;
            _simulationTime = timestamp;
            _movement = Vector2.zero;
            _accumulationHeld = false;
            RebaseCount++;
        }

        /// <summary>Queues an input edge without allocating; returns false when the ring is full.</summary>
        public bool Enqueue(GameInputSignal signal, double timestamp, Vector2 value = default)
        {
            ValidateSignal(signal);
            ValidateTimestamp(timestamp);
            if (timestamp + TimeEpsilon < _lastEnqueuedTimestamp)
            {
                throw new ArgumentException("Input timestamps must be queued in non-decreasing order.", nameof(timestamp));
            }

            if (timestamp + TimeEpsilon < SimulationTime)
            {
                throw new ArgumentException("An input edge cannot be queued behind the simulated timeline.", nameof(timestamp));
            }

            if (signal == GameInputSignal.MoveChanged &&
                (!IsFinite(value.x) || !IsFinite(value.y)))
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Movement must be finite.");
            }

            _lastEnqueuedTimestamp = timestamp;
            if (_count == _events.Length)
            {
                DroppedInputCount++;
                return false;
            }

            int tail = (_head + _count) % _events.Length;
            _events[tail] = new TimestampedInputEvent(signal, timestamp, value);
            _count++;
            return true;
        }

        /// <summary>Advances all complete fixed steps ending at or before the supplied frame timestamp.</summary>
        public int AdvanceTo(double frameTimestamp, IFixedStepInputConsumer consumer)
        {
            if (consumer == null)
            {
                throw new ArgumentNullException(nameof(consumer));
            }

            ValidateTimestamp(frameTimestamp);
            if (frameTimestamp + TimeEpsilon < _lastFrameTimestamp)
            {
                throw new ArgumentException("Frame timestamps must be monotonic.", nameof(frameTimestamp));
            }

            double completeStepCount = Math.Floor(
                ((frameTimestamp - _simulationTime) + TimeEpsilon) / FixedStepSeconds);
            if (completeStepCount > MaxCatchUpStepsPerAdvance)
            {
                Rebase(frameTimestamp);
                return 0;
            }

            _lastFrameTimestamp = frameTimestamp;
            int executedSteps = 0;
            while ((_simulationTime + FixedStepSeconds) <= frameTimestamp + TimeEpsilon)
            {
                double stepEndTime = _simulationTime + FixedStepSeconds;
                bool wasAccumulating = _accumulationHeld;
                bool accumulationStarted = false;
                bool strokeEnded = false;
                bool restartRequested = false;
                bool saveRequested = false;
                bool loadRequested = false;

                while (_count > 0 && Peek().Timestamp <= stepEndTime + TimeEpsilon)
                {
                    TimestampedInputEvent inputEvent = Dequeue();
                    switch (inputEvent.Signal)
                    {
                        case GameInputSignal.MoveChanged:
                            _movement = Vector2.ClampMagnitude(inputEvent.Value, 1f);
                            break;
                        case GameInputSignal.AccumulateStarted:
                            _accumulationHeld = true;
                            accumulationStarted = true;
                            break;
                        case GameInputSignal.AccumulateEnded:
                            _accumulationHeld = false;
                            strokeEnded = true;
                            break;
                        case GameInputSignal.RestartRequested:
                            restartRequested = true;
                            break;
                        case GameInputSignal.SaveRequested:
                            saveRequested = true;
                            break;
                        case GameInputSignal.LoadRequested:
                            loadRequested = true;
                            break;
                        default:
                            throw new InvalidOperationException("Unsupported input signal.");
                    }
                }

                bool accumulate = wasAccumulating || accumulationStarted || _accumulationHeld;
                var input = new FixedStepInput(
                    StepCount,
                    stepEndTime,
                    (float)FixedStepSeconds,
                    _movement,
                    accumulate,
                    strokeEnded,
                    restartRequested,
                    saveRequested,
                    loadRequested);
                StepCount++;
                _simulationTime = stepEndTime;
                executedSteps++;
                consumer.ExecuteFixedStep(input);
            }

            return executedSteps;
        }

        private TimestampedInputEvent Peek()
        {
            return _events[_head];
        }

        private TimestampedInputEvent Dequeue()
        {
            TimestampedInputEvent result = _events[_head];
            _head = (_head + 1) % _events.Length;
            _count--;
            return result;
        }

        private static void ValidateSignal(GameInputSignal signal)
        {
            if (signal < GameInputSignal.MoveChanged || signal > GameInputSignal.LoadRequested)
            {
                throw new ArgumentOutOfRangeException(nameof(signal));
            }
        }

        private static void ValidateTimestamp(double timestamp)
        {
            if (timestamp < 0d || !IsFinite(timestamp))
            {
                throw new ArgumentOutOfRangeException(nameof(timestamp), "Timestamp must not be negative and must be finite.");
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private readonly struct TimestampedInputEvent
        {
            public TimestampedInputEvent(GameInputSignal signal, double timestamp, Vector2 value)
            {
                Signal = signal;
                Timestamp = timestamp;
                Value = value;
            }

            public GameInputSignal Signal { get; }
            public double Timestamp { get; }
            public Vector2 Value { get; }
        }
    }
}
