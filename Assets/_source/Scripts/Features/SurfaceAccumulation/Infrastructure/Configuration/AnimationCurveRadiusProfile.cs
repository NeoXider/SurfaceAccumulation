using System;
using SurfaceTool.SurfaceAccumulation.Domain.Services;
using UnityEngine;

namespace SurfaceTool.SurfaceAccumulation.Infrastructure.Configuration
{
    /// <summary>Evaluates a cyclic Unity animation curve as a deterministic domain radius profile.</summary>
    public sealed class AnimationCurveRadiusProfile : IRadiusProfile
    {
        private const float CurveEndpointTolerance = 0.00001f;

        private readonly AnimationCurve _curve;
        private readonly float _baseRadius;
        private readonly float _amplitude;
        private readonly float _minimumRadius;
        private readonly float _maximumRadiusVariation;
        private readonly double _maximumRadiusSlope;

        public AnimationCurveRadiusProfile(
            AnimationCurve curve,
            float baseRadius,
            float amplitude,
            float minimumRadius,
            double maxPhaseStep,
            float maxRadiusError)
        {
            if (curve == null)
            {
                throw new ArgumentNullException(nameof(curve));
            }

            ValidateNonNegativeFinite(baseRadius, nameof(baseRadius));
            ValidateNonNegativeFinite(amplitude, nameof(amplitude));
            ValidateNonNegativeFinite(minimumRadius, nameof(minimumRadius));
            ValidatePositiveFinite(maxPhaseStep, nameof(maxPhaseStep));
            ValidatePositiveFinite(maxRadiusError, nameof(maxRadiusError));

            var keys = curve.keys;
            ValidateKeys(keys);

            _curve = new AnimationCurve(keys)
            {
                preWrapMode = WrapMode.ClampForever,
                postWrapMode = WrapMode.ClampForever,
            };
            _baseRadius = baseRadius;
            _amplitude = amplitude;
            _minimumRadius = minimumRadius;

            AnalyzeCurve(keys, out var minimumCurveValue, out var maximumCurveValue, out var maximumCurveSlope);
            var minimumEvaluatedRadius = EvaluateRadiusFromCurveValue(minimumCurveValue);
            var maximumEvaluatedRadius = EvaluateRadiusFromCurveValue(maximumCurveValue);
            _maximumRadiusVariation = maximumEvaluatedRadius - minimumEvaluatedRadius;
            _maximumRadiusSlope = amplitude * maximumCurveSlope;

            if ((_maximumRadiusSlope * maxPhaseStep) > maxRadiusError)
            {
                throw new ArgumentException(
                    "The radius curve changes too quickly for the configured phase step and radius error.",
                    nameof(curve));
            }
        }

        public float EvaluateRadius(double unwrappedPhase)
        {
            ValidateFinite(unwrappedPhase, nameof(unwrappedPhase));
            var repeatedPhase = unwrappedPhase - Math.Floor(unwrappedPhase);
            return EvaluateRadiusFromCurveValue(_curve.Evaluate((float)repeatedPhase));
        }

        public float GetMaximumVariation(double fromUnwrappedPhase, double toUnwrappedPhase)
        {
            ValidateFinite(fromUnwrappedPhase, nameof(fromUnwrappedPhase));
            ValidateFinite(toUnwrappedPhase, nameof(toUnwrappedPhase));
            var phaseDistance = Math.Abs(toUnwrappedPhase - fromUnwrappedPhase);
            return (float)Math.Min(_maximumRadiusVariation, _maximumRadiusSlope * phaseDistance);
        }

        private float EvaluateRadiusFromCurveValue(float curveValue)
        {
            var clampedValue = Mathf.Clamp(curveValue, -1f, 1f);
            return Mathf.Max(_minimumRadius, _baseRadius + (_amplitude * clampedValue));
        }

        private static void ValidateKeys(Keyframe[] keys)
        {
            if (keys == null || keys.Length < 2)
            {
                throw new ArgumentException("A cyclic radius curve must contain at least two keys.", nameof(keys));
            }

            if (Mathf.Abs(keys[0].time) > CurveEndpointTolerance ||
                Mathf.Abs(keys[keys.Length - 1].time - 1f) > CurveEndpointTolerance)
            {
                throw new ArgumentException("A cyclic radius curve must cover the normalized phase range [0, 1].", nameof(keys));
            }

            if (Mathf.Abs(keys[0].value - keys[keys.Length - 1].value) > CurveEndpointTolerance)
            {
                throw new ArgumentException("A cyclic radius curve must have matching endpoint values.", nameof(keys));
            }

            for (var index = 0; index < keys.Length; index++)
            {
                var key = keys[index];
                if (!IsFinite(key.time) || !IsFinite(key.value) ||
                    !IsFinite(key.inTangent) || !IsFinite(key.outTangent))
                {
                    throw new ArgumentException("Radius curve keys and tangents must be finite.", nameof(keys));
                }

                if (key.weightedMode != WeightedMode.None)
                {
                    throw new ArgumentException("Weighted radius curves are not supported by the deterministic slope bound.", nameof(keys));
                }

                if (index > 0 && key.time <= keys[index - 1].time)
                {
                    throw new ArgumentException("Radius curve key times must be strictly increasing.", nameof(keys));
                }
            }
        }

