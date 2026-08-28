using System;
using MessagePipe;
using SurfaceTool.SurfaceAccumulation.DTO.Requests;
using SurfaceTool.SurfaceAccumulation.DTO.Snapshots;
using SurfaceTool.SurfaceAccumulation.Domain.Models;
using SurfaceTool.SurfaceAccumulation.Domain.ValueObjects;

namespace SurfaceTool.SurfaceAccumulation.UseCases
{
    /// <summary>Captures an owned surface snapshot for persistence.</summary>
    public sealed class CaptureSurfaceStateUseCase :
        IRequestHandler<CaptureSurfaceStateRequestDTO, SurfaceStateSnapshotDTO>
    {
        private readonly HeightfieldModel _heightfield;
        private readonly AccumulationBrush _brush;
        private readonly SurfaceAccumulationSettings _settings;

        public CaptureSurfaceStateUseCase(
            HeightfieldModel heightfield,
            AccumulationBrush brush,
            SurfaceAccumulationSettings settings)
        {
            _heightfield = heightfield ?? throw new ArgumentNullException(nameof(heightfield));
            _brush = brush ?? throw new ArgumentNullException(nameof(brush));
            if (!settings.IsValid)
            {
                throw new ArgumentException("Surface accumulation settings are not initialized.", nameof(settings));
            }

            _settings = settings;
        }

        public SurfaceStateSnapshotDTO Invoke(CaptureSurfaceStateRequestDTO request)
        {
            var grid = _heightfield.Grid;
            var heights = new float[grid.SampleCount];
            _heightfield.CopyHeightsTo(heights);
            return new SurfaceStateSnapshotDTO(
                grid.Width,
                grid.Depth,
                grid.Size,
                grid.Origin,
                grid.MaxHeight,
                heights,
                _brush.Position,
                _brush.UnwrappedPhase,
                _heightfield.Revision,
                _settings.ConfigurationVersion);
        }
    }
}
