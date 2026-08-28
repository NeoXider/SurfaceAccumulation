using System.Runtime.InteropServices;
using UnityEngine;

namespace SurfaceTool.SurfaceAccumulation.Presentation.Views
{
    [StructLayout(LayoutKind.Sequential)]
    public struct SurfaceMeshVertex
    {
        public SurfaceMeshVertex(Vector3 position, Vector3 normal)
        {
            Position = position;
            Normal = normal;
        }

        public Vector3 Position;
        public Vector3 Normal;
    }
}
