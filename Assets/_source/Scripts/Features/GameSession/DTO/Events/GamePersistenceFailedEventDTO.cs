namespace SurfaceTool.GameSession.DTO.Events
{
    /// <summary>Reports a non-successful save or load boundary without exposing an exception.</summary>
    public readonly struct GamePersistenceFailedEventDTO
    {
        public GamePersistenceFailedEventDTO(
            PersistenceReason reason,
            PersistenceStatus status,
            string errorMessage)
        {
            Reason = reason;
            Status = status;
            ErrorMessage = errorMessage ?? string.Empty;
        }

        public PersistenceReason Reason { get; }
        public PersistenceStatus Status { get; }
        public string ErrorMessage { get; }
    }
}
