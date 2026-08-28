namespace SurfaceTool.GameSession.DTO.Requests
{
    /// <summary>Requests writing the current aggregate state to the single save slot.</summary>
    public readonly struct SaveGameRequestDTO
    {
        public SaveGameRequestDTO(PersistenceReason reason)
        {
            Reason = reason;
        }

        public PersistenceReason Reason { get; }
    }
}
