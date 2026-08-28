namespace SurfaceTool.GameSession.DTO.Requests
{
    /// <summary>Requests adding an authoritative surface-volume delta to session progress.</summary>
    public readonly struct RecordAccumulatedVolumeRequestDTO
    {
        public RecordAccumulatedVolumeRequestDTO(double addedVolume)
        {
            AddedVolume = addedVolume;
        }

        public double AddedVolume { get; }
    }
}
