namespace SurfaceTool.GameSession.UseCases.Ports
{
    /// <summary>Provides a testable timestamp for persistence metadata.</summary>
    public interface IGameClock
    {
        long UnixTimestampSeconds { get; }
    }
}
