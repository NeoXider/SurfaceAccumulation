using SurfaceTool.GameSession.DTO;

namespace SurfaceTool.GameSession.UseCases.Persistence
{
    /// <summary>Returns repository data without exposing serializer or file-system details.</summary>
    public readonly struct GameSaveReadResult
    {
        public GameSaveReadResult(PersistenceStatus status, GameSaveData data, string errorMessage)
        {
            Status = status;
            Data = data;
            ErrorMessage = errorMessage ?? string.Empty;
        }

        public PersistenceStatus Status { get; }
        public GameSaveData Data { get; }
        public string ErrorMessage { get; }
        public bool Succeeded => Status == PersistenceStatus.Success;
    }
}
