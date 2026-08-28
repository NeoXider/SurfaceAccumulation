namespace SurfaceTool.GameSession.DTO.Results
{
    /// <summary>Returns the state established by starting a round.</summary>
    public readonly struct StartRoundResultDTO
    {
        public StartRoundResultDTO(SessionOperationStatus status, long revision)
        {
            Status = status;
            Revision = revision;
        }

        public SessionOperationStatus Status { get; }
        public long Revision { get; }
        public bool Succeeded => Status == SessionOperationStatus.Success;
    }
}
