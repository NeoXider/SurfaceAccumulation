namespace SurfaceTool.GameSession.DTO.Events
{
    /// <summary>Reports that the aggregate save file was successfully replaced.</summary>
    public readonly struct GameSavedEventDTO
    {
        public GameSavedEventDTO(PersistenceReason reason, long revision)
        {
            Reason = reason;
            Revision = revision;
        }

        public PersistenceReason Reason { get; }
        public long Revision { get; }
    }
}
