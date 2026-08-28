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
using SurfaceTool.SurfaceAccumulation.DTO.Results;
using SurfaceTool.SurfaceAccumulation.DTO.Snapshots;

namespace SurfaceTool.GameSession.UseCases
{
    /// <summary>Validates and restores both features from the single save slot.</summary>
    public sealed class LoadGameUseCase : IRequestHandler<LoadGameRequestDTO, LoadGameResultDTO>
    {
        private readonly GameSessionModel _session;
        private readonly IGameSaveRepository _repository;
        private readonly IRequestHandler<CaptureSurfaceStateRequestDTO, SurfaceStateSnapshotDTO> _captureSurface;
        private readonly IRequestHandler<RestoreSurfaceStateRequestDTO, RestoreSurfaceStateResultDTO> _restoreSurface;
        private readonly IPublisher<GameLoadedEventDTO> _loadedPublisher;
        private readonly IPublisher<GamePersistenceFailedEventDTO> _failurePublisher;

        public LoadGameUseCase(
            GameSessionModel session,
            IGameSaveRepository repository,
            IRequestHandler<CaptureSurfaceStateRequestDTO, SurfaceStateSnapshotDTO> captureSurface,
            IRequestHandler<RestoreSurfaceStateRequestDTO, RestoreSurfaceStateResultDTO> restoreSurface,
            IPublisher<GameLoadedEventDTO> loadedPublisher,
            IPublisher<GamePersistenceFailedEventDTO> failurePublisher)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _captureSurface = captureSurface ?? throw new ArgumentNullException(nameof(captureSurface));
            _restoreSurface = restoreSurface ?? throw new ArgumentNullException(nameof(restoreSurface));
            _loadedPublisher = loadedPublisher ?? throw new ArgumentNullException(nameof(loadedPublisher));
            _failurePublisher = failurePublisher ?? throw new ArgumentNullException(nameof(failurePublisher));
        }

        public LoadGameResultDTO Invoke(LoadGameRequestDTO request)
        {
            if (!SessionRequestValidation.IsPersistenceReasonDefined(request.Reason))
            {
                return Fail(request.Reason, PersistenceStatus.InvalidData, "Unknown persistence reason.");
            }

            GameSaveReadResult readResult = _repository.Read();
            if (!readResult.Succeeded)
            {
                return Fail(request.Reason, readResult.Status, readResult.ErrorMessage);
            }

            GameSaveData data = readResult.Data;
            if (data.SchemaVersion != GameSaveData.CurrentSchemaVersion)
            {
                return Fail(request.Reason, PersistenceStatus.IncompatibleData, "Unsupported save schema.");
            }

            var sessionSnapshot = new SessionStateSnapshot(
                (SessionRoundState)data.Session.RoundState,
                data.Session.GoalVolume,
                data.Session.Revision);
            if (!SessionRequestValidation.TryCalculateAuthoritativeSurfaceVolume(
                    data.Surface,
                    out double expectedSurfaceVolume) ||
                !SessionRequestValidation.IsStructurallyValid(data.Session) ||
                !_session.CanRestore(sessionSnapshot, expectedSurfaceVolume))
            {
                return Fail(request.Reason, PersistenceStatus.InvalidData, "The save failed validation.");
            }

            SurfaceStateSnapshotDTO rollbackSurface = _captureSurface.Invoke(default);
            _session.BeginRestore();
            bool committed = false;
            RestoreSurfaceStateResultDTO committedSurface = default;
            long committedSessionRevision = 0L;
            try
            {
                RestoreSurfaceStateResultDTO surfaceResult = _restoreSurface.Invoke(
                    new RestoreSurfaceStateRequestDTO(data.Surface));
                if (!surfaceResult.Succeeded)
                {
                    PersistenceStatus status = surfaceResult.Status == SurfaceTool.SurfaceAccumulation.DTO.SurfaceOperationStatus.IncompatibleSnapshot
                        ? PersistenceStatus.IncompatibleData
                        : PersistenceStatus.InvalidData;
                    return Fail(request.Reason, status, "The surface snapshot is incompatible with this configuration.");
                }

                double tolerance = Math.Max(1e-9d, Math.Abs(expectedSurfaceVolume) * 1e-9d);
                if (Math.Abs(surfaceResult.TotalVolume - expectedSurfaceVolume) > tolerance)
                {
                    bool rolledBack = TryRestoreSurface(rollbackSurface);
                    string suffix = rolledBack ? string.Empty : " Surface rollback also failed.";
                    return Fail(
                        request.Reason,
                        PersistenceStatus.InvalidData,
                        "The restored surface volume did not match the validated snapshot." + suffix);
                }

                // WHY: Session commit data is fully validated before Surface changes; the captured snapshot provides rollback for unexpected failures.
                committedSessionRevision = _session.CommitRestore(sessionSnapshot, surfaceResult.TotalVolume);
                committedSurface = surfaceResult;
                committed = true;
            }
            catch (Exception exception)
            {
                bool rolledBack = TryRestoreSurface(rollbackSurface);
                string rollbackSuffix = rolledBack ? string.Empty : " Surface rollback also failed.";
                return Fail(
                    request.Reason,
                    PersistenceStatus.InvalidData,
                    $"The aggregate restore failed: {exception.Message}.{rollbackSuffix}");
            }
            finally
            {
                if (!committed)
                {
                    _session.AbortRestore();
                }
            }

            long revision = committedSurface.Revision > committedSessionRevision
                ? committedSurface.Revision
                : committedSessionRevision;
            _loadedPublisher.Publish(new GameLoadedEventDTO(request.Reason, revision, committedSurface.TotalVolume));
            return new LoadGameResultDTO(
                PersistenceStatus.Success,
                revision,
                committedSurface.TotalVolume,
                string.Empty);
        }

        private bool TryRestoreSurface(SurfaceStateSnapshotDTO snapshot)
        {
            try
            {
                RestoreSurfaceStateResultDTO result = _restoreSurface.Invoke(
                    new RestoreSurfaceStateRequestDTO(snapshot));
                return result.Succeeded && result.Revision == snapshot.SurfaceRevision;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private LoadGameResultDTO Fail(PersistenceReason reason, PersistenceStatus status, string errorMessage)
        {
            _failurePublisher.Publish(new GamePersistenceFailedEventDTO(reason, status, errorMessage));
            return new LoadGameResultDTO(status, 0L, 0d, errorMessage);
        }
    }
}
