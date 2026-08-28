using System;
using R3;
using SurfaceTool.SurfaceAccumulation.Domain.Services;
using SurfaceTool.SurfaceAccumulation.Domain.ValueObjects;
using UnityEngine;

namespace SurfaceTool.SurfaceAccumulation.Domain.Models
{
    /// <summary>
    /// Stores consecutive fixed-step brush poses and exposes read-only reactive current state.
    /// </summary>
    public sealed class AccumulationBrush : IDisposable
    {
        private readonly GridDefinition _grid;
        private readonly IRadiusProfile _radiusProfile;
        private readonly Vector2 _initialPosition;
        private readonly double _initialUnwrappedPhase;
        private readonly ReactiveProperty<Vector2> _position;
        private readonly ReactiveProperty<double> _unwrappedPhase;
        private readonly ReactiveProperty<float> _radius;
        private bool _isDisposed;

        /// <summary>Creates a brush at a clamped surface position and phase.</summary>
        public AccumulationBrush(
            GridDefinition grid,
            IRadiusProfile radiusProfile,
            Vector2 initialPosition,
            double initialUnwrappedPhase = 0d)
        {
            _radiusProfile = radiusProfile ?? throw new ArgumentNullException(nameof(radiusProfile));
            if (!grid.IsValid)
            {
                throw new ArgumentException("The grid definition is not initialized.", nameof(grid));
            }

            ValidateFinite(initialUnwrappedPhase, nameof(initialUnwrappedPhase));
            ValidateFinite(initialPosition.x, nameof(initialPosition));
            ValidateFinite(initialPosition.y, nameof(initialPosition));

            _grid = grid;
            var position = grid.ClampPosition(initialPosition);
            var radius = EvaluateRadius(initialUnwrappedPhase);
            _initialPosition = position;
            _initialUnwrappedPhase = initialUnwrappedPhase;

            PreviousPosition = position;
            PreviousUnwrappedPhase = initialUnwrappedPhase;
            _position = new ReactiveProperty<Vector2>(position);
            _unwrappedPhase = new ReactiveProperty<double>(initialUnwrappedPhase);
            _radius = new ReactiveProperty<float>(radius);
        }

        /// <summary>Gets the previous fixed-step world-space XZ position.</summary>
        public Vector2 PreviousPosition { get; private set; }

        /// <summary>Gets the current world-space XZ position.</summary>
        public Vector2 Position => _position.Value;

        /// <summary>Gets a read-only reactive position property.</summary>
        public ReadOnlyReactiveProperty<Vector2> PositionState => _position;

        /// <summary>Gets the previous fixed-step unwrapped phase.</summary>
        public double PreviousUnwrappedPhase { get; private set; }

        /// <summary>Gets the current unwrapped phase.</summary>
        public double UnwrappedPhase => _unwrappedPhase.Value;

        /// <summary>Gets a read-only reactive phase property.</summary>
        public ReadOnlyReactiveProperty<double> PhaseState => _unwrappedPhase;

        /// <summary>Gets the current radius.</summary>
        public float Radius => _radius.Value;

        /// <summary>Gets the deterministic profile shared with swept accumulation.</summary>
        public IRadiusProfile RadiusProfile => _radiusProfile;

        /// <summary>Gets a read-only reactive radius property.</summary>
        public ReadOnlyReactiveProperty<float> RadiusState => _radius;

        /// <summary>Moves the brush for one fixed step, retaining both ends of the sweep.</summary>
        public void Move(Vector2 direction, float speed, float deltaTime)
        {
            ThrowIfDisposed();
            ValidateNonNegativeFinite(speed, nameof(speed));
            ValidateNonNegativeFinite(deltaTime, nameof(deltaTime));
            ValidateFinite(direction.x, nameof(direction));
            ValidateFinite(direction.y, nameof(direction));

            PreviousPosition = Position;
            var displacement = Vector2.ClampMagnitude(direction, 1f) * (speed * deltaTime);
            _position.Value = _grid.ClampPosition(Position + displacement);
        }

        /// <summary>Advances radius phase for one fixed step without wrapping stored phase history.</summary>
        public void AdvancePhase(float frequencyCyclesPerSecond, float deltaTime)
        {
            ThrowIfDisposed();
            ValidateNonNegativeFinite(frequencyCyclesPerSecond, nameof(frequencyCyclesPerSecond));
            ValidateNonNegativeFinite(deltaTime, nameof(deltaTime));

            PreviousUnwrappedPhase = UnwrappedPhase;
            var nextPhase = UnwrappedPhase + (frequencyCyclesPerSecond * deltaTime);
            _unwrappedPhase.Value = nextPhase;
            _radius.Value = EvaluateRadius(nextPhase);
        }

        /// <summary>Returns the immutable previous fixed-step sweep pose.</summary>
        public BrushPose GetPreviousPose()
        {
            return new BrushPose(PreviousPosition, PreviousUnwrappedPhase);
        }

        /// <summary>Returns the immutable current fixed-step sweep pose.</summary>
        public BrushPose GetCurrentPose()
        {
            return new BrushPose(Position, UnwrappedPhase);
        }

        /// <summary>Collapses sweep history to the current pose, preventing retroactive accumulation.</summary>
        public void SynchronizeSweepOrigin()
        {
            ThrowIfDisposed();
            PreviousPosition = Position;
            PreviousUnwrappedPhase = UnwrappedPhase;
        }

        /// <summary>Restores a pose and resets its sweep history to that same pose.</summary>
        public void Restore(Vector2 position, double unwrappedPhase)
        {
            ThrowIfDisposed();
            ValidateFinite(unwrappedPhase, nameof(unwrappedPhase));
            ValidateFinite(position.x, nameof(position));
            ValidateFinite(position.y, nameof(position));

            var clampedPosition = _grid.ClampPosition(position);
            var radius = EvaluateRadius(unwrappedPhase);
            PreviousPosition = clampedPosition;
            PreviousUnwrappedPhase = unwrappedPhase;
            _position.Value = clampedPosition;
            _unwrappedPhase.Value = unwrappedPhase;
            _radius.Value = radius;
        }

        /// <summary>Restores the configured initial pose and collapses its sweep history.</summary>
        public bool Reset()
        {
            ThrowIfDisposed();
            bool changed = Position != _initialPosition ||
                           UnwrappedPhase != _initialUnwrappedPhase ||
                           PreviousPosition != _initialPosition ||
                           PreviousUnwrappedPhase != _initialUnwrappedPhase;
            Restore(_initialPosition, _initialUnwrappedPhase);
            return changed;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            _position.Dispose();
            _unwrappedPhase.Dispose();
            _radius.Dispose();
        }

        private float EvaluateRadius(double unwrappedPhase)
        {
            var radius = _radiusProfile.EvaluateRadius(unwrappedPhase);
            if (float.IsNaN(radius) || float.IsInfinity(radius) || radius < 0f)
            {
                throw new InvalidOperationException("The radius profile returned an invalid radius.");
            }

            return radius;
        }

        private void ThrowIfDisposed()
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(nameof(AccumulationBrush));
            }
        }

        private static void ValidateNonNegativeFinite(float value, string parameterName)
        {
            ValidateFinite(value, parameterName);
            if (value < 0f)
            {
                throw new ArgumentOutOfRangeException(parameterName, "Value must not be negative.");
            }
        }

        private static void ValidateFinite(float value, string parameterName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(parameterName, "Value must be finite.");
            }
        }

        private static void ValidateFinite(double value, string parameterName)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(parameterName, "Value must be finite.");
            }
        }
    }
}
