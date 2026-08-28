namespace SurfaceTool.GameSession.Domain.Models
{
    /// <summary>Represents the lifecycle of a session round without depending on transport DTOs.</summary>
    public enum SessionRoundState
    {
        Idle = 0,
        Running = 1,
        Completed = 2,
    }
}
