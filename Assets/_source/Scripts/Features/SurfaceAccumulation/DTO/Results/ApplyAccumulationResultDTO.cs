namespace SurfaceTool.SurfaceAccumulation.DTO.Results
{
    /// <summary>Returns the aggregate effect of one swept accumulation interval.</summary>
    public readonly struct ApplyAccumulationResultDTO
    {
        public ApplyAccumulationResultDTO(
            SurfaceOperationStatus status,
            bool changed,
            double addedVolume,
            long revision)
        {
            Status = status;
            Changed = changed;
            AddedVolume = addedVolume;
            Revision = revision;
        }

        public SurfaceOperationStatus Status { get; }
        public bool Changed { get; }
        public double AddedVolume { get; }
        public long Revision { get; }
        public bool Succeeded => Status == SurfaceOperationStatus.Success;
    }
}
