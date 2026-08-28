using System;
using MessagePipe;
using R3;
using SurfaceTool.GameSession.DTO;
using SurfaceTool.GameSession.DTO.Events;
using SurfaceTool.GameSession.Domain.Models;
using SurfaceTool.GameSession.Presentation.Views;

namespace SurfaceTool.GameSession.Presentation.Presenters
{
    /// <summary>Projects reactive session state and persistence facts into cached HUD text.</summary>
    public sealed class HudPresenter : IDisposable
    {
        private readonly GameSessionModel _model;
        private readonly IHudView _view;
        private readonly CompositeDisposable _subscriptions = new CompositeDisposable();
        private readonly string[] _progressLabels;
        private string _persistenceText = "Save slot: ready";
        private int _progressLabelIndex = -1;
        private bool _isDirty = true;

        public HudPresenter(
            GameSessionModel model,
            IHudView view,
            ISubscriber<GameSavedEventDTO> savedSubscriber,
            ISubscriber<GameLoadedEventDTO> loadedSubscriber,
            ISubscriber<GamePersistenceFailedEventDTO> failureSubscriber)
        {
            _model = model ?? throw new ArgumentNullException(nameof(model));
            _view = view ?? throw new ArgumentNullException(nameof(view));
            _progressLabels = BuildProgressLabels(_model.GoalVolume);
            if (savedSubscriber == null)
            {
                throw new ArgumentNullException(nameof(savedSubscriber));
            }

            if (loadedSubscriber == null)
            {
                throw new ArgumentNullException(nameof(loadedSubscriber));
            }

            if (failureSubscriber == null)
            {
                throw new ArgumentNullException(nameof(failureSubscriber));
            }

            _subscriptions.Add(_model.IsReadyState.Subscribe(OnSessionChanged));
            _subscriptions.Add(_model.RoundStateState.Subscribe(OnSessionChanged));
            _subscriptions.Add(_model.AccumulatedVolumeState.Subscribe(OnAccumulatedVolumeChanged));
            _subscriptions.Add(savedSubscriber.Subscribe(OnGameSaved));
            _subscriptions.Add(loadedSubscriber.Subscribe(OnGameLoaded));
            _subscriptions.Add(failureSubscriber.Subscribe(OnPersistenceFailed));
        }

        /// <summary>Formats and renders at most once for all state changes observed since the previous render tick.</summary>
        public bool RenderIfDirty()
        {
            if (!_isDirty)
            {
                return false;
            }

            _isDirty = false;
            Render();
            return true;
        }

        /// <inheritdoc />
        public void Dispose()
        {
            _subscriptions.Dispose();
        }

        private void OnSessionChanged<T>(T value)
        {
            _isDirty = true;
        }

        private void OnGameSaved(GameSavedEventDTO message)
        {
            _persistenceText = string.Concat("Saved: ", message.Reason.ToString());
            _isDirty = true;
        }

        private void OnGameLoaded(GameLoadedEventDTO message)
        {
            _persistenceText = string.Concat("Loaded: ", message.Reason.ToString());
            _isDirty = true;
        }

        private void OnPersistenceFailed(GamePersistenceFailedEventDTO message)
        {
            _persistenceText = message.Status == PersistenceStatus.NotFound
                ? "Save slot: empty"
                : string.Concat("Save slot: ", message.Status.ToString());
            _isDirty = true;
        }

        private void OnAccumulatedVolumeChanged(double volume)
        {
            int index = CalculateProgressLabelIndex(volume, _model.GoalVolume, _progressLabels.Length);
            if (index == _progressLabelIndex)
            {
                return;
            }

            _progressLabelIndex = index;
            _isDirty = true;
        }

        private void Render()
        {
            string progressText = _progressLabels[_progressLabelIndex < 0 ? 0 : _progressLabelIndex];
            string roundText = _model.IsReady ? GetRoundText(_model.RoundState) : "Round: loading";
            _view.Render(new HudPresentationState(
                progressText,
                roundText,
                _persistenceText,
                _model.IsReady));
        }

        private static string[] BuildProgressLabels(double goalVolume)
        {
            int stepCount = Math.Max(1, (int)Math.Ceiling(goalVolume * 10d));
            var labels = new string[stepCount + 1];
            for (int index = 0; index <= stepCount; index++)
            {
                double displayedVolume = Math.Min(goalVolume, index * goalVolume / stepCount);
                labels[index] = string.Concat(
                    "Accumulated volume: ",
                    displayedVolume.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture),
                    " / ",
                    goalVolume.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture));
            }

            return labels;
        }

        private static int CalculateProgressLabelIndex(double volume, double goalVolume, int labelCount)
        {
            double normalized = Math.Min(1d, Math.Max(0d, volume / goalVolume));
            return Math.Min(labelCount - 1, (int)Math.Floor(normalized * (labelCount - 1)));
        }

        private static string GetRoundText(SessionRoundState state)
        {
            switch (state)
            {
                case SessionRoundState.Idle:
                    return "Round: idle";
                case SessionRoundState.Running:
                    return "Round: running";
                case SessionRoundState.Completed:
                    return "Round: completed — press R to restart";
                default:
                    return "Round: unknown";
            }
        }
    }
}
