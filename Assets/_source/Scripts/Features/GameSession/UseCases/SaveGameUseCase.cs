using System;
using MessagePipe;
using SurfaceTool.GameSession.DTO;
using SurfaceTool.GameSession.DTO.Events;
using SurfaceTool.GameSession.DTO.Requests;
using SurfaceTool.GameSession.DTO.Results;
using SurfaceTool.GameSession.Domain.Models;
using SurfaceTool.GameSession.UseCases.Persistence;
using SurfaceTool.GameSession.UseCases.Ports;
using SurfaceTool.SurfaceAccumulation.DTO.Requests;
using SurfaceTool.SurfaceAccumulation.DTO.Snapshots;

namespace SurfaceTool.GameSession.UseCases
{
    /// <summary>Captures both features and replaces the single save slot.</summary>
    public sealed class SaveGameUseCase : IRequestHandler<SaveGameRequestDTO, SaveGameResultDTO>
    {
        private readonly GameSessionModel _session;
        private readonly IGameSaveRepository _repository;
        private readonly IGameClock _clock;
        private readonly IRequestHandler<CaptureSurfaceStateRequestDTO, SurfaceStateSnapshotDTO> _captureSurface;
        private readonly IPublisher<GameSavedEventDTO> _savedPublisher;
        private readonly IPublisher<GamePersistenceFailedEventDTO> _failurePublisher;

        public SaveGameUseCase(
            GameSessionModel session,
            IGameSaveRepository repository,
            IGameClock clock,
            IRequestHandler<CaptureSurfaceStateRequestDTO, SurfaceStateSnapshotDTO> captureSurface,
            IPublisher<GameSavedEventDTO> savedPublisher,
            IPublisher<GamePersistenceFailedEventDTO> failurePublisher)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _captureSurface = captureSurface ?? throw new ArgumentNullException(nameof(captureSurface));
            _savedPublisher = savedPublisher ?? throw new ArgumentNullException(nameof(savedPublisher));
            _failurePublisher = failurePublisher ?? throw new ArgumentNullException(nameof(failurePublisher));
        }

        public SaveGameResultDTO Invoke(SaveGameRequestDTO request)
        {
            if (!SessionRequestValidation.IsPersistenceReasonDefined(request.Reason))
            {
                return Fail(request.Reason, PersistenceStatus.InvalidData, "Unknown persistence reason.", 0L);
            }

            SurfaceStateSnapshotDTO surface = _captureSurface.Invoke(default);
            SessionStateSnapshot sessionSnapshot = _session.CaptureState();
            var session = new GameSessionStateData(
                (RoundState)sessionSnapshot.RoundState,
                sessionSnapshot.GoalVolume,
                sessionSnapshot.Revision);
            if (!SessionRequestValidation.IsStructurallyValid(surface) ||
                !SessionRequestValidation.IsStructurallyValid(session))
            {
                return Fail(request.Reason, PersistenceStatus.InvalidData, "Current state is not persistable.", surface.SurfaceRevision);
            }

            GameSaveData data = new GameSaveData(
                GameSaveData.CurrentSchemaVersion,
                _clock.UnixTimestampSeconds,
                surface,
                session);
            GameSaveWriteResult writeResult = _repository.Write(data);
            if (!writeResult.Succeeded)
            {
                return Fail(request.Reason, writeResult.Status, writeResult.ErrorMessage, surface.SurfaceRevision);
            }

            _savedPublisher.Publish(new GameSavedEventDTO(request.Reason, surface.SurfaceRevision));
            return new SaveGameResultDTO(PersistenceStatus.Success, surface.SurfaceRevision, string.Empty);
        }

        private SaveGameResultDTO Fail(
            PersistenceReason reason,
            PersistenceStatus status,
            string errorMessage,
            long revision)
        {
            _failurePublisher.Publish(new GamePersistenceFailedEventDTO(reason, status, errorMessage));
            return new SaveGameResultDTO(status, revision, errorMessage);
        }
    }
}
