namespace SurfaceTool.GameSession.DTO.Requests
{
    /// <summary>Requests restoring aggregate state from the single save slot.</summary>
    public readonly struct LoadGameRequestDTO
    {
        public LoadGameRequestDTO(PersistenceReason reason)
        {
            Reason = reason;
        }

        public PersistenceReason Reason { get; }
    }
}
