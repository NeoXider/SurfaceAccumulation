namespace SurfaceTool.GameSession.DTO.Results
{
    /// <summary>Describes how the playable startup state was established.</summary>
    public readonly struct InitializeGameResultDTO
    {
        public InitializeGameResultDTO(
            PersistenceStatus loadStatus,
            SessionOperationStatus sessionStatus,
            long revision,
            double restoredVolume,
            bool startedCleanRound,
            string errorMessage)
        {
            LoadStatus = loadStatus;
            SessionStatus = sessionStatus;
            Revision = revision;
            RestoredVolume = restoredVolume;
            StartedCleanRound = startedCleanRound;
            ErrorMessage = errorMessage ?? string.Empty;
        }

        public PersistenceStatus LoadStatus { get; }
        public SessionOperationStatus SessionStatus { get; }
        public long Revision { get; }
        public double RestoredVolume { get; }
        public bool StartedCleanRound { get; }
        public string ErrorMessage { get; }
        public bool Succeeded => SessionStatus == SessionOperationStatus.Success;
    }
}
