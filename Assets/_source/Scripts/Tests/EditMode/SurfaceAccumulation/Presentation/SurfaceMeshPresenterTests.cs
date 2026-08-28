using NUnit.Framework;
using SurfaceTool.SurfaceAccumulation.Domain.Models;
using SurfaceTool.SurfaceAccumulation.Domain.ValueObjects;
using SurfaceTool.SurfaceAccumulation.Presentation.Presenters;
using SurfaceTool.SurfaceAccumulation.Presentation.Views;
using UnityEngine;

namespace SurfaceTool.Tests.EditMode.SurfaceAccumulation.Presentation
{
    public sealed class SurfaceMeshPresenterTests
    {
        [Test]
        public void Render_MergesMultipleDomainChangesIntoOneUpload()
        {
            var grid = new GridDefinition(5, 5, Vector2.zero, new Vector2(4f, 4f), 2f);
            using var surface = new HeightfieldModel(grid);
            var view = new RecordingMeshView();
            using var presenter = new SurfaceMeshPresenter(surface, view);
            var first = new float[grid.SampleCount];
            first[12] = 0.25f;
            var second = new float[grid.SampleCount];
            second[12] = 0.5f;

            surface.Restore(first);
            surface.Restore(second);

            Assert.That(view.UploadCount, Is.EqualTo(1));
            Assert.That(presenter.HasPendingUpdate, Is.True);
            Assert.That(presenter.Render(), Is.True);
            Assert.That(view.UploadCount, Is.EqualTo(2));
            Assert.That(view.LastStartVertex, Is.Zero);
            Assert.That(view.LastVertexCount, Is.EqualTo(grid.SampleCount));
            Assert.That(presenter.Render(), Is.False);
            Assert.That(view.UploadCount, Is.EqualTo(2));
        }

        private sealed class RecordingMeshView : ISurfaceMeshView
        {
            public int UploadCount { get; private set; }
            public int LastStartVertex { get; private set; }
            public int LastVertexCount { get; private set; }

            public void Initialize(int width, int depth, Bounds conservativeBounds)
            {
                Assert.That(width, Is.GreaterThanOrEqualTo(2));
                Assert.That(depth, Is.GreaterThanOrEqualTo(2));
                Assert.That(conservativeBounds.size.y, Is.GreaterThan(0f));
            }

            public void UploadVertices(SurfaceMeshVertex[] vertices, int startVertex, int vertexCount)
            {
                UploadCount++;
                LastStartVertex = startVertex;
                LastVertexCount = vertexCount;
            }
        }
    }
}
