namespace SurfaceTool.SurfaceAccumulation.Domain.ValueObjects
{
    /// <summary>
    /// Describes one completed surface mutation batch without copying the height field.
    /// </summary>
    public readonly struct SurfaceChange
    {
        /// <summary>Creates a completed surface change.</summary>
        public SurfaceChange(
            SurfaceChangeKind kind,
            long revision,
            DirtyGridRegion dirtyRegion,
            double volumeDelta,
            double totalVolume)
        {
            Kind = kind;
            Revision = revision;
            DirtyRegion = dirtyRegion;
            VolumeDelta = volumeDelta;
            TotalVolume = totalVolume;
        }

        /// <summary>Gets the mutation kind.</summary>
        public SurfaceChangeKind Kind { get; }

        /// <summary>Gets the surface revision after the batch.</summary>
        public long Revision { get; }

        /// <summary>Gets the inclusive bounds of all samples changed by the batch.</summary>
        public DirtyGridRegion DirtyRegion { get; }

        /// <summary>Gets the signed volume difference produced by the batch.</summary>
        public double VolumeDelta { get; }

        /// <summary>Gets the authoritative total volume after the batch.</summary>
        public double TotalVolume { get; }
    }
}