        private static void AnalyzeCurve(
            Keyframe[] keys,
            out float minimumValue,
            out float maximumValue,
            out double maximumSlope)
        {
            minimumValue = keys[0].value;
            maximumValue = keys[0].value;
            maximumSlope = 0d;

            for (var index = 0; index < keys.Length - 1; index++)
            {
                var from = keys[index];
                var to = keys[index + 1];
                var duration = to.time - from.time;
                var fromTangent = from.outTangent * duration;
                var toTangent = to.inTangent * duration;
                var a = (2d * from.value) - (2d * to.value) + fromTangent + toTangent;
                var b = (-3d * from.value) + (3d * to.value) - (2d * fromTangent) - toTangent;
                var c = fromTangent;
                var d = from.value;

                IncludeValue(EvaluateCubic(a, b, c, d, 0d), ref minimumValue, ref maximumValue);
                IncludeValue(EvaluateCubic(a, b, c, d, 1d), ref minimumValue, ref maximumValue);
                IncludeExtrema(a, b, c, d, ref minimumValue, ref maximumValue);

                maximumSlope = Math.Max(maximumSlope, Math.Abs(EvaluateDerivative(a, b, c, 0d) / duration));
                maximumSlope = Math.Max(maximumSlope, Math.Abs(EvaluateDerivative(a, b, c, 1d) / duration));
                if (Math.Abs(a) > double.Epsilon)
                {
                    var derivativeExtremum = -b / (3d * a);
                    if (derivativeExtremum > 0d && derivativeExtremum < 1d)
                    {
                        maximumSlope = Math.Max(
                            maximumSlope,
                            Math.Abs(EvaluateDerivative(a, b, c, derivativeExtremum) / duration));
                    }
                }
            }
        }

        private static void IncludeExtrema(
            double a,
            double b,
            double c,
            double d,
            ref float minimumValue,
            ref float maximumValue)
        {
            if (Math.Abs(a) <= double.Epsilon)
            {
                if (Math.Abs(b) <= double.Epsilon)
                {
                    return;
                }

                var root = -c / (2d * b);
                IncludeRoot(root, a, b, c, d, ref minimumValue, ref maximumValue);
                return;
            }

            var discriminant = (4d * b * b) - (12d * a * c);
            if (discriminant < 0d)
            {
                return;
            }

            var squareRoot = Math.Sqrt(discriminant);
            IncludeRoot((-2d * b + squareRoot) / (6d * a), a, b, c, d, ref minimumValue, ref maximumValue);
            IncludeRoot((-2d * b - squareRoot) / (6d * a), a, b, c, d, ref minimumValue, ref maximumValue);
        }

        private static void IncludeRoot(
            double root,
            double a,
            double b,
            double c,
            double d,
            ref float minimumValue,
            ref float maximumValue)
        {
            if (root > 0d && root < 1d)
            {
                IncludeValue(EvaluateCubic(a, b, c, d, root), ref minimumValue, ref maximumValue);
            }
        }

        private static void IncludeValue(double value, ref float minimumValue, ref float maximumValue)
        {
            minimumValue = Math.Min(minimumValue, (float)value);
            maximumValue = Math.Max(maximumValue, (float)value);
        }

        private static double EvaluateCubic(double a, double b, double c, double d, double t)
        {
            return (((a * t) + b) * t + c) * t + d;
        }

        private static double EvaluateDerivative(double a, double b, double c, double t)
        {
            return ((3d * a * t) + (2d * b)) * t + c;
        }

        private static void ValidateNonNegativeFinite(float value, string parameterName)
        {
            if (!IsFinite(value) || value < 0f)
            {
                throw new ArgumentOutOfRangeException(parameterName, "Value must be finite and non-negative.");
            }
        }

        private static void ValidatePositiveFinite(float value, string parameterName)
        {
            if (!IsFinite(value) || value <= 0f)
            {
                throw new ArgumentOutOfRangeException(parameterName, "Value must be finite and greater than zero.");
            }
        }

        private static void ValidatePositiveFinite(double value, string parameterName)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0d)
            {
                throw new ArgumentOutOfRangeException(parameterName, "Value must be finite and greater than zero.");
            }
        }

        private static void ValidateFinite(double value, string parameterName)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new ArgumentOutOfRangeException(parameterName, "Value must be finite.");
            }
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
