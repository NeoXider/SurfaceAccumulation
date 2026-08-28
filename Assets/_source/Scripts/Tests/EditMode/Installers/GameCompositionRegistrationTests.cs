using System;
using System.Reflection;
using MessagePipe;
using NUnit.Framework;
using SurfaceTool.Installers;
using SurfaceTool.GameSession.DTO.Events;
using SurfaceTool.GameSession.DTO.Requests;
using SurfaceTool.GameSession.DTO.Results;
using SurfaceTool.GameSession.Presentation.Input;
using SurfaceTool.GameSession.Presentation.Views;
using SurfaceTool.SurfaceAccumulation.DTO.Requests;
using SurfaceTool.SurfaceAccumulation.DTO.Results;
using SurfaceTool.SurfaceAccumulation.DTO.Snapshots;
using SurfaceTool.SurfaceAccumulation.Infrastructure.Configuration;
using SurfaceTool.SurfaceAccumulation.Presentation.Views;
using UnityEngine;
using VContainer;

namespace SurfaceTool.Tests.EditMode.Installers
{
    public sealed class GameCompositionRegistrationTests
    {
        [Test]
        public void Configure_RegistersEveryRequestContractAndSceneBoundary()
        {
            var root = new GameObject("CompositionTestRoot");
            var config = ScriptableObject.CreateInstance<SurfaceAccumulationConfig>();
            try
            {
                var scope = root.AddComponent<GameLifetimeScope>();
                var surfaceView = new GameObject("Surface").AddComponent<SurfaceMeshView>();
                surfaceView.transform.SetParent(root.transform);
                var brushView = new GameObject("Brush").AddComponent<AccumulationBrushView>();
                brushView.transform.SetParent(root.transform);
                var inputView = new GameObject("Input").AddComponent<GameInputView>();
                inputView.transform.SetParent(root.transform);
                var lifecycleView = new GameObject("Lifecycle").AddComponent<ApplicationLifecycleView>();
                lifecycleView.transform.SetParent(root.transform);
                var hudView = new GameObject("HUD").AddComponent<HudView>();
                hudView.transform.SetParent(root.transform);
                SetField(scope, "_surfaceConfig", config);
                SetField(scope, "_surfaceView", surfaceView);
                SetField(scope, "_brushView", brushView);
                SetField(scope, "_inputView", inputView);
                SetField(scope, "_lifecycleView", lifecycleView);
                SetField(scope, "_hudView", hudView);

                var builder = new ContainerBuilder();
                InvokeConfigure(scope, builder);

                AssertRequest<MoveBrushRequestDTO, MoveBrushResultDTO>(builder);
                AssertRequest<AdvanceBrushRadiusRequestDTO, AdvanceBrushRadiusResultDTO>(builder);
                AssertRequest<ApplyAccumulationRequestDTO, ApplyAccumulationResultDTO>(builder);
                AssertRequest<ResetSurfaceRequestDTO, ResetSurfaceResultDTO>(builder);
                AssertRequest<CaptureSurfaceStateRequestDTO, SurfaceStateSnapshotDTO>(builder);
                AssertRequest<RestoreSurfaceStateRequestDTO, RestoreSurfaceStateResultDTO>(builder);
                AssertRequest<StartRoundRequestDTO, StartRoundResultDTO>(builder);
                AssertRequest<RecordAccumulatedVolumeRequestDTO, RecordAccumulatedVolumeResultDTO>(builder);
                AssertRequest<CompleteRoundRequestDTO, CompleteRoundResultDTO>(builder);
                AssertRequest<RestartGameRequestDTO, RestartGameResultDTO>(builder);
                AssertRequest<SaveGameRequestDTO, SaveGameResultDTO>(builder);
                AssertRequest<LoadGameRequestDTO, LoadGameResultDTO>(builder);
                AssertRequest<InitializeGameRequestDTO, InitializeGameResultDTO>(builder);
                Assert.That(builder.Exists(typeof(IPublisher<InputBufferOverflowEventDTO>), true), Is.True);
                Assert.That(builder.Exists(typeof(ISubscriber<InputBufferOverflowEventDTO>), true), Is.True);
                Assert.That(builder.Exists(typeof(SurfaceTool.Installers.ILogger), true), Is.True);
                Assert.That(builder.Exists(typeof(ISurfaceMeshView), true), Is.True);
                Assert.That(builder.Exists(typeof(IAccumulationBrushView), true), Is.True);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
                UnityEngine.Object.DestroyImmediate(config);
            }
        }

        private static void AssertRequest<TRequest, TResponse>(IContainerBuilder builder)
        {
            Assert.That(
                builder.Exists(typeof(IRequestHandler<TRequest, TResponse>), true),
                Is.True,
                typeof(TRequest).Name);
        }

        private static void InvokeConfigure(GameLifetimeScope scope, IContainerBuilder builder)
        {
            var method = typeof(GameLifetimeScope).GetMethod(
                "Configure",
                BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(method, Is.Not.Null);
            method.Invoke(scope, new object[] { builder });
        }

        private static void SetField(GameLifetimeScope scope, string name, object value)
        {
            var field = typeof(GameLifetimeScope).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.That(field, Is.Not.Null, name);
            field.SetValue(scope, value);
        }
    }
}
