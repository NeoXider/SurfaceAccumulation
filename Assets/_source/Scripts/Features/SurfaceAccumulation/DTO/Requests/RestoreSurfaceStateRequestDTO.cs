using SurfaceTool.SurfaceAccumulation.DTO.Snapshots;

namespace SurfaceTool.SurfaceAccumulation.DTO.Requests
{
    /// <summary>Requests validation and atomic restoration of a surface snapshot.</summary>
    public readonly struct RestoreSurfaceStateRequestDTO
    {
        public RestoreSurfaceStateRequestDTO(SurfaceStateSnapshotDTO snapshot)
        {
            Snapshot = snapshot;
        }

        public SurfaceStateSnapshotDTO Snapshot { get; }
    }
}
