using System;
using MessagePipe;
using SurfaceTool.SurfaceAccumulation.DTO;
using SurfaceTool.SurfaceAccumulation.DTO.Requests;
using SurfaceTool.SurfaceAccumulation.DTO.Results;
using SurfaceTool.SurfaceAccumulation.Domain.Models;
using SurfaceTool.SurfaceAccumulation.Domain.ValueObjects;

namespace SurfaceTool.SurfaceAccumulation.UseCases
{
    /// <summary>Advances the brush radius phase for one fixed simulation step.</summary>
    public sealed class AdvanceBrushRadiusUseCase :
        IRequestHandler<AdvanceBrushRadiusRequestDTO, AdvanceBrushRadiusResultDTO>
    {
        private readonly AccumulationBrush _brush;
        private readonly SurfaceAccumulationSettings _settings;

        public AdvanceBrushRadiusUseCase(AccumulationBrush brush, SurfaceAccumulationSettings settings)
        {
            _brush = brush ?? throw new ArgumentNullException(nameof(brush));
            if (!settings.IsValid)
            {
                throw new ArgumentException("Surface accumulation settings are not initialized.", nameof(settings));
            }

            _settings = settings;
        }

        public AdvanceBrushRadiusResultDTO Invoke(AdvanceBrushRadiusRequestDTO request)
        {
            if (!RequestValidation.IsPositiveFinite(request.DeltaTime))
            {
                return new AdvanceBrushRadiusResultDTO(
                    SurfaceOperationStatus.InvalidRequest,
                    _brush.Radius,
                    _brush.UnwrappedPhase);
            }

            _brush.AdvancePhase(_settings.RadiusFrequencyCyclesPerSecond, request.DeltaTime);
            return new AdvanceBrushRadiusResultDTO(
                SurfaceOperationStatus.Success,
                _brush.Radius,
                _brush.UnwrappedPhase);
        }
    }
}
