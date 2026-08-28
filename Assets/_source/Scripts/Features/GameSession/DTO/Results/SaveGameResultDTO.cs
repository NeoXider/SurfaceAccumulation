namespace SurfaceTool.GameSession.DTO.Results
{
    /// <summary>Returns the result of writing the single save slot.</summary>
    public readonly struct SaveGameResultDTO
    {
        public SaveGameResultDTO(PersistenceStatus status, long revision, string errorMessage)
        {
            Status = status;
            Revision = revision;
            ErrorMessage = errorMessage ?? string.Empty;
        }

        public PersistenceStatus Status { get; }
        public long Revision { get; }
        public string ErrorMessage { get; }
        public bool Succeeded => Status == PersistenceStatus.Success;
    }
}
