namespace SurfaceTool.SurfaceAccumulation.DTO.Events
{
    /// <summary>Reports material added by a successful surface action.</summary>
    public readonly struct AccumulationAppliedEventDTO
    {
        public AccumulationAppliedEventDTO(double addedVolume, long revision)
        {
            AddedVolume = addedVolume;
            Revision = revision;
        }

        public double AddedVolume { get; }
        public long Revision { get; }
    }
}
