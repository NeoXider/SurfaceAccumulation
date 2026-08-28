using SurfaceTool.GameSession.DTO;

namespace SurfaceTool.GameSession.UseCases.Persistence
{
    /// <summary>Returns a repository write outcome without exposing an exception.</summary>
    public readonly struct GameSaveWriteResult
    {
        public GameSaveWriteResult(PersistenceStatus status, string errorMessage)
        {
            Status = status;
            ErrorMessage = errorMessage ?? string.Empty;
        }

        public PersistenceStatus Status { get; }
        public string ErrorMessage { get; }
        public bool Succeeded => Status == PersistenceStatus.Success;
    }
}
