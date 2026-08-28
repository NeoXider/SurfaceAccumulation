using System;
using MessagePipe;
using SurfaceTool.SurfaceAccumulation.DTO;
using SurfaceTool.SurfaceAccumulation.DTO.Requests;
using SurfaceTool.SurfaceAccumulation.DTO.Results;
using SurfaceTool.SurfaceAccumulation.Domain.Models;
using SurfaceTool.SurfaceAccumulation.Domain.ValueObjects;

namespace SurfaceTool.SurfaceAccumulation.UseCases
{
    /// <summary>Moves the accumulation brush for one fixed simulation step.</summary>
    public sealed class MoveBrushUseCase : IRequestHandler<MoveBrushRequestDTO, MoveBrushResultDTO>
    {
        private readonly AccumulationBrush _brush;
        private readonly SurfaceAccumulationSettings _settings;

        public MoveBrushUseCase(AccumulationBrush brush, SurfaceAccumulationSettings settings)
        {
            _brush = brush ?? throw new ArgumentNullException(nameof(brush));
            if (!settings.IsValid)
            {
                throw new ArgumentException("Surface accumulation settings are not initialized.", nameof(settings));
            }

            _settings = settings;
        }

        public MoveBrushResultDTO Invoke(MoveBrushRequestDTO request)
        {
            if (!RequestValidation.IsFinite(request.Direction) ||
                !RequestValidation.IsPositiveFinite(request.DeltaTime))
            {
                return new MoveBrushResultDTO(SurfaceOperationStatus.InvalidRequest, _brush.Position);
            }

            _brush.Move(request.Direction, _settings.MovementSpeed, request.DeltaTime);
            return new MoveBrushResultDTO(SurfaceOperationStatus.Success, _brush.Position);
        }
    }
}
