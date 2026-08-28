using UnityEngine;

namespace SurfaceTool.SurfaceAccumulation.Presentation.Views
{
    /// <summary>Receives persistent display buffers without observing the surface domain directly.</summary>
    public interface ISurfaceMeshView
    {
        void Initialize(int width, int depth, Bounds conservativeBounds);

        void UploadVertices(SurfaceMeshVertex[] vertices, int startVertex, int vertexCount);
    }
}
