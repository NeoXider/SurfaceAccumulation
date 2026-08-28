using System;
using MessagePipe;
using SurfaceTool.GameSession.DTO;
using SurfaceTool.GameSession.DTO.Events;
using SurfaceTool.GameSession.DTO.Requests;
using SurfaceTool.GameSession.DTO.Results;
using SurfaceTool.GameSession.Domain.Models;

namespace SurfaceTool.GameSession.UseCases
{
    /// <summary>Completes the running round after its goal has been reached.</summary>
    public sealed class CompleteRoundUseCase : IRequestHandler<CompleteRoundRequestDTO, CompleteRoundResultDTO>
    {
        private readonly GameSessionModel _session;
        private readonly IPublisher<RoundCompletedEventDTO> _publisher;

        public CompleteRoundUseCase(GameSessionModel session, IPublisher<RoundCompletedEventDTO> publisher)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _publisher = publisher ?? throw new ArgumentNullException(nameof(publisher));
        }

        public CompleteRoundResultDTO Invoke(CompleteRoundRequestDTO request)
        {
            bool completed = _session.CompleteRound();
            var result = new CompleteRoundResultDTO(
                completed ? SessionOperationStatus.Success : SessionOperationStatus.InvalidState,
                _session.AccumulatedVolume,
                _session.Revision);
            if (result.Succeeded)
            {
                _publisher.Publish(new RoundCompletedEventDTO(result.AccumulatedVolume, result.Revision));
            }

            return result;
        }
    }
}
