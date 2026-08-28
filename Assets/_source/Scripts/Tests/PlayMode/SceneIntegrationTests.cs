using System;
using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using MessagePipe;
using NUnit.Framework;
using SurfaceTool.Installers;
using SurfaceTool.GameSession.DTO;
using SurfaceTool.GameSession.DTO.Requests;
using SurfaceTool.GameSession.DTO.Results;
using SurfaceTool.GameSession.Domain.Models;
using SurfaceTool.GameSession.Presentation.Input;
using SurfaceTool.GameSession.Presentation.Presenters;
using SurfaceTool.GameSession.Presentation.Views;
using SurfaceTool.SurfaceAccumulation.DTO.Requests;
using SurfaceTool.SurfaceAccumulation.DTO.Results;
using SurfaceTool.SurfaceAccumulation.Domain.Models;
using SurfaceTool.SurfaceAccumulation.Infrastructure.Configuration;
using SurfaceTool.SurfaceAccumulation.Presentation.Presenters;
using SurfaceTool.SurfaceAccumulation.Presentation.Views;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using VContainer;

namespace SurfaceTool.Tests.PlayMode
{
    public sealed class SceneIntegrationTests
    {
        private const string ScenePath = "Assets/_source/Scenes/SurfaceAccumulation.unity";
        private static readonly Regex MissingSaveLog = new Regex(
            @"^\[SurfaceTool\]\[GameSession\]\[Persistence\] Save slot is empty \| reason=Startup \| status=NotFound");
        private static readonly Regex StartupLog = new Regex(
            @"^\[SurfaceTool\]\[Lifecycle\]\[Startup\] Scene composition started \| loadStatus=NotFound$");

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            DeleteSaveSlot();
            LogAssert.Expect(LogType.Log, MissingSaveLog);
            LogAssert.Expect(LogType.Log, StartupLog);

            AsyncOperation load = SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);
            Assert.That(load, Is.Not.Null, "The demo scene must be present in build settings.");
            while (!load.isDone)
            {
                yield return null;
            }

