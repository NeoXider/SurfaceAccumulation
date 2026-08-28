namespace SurfaceTool.GameSession.DTO
{
    /// <summary>Identifies the boundary that initiated a save or load operation.</summary>
    public enum PersistenceReason
    {
        Startup = 0,
        Manual = 1,
        ApplicationQuit = 2,
    }
}
