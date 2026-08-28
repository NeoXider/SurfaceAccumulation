namespace SurfaceTool.SurfaceAccumulation.DTO.Results
{
    /// <summary>Returns the surface revision after a reset request.</summary>
    public readonly struct ResetSurfaceResultDTO
    {
        public ResetSurfaceResultDTO(SurfaceOperationStatus status, bool changed, long revision)
        {
            Status = status;
            Changed = changed;
            Revision = revision;
        }

        public SurfaceOperationStatus Status { get; }
        public bool Changed { get; }
        public long Revision { get; }
        public bool Succeeded => Status == SurfaceOperationStatus.Success;
    }
}
