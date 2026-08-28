using System;

namespace SurfaceTool.GameSession.Infrastructure.Persistence.Serialization
{
    [Serializable]
    internal sealed class GameSessionSaveFileDTO
    {
        public int roundState;
        public double goalVolume;
        public long revision;
    }
}
