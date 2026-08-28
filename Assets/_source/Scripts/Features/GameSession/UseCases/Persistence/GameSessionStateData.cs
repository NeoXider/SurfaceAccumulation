using SurfaceTool.GameSession.DTO;

namespace SurfaceTool.GameSession.UseCases.Persistence
{
    /// <summary>Contains the minimal non-derived session state written to persistence.</summary>
    public readonly struct GameSessionStateData
    {
        public GameSessionStateData(RoundState roundState, double goalVolume, long revision)
        {
            RoundState = roundState;
            GoalVolume = goalVolume;
            Revision = revision;
        }

        public RoundState RoundState { get; }
        public double GoalVolume { get; }
        public long Revision { get; }
    }
}
