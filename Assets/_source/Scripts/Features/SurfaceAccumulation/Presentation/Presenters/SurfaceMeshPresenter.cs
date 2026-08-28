using System;
using R3;
using SurfaceTool.SurfaceAccumulation.Domain.Models;
using SurfaceTool.SurfaceAccumulation.Domain.ValueObjects;
using SurfaceTool.SurfaceAccumulation.Presentation.Views;
using UnityEngine;

namespace SurfaceTool.SurfaceAccumulation.Presentation.Presenters
{
    /// <summary>Merges domain dirty batches and rebuilds one continuous row span per render frame.</summary>
    public sealed class SurfaceMeshPresenter : IDisposable
    {
        private const float FullUploadRowFraction = 0.5f;

        private readonly HeightfieldModel _heightfield;
        private readonly ISurfaceMeshView _view;
        private readonly SurfaceMeshVertex[] _vertices;
        private readonly IDisposable _changeSubscription;
        private DirtyGridRegion _pendingDirtyRegion;
        private bool _isDisposed;

        public SurfaceMeshPresenter(HeightfieldModel heightfield, ISurfaceMeshView view)
        {
            _heightfield = heightfield ?? throw new ArgumentNullException(nameof(heightfield));
            _view = view ?? throw new ArgumentNullException(nameof(view));

            var grid = heightfield.Grid;
            _vertices = new SurfaceMeshVertex[grid.SampleCount];
            var bounds = new Bounds(
                new Vector3(
                    grid.Origin.x + (grid.Size.x * 0.5f),
                    grid.MaxHeight * 0.5f,
                    grid.Origin.y + (grid.Size.y * 0.5f)),
                new Vector3(grid.Size.x, grid.MaxHeight, grid.Size.y));
            _view.Initialize(grid.Width, grid.Depth, bounds);
            RebuildRows(0, grid.Depth - 1);
            _view.UploadVertices(_vertices, 0, _vertices.Length);

            _changeSubscription = _heightfield.Changes.Subscribe(OnHeightfieldChanged);
        }

        public bool HasPendingUpdate => !_pendingDirtyRegion.IsEmpty;

        /// <summary>Flushes all pending surface changes using at most one contiguous vertex upload.</summary>
        public bool Render()
        {
            ThrowIfDisposed();
            if (_pendingDirtyRegion.IsEmpty)
            {
                return false;
            }

            var grid = _heightfield.Grid;
            var minimumRow = Math.Max(0, _pendingDirtyRegion.MinZ - 1);
            var maximumRow = Math.Min(grid.Depth - 1, _pendingDirtyRegion.MaxZ + 1);
            var rowCount = maximumRow - minimumRow + 1;
            if (rowCount >= Mathf.CeilToInt(grid.Depth * FullUploadRowFraction))
            {
                minimumRow = 0;
                maximumRow = grid.Depth - 1;
                rowCount = grid.Depth;
            }

            RebuildRows(minimumRow, maximumRow);
            var startVertex = minimumRow * grid.Width;
            _view.UploadVertices(_vertices, startVertex, rowCount * grid.Width);
            _pendingDirtyRegion = DirtyGridRegion.Empty;
            return true;
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            _changeSubscription.Dispose();
        }

        private void OnHeightfieldChanged(SurfaceChange change)
        {
            if (!change.DirtyRegion.IsEmpty)
            {
                _pendingDirtyRegion = _pendingDirtyRegion.Union(change.DirtyRegion);
            }
        }

        private void RebuildRows(int minimumRow, int maximumRow)
        {
            var grid = _heightfield.Grid;
            for (var z = minimumRow; z <= maximumRow; z++)
            {
                var worldZ = grid.Origin.y + (z * grid.CellSizeZ);
                var lowerZ = Math.Max(0, z - 1);
                var upperZ = Math.Min(grid.Depth - 1, z + 1);
                var zDistance = (upperZ - lowerZ) * grid.CellSizeZ;

                for (var x = 0; x < grid.Width; x++)
                {
                    var leftX = Math.Max(0, x - 1);
                    var rightX = Math.Min(grid.Width - 1, x + 1);
                    var xDistance = (rightX - leftX) * grid.CellSizeX;
                    var horizontalSlope = (_heightfield.GetHeight(rightX, z) - _heightfield.GetHeight(leftX, z)) / xDistance;
                    var verticalSlope = (_heightfield.GetHeight(x, upperZ) - _heightfield.GetHeight(x, lowerZ)) / zDistance;
                    var normal = new Vector3(-horizontalSlope, 1f, -verticalSlope).normalized;
                    var index = (z * grid.Width) + x;
                    _vertices[index] = new SurfaceMeshVertex(
                        new Vector3(
                            grid.Origin.x + (x * grid.CellSizeX),
                            _heightfield.GetHeight(x, z),
                            worldZ),
                        normal);
                }
            }
        }

        private void ThrowIfDisposed()
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(nameof(SurfaceMeshPresenter));
            }
        }
    }
}
