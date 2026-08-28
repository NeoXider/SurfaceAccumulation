namespace SurfaceTool.GameSession.DTO.Results
{
    /// <summary>Returns session progress after recording a surface-volume delta.</summary>
    public readonly struct RecordAccumulatedVolumeResultDTO
    {
        public RecordAccumulatedVolumeResultDTO(
            SessionOperationStatus status,
            double totalVolume,
            bool goalReached,
            long revision)
        {
            Status = status;
            TotalVolume = totalVolume;
            GoalReached = goalReached;
            Revision = revision;
        }

        public SessionOperationStatus Status { get; }
        public double TotalVolume { get; }
        public bool GoalReached { get; }
        public long Revision { get; }
        public bool Succeeded => Status == SessionOperationStatus.Success;
    }
}
