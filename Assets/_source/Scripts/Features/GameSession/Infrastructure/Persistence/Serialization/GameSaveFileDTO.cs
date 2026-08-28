using System;

namespace SurfaceTool.GameSession.Infrastructure.Persistence.Serialization
{
    [Serializable]
    internal sealed class GameSaveFileDTO
    {
        public int schemaVersion;
        public long unixTimestampSeconds;
        public SurfaceSaveFileDTO surface;
        public GameSessionSaveFileDTO session;
    }
}
