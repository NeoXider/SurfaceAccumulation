namespace SurfaceTool.SurfaceAccumulation.DTO
{
    /// <summary>Describes the outcome of a surface action.</summary>
    public enum SurfaceOperationStatus
    {
        Success = 0,
        InvalidRequest = 1,
        IncompatibleSnapshot = 2,
    }
}
