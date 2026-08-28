namespace SurfaceTool.GameSession.DTO.Results
{
    /// <summary>Returns the final score and revision of a completed round.</summary>
    public readonly struct CompleteRoundResultDTO
    {
        public CompleteRoundResultDTO(SessionOperationStatus status, double accumulatedVolume, long revision)
        {
            Status = status;
            AccumulatedVolume = accumulatedVolume;
            Revision = revision;
        }

        public SessionOperationStatus Status { get; }
        public double AccumulatedVolume { get; }
        public long Revision { get; }
        public bool Succeeded => Status == SessionOperationStatus.Success;
    }
}
