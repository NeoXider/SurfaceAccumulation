using System;
using SurfaceTool.GameSession.UseCases.Ports;

namespace SurfaceTool.GameSession.Infrastructure.Persistence
{
    /// <summary>Provides UTC Unix time for persistence metadata.</summary>
    public sealed class UtcGameClock : IGameClock
    {
        public long UnixTimestampSeconds => DateTimeOffset.UtcNow.ToUnixTimeSeconds();
    }
}
