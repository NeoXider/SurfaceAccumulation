using System;
using R3;
using SurfaceTool.SurfaceAccumulation.Domain.ValueObjects;

namespace SurfaceTool.SurfaceAccumulation.Domain.Models
{
    /// <summary>
    /// Owns the authoritative surface height field and publishes one notification per completed batch.
    /// </summary>
    public sealed class HeightfieldModel : IDisposable
    {
        private readonly float[] _heights;
        private readonly Subject<SurfaceChange> _changes = new Subject<SurfaceChange>();
        private bool _isDisposed;

        /// <summary>Creates an empty height field for the supplied grid.</summary>
        public HeightfieldModel(GridDefinition grid)
        {
            if (!grid.IsValid)
            {
                throw new ArgumentException("The grid definition is not initialized.", nameof(grid));
            }

            Grid = grid;
            _heights = new float[grid.SampleCount];
        }

        /// <summary>Gets the immutable grid description.</summary>
        public GridDefinition Grid { get; }

        /// <summary>Gets the revision, which advances only after an actual height change.</summary>
        public long Revision { get; private set; }

        /// <summary>Gets the authoritative volume computed with vertex quadrature weights.</summary>
        public double TotalVolume { get; private set; }

        /// <summary>Gets a batch stream that never exposes the mutable height buffer.</summary>
        public Observable<SurfaceChange> Changes => _changes;

        /// <summary>Gets an allocation-free read-only view of all row-major heights.</summary>
        public ReadOnlySpan<float> Heights => _heights;

        /// <summary>Gets one height by grid coordinate.</summary>
        public float GetHeight(int x, int z)
        {
            return _heights[Grid.GetIndex(x, z)];
        }

        /// <summary>Copies all row-major heights to a caller-owned destination.</summary>
        public void CopyHeightsTo(Span<float> destination)
        {
            if (destination.Length < _heights.Length)
            {
                throw new ArgumentException("The destination is smaller than the height field.", nameof(destination));
            }

            _heights.AsSpan().CopyTo(destination);
        }

        /// <summary>Clears all accumulated material and publishes one full-grid batch when needed.</summary>
        public bool Reset()
        {
            ThrowIfDisposed();
            if (TotalVolume <= 0d)
            {
                return false;
            }

            var volumeDelta = -TotalVolume;
            Array.Clear(_heights, 0, _heights.Length);
            TotalVolume = 0d;
            CommitBatch(SurfaceChangeKind.Reset, DirtyGridRegion.Full(Grid), volumeDelta);
            return true;
        }

        /// <summary>
        /// Validates and restores caller-owned height data, then publishes one full-grid batch when it differs.
        /// </summary>
        public bool Restore(ReadOnlySpan<float> heights)
        {
            return RestoreCore(heights, null);
        }

        /// <summary>Restores persisted heights and their exact revision for load or rollback boundaries.</summary>
        public bool RestoreSnapshot(ReadOnlySpan<float> heights, long restoredRevision)
        {
            if (restoredRevision < 0L || restoredRevision > long.MaxValue - 2L)
            {
                throw new ArgumentOutOfRangeException(nameof(restoredRevision));
            }

            return RestoreCore(heights, restoredRevision);
        }

        private bool RestoreCore(ReadOnlySpan<float> heights, long? restoredRevision)
        {
            ThrowIfDisposed();
            if (heights.Length != _heights.Length)
            {
                throw new ArgumentException("The source dimensions do not match the grid.", nameof(heights));
            }

            var differs = false;
            for (var index = 0; index < heights.Length; index++)
            {
                var height = heights[index];
                if (float.IsNaN(height) || float.IsInfinity(height) || height < 0f || height > Grid.MaxHeight)
                {
                    throw new ArgumentOutOfRangeException(nameof(heights), "Every height must be finite and within the grid height range.");
                }

                differs |= !_heights[index].Equals(height);
            }

            bool revisionDiffers = restoredRevision.HasValue && Revision != restoredRevision.Value;
            if (!differs && !revisionDiffers)
            {
                return false;
            }

            var previousVolume = TotalVolume;
            if (differs)
            {
                heights.CopyTo(_heights);
                TotalVolume = RecomputeTotalVolume();
            }

            double volumeDelta = TotalVolume - previousVolume;
            if (restoredRevision.HasValue)
            {
                Revision = restoredRevision.Value;
                _changes.OnNext(new SurfaceChange(
                    SurfaceChangeKind.Restored,
                    Revision,
                    DirtyGridRegion.Full(Grid),
                    volumeDelta,
                    TotalVolume));
            }
            else
            {
                CommitBatch(
                    SurfaceChangeKind.Restored,
                    DirtyGridRegion.Full(Grid),
                    volumeDelta);
            }

            return true;
        }

        /// <summary>Recomputes volume from the authoritative height field for validation and persistence boundaries.</summary>
        public double RecomputeTotalVolume()
        {
            var sum = 0d;
            var compensation = 0d;
            for (var z = 0; z < Grid.Depth; z++)
            {
                for (var x = 0; x < Grid.Width; x++)
                {
                    var value = _heights[(z * Grid.Width) + x]
                        * Grid.CellArea
                        * Grid.GetQuadratureWeight(x, z);
                    var corrected = value - compensation;
                    var next = sum + corrected;
                    compensation = (next - sum) - corrected;
                    sum = next;
                }
            }

            return sum;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            _changes.Dispose();
        }

        internal double RaiseHeight(int x, int z, float nextHeight)
        {
            var index = (z * Grid.Width) + x;
            var currentHeight = _heights[index];
            if (nextHeight <= currentHeight)
            {
                return 0d;
            }

            var clampedHeight = Math.Min(nextHeight, Grid.MaxHeight);
            var heightDelta = clampedHeight - currentHeight;
            if (heightDelta <= 0f)
            {
                return 0d;
            }

            _heights[index] = clampedHeight;
            var volumeDelta = heightDelta * Grid.CellArea * Grid.GetQuadratureWeight(x, z);
            TotalVolume += volumeDelta;
            return volumeDelta;
        }

        internal long CommitAccumulation(DirtyGridRegion dirtyRegion, double addedVolume)
        {
            if (dirtyRegion.IsEmpty || addedVolume <= 0d)
            {
                return Revision;
            }

            CommitBatch(SurfaceChangeKind.Accumulated, dirtyRegion, addedVolume);
            return Revision;
        }

        internal void EnsureCanMutate()
        {
            ThrowIfDisposed();
        }

        private void CommitBatch(SurfaceChangeKind kind, DirtyGridRegion dirtyRegion, double volumeDelta)
        {
            checked
            {
                Revision++;
            }

            _changes.OnNext(new SurfaceChange(kind, Revision, dirtyRegion, volumeDelta, TotalVolume));
        }

        private void ThrowIfDisposed()
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(nameof(HeightfieldModel));
            }
        }
    }
}
