using System;
using MessagePipe;
using SurfaceTool.GameSession.DTO.Requests;
using SurfaceTool.GameSession.DTO.Results;
using SurfaceTool.SurfaceAccumulation.DTO.Events;

namespace SurfaceTool.GameSession.UseCases.Handlers
{
    /// <summary>Routes successful Surface progress facts into GameSession actions.</summary>
    public sealed class AccumulationAppliedHandler : IDisposable
    {
        private readonly IRequestHandler<RecordAccumulatedVolumeRequestDTO, RecordAccumulatedVolumeResultDTO> _recordVolume;
        private readonly IRequestHandler<CompleteRoundRequestDTO, CompleteRoundResultDTO> _completeRound;
        private readonly IDisposable _subscription;

        public AccumulationAppliedHandler(
            ISubscriber<AccumulationAppliedEventDTO> accumulatedSubscriber,
            IRequestHandler<RecordAccumulatedVolumeRequestDTO, RecordAccumulatedVolumeResultDTO> recordVolume,
            IRequestHandler<CompleteRoundRequestDTO, CompleteRoundResultDTO> completeRound)
        {
            _recordVolume = recordVolume ?? throw new ArgumentNullException(nameof(recordVolume));
            _completeRound = completeRound ?? throw new ArgumentNullException(nameof(completeRound));
            _subscription = (accumulatedSubscriber ?? throw new ArgumentNullException(nameof(accumulatedSubscriber)))
                .Subscribe(OnAccumulationApplied);
        }

        public void Dispose()
        {
            _subscription.Dispose();
        }

        private void OnAccumulationApplied(AccumulationAppliedEventDTO message)
        {
            RecordAccumulatedVolumeResultDTO result = _recordVolume.Invoke(
                new RecordAccumulatedVolumeRequestDTO(message.AddedVolume));
            if (result.Succeeded && result.GoalReached)
            {
                _completeRound.Invoke(default);
            }
        }
    }
}
