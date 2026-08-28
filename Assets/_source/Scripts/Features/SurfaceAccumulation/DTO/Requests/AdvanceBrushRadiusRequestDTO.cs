namespace SurfaceTool.SurfaceAccumulation.DTO.Requests
{
    /// <summary>Requests one fixed-step advance of the radius phase.</summary>
    public readonly struct AdvanceBrushRadiusRequestDTO
    {
        public AdvanceBrushRadiusRequestDTO(float deltaTime)
        {
            DeltaTime = deltaTime;
        }

        public float DeltaTime { get; }
    }
}
