namespace SurfaceTool.GameSession.DTO.Events
{
    /// <summary>Reports that the round goal was completed.</summary>
    public readonly struct RoundCompletedEventDTO
    {
        public RoundCompletedEventDTO(double accumulatedVolume, long revision)
        {
            AccumulatedVolume = accumulatedVolume;
            Revision = revision;
        }

        public double AccumulatedVolume { get; }
        public long Revision { get; }
    }
}
