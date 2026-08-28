using System;
using SurfaceTool.GameSession.UseCases.Handlers;
using SurfaceTool.GameSession.UseCases.Ports;
using SurfaceTool.GameSession.Domain.Models;
using SurfaceTool.GameSession.Infrastructure.Persistence;
using SurfaceTool.GameSession.Presentation.Input;
using SurfaceTool.GameSession.Presentation.Presenters;
using SurfaceTool.GameSession.Presentation.Views;
using SurfaceTool.SurfaceAccumulation.Domain.Models;
using SurfaceTool.SurfaceAccumulation.Domain.Services;
using SurfaceTool.SurfaceAccumulation.Domain.ValueObjects;
using SurfaceTool.SurfaceAccumulation.Infrastructure.Configuration;
using SurfaceTool.SurfaceAccumulation.Presentation.Presenters;
using SurfaceTool.SurfaceAccumulation.Presentation.Views;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace SurfaceTool.Installers
{
    public sealed class GameLifetimeScope : LifetimeScope
    {
        [Header("Configuration")]
        [SerializeField] private SurfaceAccumulationConfig _surfaceConfig;
        [SerializeField, Min(0.001f)] private float _goalVolume = 12f;

        [Header("Scene Views")]
        [SerializeField] private SurfaceMeshView _surfaceView;
        [SerializeField] private AccumulationBrushView _brushView;
        [SerializeField] private GameInputView _inputView;
        [SerializeField] private ApplicationLifecycleView _lifecycleView;
        [SerializeField] private HudView _hudView;

        protected override void Configure(IContainerBuilder builder)
        {
            ValidateSceneReferences();

            var logger = new UnityLogger();
            builder.RegisterInstance<ILogger>(logger);
            builder.RegisterEntryPointExceptionHandler(exception =>
                logger.Error(
                    "Lifecycle",
                    "EntryPoint",
                    "Unexpected lifecycle exception",
                    exception,
                    "type=" + exception.GetType().Name));

            builder.RegisterInstance(_surfaceConfig);
            builder.Register<GridDefinition>(_ => _surfaceConfig.CreateGridDefinition(), Lifetime.Singleton);
            builder.Register<IRadiusProfile>(_ => _surfaceConfig.CreateRadiusProfile(), Lifetime.Singleton);
            builder.Register<SurfaceAccumulationSettings>(
                _ => _surfaceConfig.CreateSettings(),
                Lifetime.Singleton);

            builder.Register<HeightfieldModel>(
                resolver => new HeightfieldModel(resolver.Resolve<GridDefinition>()),
                Lifetime.Singleton);
            builder.Register<AccumulationBrush>(
                resolver => new AccumulationBrush(
                    resolver.Resolve<GridDefinition>(),
                    resolver.Resolve<IRadiusProfile>(),
                    _surfaceConfig.InitialBrushPosition),
                Lifetime.Singleton);
            builder.Register<SweptHemisphereAccumulator>(Lifetime.Singleton);

            builder.Register<GameSessionModel>(_ => new GameSessionModel(_goalVolume), Lifetime.Singleton);
            builder.Register<JsonGameSaveRepository>(_ => new JsonGameSaveRepository(), Lifetime.Singleton)
                .As<IGameSaveRepository>();
            builder.Register<UtcGameClock>(Lifetime.Singleton).As<IGameClock>();

            builder.Register<FixedStepScheduler>(_ => new FixedStepScheduler(), Lifetime.Singleton);
            MessagePipeRegistration.Register(builder);

            builder.RegisterComponent(_surfaceView).As<ISurfaceMeshView>();
            builder.RegisterComponent(_brushView).As<IAccumulationBrushView>();
            builder.RegisterComponent(_inputView);
            builder.RegisterComponent(_lifecycleView);
            builder.RegisterComponent(_hudView).As<IHudView>();

            builder.Register<SurfaceMeshPresenter>(Lifetime.Singleton);
            builder.Register<AccumulationBrushPresenter>(Lifetime.Singleton);
            builder.Register<PersistencePresenter>(Lifetime.Singleton);
            builder.Register<GameLoopPresenter>(Lifetime.Singleton);
            builder.Register<HudPresenter>(Lifetime.Singleton);
            builder.Register<AccumulationAppliedHandler>(Lifetime.Singleton);
            builder.Register<EventLogger>(Lifetime.Singleton);
            builder.RegisterBuildCallback(resolver =>
            {
                resolver.Resolve<AccumulationAppliedHandler>();
                resolver.Resolve<EventLogger>();
            });
            builder.RegisterEntryPoint<GameEntryPoint>(Lifetime.Singleton);
        }

        private void ValidateSceneReferences()
        {
            if (_surfaceConfig == null)
            {
                throw new InvalidOperationException("GameLifetimeScope requires a SurfaceAccumulationConfig.");
            }

            if (_surfaceView == null || _brushView == null || _inputView == null ||
                _lifecycleView == null || _hudView == null)
            {
                throw new InvalidOperationException("GameLifetimeScope requires every scene view reference.");
            }

            if (float.IsNaN(_goalVolume) || float.IsInfinity(_goalVolume) || _goalVolume <= 0f)
            {
                throw new InvalidOperationException("The configured goal volume must be finite and greater than zero.");
            }
        }
    }
}
