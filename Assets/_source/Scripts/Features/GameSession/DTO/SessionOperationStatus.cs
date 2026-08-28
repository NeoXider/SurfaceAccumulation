namespace SurfaceTool.GameSession.DTO
{
    /// <summary>Describes the outcome of a game-session action.</summary>
    public enum SessionOperationStatus
    {
        Success = 0,
        InvalidRequest = 1,
        InvalidState = 2,
        NoChange = 3,
    }
}