            yield return null;
            yield return null;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GameInputView inputView = UnityEngine.Object.FindFirstObjectByType<GameInputView>();
            ApplicationLifecycleView lifecycleView = UnityEngine.Object.FindFirstObjectByType<ApplicationLifecycleView>();
            inputView?.Unbind();
            lifecycleView?.Unbind();
            DeleteSaveSlot();
            yield return null;
        }

        [UnityTest]
        public IEnumerator SceneStarts_WithResolvedCompositionViewsAndInitializedMesh()
        {
            GameLifetimeScope scope = RequireSceneObject<GameLifetimeScope>();
            SurfaceMeshView surfaceView = RequireSceneObject<SurfaceMeshView>();
            RequireSceneObject<AccumulationBrushView>();
            RequireSceneObject<GameInputView>();
            RequireSceneObject<ApplicationLifecycleView>();
            RequireSceneObject<HudView>();

            Assert.That(scope.Container, Is.Not.Null);
            Assert.That(scope.Container.Resolve<GameLoopPresenter>(), Is.Not.Null);
            Assert.That(scope.Container.Resolve<PersistencePresenter>(), Is.Not.Null);
            Assert.That(scope.Container.Resolve<GameSessionModel>().RoundState, Is.EqualTo(SessionRoundState.Running));

            MeshFilter meshFilter = surfaceView.GetComponent<MeshFilter>();
            Assert.That(meshFilter, Is.Not.Null);
            Assert.That(meshFilter.sharedMesh, Is.Not.Null);
            Assert.That(meshFilter.sharedMesh.name, Is.EqualTo("Surface Runtime Mesh"));
            Assert.That(meshFilter.sharedMesh.vertexCount, Is.GreaterThan(0));
            Assert.That(meshFilter.sharedMesh.GetIndexCount(0), Is.GreaterThan(0u));

            yield return null;
            LogAssert.NoUnexpectedReceived();
        }

        [UnityTest]
        public IEnumerator PublicHandlers_AccumulateSaveRestartAndRestoreVisibleSurface()
        {
            GameLifetimeScope scope = RequireSceneObject<GameLifetimeScope>();
            IObjectResolver container = scope.Container;
            HeightfieldModel surface = container.Resolve<HeightfieldModel>();
            AccumulationBrush brush = container.Resolve<AccumulationBrush>();
            Vector2 initialBrushPosition = container.Resolve<SurfaceAccumulationConfig>().InitialBrushPosition;
            const double initialBrushPhase = 0d;
            SurfaceMeshView surfaceView = RequireSceneObject<SurfaceMeshView>();
            Mesh mesh = surfaceView.GetComponent<MeshFilter>().sharedMesh;
            var advance = container.Resolve<
                IRequestHandler<AdvanceBrushRadiusRequestDTO, AdvanceBrushRadiusResultDTO>>();
            var move = container.Resolve<
                IRequestHandler<MoveBrushRequestDTO, MoveBrushResultDTO>>();
            var accumulate = container.Resolve<
                IRequestHandler<ApplyAccumulationRequestDTO, ApplyAccumulationResultDTO>>();
            var save = container.Resolve<
                IRequestHandler<SaveGameRequestDTO, SaveGameResultDTO>>();
            var resetSurface = container.Resolve<
                IRequestHandler<ResetSurfaceRequestDTO, ResetSurfaceResultDTO>>();
            var restart = container.Resolve<
                IRequestHandler<RestartGameRequestDTO, RestartGameResultDTO>>();
            var load = container.Resolve<
                IRequestHandler<LoadGameRequestDTO, LoadGameResultDTO>>();

            MoveBrushResultDTO moveResult = move.Invoke(new MoveBrushRequestDTO(Vector2.right, 0.2f));
            AdvanceBrushRadiusResultDTO radiusResult = advance.Invoke(new AdvanceBrushRadiusRequestDTO(0.1f));
            ApplyAccumulationResultDTO accumulationResult = accumulate.Invoke(new ApplyAccumulationRequestDTO(0.1f));
            Assert.That(moveResult.Succeeded, Is.True);
            Assert.That(radiusResult.Succeeded, Is.True);
            Assert.That(accumulationResult.Succeeded, Is.True);
            Assert.That(accumulationResult.Changed, Is.True);
            Assert.That(accumulationResult.AddedVolume, Is.GreaterThan(0d));
            Assert.That(surface.TotalVolume, Is.GreaterThan(0d));

            yield return null;
            Assert.That(HasRaisedVertex(mesh), Is.True, "Accumulation must reach the runtime Mesh upload.");

            LogAssert.Expect(
                LogType.Log,
                new Regex(@"^\[SurfaceTool\]\[GameSession\]\[Save\] Save slot replaced \| reason=Manual"));
            SaveGameResultDTO saveResult = save.Invoke(new SaveGameRequestDTO(PersistenceReason.Manual));
            Vector2 savedBrushPosition = brush.Position;
            double savedBrushPhase = brush.UnwrappedPhase;
            Assert.That(saveResult.Succeeded, Is.True);
            Assert.That(File.Exists(GetSaveFilePath()), Is.True);

            LogAssert.Expect(
                LogType.Log,
                new Regex(@"^\[SurfaceTool\]\[SurfaceAccumulation\]\[Reset\] Surface state cleared \| revision="));
            ResetSurfaceResultDTO resetResult = resetSurface.Invoke(default);
            Assert.That(resetResult.Succeeded, Is.True);
            Assert.That(surface.TotalVolume, Is.Zero.Within(1e-12d));
            Assert.That(brush.Position, Is.EqualTo(initialBrushPosition));
            Assert.That(brush.UnwrappedPhase, Is.EqualTo(initialBrushPhase).Within(1e-12d));

            yield return null;
            Assert.That(HasRaisedVertex(mesh), Is.False, "Surface reset must clear the displayed trail.");

            LogAssert.Expect(
                LogType.Log,
                new Regex(@"^\[SurfaceTool\]\[GameSession\]\[Load\] Save slot restored \| reason=Manual"));
            LoadGameResultDTO loadResult = load.Invoke(new LoadGameRequestDTO(PersistenceReason.Manual));
            Assert.That(loadResult.Succeeded, Is.True);
            Assert.That(loadResult.RestoredVolume, Is.GreaterThan(0d));
            Assert.That(brush.Position, Is.EqualTo(savedBrushPosition));
            Assert.That(brush.UnwrappedPhase, Is.EqualTo(savedBrushPhase).Within(1e-12d));

            yield return null;
            Assert.That(surface.TotalVolume, Is.GreaterThan(0d));
            Assert.That(HasRaisedVertex(mesh), Is.True, "Load must restore the visible trail through the presenter.");

            advance.Invoke(new AdvanceBrushRadiusRequestDTO(0.1f));
            Assert.That(brush.UnwrappedPhase, Is.Not.EqualTo(initialBrushPhase));
            LogAssert.Expect(
                LogType.Log,
                new Regex(@"^\[SurfaceTool\]\[SurfaceAccumulation\]\[Reset\] Surface state cleared \| revision="));
            RestartGameResultDTO restartResult = restart.Invoke(default);
            Assert.That(restartResult.Succeeded, Is.True);
            Assert.That(surface.TotalVolume, Is.Zero.Within(1e-12d));
            Assert.That(brush.Position, Is.EqualTo(initialBrushPosition));
            Assert.That(brush.UnwrappedPhase, Is.EqualTo(initialBrushPhase).Within(1e-12d));
            Assert.That(container.Resolve<GameSessionModel>().RoundState, Is.EqualTo(SessionRoundState.Running));

            LogAssert.Expect(
                LogType.Log,
                new Regex(@"^\[SurfaceTool\]\[GameSession\]\[Load\] Save slot restored \| reason=Manual"));
            LoadGameResultDTO resetLoadResult = load.Invoke(new LoadGameRequestDTO(PersistenceReason.Manual));
            Assert.That(resetLoadResult.Succeeded, Is.True);
            Assert.That(resetLoadResult.RestoredVolume, Is.GreaterThan(0d));
            Assert.That(brush.Position, Is.EqualTo(savedBrushPosition));
            Assert.That(brush.UnwrappedPhase, Is.EqualTo(savedBrushPhase).Within(1e-12d));

            yield return null;
            Assert.That(HasRaisedVertex(mesh), Is.True, "Manual load after restart must restore the previous save.");

            var gameLoopPresenter = container.Resolve<GameLoopPresenter>();
            var surfacePresenter = container.Resolve<SurfaceMeshPresenter>();
            var brushPresenter = container.Resolve<AccumulationBrushPresenter>();
            var hudPresenter = container.Resolve<HudPresenter>();
            const int measuredStepCount = 120;
            float fixedDeltaTime = (float)FixedStepScheduler.FixedStepSeconds;

            ExecuteMeasuredGameplayStep(
                gameLoopPresenter,
                surfacePresenter,
                brushPresenter,
                hudPresenter,
                -1L,
                fixedDeltaTime);

            double measuredVolumeBefore = surface.TotalVolume;
            long measuredRevisionBefore = surface.Revision;
            long allocatedBytesBefore = GC.GetAllocatedBytesForCurrentThread();
            for (int step = 0; step < measuredStepCount; step++)
            {
                ExecuteMeasuredGameplayStep(
                    gameLoopPresenter,
                    surfacePresenter,
                    brushPresenter,
                    hudPresenter,
                    step,
                    fixedDeltaTime);
            }

            long allocatedBytes = GC.GetAllocatedBytesForCurrentThread() - allocatedBytesBefore;
            Assert.That(
                allocatedBytes,
                Is.Zero,
                "The warmed 120 Hz gameplay, MessagePipe/R3 and coalesced presentation path must not allocate managed memory.");
            Assert.That(surface.TotalVolume, Is.GreaterThan(measuredVolumeBefore));
            Assert.That(surface.Revision, Is.GreaterThan(measuredRevisionBefore));
            TestContext.Out.WriteLine(
                $"Allocation gate: {allocatedBytes} B across {measuredStepCount} accumulating gameplay and presentation steps.");
            LogAssert.NoUnexpectedReceived();
        }

        private static void ExecuteMeasuredGameplayStep(
            GameLoopPresenter gameLoopPresenter,
            SurfaceMeshPresenter surfacePresenter,
            AccumulationBrushPresenter brushPresenter,
            HudPresenter hudPresenter,
            long step,
            float fixedDeltaTime)
        {
            gameLoopPresenter.ExecuteFixedStep(new FixedStepInput(
                step,
                (step + 1L) * FixedStepScheduler.FixedStepSeconds,
                fixedDeltaTime,
                Vector2.zero,
                true,
                false,
                false,
                false,
                false));
            surfacePresenter.Render();
            brushPresenter.Render();
            hudPresenter.RenderIfDirty();
        }

        private static T RequireSceneObject<T>() where T : UnityEngine.Object
        {
            T instance = UnityEngine.Object.FindFirstObjectByType<T>();
            Assert.That(instance, Is.Not.Null, typeof(T).Name + " must exist in the demo scene.");
            return instance;
        }

        private static bool HasRaisedVertex(Mesh mesh)
        {
            Vector3[] vertices = mesh.vertices;
            for (int index = 0; index < vertices.Length; index++)
            {
                if (vertices[index].y > 0.000001f)
                {
                    return true;
                }
            }

            return false;
        }

        private static string GetSaveFilePath()
        {
            return Path.Combine(UnityEngine.Application.persistentDataPath, "SurfaceTool", "save-v1.json");
        }

        private static void DeleteSaveSlot()
        {
            string saveFilePath = GetSaveFilePath();
            DeleteIfExists(saveFilePath);
            DeleteIfExists(saveFilePath + ".tmp");
        }

        private static void DeleteIfExists(string path)
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }
        }
    }
}
