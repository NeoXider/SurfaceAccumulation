using System;
using SurfaceTool.SurfaceAccumulation.Domain.Models;
using SurfaceTool.SurfaceAccumulation.Domain.ValueObjects;
using UnityEngine;

namespace SurfaceTool.SurfaceAccumulation.Domain.Services
{
    /// <summary>
    /// Applies time-weighted hemisphere stamps at swept-interval midpoints.
    /// </summary>
    public sealed class SweptHemisphereAccumulator
    {
        /// <summary>
        /// Applies one fixed-step sweep to the surface and commits at most one reactive batch.
        /// </summary>
        /// <param name="heightfield">Model that owns the authoritative height data.</param>
        /// <param name="from">Pose at the beginning of the fixed interval.</param>
        /// <param name="to">Pose at the end of the fixed interval.</param>
        /// <param name="fixedDeltaTime">Duration represented by the complete sweep.</param>
        /// <param name="accumulationSpeed">Vertical fill speed in world units per second.</param>
        /// <param name="radiusProfile">Deterministic radius evaluator.</param>
        /// <param name="maxPhaseStep">Maximum phase span represented by one midpoint stamp.</param>
        public SurfaceAccumulationResult Accumulate(
            HeightfieldModel heightfield,
            BrushPose from,
            BrushPose to,
            float fixedDeltaTime,
            float accumulationSpeed,
            IRadiusProfile radiusProfile,
            double maxPhaseStep)
        {
            if (heightfield == null)
            {
                throw new ArgumentNullException(nameof(heightfield));
            }

            heightfield.EnsureCanMutate();

            if (radiusProfile == null)
            {
                throw new ArgumentNullException(nameof(radiusProfile));
            }

            ValidatePositiveFinite(fixedDeltaTime, nameof(fixedDeltaTime));
            ValidateNonNegativeFinite(accumulationSpeed, nameof(accumulationSpeed));
            ValidatePositiveFinite(maxPhaseStep, nameof(maxPhaseStep));
            ValidateFinite(from.Position.x, nameof(from));
            ValidateFinite(from.Position.y, nameof(from));
            ValidateFinite(to.Position.x, nameof(to));
            ValidateFinite(to.Position.y, nameof(to));
            ValidateFinite(from.UnwrappedPhase, nameof(from));
            ValidateFinite(to.UnwrappedPhase, nameof(to));

            var grid = heightfield.Grid;
            var distance = Vector2.Distance(from.Position, to.Position);
            var phaseDistance = Math.Abs(to.UnwrappedPhase - from.UnwrappedPhase);
            var radialVariation = radiusProfile.GetMaximumVariation(
                from.UnwrappedPhase,
                to.UnwrappedPhase);
            ValidateNonNegativeFinite(radialVariation, nameof(radiusProfile));

            var positionIntervals = CeilToPositiveIntervalCount(distance / (grid.MinimumCellSize * 0.5d));
            var phaseIntervals = CeilToPositiveIntervalCount(phaseDistance / maxPhaseStep);
            var radiusIntervals = CeilToPositiveIntervalCount(radialVariation / (grid.MinimumCellSize * 0.25d));
            var intervalCount = Math.Max(positionIntervals, Math.Max(phaseIntervals, radiusIntervals));

            if (accumulationSpeed <= 0f)
            {
                return new SurfaceAccumulationResult(
                    false,
                    0d,
                    heightfield.Revision,
                    DirtyGridRegion.Empty,
                    intervalCount);
            }

            var sampleDeltaTime = fixedDeltaTime / intervalCount;
            var dirtyRegion = DirtyGridRegion.Empty;
            var addedVolume = 0d;

            for (var interval = 0; interval < intervalCount; interval++)
            {
                // WHY: Midpoints distribute the fixed-step duration exactly once without duplicating shared endpoints.
                var t = (interval + 0.5d) / intervalCount;
                var center = Vector2.LerpUnclamped(from.Position, to.Position, (float)t);
                var phase = Lerp(from.UnwrappedPhase, to.UnwrappedPhase, t);
                var radius = radiusProfile.EvaluateRadius(phase);
                ValidateNonNegativeFinite(radius, nameof(radiusProfile));

                ApplyStamp(
                    heightfield,
                    center,
                    radius,
                    accumulationSpeed * sampleDeltaTime,
                    ref dirtyRegion,
                    ref addedVolume);
            }

            var revision = heightfield.CommitAccumulation(dirtyRegion, addedVolume);
            return new SurfaceAccumulationResult(
                !dirtyRegion.IsEmpty,
                addedVolume,
                revision,
                dirtyRegion,
                intervalCount);
        }

        private static void ApplyStamp(
            HeightfieldModel heightfield,
            Vector2 center,
            float radius,
            float heightStep,
            ref DirtyGridRegion dirtyRegion,
            ref double addedVolume)
        {
            if (radius <= 0f || heightStep <= 0f)
            {
                return;
            }

            var grid = heightfield.Grid;
            var minX = Mathf.Max(0, Mathf.CeilToInt((center.x - radius - grid.Origin.x) / grid.CellSizeX));
            var maxX = Mathf.Min(grid.Width - 1, Mathf.FloorToInt((center.x + radius - grid.Origin.x) / grid.CellSizeX));
            var minZ = Mathf.Max(0, Mathf.CeilToInt((center.y - radius - grid.Origin.y) / grid.CellSizeZ));
            var maxZ = Mathf.Min(grid.Depth - 1, Mathf.FloorToInt((center.y + radius - grid.Origin.y) / grid.CellSizeZ));
            if (minX > maxX || minZ > maxZ)
            {
                return;
            }

            var radiusSquared = (double)radius * radius;
            for (var z = minZ; z <= maxZ; z++)
            {
                var sampleZ = grid.Origin.y + (z * grid.CellSizeZ);
                var deltaZ = sampleZ - center.y;
                for (var x = minX; x <= maxX; x++)
                {
                    var sampleX = grid.Origin.x + (x * grid.CellSizeX);
                    var deltaX = sampleX - center.x;
                    var distanceSquared = ((double)deltaX * deltaX) + ((double)deltaZ * deltaZ);
                    if (distanceSquared > radiusSquared)
                    {
                        continue;
                    }

                    var cap = (float)Math.Min(
                        grid.MaxHeight,
                        Math.Sqrt(Math.Max(0d, radiusSquared - distanceSquared)));
                    var currentHeight = heightfield.GetHeight(x, z);
                    var nextHeight = Math.Max(currentHeight, Math.Min(cap, currentHeight + heightStep));
                    var volumeDelta = heightfield.RaiseHeight(x, z, nextHeight);
                    if (volumeDelta <= 0d)
                    {
                        continue;
                    }

                    addedVolume += volumeDelta;
                    dirtyRegion = dirtyRegion.Include(x, z);
                }
            }
        }

        private static int CeilToPositiveIntervalCount(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "Sweep subdivision exceeds the supported interval count.");
            }

            return Math.Max(1, (int)Math.Ceiling(value));
        }

        private static double Lerp(double from, double to, double t)
        {
            return from + ((to - from) * t);
        }

        private static void ValidatePositiveFinite(float value, string parameterName)
        {
            ValidateNonNegativeFinite(value, parameterName);
            if (value <= 0f)
            {
                throw new ArgumentOutOfRangeException(parameterName, "Value must be greater than zero.");
            }
        }

        private static void ValidatePositiveFinite(double value, string parameterName)
        {
            ValidateFinite(value, parameterName);
            if (value <= 0d)
            {
                throw new ArgumentOutOfRangeException(parameterName, "Value must be greater than zero.");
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
