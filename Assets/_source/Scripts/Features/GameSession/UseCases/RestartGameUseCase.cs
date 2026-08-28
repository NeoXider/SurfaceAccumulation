using MessagePipe;
using SurfaceTool.GameSession.DTO;
using SurfaceTool.GameSession.DTO.Requests;
using SurfaceTool.GameSession.DTO.Results;
using SurfaceTool.GameSession.Domain.Models;
using SurfaceTool.SurfaceAccumulation.DTO.Requests;
using SurfaceTool.SurfaceAccumulation.DTO.Results;

namespace SurfaceTool.GameSession.UseCases
{
    /// <summary>Coordinates one game restart across Surface and GameSession feature boundaries.</summary>
    public sealed class RestartGameUseCase : IRequestHandler<RestartGameRequestDTO, RestartGameResultDTO>
    {
        private readonly GameSessionModel _session;
        private readonly IRequestHandler<ResetSurfaceRequestDTO, ResetSurfaceResultDTO> _resetSurface;
        private readonly IRequestHandler<StartRoundRequestDTO, StartRoundResultDTO> _startRound;

        public RestartGameUseCase(
            GameSessionModel session,
            IRequestHandler<ResetSurfaceRequestDTO, ResetSurfaceResultDTO> resetSurface,
            IRequestHandler<StartRoundRequestDTO, StartRoundResultDTO> startRound)
        {
            _session = session ?? throw new System.ArgumentNullException(nameof(session));
            _resetSurface = resetSurface ?? throw new System.ArgumentNullException(nameof(resetSurface));
            _startRound = startRound ?? throw new System.ArgumentNullException(nameof(startRound));
        }

        public RestartGameResultDTO Invoke(RestartGameRequestDTO request)
        {
            ResetSurfaceResultDTO surfaceResult = _resetSurface.Invoke(default);
            if (!surfaceResult.Succeeded)
            {
                return new RestartGameResultDTO(SessionOperationStatus.InvalidState, 0L, surfaceResult.Revision);
            }

            long sessionRevision = _session.Restart();
            StartRoundResultDTO startResult = _startRound.Invoke(default);
            if (!startResult.Succeeded)
            {
                return new RestartGameResultDTO(
                    startResult.Status,
                    sessionRevision,
                    surfaceResult.Revision);
            }

            return new RestartGameResultDTO(
                SessionOperationStatus.Success,
                _session.Revision,
                surfaceResult.Revision);
        }
    }
}
