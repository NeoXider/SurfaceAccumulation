using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace SurfaceTool.SurfaceAccumulation.Presentation.Views
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class SurfaceMeshView : MonoBehaviour, ISurfaceMeshView
    {
        [SerializeField] private MeshFilter _meshFilter;

        private Mesh _mesh;
        private int _vertexCount;

        public void Initialize(int width, int depth, Bounds conservativeBounds)
        {
            if (width < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(width));
            }

            if (depth < 2)
            {
                throw new ArgumentOutOfRangeException(nameof(depth));
            }

            ReleaseMesh();
            ResolveMeshFilter();

            _vertexCount = checked(width * depth);
            var indexCount = checked((width - 1) * (depth - 1) * 6);
            var indices = new int[indexCount];
            BuildTriangleIndices(indices, width, depth);

            _mesh = new Mesh
            {
                name = "Surface Runtime Mesh",
                indexFormat = _vertexCount > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16,
            };
            _mesh.MarkDynamic();
            _mesh.SetVertexBufferParams(
                _vertexCount,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
                new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.Float32, 3));
            _mesh.SetIndices(indices, MeshTopology.Triangles, 0, false, 0);
            _mesh.bounds = conservativeBounds;
            _meshFilter.sharedMesh = _mesh;
        }

        public void UploadVertices(SurfaceMeshVertex[] vertices, int startVertex, int vertexCount)
        {
            if (_mesh == null)
            {
                throw new InvalidOperationException("The runtime mesh has not been initialized.");
            }

            if (vertices == null)
            {
                throw new ArgumentNullException(nameof(vertices));
            }

            if (startVertex < 0 || vertexCount < 0 || startVertex + vertexCount > _vertexCount ||
                startVertex + vertexCount > vertices.Length)
            {
                throw new ArgumentOutOfRangeException(nameof(vertexCount));
            }

            if (vertexCount == 0)
            {
                return;
            }

            _mesh.SetVertexBufferData(
                vertices,
                startVertex,
                startVertex,
                vertexCount,
                0,
                MeshUpdateFlags.DontRecalculateBounds |
                MeshUpdateFlags.DontValidateIndices |
                MeshUpdateFlags.DontNotifyMeshUsers);
        }

        public void ReleaseMesh()
        {
            if (_mesh == null)
            {
                return;
            }

            if (_meshFilter != null && _meshFilter.sharedMesh == _mesh)
            {
                _meshFilter.sharedMesh = null;
            }

            if (Application.isPlaying)
            {
                Destroy(_mesh);
            }
            else
            {
                DestroyImmediate(_mesh);
            }

            _mesh = null;
            _vertexCount = 0;
        }

        private void OnDestroy()
        {
            ReleaseMesh();
        }

        private void ResolveMeshFilter()
        {
            if (_meshFilter == null)
            {
                _meshFilter = GetComponent<MeshFilter>();
            }

            if (_meshFilter == null)
            {
                throw new InvalidOperationException("SurfaceMeshView requires a MeshFilter.");
            }
        }

        private static void BuildTriangleIndices(int[] indices, int width, int depth)
        {
            var writeIndex = 0;
            for (var z = 0; z < depth - 1; z++)
            {
                var row = z * width;
                var nextRow = row + width;
                for (var x = 0; x < width - 1; x++)
                {
                    var bottomLeft = row + x;
                    var bottomRight = bottomLeft + 1;
                    var topLeft = nextRow + x;
                    var topRight = topLeft + 1;

                    indices[writeIndex++] = bottomLeft;
                    indices[writeIndex++] = topLeft;
                    indices[writeIndex++] = topRight;
                    indices[writeIndex++] = bottomLeft;
                    indices[writeIndex++] = topRight;
                    indices[writeIndex++] = bottomRight;
                }
            }
        }
    }
}
