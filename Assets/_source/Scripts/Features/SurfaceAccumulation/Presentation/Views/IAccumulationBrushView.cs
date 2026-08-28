using UnityEngine;

namespace SurfaceTool.SurfaceAccumulation.Presentation.Views
{
    /// <summary>Displays the current accumulation-brush pose supplied by its presenter.</summary>
    public interface IAccumulationBrushView
    {
        void SetState(Vector2 position, float radius);
    }
}
