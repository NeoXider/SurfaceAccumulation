using System;
using UnityEngine;

namespace SurfaceTool.SurfaceAccumulation.Presentation.Views
{
    [DisallowMultipleComponent]
    public sealed class AccumulationBrushView : MonoBehaviour, IAccumulationBrushView
    {
        [SerializeField] private Transform _visual;
        [SerializeField] private float _surfaceHeight;

        public void SetState(Vector2 position, float radius)
        {
            if (float.IsNaN(radius) || float.IsInfinity(radius) || radius < 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(radius));
            }

            var target = _visual == null ? transform : _visual;
            target.position = new Vector3(position.x, _surfaceHeight, position.y);
            target.localScale = Vector3.one * (radius * 2f);
        }
    }
}
