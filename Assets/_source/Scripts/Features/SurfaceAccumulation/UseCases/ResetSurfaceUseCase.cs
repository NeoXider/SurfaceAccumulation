using System;
using MessagePipe;
using SurfaceTool.SurfaceAccumulation.DTO;
using SurfaceTool.SurfaceAccumulation.DTO.Events;
using SurfaceTool.SurfaceAccumulation.DTO.Requests;
using SurfaceTool.SurfaceAccumulation.DTO.Results;
using SurfaceTool.SurfaceAccumulation.Domain.Models;

namespace SurfaceTool.SurfaceAccumulation.UseCases
{
    /// <summary>Clears accumulated material while retaining the configured grid.</summary>
    public sealed class ResetSurfaceUseCase : IRequestHandler<ResetSurfaceRequestDTO, ResetSurfaceResultDTO>
    {
        private readonly HeightfieldModel _heightfield;
        private readonly AccumulationBrush _brush;
        private readonly IPublisher<SurfaceResetEventDTO> _publisher;

        public ResetSurfaceUseCase(
            HeightfieldModel heightfield,
            AccumulationBrush brush,
            IPublisher<SurfaceResetEventDTO> publisher)
        {
            _heightfield = heightfield ?? throw new ArgumentNullException(nameof(heightfield));
            _brush = brush ?? throw new ArgumentNullException(nameof(brush));
            _publisher = publisher ?? throw new ArgumentNullException(nameof(publisher));
        }

        public ResetSurfaceResultDTO Invoke(ResetSurfaceRequestDTO request)
        {
            bool heightfieldChanged = _heightfield.Reset();
            bool brushChanged = _brush.Reset();
            bool changed = heightfieldChanged || brushChanged;
            var result = new ResetSurfaceResultDTO(
                SurfaceOperationStatus.Success,
                changed,
                _heightfield.Revision);

            if (changed)
            {
                _publisher.Publish(new SurfaceResetEventDTO(result.Revision));
            }

            return result;
        }
    }
}
