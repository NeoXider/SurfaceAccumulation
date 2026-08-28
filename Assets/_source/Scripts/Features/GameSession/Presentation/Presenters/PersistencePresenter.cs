using System;
using MessagePipe;
using SurfaceTool.GameSession.DTO;
using SurfaceTool.GameSession.DTO.Requests;
using SurfaceTool.GameSession.DTO.Results;

namespace SurfaceTool.GameSession.Presentation.Presenters
{
    /// <summary>Owns the explicit lifecycle boundaries of the deliberately synchronous save slot.</summary>
    public sealed class PersistencePresenter
    {
        private readonly IRequestHandler<LoadGameRequestDTO, LoadGameResultDTO> _loadGame;
        private readonly IRequestHandler<SaveGameRequestDTO, SaveGameResultDTO> _saveGame;
        private readonly IRequestHandler<InitializeGameRequestDTO, InitializeGameResultDTO> _initializeGame;
        private bool _isInitialized;
        private InitializeGameResultDTO _initializationResult;

        public PersistencePresenter(
            IRequestHandler<InitializeGameRequestDTO, InitializeGameResultDTO> initializeGame,
            IRequestHandler<LoadGameRequestDTO, LoadGameResultDTO> loadGame,
            IRequestHandler<SaveGameRequestDTO, SaveGameResultDTO> saveGame)
        {
            _initializeGame = initializeGame ?? throw new ArgumentNullException(nameof(initializeGame));
            _loadGame = loadGame ?? throw new ArgumentNullException(nameof(loadGame));
            _saveGame = saveGame ?? throw new ArgumentNullException(nameof(saveGame));
        }

        /// <summary>Loads once at startup and starts a clean round when no valid save can be restored.</summary>
        public InitializeGameResultDTO Initialize()
        {
            if (_isInitialized)
            {
                return _initializationResult;
            }

            InitializeGameResultDTO result = _initializeGame.Invoke(default);
            _initializationResult = result;
            _isInitialized = true;
            return _initializationResult;
        }

        public LoadGameResultDTO Load(PersistenceReason reason)
        {
            return _loadGame.Invoke(new LoadGameRequestDTO(reason));
        }

        public SaveGameResultDTO Save(PersistenceReason reason)
        {
            return _saveGame.Invoke(new SaveGameRequestDTO(reason));
        }

        public void OnApplicationQuit()
        {
            Save(PersistenceReason.ApplicationQuit);
        }
    }
}
