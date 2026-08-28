using System;

namespace SurfaceTool.SurfaceAccumulation.Domain.ValueObjects
{
    /// <summary>
    /// Identifies an inclusive rectangular range of changed grid samples.
    /// </summary>
    public readonly struct DirtyGridRegion : IEquatable<DirtyGridRegion>
    {
        private readonly bool _hasValue;

        /// <summary>Creates a non-empty inclusive sample range.</summary>
        public DirtyGridRegion(int minX, int minZ, int maxX, int maxZ)
        {
            if (minX < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(minX));
            }

            if (minZ < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(minZ));
            }

            if (maxX < minX)
            {
                throw new ArgumentOutOfRangeException(nameof(maxX));
            }

            if (maxZ < minZ)
            {
                throw new ArgumentOutOfRangeException(nameof(maxZ));
            }

            MinX = minX;
            MinZ = minZ;
            MaxX = maxX;
            MaxZ = maxZ;
            _hasValue = true;
        }

        /// <summary>Gets an empty region.</summary>
        public static DirtyGridRegion Empty => default;

        /// <summary>Gets whether this region contains no samples.</summary>
        public bool IsEmpty => !_hasValue;

        /// <summary>Gets the inclusive minimum X sample index.</summary>
        public int MinX { get; }

        /// <summary>Gets the inclusive minimum Z sample index.</summary>
        public int MinZ { get; }

        /// <summary>Gets the inclusive maximum X sample index.</summary>
        public int MaxX { get; }

        /// <summary>Gets the inclusive maximum Z sample index.</summary>
        public int MaxZ { get; }

        /// <summary>Gets the number of covered X samples.</summary>
        public int Width => IsEmpty ? 0 : MaxX - MinX + 1;

        /// <summary>Gets the number of covered Z samples.</summary>
        public int Depth => IsEmpty ? 0 : MaxZ - MinZ + 1;

        /// <summary>Creates a region that covers the entire grid.</summary>
        public static DirtyGridRegion Full(GridDefinition grid)
        {
            return new DirtyGridRegion(0, 0, grid.Width - 1, grid.Depth - 1);
        }

        /// <summary>Returns a region expanded to include one sample.</summary>
        public DirtyGridRegion Include(int x, int z)
        {
            if (x < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(x));
            }

            if (z < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(z));
            }

            if (IsEmpty)
            {
                return new DirtyGridRegion(x, z, x, z);
            }

            return new DirtyGridRegion(
                Math.Min(MinX, x),
                Math.Min(MinZ, z),
                Math.Max(MaxX, x),
                Math.Max(MaxZ, z));
        }

        /// <summary>Returns the union of this region and another region.</summary>
        public DirtyGridRegion Union(DirtyGridRegion other)
        {
            if (IsEmpty)
            {
                return other;
            }

            if (other.IsEmpty)
            {
                return this;
            }

            return new DirtyGridRegion(
                Math.Min(MinX, other.MinX),
                Math.Min(MinZ, other.MinZ),
                Math.Max(MaxX, other.MaxX),
                Math.Max(MaxZ, other.MaxZ));
        }

        /// <inheritdoc />
        public bool Equals(DirtyGridRegion other)
        {
            if (IsEmpty || other.IsEmpty)
            {
                return IsEmpty == other.IsEmpty;
            }

            return MinX == other.MinX
                && MinZ == other.MinZ
                && MaxX == other.MaxX
                && MaxZ == other.MaxZ;
        }

        /// <inheritdoc />
        public override bool Equals(object obj)
        {
            return obj is DirtyGridRegion other && Equals(other);
        }

        /// <inheritdoc />
        public override int GetHashCode()
        {
            unchecked
            {
                if (IsEmpty)
                {
                    return 0;
                }

                var hash = MinX;
                hash = (hash * 397) ^ MinZ;
                hash = (hash * 397) ^ MaxX;
                hash = (hash * 397) ^ MaxZ;
                return hash;
            }
        }
    }
}
