using System;
using R3;

namespace SurfaceTool.GameSession.Domain.Models
{
    /// <summary>
    /// Owns round lifecycle, authoritative accumulated volume, and restore readiness.
    /// </summary>
    public sealed class GameSessionModel : IDisposable
    {
        private readonly ReactiveProperty<bool> _isReady;
        private readonly ReactiveProperty<SessionRoundState> _roundState;
        private readonly ReactiveProperty<double> _accumulatedVolume;
        private readonly ReactiveProperty<double> _goalVolume;
        private readonly ReactiveProperty<long> _revision;
        private bool _isDisposed;

        /// <summary>Creates a ready, idle session with an empty score.</summary>
        public GameSessionModel(double goalVolume)
        {
            ValidatePositiveFinite(goalVolume, nameof(goalVolume));

            _isReady = new ReactiveProperty<bool>(true);
            _roundState = new ReactiveProperty<SessionRoundState>(SessionRoundState.Idle);
            _accumulatedVolume = new ReactiveProperty<double>(0d);
            _goalVolume = new ReactiveProperty<double>(goalVolume);
            _revision = new ReactiveProperty<long>(0L);
        }

        public bool IsReady => _isReady.Value;
        public ReadOnlyReactiveProperty<bool> IsReadyState => _isReady;
        public SessionRoundState RoundState => _roundState.Value;
        public ReadOnlyReactiveProperty<SessionRoundState> RoundStateState => _roundState;
        public double AccumulatedVolume => _accumulatedVolume.Value;
        public ReadOnlyReactiveProperty<double> AccumulatedVolumeState => _accumulatedVolume;
        public double GoalVolume => _goalVolume.Value;
        public ReadOnlyReactiveProperty<double> GoalVolumeState => _goalVolume;
        public long Revision => _revision.Value;
        public ReadOnlyReactiveProperty<long> RevisionState => _revision;

        /// <summary>Starts an idle round and reports whether the state changed.</summary>
        public bool StartRound()
        {
            ThrowIfDisposed();
            if (!IsReady || RoundState != SessionRoundState.Idle)
            {
                return false;
            }

            _roundState.Value = SessionRoundState.Running;
            AdvanceRevision();
            return true;
        }

        /// <summary>Adds authoritative surface volume while the round is running.</summary>
        public bool RecordAccumulatedVolume(double addedVolume, out bool goalReached)
        {
            ThrowIfDisposed();
            ValidatePositiveFinite(addedVolume, nameof(addedVolume));

            goalReached = false;
            if (!IsReady || RoundState != SessionRoundState.Running)
            {
                return false;
            }

            double nextVolume = AccumulatedVolume + addedVolume;
            if (double.IsInfinity(nextVolume))
            {
                throw new InvalidOperationException("The accumulated session volume exceeded the supported range.");
            }

            _accumulatedVolume.Value = nextVolume;
            AdvanceRevision();
            goalReached = nextVolume >= GoalVolume;
            return true;
        }

        /// <summary>Completes a running round after its volume goal has been reached.</summary>
        public bool CompleteRound()
        {
            ThrowIfDisposed();
            if (!IsReady || RoundState != SessionRoundState.Running || AccumulatedVolume < GoalVolume)
            {
                return false;
            }

            _roundState.Value = SessionRoundState.Completed;
            AdvanceRevision();
            return true;
        }

        /// <summary>Returns the session to its ready idle state and clears derived progress.</summary>
        public long Restart()
        {
            ThrowIfDisposed();
            _isReady.Value = true;
            _roundState.Value = SessionRoundState.Idle;
            _accumulatedVolume.Value = 0d;
            AdvanceRevision();
            return Revision;
        }

        /// <summary>Captures only the non-derived state required by persistence.</summary>
        public SessionStateSnapshot CaptureState()
        {
            ThrowIfDisposed();
            return new SessionStateSnapshot(RoundState, GoalVolume, Revision);
        }

