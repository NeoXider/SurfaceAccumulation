using System;
using MessagePipe;
using SurfaceTool.SurfaceAccumulation.DTO;
using SurfaceTool.SurfaceAccumulation.DTO.Events;
using SurfaceTool.SurfaceAccumulation.DTO.Requests;
using SurfaceTool.SurfaceAccumulation.DTO.Results;
using SurfaceTool.SurfaceAccumulation.Domain.Models;
using SurfaceTool.SurfaceAccumulation.Domain.Services;
using SurfaceTool.SurfaceAccumulation.Domain.ValueObjects;

namespace SurfaceTool.SurfaceAccumulation.UseCases
{
    /// <summary>Applies exactly one swept material-accumulation interval.</summary>
    public sealed class ApplyAccumulationUseCase :
        IRequestHandler<ApplyAccumulationRequestDTO, ApplyAccumulationResultDTO>
    {
        private readonly HeightfieldModel _heightfield;
        private readonly AccumulationBrush _brush;
        private readonly SweptHemisphereAccumulator _accumulator;
        private readonly IRadiusProfile _radiusProfile;
        private readonly SurfaceAccumulationSettings _settings;
        private readonly IPublisher<AccumulationAppliedEventDTO> _publisher;

        public ApplyAccumulationUseCase(
            HeightfieldModel heightfield,
            AccumulationBrush brush,
            SweptHemisphereAccumulator accumulator,
            IRadiusProfile radiusProfile,
            SurfaceAccumulationSettings settings,
            IPublisher<AccumulationAppliedEventDTO> publisher)
        {
            _heightfield = heightfield ?? throw new ArgumentNullException(nameof(heightfield));
            _brush = brush ?? throw new ArgumentNullException(nameof(brush));
            _accumulator = accumulator ?? throw new ArgumentNullException(nameof(accumulator));
            _radiusProfile = radiusProfile ?? throw new ArgumentNullException(nameof(radiusProfile));
            _publisher = publisher ?? throw new ArgumentNullException(nameof(publisher));

            if (!ReferenceEquals(_brush.RadiusProfile, _radiusProfile))
            {
                throw new ArgumentException(
                    "The brush and swept accumulation must share one deterministic radius profile instance.",
                    nameof(radiusProfile));
            }

            if (!settings.IsValid)
            {
                throw new ArgumentException("Surface accumulation settings are not initialized.", nameof(settings));
            }

            _settings = settings;
        }

        public ApplyAccumulationResultDTO Invoke(ApplyAccumulationRequestDTO request)
        {
            if (!RequestValidation.IsPositiveFinite(request.DeltaTime))
            {
                return new ApplyAccumulationResultDTO(
                    SurfaceOperationStatus.InvalidRequest,
                    false,
                    0d,
                    _heightfield.Revision);
            }

            SurfaceAccumulationResult accumulation = _accumulator.Accumulate(
                _heightfield,
                _brush.GetPreviousPose(),
                _brush.GetCurrentPose(),
                request.DeltaTime,
                _settings.AccumulationSpeed,
                _radiusProfile,
                _settings.MaxPhaseStep);
            var result = new ApplyAccumulationResultDTO(
                SurfaceOperationStatus.Success,
                accumulation.Changed,
                accumulation.AddedVolume,
                accumulation.Revision);

            if (result.Changed && result.AddedVolume > 0d)
            {
                _publisher.Publish(new AccumulationAppliedEventDTO(result.AddedVolume, result.Revision));
            }

            return result;
        }
    }
}
