using System;
using SurfaceTool.GameSession.Presentation.Input;
using SurfaceTool.GameSession.Presentation.Presenters;
using SurfaceTool.GameSession.Presentation.Views;
using SurfaceTool.SurfaceAccumulation.Presentation.Presenters;
using VContainer.Unity;

namespace SurfaceTool.Installers
{
    /// <summary>Owns scene binding and the single render-flush point for all coalesced presenters.</summary>
    public sealed class GameEntryPoint : IStartable, ILateTickable, IDisposable
    {
        private readonly GameInputView _inputView;
        private readonly ApplicationLifecycleView _lifecycleView;
        private readonly GameLoopPresenter _gameLoopPresenter;
        private readonly PersistencePresenter _persistencePresenter;
        private readonly SurfaceMeshPresenter _surfacePresenter;
        private readonly AccumulationBrushPresenter _brushPresenter;
        private readonly HudPresenter _hudPresenter;
        private readonly ILogger _logger;
        private bool _isStarted;

        public GameEntryPoint(
            GameInputView inputView,
            ApplicationLifecycleView lifecycleView,
            GameLoopPresenter gameLoopPresenter,
            PersistencePresenter persistencePresenter,
            SurfaceMeshPresenter surfacePresenter,
            AccumulationBrushPresenter brushPresenter,
            HudPresenter hudPresenter,
            ILogger logger)
        {
            _inputView = inputView ?? throw new ArgumentNullException(nameof(inputView));
            _lifecycleView = lifecycleView ?? throw new ArgumentNullException(nameof(lifecycleView));
            _gameLoopPresenter = gameLoopPresenter ?? throw new ArgumentNullException(nameof(gameLoopPresenter));
            _persistencePresenter = persistencePresenter ?? throw new ArgumentNullException(nameof(persistencePresenter));
            _surfacePresenter = surfacePresenter ?? throw new ArgumentNullException(nameof(surfacePresenter));
            _brushPresenter = brushPresenter ?? throw new ArgumentNullException(nameof(brushPresenter));
            _hudPresenter = hudPresenter ?? throw new ArgumentNullException(nameof(hudPresenter));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        public void Start()
        {
            if (_isStarted)
            {
                return;
            }

            _isStarted = true;
            var initializationResult = _persistencePresenter.Initialize();
            _inputView.Bind(_gameLoopPresenter);
            _lifecycleView.Bind(_persistencePresenter);
            FlushPresentation();
            _logger.Info(
                "Lifecycle",
                "Startup",
                "Scene composition started",
                "loadStatus=" + initializationResult.LoadStatus.ToString());
        }

        public void LateTick()
        {
            if (_isStarted)
            {
                FlushPresentation();
            }
        }

        public void Dispose()
        {
            if (!_isStarted)
            {
                return;
            }

            _isStarted = false;
            _inputView.Unbind();
            _lifecycleView.Unbind();
        }

        private void FlushPresentation()
        {
            _surfacePresenter.Render();
            _brushPresenter.Render();
            _hudPresenter.RenderIfDirty();
        }
    }
}
