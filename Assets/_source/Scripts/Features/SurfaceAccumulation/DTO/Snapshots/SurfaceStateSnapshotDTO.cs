using System;
using UnityEngine;

namespace SurfaceTool.SurfaceAccumulation.DTO.Snapshots
{
    /// <summary>
    /// Owns a defensive copy of the persistent surface state. It is intended for rare save/load boundaries.
    /// </summary>
    public readonly struct SurfaceStateSnapshotDTO
    {
        private readonly float[] _heights;

        public SurfaceStateSnapshotDTO(
            int width,
            int height,
            Vector2 worldSize,
            Vector2 gridOrigin,
            float maxHeight,
            float[] heights,
            Vector2 brushPosition,
            double brushRadiusPhase,
            long surfaceRevision,
            int configurationVersion = 1)
        {
            Width = width;
            Height = height;
            WorldSize = worldSize;
            GridOrigin = gridOrigin;
            MaxHeight = maxHeight;
            _heights = heights == null ? Array.Empty<float>() : (float[])heights.Clone();
            BrushPosition = brushPosition;
            BrushRadiusPhase = brushRadiusPhase;
            SurfaceRevision = surfaceRevision;
            ConfigurationVersion = configurationVersion;
        }

        public int Width { get; }
        public int Height { get; }
        public Vector2 WorldSize { get; }
        public Vector2 GridOrigin { get; }
        public float MaxHeight { get; }
        public Vector2 BrushPosition { get; }
        public double BrushRadiusPhase { get; }
        public long SurfaceRevision { get; }
        public int ConfigurationVersion { get; }
        public int HeightCount => _heights?.Length ?? 0;

        public float GetHeight(int index)
        {
            if (_heights == null)
            {
                throw new InvalidOperationException("The snapshot is not initialized.");
            }

            return _heights[index];
        }

        /// <summary>Creates a caller-owned copy for a persistence serializer.</summary>
        public float[] CopyHeights()
        {
            return _heights == null ? Array.Empty<float>() : (float[])_heights.Clone();
        }

        /// <summary>Copies heights into a preallocated destination without exposing snapshot ownership.</summary>
        public void CopyHeightsTo(float[] destination)
        {
            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            if (destination.Length < HeightCount)
            {
                throw new ArgumentException("The destination is smaller than the snapshot height map.", nameof(destination));
            }

            if (HeightCount > 0)
            {
                Array.Copy(_heights, destination, HeightCount);
            }
        }
    }
}