        /// <summary>Checks whether a snapshot can be committed without further validation.</summary>
        public bool CanRestore(SessionStateSnapshot state, double authoritativeSurfaceVolume)
        {
            ThrowIfDisposed();
            return IsReady &&
                   state.RoundState >= SessionRoundState.Idle &&
                   state.RoundState <= SessionRoundState.Completed &&
                   IsPositiveFinite(state.GoalVolume) &&
                   state.Revision >= 0L &&
                   state.Revision <= long.MaxValue - 2L &&
                   Revision <= long.MaxValue - 2L &&
                   IsNonNegativeFinite(authoritativeSurfaceVolume) &&
                   AreApproximatelyEqual(state.GoalVolume, GoalVolume) &&
                   IsRoundProgressCompatible(state.RoundState, authoritativeSurfaceVolume, GoalVolume);
        }

        /// <summary>Marks the model unavailable while an aggregate restore is committing.</summary>
        public void BeginRestore()
        {
            ThrowIfDisposed();
            if (!IsReady)
            {
                throw new InvalidOperationException("A session restore is already in progress.");
            }

            _isReady.Value = false;
        }

        /// <summary>Commits a previously accepted snapshot and derives score from surface volume.</summary>
        public long CommitRestore(SessionStateSnapshot state, double authoritativeSurfaceVolume)
        {
            ThrowIfDisposed();
            if (IsReady)
            {
                throw new InvalidOperationException("BeginRestore must be called before committing a session snapshot.");
            }

            ValidateNonNegativeFinite(authoritativeSurfaceVolume, nameof(authoritativeSurfaceVolume));

            _roundState.Value = state.RoundState;
            _accumulatedVolume.Value = authoritativeSurfaceVolume;
            _revision.Value = Math.Max(Revision, state.Revision) + 1L;
            _isReady.Value = true;
            return Revision;
        }

        /// <summary>Leaves restore mode without changing persistent session state.</summary>
        public void AbortRestore()
        {
            ThrowIfDisposed();
            _isReady.Value = true;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            _isReady.Dispose();
            _roundState.Dispose();
            _accumulatedVolume.Dispose();
            _goalVolume.Dispose();
            _revision.Dispose();
        }

        private void AdvanceRevision()
        {
            checked
            {
                _revision.Value++;
            }
        }

        private void ThrowIfDisposed()
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(nameof(GameSessionModel));
            }
        }

        private static void ValidatePositiveFinite(double value, string parameterName)
        {
            if (!IsPositiveFinite(value))
            {
                throw new ArgumentOutOfRangeException(parameterName, "Value must be positive and finite.");
            }
        }

        private static void ValidateNonNegativeFinite(double value, string parameterName)
        {
            if (!IsNonNegativeFinite(value))
            {
                throw new ArgumentOutOfRangeException(parameterName, "Value must not be negative and must be finite.");
            }
        }

        private static bool IsPositiveFinite(double value)
        {
            return value > 0d && !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static bool IsNonNegativeFinite(double value)
        {
            return value >= 0d && !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static bool IsRoundProgressCompatible(
            SessionRoundState roundState,
            double authoritativeSurfaceVolume,
            double goalVolume)
        {
            double tolerance = Math.Max(1e-9d, goalVolume * 1e-9d);
            switch (roundState)
            {
                case SessionRoundState.Idle:
                    return authoritativeSurfaceVolume <= tolerance;
                case SessionRoundState.Running:
                    return authoritativeSurfaceVolume < goalVolume - tolerance;
                case SessionRoundState.Completed:
                    return authoritativeSurfaceVolume >= goalVolume - tolerance;
                default:
                    return false;
            }
        }

        private static bool AreApproximatelyEqual(double left, double right)
        {
            double scale = Math.Max(1d, Math.Max(Math.Abs(left), Math.Abs(right)));
            return Math.Abs(left - right) <= scale * 1e-9d;
        }
    }
}
