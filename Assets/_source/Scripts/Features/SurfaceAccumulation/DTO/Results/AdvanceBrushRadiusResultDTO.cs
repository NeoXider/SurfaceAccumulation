namespace SurfaceTool.SurfaceAccumulation.DTO.Results
{
    /// <summary>Returns the radius state after advancing its phase.</summary>
    public readonly struct AdvanceBrushRadiusResultDTO
    {
        public AdvanceBrushRadiusResultDTO(SurfaceOperationStatus status, float radius, double unwrappedPhase)
        {
            Status = status;
            Radius = radius;
            UnwrappedPhase = unwrappedPhase;
        }

        public SurfaceOperationStatus Status { get; }
        public float Radius { get; }
        public double UnwrappedPhase { get; }
        public bool Succeeded => Status == SurfaceOperationStatus.Success;
    }
}
