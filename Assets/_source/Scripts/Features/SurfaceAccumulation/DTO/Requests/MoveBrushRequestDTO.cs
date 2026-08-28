using UnityEngine;

namespace SurfaceTool.SurfaceAccumulation.DTO.Requests
{
    /// <summary>Requests one fixed-step movement of the accumulation brush.</summary>
    public readonly struct MoveBrushRequestDTO
    {
        public MoveBrushRequestDTO(Vector2 direction, float deltaTime)
        {
            Direction = direction;
            DeltaTime = deltaTime;
        }

        public Vector2 Direction { get; }
        public float DeltaTime { get; }
    }
}
