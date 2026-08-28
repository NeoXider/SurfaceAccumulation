using System;
using UnityEngine;

namespace SurfaceTool.SurfaceAccumulation.Domain.ValueObjects
{
    /// <summary>
    /// Describes the immutable XZ sampling grid used by the surface height field.
    /// </summary>
    public readonly struct GridDefinition : IEquatable<GridDefinition>
    {
        /// <summary>
        /// Creates a vertex grid whose samples include both ends of the supplied world-space size.
        /// </summary>
        /// <param name="width">Number of samples along the world X axis.</param>
        /// <param name="depth">Number of samples along the world Z axis.</param>
        /// <param name="origin">World-space XZ coordinate of sample (0, 0).</param>
        /// <param name="size">World-space size from the first sample to the last sample.</param>
        /// <param name="maxHeight">Maximum height that any sample may hold.</param>
        public GridDefinition(int width, int depth, Vector2 origin, Vector2 size, float maxHeight)
        {
            if (width < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(width), "A grid must have at least two X samples.");
            }

            if (depth < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(depth), "A grid must have at least two Z samples.");
            }

            ValidateFinite(origin.x, nameof(origin));
            ValidateFinite(origin.y, nameof(origin));
            ValidatePositiveFinite(size.x, nameof(size));
            ValidatePositiveFinite(size.y, nameof(size));
            ValidatePositiveFinite(maxHeight, nameof(maxHeight));

            Width = width;
            Depth = depth;
            Origin = origin;
            Size = size;
            MaxHeight = maxHeight;
        }

        /// <summary>Gets the number of samples along world X.</summary>
        public int Width { get; }

        /// <summary>Gets the number of samples along world Z.</summary>
        public int Depth { get; }

        /// <summary>Gets the world-space XZ coordinate of sample (0, 0).</summary>
        public Vector2 Origin { get; }

        /// <summary>Gets the world-space size covered by the grid.</summary>
        public Vector2 Size { get; }

        /// <summary>Gets the maximum supported surface height.</summary>
        public float MaxHeight { get; }

        /// <summary>Gets whether this value was created with valid grid dimensions and finite ranges.</summary>
        public bool IsValid => Width >= 2
            && Depth >= 2
            && IsPositiveFinite(Size.x)
            && IsPositiveFinite(Size.y)
            && IsPositiveFinite(MaxHeight)
            && IsFinite(Origin.x)
            && IsFinite(Origin.y);

        /// <summary>Gets the distance between adjacent X samples.</summary>
        public float CellSizeX => Size.x / (Width - 1);

        /// <summary>Gets the distance between adjacent Z samples.</summary>
        public float CellSizeZ => Size.y / (Depth - 1);

        /// <summary>Gets the smaller sample spacing used by conservative sweep subdivision.</summary>
        public float MinimumCellSize => Mathf.Min(CellSizeX, CellSizeZ);

        /// <summary>Gets the area represented by an interior sample before quadrature weighting.</summary>
        public double CellArea => (double)CellSizeX * CellSizeZ;

        /// <summary>Gets the total number of height samples.</summary>
        public int SampleCount => checked(Width * Depth);

        /// <summary>Returns the row-major index of a sample.</summary>
        public int GetIndex(int x, int z)
        {
            ValidateCoordinates(x, z);
            return (z * Width) + x;
        }

        /// <summary>Returns the world-space XZ coordinate of a sample.</summary>
        public Vector2 GetWorldPosition(int x, int z)
        {
            ValidateCoordinates(x, z);
            return new Vector2(Origin.x + (x * CellSizeX), Origin.y + (z * CellSizeZ));
        }

        /// <summary>Clamps a world-space XZ coordinate to the grid bounds.</summary>
        public Vector2 ClampPosition(Vector2 position)
        {
            return new Vector2(
                Mathf.Clamp(position.x, Origin.x, Origin.x + Size.x),
                Mathf.Clamp(position.y, Origin.y, Origin.y + Size.y));
        }

        /// <summary>Returns the trapezoidal quadrature weight for a vertex sample.</summary>
        public double GetQuadratureWeight(int x, int z)
        {
            ValidateCoordinates(x, z);
            var xWeight = x == 0 || x == Width - 1 ? 0.5d : 1d;
            var zWeight = z == 0 || z == Depth - 1 ? 0.5d : 1d;
            return xWeight * zWeight;
        }

        /// <inheritdoc />
        public bool Equals(GridDefinition other)
        {
            return Width == other.Width
                && Depth == other.Depth
                && Origin.Equals(other.Origin)
                && Size.Equals(other.Size)
                && MaxHeight.Equals(other.MaxHeight);
        }

        /// <inheritdoc />
        public override bool Equals(object obj)
        {
            return obj is GridDefinition other && Equals(other);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            unchecked
            {
                var hash = Width;
                hash = (hash * 397) ^ Depth;
                hash = (hash * 397) ^ Origin.GetHashCode();
                hash = (hash * 397) ^ Size.GetHashCode();
                hash = (hash * 397) ^ MaxHeight.GetHashCode();
                return hash;
            }
        }

        private void ValidateCoordinates(int x, int z)
        {
            if ((uint)x >= (uint)Width)
            {
                throw new ArgumentOutOfRangeException(nameof(x));
            }

            if ((uint)z >= (uint)Depth)
            {
                throw new ArgumentOutOfRangeException(nameof(z));
            }
        }

        private static void ValidatePositiveFinite(float value, string parameterName)
        {
            ValidateFinite(value, parameterName);
            if (value <= 0f)
            {
                throw new ArgumentOutOfRangeException(parameterName, "Value must be greater than zero.");
            }
        }

        private static void ValidateFinite(float value, string parameterName)
        {
            if (!IsFinite(value))
            {
                throw new ArgumentOutOfRangeException(parameterName, "Value must be finite.");
            }
        }

        private static bool IsPositiveFinite(float value)
        {
            return value > 0f && IsFinite(value);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
