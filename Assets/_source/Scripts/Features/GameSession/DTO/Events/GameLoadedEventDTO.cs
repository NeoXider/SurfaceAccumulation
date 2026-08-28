namespace SurfaceTool.GameSession.DTO.Events
{
    /// <summary>Reports that both features were restored from one validated save.</summary>
    public readonly struct GameLoadedEventDTO
    {
        public GameLoadedEventDTO(PersistenceReason reason, long revision, double restoredVolume)
        {
            Reason = reason;
            Revision = revision;
            RestoredVolume = restoredVolume;
        }

        public PersistenceReason Reason { get; }
        public long Revision { get; }
        public double RestoredVolume { get; }
    }
}
