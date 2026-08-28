using NUnit.Framework;
using SurfaceTool.SurfaceAccumulation.Presentation.Views;
using UnityEngine;

namespace SurfaceTool.Tests.EditMode.SurfaceAccumulation.Presentation
{
    public sealed class SurfaceMeshViewTests
    {
        [Test]
        public void InitializeAndUpload_CreateOnePersistentMeshWithExpectedTopology()
        {
            var gameObject = new GameObject("SurfaceMeshViewTests");
            try
            {
                var view = gameObject.AddComponent<SurfaceMeshView>();
                var bounds = new Bounds(new Vector3(1f, 1f, 1f), new Vector3(2f, 2f, 2f));
                view.Initialize(3, 3, bounds);
                var vertices = new SurfaceMeshVertex[9];
                for (var index = 0; index < vertices.Length; index++)
                {
                    vertices[index] = new SurfaceMeshVertex(new Vector3(index, 0f, 0f), Vector3.up);
                }

                view.UploadVertices(vertices, 0, vertices.Length);

                var mesh = gameObject.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh, Is.Not.Null);
                Assert.That(mesh.vertexCount, Is.EqualTo(9));
                Assert.That(mesh.GetIndexCount(0), Is.EqualTo(24u));
                Assert.That(mesh.bounds, Is.EqualTo(bounds));

                view.ReleaseMesh();
                Assert.That(gameObject.GetComponent<MeshFilter>().sharedMesh, Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(gameObject);
            }
        }
    }
}
