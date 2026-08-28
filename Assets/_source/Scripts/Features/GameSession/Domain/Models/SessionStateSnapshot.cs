namespace SurfaceTool.GameSession.Domain.Models
{
    /// <summary>Contains the non-derived state needed to restore a session model.</summary>
    public readonly struct SessionStateSnapshot
    {
        public SessionStateSnapshot(
            SessionRoundState roundState,
            double goalVolume,
            long revision)
        {
            RoundState = roundState;
            GoalVolume = goalVolume;
            Revision = revision;
        }

        public SessionRoundState RoundState { get; }
        public double GoalVolume { get; }
        public long Revision { get; }
    }
}
