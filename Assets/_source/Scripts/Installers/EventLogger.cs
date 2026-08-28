using System;
using System.Globalization;
using MessagePipe;
using SurfaceTool.GameSession.DTO;
using SurfaceTool.GameSession.DTO.Events;
using SurfaceTool.SurfaceAccumulation.DTO.Events;

namespace SurfaceTool.Installers
{
    /// <summary>Logs discrete application and boundary events, never gameplay hot-path updates.</summary>
    public sealed class EventLogger : IDisposable
    {
        private readonly ILogger _logger;
        private readonly IDisposable _loadedSubscription;
        private readonly IDisposable _savedSubscription;
        private readonly IDisposable _failureSubscription;
        private readonly IDisposable _resetSubscription;
        private readonly IDisposable _inputBufferOverflowSubscription;

        public EventLogger(
            ILogger logger,
            ISubscriber<GameLoadedEventDTO> loadedSubscriber,
            ISubscriber<GameSavedEventDTO> savedSubscriber,
            ISubscriber<GamePersistenceFailedEventDTO> failureSubscriber,
            ISubscriber<SurfaceResetEventDTO> resetSubscriber,
            ISubscriber<InputBufferOverflowEventDTO> inputBufferOverflowSubscriber)
        {
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _loadedSubscription = loadedSubscriber.Subscribe(OnLoaded);
            _savedSubscription = savedSubscriber.Subscribe(OnSaved);
            _failureSubscription = failureSubscriber.Subscribe(OnPersistenceFailed);
            _resetSubscription = resetSubscriber.Subscribe(OnReset);
            _inputBufferOverflowSubscription = inputBufferOverflowSubscriber.Subscribe(OnInputBufferOverflow);
        }

        public void Dispose()
        {
            _inputBufferOverflowSubscription.Dispose();
            _resetSubscription.Dispose();
            _failureSubscription.Dispose();
            _savedSubscription.Dispose();
            _loadedSubscription.Dispose();
        }

        private void OnLoaded(GameLoadedEventDTO message)
        {
            _logger.Info(
                "GameSession",
                "Load",
                "Save slot restored",
                string.Concat(
                    "reason=", message.Reason.ToString(),
                    " | revision=", message.Revision.ToString(CultureInfo.InvariantCulture),
                    " | volume=", message.RestoredVolume.ToString("R", CultureInfo.InvariantCulture)));
        }

        private void OnSaved(GameSavedEventDTO message)
        {
            _logger.Info(
                "GameSession",
                "Save",
                "Save slot replaced",
                string.Concat(
                    "reason=", message.Reason.ToString(),
                    " | revision=", message.Revision.ToString(CultureInfo.InvariantCulture)));
        }

        private void OnPersistenceFailed(GamePersistenceFailedEventDTO message)
        {
            var properties = string.Concat(
                "reason=", message.Reason.ToString(),
                " | status=", message.Status.ToString(),
                " | detail=", message.ErrorMessage);
            if (message.Status == PersistenceStatus.NotFound)
            {
                _logger.Info("GameSession", "Persistence", "Save slot is empty", properties);
            }
            else if (message.Status == PersistenceStatus.IoError)
            {
                _logger.Error("GameSession", "Persistence", "Persistence boundary failed", null, properties);
            }
            else
            {
                _logger.Warning("GameSession", "Persistence", "Persistence boundary was not applied", properties);
            }
        }

        private void OnReset(SurfaceResetEventDTO message)
        {
            _logger.Info(
                "SurfaceAccumulation",
                "Reset",
                "Surface state cleared",
                "revision=" + message.Revision.ToString(CultureInfo.InvariantCulture));
        }

        private void OnInputBufferOverflow(InputBufferOverflowEventDTO message)
        {
            _logger.Error(
                "Input",
                "Buffer",
                "Input event dropped because the preallocated queue is full",
                null,
                string.Concat(
                    "capacity=", message.Capacity.ToString(CultureInfo.InvariantCulture),
                    " | dropped=", message.DroppedInputCount.ToString(CultureInfo.InvariantCulture),
                    " | action=increase-capacity"));
        }
    }
}
