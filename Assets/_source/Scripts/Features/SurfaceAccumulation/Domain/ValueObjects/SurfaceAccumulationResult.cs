namespace SurfaceTool.SurfaceAccumulation.Domain.ValueObjects
{
    /// <summary>Reports the outcome of one swept accumulation batch.</summary>
    public readonly struct SurfaceAccumulationResult
    {
        /// <summary>Creates an accumulation result.</summary>
        public SurfaceAccumulationResult(
            bool changed,
            double addedVolume,
            long revision,
            DirtyGridRegion dirtyRegion,
            int sampleCount)
        {
            Changed = changed;
            AddedVolume = addedVolume;
            Revision = revision;
            DirtyRegion = dirtyRegion;
            SampleCount = sampleCount;
        }

        /// <summary>Gets whether at least one height sample increased.</summary>
        public bool Changed { get; }

        /// <summary>Gets the volume added by this batch.</summary>
        public double AddedVolume { get; }

        /// <summary>Gets the surface revision after the batch.</summary>
        public long Revision { get; }

        /// <summary>Gets the bounds of samples changed by the batch.</summary>
        public DirtyGridRegion DirtyRegion { get; }

        /// <summary>Gets the number of midpoint stamps evaluated.</summary>
        public int SampleCount { get; }
    }
}
