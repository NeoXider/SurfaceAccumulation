using System.Collections.Generic;
using NUnit.Framework;
using R3;
using SurfaceTool.SurfaceAccumulation.Domain.Models;
using SurfaceTool.SurfaceAccumulation.Domain.Services;
using SurfaceTool.SurfaceAccumulation.Domain.ValueObjects;
using UnityEngine;

namespace SurfaceTool.Tests.EditMode
{
    public sealed class SurfaceAccumulationDomainTests
    {
        private readonly SweptHemisphereAccumulator _accumulator = new SweptHemisphereAccumulator();

        [Test]
        public void Accumulation_IsMonotonicStopsAtCapAndAllowsHigherOverlap()
        {
            using var surface = CreateCenteredSurface();
            var radius = new ConstantRadiusProfile(1f);

            AccumulateStationary(surface, radius, 0.25f, 1f);
            float firstHeight = surface.GetHeight(2, 2);
            AccumulateStationary(surface, radius, 0.25f, 1f);
            float secondHeight = surface.GetHeight(2, 2);
            AccumulateStationary(surface, radius, 1f, 100f);
            float saturatedHeight = surface.GetHeight(2, 2);
            long saturatedRevision = surface.Revision;
            double saturatedVolume = surface.TotalVolume;
            SurfaceAccumulationResult repeated = AccumulateStationary(surface, radius, 1f, 100f);
            SurfaceAccumulationResult overlap = AccumulateStationary(
                surface,
                new ConstantRadiusProfile(2f),
                1f,
                100f);

            Assert.That(firstHeight, Is.EqualTo(0.25f).Within(1e-6f));
            Assert.That(secondHeight, Is.EqualTo(0.5f).Within(1e-6f));
            Assert.That(secondHeight, Is.GreaterThanOrEqualTo(firstHeight));
            Assert.That(saturatedHeight, Is.EqualTo(1f).Within(1e-6f));
            Assert.That(repeated.Changed, Is.False);
            Assert.That(repeated.AddedVolume, Is.Zero);
            Assert.That(saturatedRevision, Is.EqualTo(surface.Revision - 1L));
            Assert.That(surface.TotalVolume, Is.GreaterThan(saturatedVolume));
            Assert.That(overlap.AddedVolume, Is.GreaterThan(0d));
            Assert.That(surface.GetHeight(2, 2), Is.EqualTo(2f).Within(1e-6f));
        }

        [Test]
        public void FastSweep_SubdividesPathAndDoesNotTunnelAcrossGridSamples()
        {
            var grid = new GridDefinition(9, 3, new Vector2(0f, -1f), new Vector2(8f, 2f), 5f);
            using var surface = new HeightfieldModel(grid);

            SurfaceAccumulationResult result = _accumulator.Accumulate(
                surface,
                new BrushPose(new Vector2(0f, 0f), 0d),
                new BrushPose(new Vector2(8f, 0f), 0d),
                1f,
                100f,
                new ConstantRadiusProfile(0.75f),
                0.05d);

            Assert.That(result.SampleCount, Is.EqualTo(16));
            for (int x = 0; x < grid.Width; x++)
            {
                Assert.That(surface.GetHeight(x, 1), Is.GreaterThan(0f), $"Expected a continuous trail at x={x}.");
            }
        }

        [Test]
        public void Sweep_EvaluatesRadiusAtEveryIntervalMidpoint()
        {
            using var surface = CreateCenteredSurface();
            var radius = new RecordingRadiusProfile(1f);

            SurfaceAccumulationResult result = _accumulator.Accumulate(
                surface,
                new BrushPose(Vector2.zero, 0d),
                new BrushPose(Vector2.zero, 1d),
                1f,
                1f,
                radius,
                0.25d);

            Assert.That(result.SampleCount, Is.EqualTo(4));
            Assert.That(radius.EvaluatedPhases, Is.EqualTo(new[] { 0.125d, 0.375d, 0.625d, 0.875d }));
        }

        [Test]
        public void Restore_RecomputesVolumeAndResetPublishesFullDirty()
        {
            var grid = new GridDefinition(3, 3, Vector2.zero, new Vector2(2f, 2f), 2f);
            using var surface = new HeightfieldModel(grid);
            var changes = new List<SurfaceChange>();
            using var subscription = surface.Changes.Subscribe(changes.Add);

            bool restored = surface.Restore(new[]
            {
                1f, 1f, 1f,
                1f, 1f, 1f,
                1f, 1f, 1f,
            });
            double restoredVolume = surface.TotalVolume;
            bool reset = surface.Reset();

            Assert.That(restored, Is.True);
            Assert.That(restoredVolume, Is.EqualTo(4d).Within(1e-12d));
            Assert.That(reset, Is.True);
            Assert.That(surface.TotalVolume, Is.Zero);
            Assert.That(changes, Has.Count.EqualTo(2));
            Assert.That(changes[0].Kind, Is.EqualTo(SurfaceChangeKind.Restored));
            Assert.That(changes[1].Kind, Is.EqualTo(SurfaceChangeKind.Reset));
            Assert.That(changes[1].DirtyRegion, Is.EqualTo(DirtyGridRegion.Full(grid)));
            Assert.That(changes[1].VolumeDelta, Is.EqualTo(-restoredVolume).Within(1e-12d));
        }

        private SurfaceAccumulationResult AccumulateStationary(
            HeightfieldModel surface,
            IRadiusProfile radiusProfile,
            float duration,
            float speed)
        {
            var pose = new BrushPose(Vector2.zero, 0d);
            return _accumulator.Accumulate(surface, pose, pose, duration, speed, radiusProfile, 0.05d);
        }

        private static HeightfieldModel CreateCenteredSurface()
        {
            return new HeightfieldModel(
                new GridDefinition(5, 5, new Vector2(-2f, -2f), new Vector2(4f, 4f), 10f));
        }

        private sealed class ConstantRadiusProfile : IRadiusProfile
        {
            private readonly float _radius;

            public ConstantRadiusProfile(float radius)
            {
                _radius = radius;
            }

            public float EvaluateRadius(double unwrappedPhase)
            {
                return _radius;
            }

            public float GetMaximumVariation(double fromUnwrappedPhase, double toUnwrappedPhase)
            {
                return 0f;
            }
        }

        private sealed class RecordingRadiusProfile : IRadiusProfile
        {
            private readonly float _radius;

            public RecordingRadiusProfile(float radius)
            {
                _radius = radius;
            }

            public List<double> EvaluatedPhases { get; } = new List<double>();

            public float EvaluateRadius(double unwrappedPhase)
            {
                EvaluatedPhases.Add(unwrappedPhase);
                return _radius;
            }

            public float GetMaximumVariation(double fromUnwrappedPhase, double toUnwrappedPhase)
            {
                return 0f;
            }
        }
    }
}
