using SurfaceTool.SurfaceAccumulation.DTO.Snapshots;

namespace SurfaceTool.GameSession.UseCases.Persistence
{
    /// <summary>Represents a serializer-independent aggregate save owned by the use-case boundary.</summary>
    public readonly struct GameSaveData
    {
        public const int CurrentSchemaVersion = 1;

        public GameSaveData(
            int schemaVersion,
            long unixTimestampSeconds,
            SurfaceStateSnapshotDTO surface,
            GameSessionStateData session)
        {
            SchemaVersion = schemaVersion;
            UnixTimestampSeconds = unixTimestampSeconds;
            Surface = surface;
            Session = session;
        }

        public int SchemaVersion { get; }
        public long UnixTimestampSeconds { get; }
        public SurfaceStateSnapshotDTO Surface { get; }
        public GameSessionStateData Session { get; }
    }
}
