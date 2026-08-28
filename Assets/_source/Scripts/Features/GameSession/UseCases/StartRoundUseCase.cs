using System;
using MessagePipe;
using SurfaceTool.GameSession.DTO;
using SurfaceTool.GameSession.DTO.Events;
using SurfaceTool.GameSession.DTO.Requests;
using SurfaceTool.GameSession.DTO.Results;
using SurfaceTool.GameSession.Domain.Models;

namespace SurfaceTool.GameSession.UseCases
{
    /// <summary>Starts one round from the current session configuration.</summary>
    public sealed class StartRoundUseCase : IRequestHandler<StartRoundRequestDTO, StartRoundResultDTO>
    {
        private readonly GameSessionModel _session;
        private readonly IPublisher<RoundStartedEventDTO> _publisher;

        public StartRoundUseCase(GameSessionModel session, IPublisher<RoundStartedEventDTO> publisher)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _publisher = publisher ?? throw new ArgumentNullException(nameof(publisher));
        }

        public StartRoundResultDTO Invoke(StartRoundRequestDTO request)
        {
            bool started = _session.StartRound();
            var result = new StartRoundResultDTO(
                started ? SessionOperationStatus.Success : SessionOperationStatus.InvalidState,
                _session.Revision);
            if (result.Succeeded)
            {
                _publisher.Publish(new RoundStartedEventDTO(result.Revision));
            }

            return result;
        }
    }
}
