namespace SurfaceTool.GameSession.DTO.Results
{
    /// <summary>Returns the authoritative restored revision and volume.</summary>
    public readonly struct LoadGameResultDTO
    {
        public LoadGameResultDTO(
            PersistenceStatus status,
            long revision,
            double restoredVolume,
            string errorMessage)
        {
            Status = status;
            Revision = revision;
            RestoredVolume = restoredVolume;
            ErrorMessage = errorMessage ?? string.Empty;
        }

        public PersistenceStatus Status { get; }
        public long Revision { get; }
        public double RestoredVolume { get; }
        public string ErrorMessage { get; }
        public bool Succeeded => Status == PersistenceStatus.Success;
    }
}
