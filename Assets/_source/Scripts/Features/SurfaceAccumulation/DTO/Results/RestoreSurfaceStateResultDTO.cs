namespace SurfaceTool.SurfaceAccumulation.DTO.Results
{
    /// <summary>Returns authoritative state recomputed while restoring a snapshot.</summary>
    public readonly struct RestoreSurfaceStateResultDTO
    {
        public RestoreSurfaceStateResultDTO(SurfaceOperationStatus status, long revision, double totalVolume)
        {
            Status = status;
            Revision = revision;
            TotalVolume = totalVolume;
        }

        public SurfaceOperationStatus Status { get; }
        public long Revision { get; }
        public double TotalVolume { get; }
        public bool Succeeded => Status == SurfaceOperationStatus.Success;
    }
}
