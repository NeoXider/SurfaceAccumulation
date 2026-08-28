using UnityEngine;

namespace SurfaceTool.SurfaceAccumulation.DTO.Results
{
    /// <summary>Returns the brush position after a movement request.</summary>
    public readonly struct MoveBrushResultDTO
    {
        public MoveBrushResultDTO(SurfaceOperationStatus status, Vector2 position)
        {
            Status = status;
            Position = position;
        }

        public SurfaceOperationStatus Status { get; }
        public Vector2 Position { get; }
        public bool Succeeded => Status == SurfaceOperationStatus.Success;
    }
}
