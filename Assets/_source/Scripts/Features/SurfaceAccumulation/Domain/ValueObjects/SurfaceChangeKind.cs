namespace SurfaceTool.SurfaceAccumulation.Domain.ValueObjects
{
    /// <summary>Describes why a surface batch changed.</summary>
    public enum SurfaceChangeKind
    {
        Accumulated = 0,
        Reset = 1,
        Restored = 2,
    }
}
