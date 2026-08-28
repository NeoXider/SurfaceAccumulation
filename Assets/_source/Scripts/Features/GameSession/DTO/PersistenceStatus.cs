namespace SurfaceTool.GameSession.DTO
{
    /// <summary>Describes the externally visible outcome of a persistence operation.</summary>
    public enum PersistenceStatus
    {
        Success = 0,
        NotFound = 1,
        InvalidData = 2,
        IncompatibleData = 3,
        IoError = 4,
        Cancelled = 5,
    }
}
