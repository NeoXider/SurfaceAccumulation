namespace SurfaceTool.SurfaceAccumulation.DTO.Events
{
    /// <summary>Reports that accumulated material was cleared.</summary>
    public readonly struct SurfaceResetEventDTO
    {
        public SurfaceResetEventDTO(long revision)
        {
            Revision = revision;
        }

        public long Revision { get; }
    }
}
