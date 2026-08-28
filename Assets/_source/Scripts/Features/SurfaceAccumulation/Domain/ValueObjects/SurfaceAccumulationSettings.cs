using System;

namespace SurfaceTool.SurfaceAccumulation.Domain.ValueObjects
{
    /// <summary>Contains validated rates and compatibility metadata for surface accumulation actions.</summary>
    public readonly struct SurfaceAccumulationSettings
    {
        public SurfaceAccumulationSettings(
            float movementSpeed,
            float radiusFrequencyCyclesPerSecond,
            float accumulationSpeed,
            double maxPhaseStep,
            int configurationVersion = 1)
        {
            ValidateNonNegativeFinite(movementSpeed, nameof(movementSpeed));
            ValidateNonNegativeFinite(radiusFrequencyCyclesPerSecond, nameof(radiusFrequencyCyclesPerSecond));
            ValidateNonNegativeFinite(accumulationSpeed, nameof(accumulationSpeed));
            ValidatePositiveFinite(maxPhaseStep, nameof(maxPhaseStep));
            if (configurationVersion < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(configurationVersion));
            }

            MovementSpeed = movementSpeed;
            RadiusFrequencyCyclesPerSecond = radiusFrequencyCyclesPerSecond;
            AccumulationSpeed = accumulationSpeed;
            MaxPhaseStep = maxPhaseStep;
            ConfigurationVersion = configurationVersion;
        }

        public float MovementSpeed { get; }

        public float RadiusFrequencyCyclesPerSecond { get; }

        public float AccumulationSpeed { get; }

        public double MaxPhaseStep { get; }

        public int ConfigurationVersion { get; }

        public bool IsValid =>
            IsNonNegativeFinite(MovementSpeed) &&
            IsNonNegativeFinite(RadiusFrequencyCyclesPerSecond) &&
            IsNonNegativeFinite(AccumulationSpeed) &&
            !double.IsNaN(MaxPhaseStep) &&
            !double.IsInfinity(MaxPhaseStep) &&
            MaxPhaseStep > 0d &&
            ConfigurationVersion > 0;

        private static void ValidateNonNegativeFinite(float value, string parameterName)
        {
            if (float.IsNaN(value) || float.IsInfinity(value) || value < 0f)
            {
                throw new ArgumentOutOfRangeException(parameterName, "Value must be finite and non-negative.");
            }
        }

        private static bool IsNonNegativeFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value) && value >= 0f;
        }

        private static void ValidatePositiveFinite(double value, string parameterName)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0d)
            {
                throw new ArgumentOutOfRangeException(parameterName, "Value must be finite and greater than zero.");
            }
        }
    }
}
