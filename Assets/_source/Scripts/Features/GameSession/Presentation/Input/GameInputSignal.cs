namespace SurfaceTool.GameSession.Presentation.Input
{
    /// <summary>Identifies one timestamped change produced by the Input System adapter.</summary>
    public enum GameInputSignal
    {
        MoveChanged = 0,
        AccumulateStarted = 1,
        AccumulateEnded = 2,
        RestartRequested = 3,
        SaveRequested = 4,
        LoadRequested = 5,
    }
}
