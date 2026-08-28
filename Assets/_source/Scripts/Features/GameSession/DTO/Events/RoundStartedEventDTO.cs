namespace SurfaceTool.GameSession.DTO.Events
{
    /// <summary>Reports that a round entered the running state.</summary>
    public readonly struct RoundStartedEventDTO
    {
        public RoundStartedEventDTO(long revision)
        {
            Revision = revision;
        }

        public long Revision { get; }
    }
}
