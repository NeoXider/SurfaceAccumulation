using MessagePipe;
using SurfaceTool.GameSession.DTO;
using SurfaceTool.GameSession.DTO.Requests;
using SurfaceTool.GameSession.DTO.Results;
using SurfaceTool.GameSession.Domain.Models;

namespace SurfaceTool.GameSession.UseCases
{
    /// <summary>Records one authoritative cross-feature surface-volume delta.</summary>
    public sealed class RecordAccumulatedVolumeUseCase :
        IRequestHandler<RecordAccumulatedVolumeRequestDTO, RecordAccumulatedVolumeResultDTO>
    {
        private readonly GameSessionModel _session;

        public RecordAccumulatedVolumeUseCase(GameSessionModel session)
        {
            _session = session ?? throw new System.ArgumentNullException(nameof(session));
        }

        public RecordAccumulatedVolumeResultDTO Invoke(RecordAccumulatedVolumeRequestDTO request)
        {
            if (!SessionRequestValidation.IsPositiveFinite(request.AddedVolume))
            {
                return new RecordAccumulatedVolumeResultDTO(
                    SessionOperationStatus.InvalidRequest,
                    0d,
                    false,
                    0L);
            }

            bool recorded = _session.RecordAccumulatedVolume(request.AddedVolume, out bool goalReached);
            return new RecordAccumulatedVolumeResultDTO(
                recorded ? SessionOperationStatus.Success : SessionOperationStatus.InvalidState,
                _session.AccumulatedVolume,
                goalReached,
                _session.Revision);
        }
    }
}
