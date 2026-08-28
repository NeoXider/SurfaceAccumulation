namespace SurfaceTool.GameSession.DTO.Results
{
    /// <summary>Returns revisions after restarting session and surface state.</summary>
    public readonly struct RestartGameResultDTO
    {
        public RestartGameResultDTO(
            SessionOperationStatus status,
            long sessionRevision,
            long surfaceRevision)
        {
            Status = status;
            SessionRevision = sessionRevision;
            SurfaceRevision = surfaceRevision;
        }

        public SessionOperationStatus Status { get; }
        public long SessionRevision { get; }
        public long SurfaceRevision { get; }
        public bool Succeeded => Status == SessionOperationStatus.Success;
    }
}
