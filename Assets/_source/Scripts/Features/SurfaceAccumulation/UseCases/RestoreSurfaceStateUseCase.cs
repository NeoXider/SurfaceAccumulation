using System;
using MessagePipe;
using SurfaceTool.SurfaceAccumulation.DTO;
using SurfaceTool.SurfaceAccumulation.DTO.Requests;
using SurfaceTool.SurfaceAccumulation.DTO.Results;
using SurfaceTool.SurfaceAccumulation.DTO.Snapshots;
using SurfaceTool.SurfaceAccumulation.Domain.Models;
using SurfaceTool.SurfaceAccumulation.Domain.Services;
using SurfaceTool.SurfaceAccumulation.Domain.ValueObjects;
using UnityEngine;

namespace SurfaceTool.SurfaceAccumulation.UseCases
{
    /// <summary>Validates and atomically restores one surface snapshot.</summary>
    public sealed class RestoreSurfaceStateUseCase :
        IRequestHandler<RestoreSurfaceStateRequestDTO, RestoreSurfaceStateResultDTO>
    {
        private const float ConfigurationTolerance = 0.00001f;

        private readonly HeightfieldModel _heightfield;
        private readonly AccumulationBrush _brush;
        private readonly IRadiusProfile _radiusProfile;
        private readonly SurfaceAccumulationSettings _settings;

        public RestoreSurfaceStateUseCase(
            HeightfieldModel heightfield,
            AccumulationBrush brush,
            IRadiusProfile radiusProfile,
            SurfaceAccumulationSettings settings)
        {
            _heightfield = heightfield ?? throw new ArgumentNullException(nameof(heightfield));
            _brush = brush ?? throw new ArgumentNullException(nameof(brush));
            _radiusProfile = radiusProfile ?? throw new ArgumentNullException(nameof(radiusProfile));

            if (!ReferenceEquals(_brush.RadiusProfile, _radiusProfile))
            {
                throw new ArgumentException(
                    "The brush and state restoration must share one deterministic radius profile instance.",
                    nameof(radiusProfile));
            }

            if (!settings.IsValid)
            {
                throw new ArgumentException("Surface accumulation settings are not initialized.", nameof(settings));
            }

            _settings = settings;
        }

        public RestoreSurfaceStateResultDTO Invoke(RestoreSurfaceStateRequestDTO request)
        {
            SurfaceStateSnapshotDTO snapshot = request.Snapshot;
            GridDefinition grid = _heightfield.Grid;
            if (snapshot.Width != grid.Width ||
                snapshot.Height != grid.Depth ||
                !Approximately(snapshot.WorldSize.x, grid.Size.x) ||
                !Approximately(snapshot.WorldSize.y, grid.Size.y) ||
                !Approximately(snapshot.GridOrigin.x, grid.Origin.x) ||
                !Approximately(snapshot.GridOrigin.y, grid.Origin.y) ||
                !Approximately(snapshot.MaxHeight, grid.MaxHeight) ||
                snapshot.ConfigurationVersion != _settings.ConfigurationVersion)
            {
                return Failed(SurfaceOperationStatus.IncompatibleSnapshot);
            }

            if (snapshot.HeightCount != grid.SampleCount ||
                snapshot.SurfaceRevision < 0L ||
                snapshot.SurfaceRevision > long.MaxValue - 2L ||
                !IsFinite(snapshot.BrushPosition) ||
                !IsFinite(snapshot.BrushRadiusPhase) ||
                !IsInsideGrid(snapshot.BrushPosition, grid))
            {
                return Failed(SurfaceOperationStatus.InvalidRequest);
            }

            var restoredRadius = _radiusProfile.EvaluateRadius(snapshot.BrushRadiusPhase);
            if (!IsNonNegativeFinite(restoredRadius))
            {
                return Failed(SurfaceOperationStatus.InvalidRequest);
            }

            var heights = new float[grid.SampleCount];
            for (var index = 0; index < heights.Length; index++)
            {
                var height = snapshot.GetHeight(index);
                if (!IsNonNegativeFinite(height) || height > grid.MaxHeight)
                {
                    return Failed(SurfaceOperationStatus.InvalidRequest);
                }

                heights[index] = height;
            }

            _heightfield.RestoreSnapshot(heights, snapshot.SurfaceRevision);
            _brush.Restore(snapshot.BrushPosition, snapshot.BrushRadiusPhase);
            return new RestoreSurfaceStateResultDTO(
                SurfaceOperationStatus.Success,
                _heightfield.Revision,
                _heightfield.TotalVolume);
        }

        private RestoreSurfaceStateResultDTO Failed(SurfaceOperationStatus status)
        {
            return new RestoreSurfaceStateResultDTO(status, _heightfield.Revision, _heightfield.TotalVolume);
        }

        private static bool IsInsideGrid(Vector2 position, GridDefinition grid)
        {
            return position.x >= grid.Origin.x &&
                   position.x <= grid.Origin.x + grid.Size.x &&
                   position.y >= grid.Origin.y &&
                   position.y <= grid.Origin.y + grid.Size.y;
        }

        private static bool Approximately(float left, float right)
        {
            var scale = Math.Max(1f, Math.Max(Math.Abs(left), Math.Abs(right)));
            return Math.Abs(left - right) <= ConfigurationTolerance * scale;
        }

        private static bool IsFinite(Vector2 value)
        {
            return IsFinite(value.x) && IsFinite(value.y);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }

        private static bool IsNonNegativeFinite(float value)
        {
            return value >= 0f && IsFinite(value);
        }
    }
}
