using System;
using R3;
using SurfaceTool.SurfaceAccumulation.Domain.Models;
using SurfaceTool.SurfaceAccumulation.Presentation.Views;
using UnityEngine;

namespace SurfaceTool.SurfaceAccumulation.Presentation.Presenters
{
    /// <summary>Coalesces reactive brush state into one passive-view update per render frame.</summary>
    public sealed class AccumulationBrushPresenter : IDisposable
    {
        private readonly IAccumulationBrushView _view;
        private readonly IDisposable _positionSubscription;
        private readonly IDisposable _radiusSubscription;
        private Vector2 _position;
        private float _radius;
        private bool _hasPendingUpdate;
        private bool _isDisposed;

        public AccumulationBrushPresenter(AccumulationBrush brush, IAccumulationBrushView view)
        {
            if (brush == null)
            {
                throw new ArgumentNullException(nameof(brush));
            }

            _view = view ?? throw new ArgumentNullException(nameof(view));
            _position = brush.Position;
            _radius = brush.Radius;
            _hasPendingUpdate = true;
            _positionSubscription = brush.PositionState.Subscribe(OnPositionChanged);
            _radiusSubscription = brush.RadiusState.Subscribe(OnRadiusChanged);
            Render();
        }

        public bool HasPendingUpdate => _hasPendingUpdate;

        public bool Render()
        {
            ThrowIfDisposed();
            if (!_hasPendingUpdate)
            {
                return false;
            }

            _view.SetState(_position, _radius);
            _hasPendingUpdate = false;
            return true;
        }

        public void Dispose()
        {
            if (_isDisposed)
            {
                return;
            }

            _isDisposed = true;
            _positionSubscription.Dispose();
            _radiusSubscription.Dispose();
        }

        private void OnPositionChanged(Vector2 position)
        {
            _position = position;
            _hasPendingUpdate = true;
        }

        private void OnRadiusChanged(float radius)
        {
            _radius = radius;
            _hasPendingUpdate = true;
        }

        private void ThrowIfDisposed()
        {
            if (_isDisposed)
            {
                throw new ObjectDisposedException(nameof(AccumulationBrushPresenter));
            }
        }
    }
}
