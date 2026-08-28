using UnityEngine;

namespace SurfaceTool.SurfaceAccumulation.Domain.ValueObjects
{
    /// <summary>Captures the brush position and unwrapped radius phase at one fixed-step boundary.</summary>
    public readonly struct BrushPose
    {
        /// <summary>Creates a sweep pose.</summary>
        public BrushPose(Vector2 position, double unwrappedPhase)
        {
            Position = position;
            UnwrappedPhase = unwrappedPhase;
        }

        /// <summary>Gets the world-space XZ position.</summary>
        public Vector2 Position { get; }

        /// <summary>Gets the unwrapped phase in cycles.</summary>
        public double UnwrappedPhase { get; }
    }
}
