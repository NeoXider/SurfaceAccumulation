using System;
using MessagePipe;
using SurfaceTool.GameSession.DTO;
using SurfaceTool.GameSession.DTO.Requests;
using SurfaceTool.GameSession.DTO.Results;

namespace SurfaceTool.GameSession.UseCases
{
    /// <summary>Establishes one playable startup state from persistence or a clean round.</summary>
    public sealed class InitializeGameUseCase : IRequestHandler<InitializeGameRequestDTO, InitializeGameResultDTO>
    {
        private readonly IRequestHandler<LoadGameRequestDTO, LoadGameResultDTO> _loadGame;
        private readonly IRequestHandler<StartRoundRequestDTO, StartRoundResultDTO> _startRound;

        public InitializeGameUseCase(
            IRequestHandler<LoadGameRequestDTO, LoadGameResultDTO> loadGame,
            IRequestHandler<StartRoundRequestDTO, StartRoundResultDTO> startRound)
        {
            _loadGame = loadGame ?? throw new ArgumentNullException(nameof(loadGame));
            _startRound = startRound ?? throw new ArgumentNullException(nameof(startRound));
        }

        public InitializeGameResultDTO Invoke(InitializeGameRequestDTO request)
        {
            LoadGameResultDTO loadResult = _loadGame.Invoke(new LoadGameRequestDTO(PersistenceReason.Startup));
            if (loadResult.Succeeded)
            {
                return new InitializeGameResultDTO(
                    loadResult.Status,
                    SessionOperationStatus.Success,
                    loadResult.Revision,
                    loadResult.RestoredVolume,
                    false,
                    string.Empty);
            }

            StartRoundResultDTO startResult = _startRound.Invoke(default);
            return new InitializeGameResultDTO(
                loadResult.Status,
                startResult.Status,
                startResult.Revision,
                0d,
                startResult.Succeeded,
                loadResult.ErrorMessage);
        }
    }
}
