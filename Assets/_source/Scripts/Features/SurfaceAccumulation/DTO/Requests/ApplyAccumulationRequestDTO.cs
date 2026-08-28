namespace SurfaceTool.SurfaceAccumulation.DTO.Requests
{
    /// <summary>Requests one swept accumulation interval.</summary>
    public readonly struct ApplyAccumulationRequestDTO
    {
        public ApplyAccumulationRequestDTO(float deltaTime)
        {
            DeltaTime = deltaTime;
        }

        public float DeltaTime { get; }
    }
}
