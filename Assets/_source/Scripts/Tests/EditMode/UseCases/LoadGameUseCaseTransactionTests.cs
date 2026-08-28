using System;
using System.Collections.Generic;
using MessagePipe;
using NUnit.Framework;
using SurfaceTool.GameSession.UseCases;
using SurfaceTool.GameSession.UseCases.Persistence;
using SurfaceTool.GameSession.UseCases.Ports;
using SurfaceTool.GameSession.DTO;
using SurfaceTool.GameSession.DTO.Events;
using SurfaceTool.GameSession.DTO.Requests;
using SurfaceTool.GameSession.DTO.Results;
using SurfaceTool.GameSession.Domain.Models;
using SurfaceTool.SurfaceAccumulation.DTO;
using SurfaceTool.SurfaceAccumulation.DTO.Requests;
using SurfaceTool.SurfaceAccumulation.DTO.Results;
using SurfaceTool.SurfaceAccumulation.DTO.Snapshots;
using UnityEngine;

namespace SurfaceTool.Tests.EditMode.UseCases
{
    public sealed class LoadGameUseCaseTransactionTests
    {
        [Test]
        public void SessionCommitFailure_RollsBackAndAbortsEvenWhenRollbackCannotBeConfirmed()
        {
            SurfaceStateSnapshotDTO savedSurface = CreateSnapshot(0.5f, 4L);
            SurfaceStateSnapshotDTO rollbackSurface = CreateSnapshot(0.1f, 7L);
            using TestContext successfulRollback = CreateContext(savedSurface, rollbackSurface);
            successfulRollback.Restore.Handler = snapshot =>
                snapshot.SurfaceRevision == savedSurface.SurfaceRevision
                    ? new RestoreSurfaceStateResultDTO(
                        SurfaceOperationStatus.Success,
                        snapshot.SurfaceRevision,
                        CalculateExpectedVolume(snapshot) + 1d)
                    : Success(snapshot);

            LoadGameResultDTO successfulRollbackResult = successfulRollback.UseCase.Invoke(
                new LoadGameRequestDTO(PersistenceReason.Startup));

            Assert.That(successfulRollbackResult.Status, Is.EqualTo(PersistenceStatus.InvalidData));
            Assert.That(successfulRollback.Session.IsReady, Is.True);
            Assert.That(successfulRollback.Session.RoundState, Is.EqualTo(SessionRoundState.Idle));
            Assert.That(successfulRollback.Restore.Requests, Has.Count.EqualTo(2));
            AssertSnapshotsEqual(rollbackSurface, successfulRollback.Restore.Requests[1]);

            foreach (bool rollbackThrows in new[] { false, true })
            {
                using TestContext failedRollback = CreateContext(savedSurface, rollbackSurface);
                failedRollback.Restore.Handler = snapshot =>
                {
                    if (snapshot.SurfaceRevision == savedSurface.SurfaceRevision)
                    {
                        return new RestoreSurfaceStateResultDTO(
                            SurfaceOperationStatus.Success,
                            snapshot.SurfaceRevision,
                            CalculateExpectedVolume(snapshot) + 1d);
                    }

                    if (rollbackThrows)
                    {
                        throw new InvalidOperationException("rollback handler failure");
                    }

                    return new RestoreSurfaceStateResultDTO(
                        SurfaceOperationStatus.Success,
                        snapshot.SurfaceRevision + 1L,
                        CalculateExpectedVolume(snapshot));
                };

                LoadGameResultDTO failedRollbackResult = failedRollback.UseCase.Invoke(
                    new LoadGameRequestDTO(PersistenceReason.Startup));

                Assert.That(failedRollbackResult.Status, Is.EqualTo(PersistenceStatus.InvalidData));
                Assert.That(failedRollbackResult.ErrorMessage, Does.Contain("restored surface volume"));
                Assert.That(failedRollbackResult.ErrorMessage, Does.Contain("Surface rollback also failed"));
                Assert.That(failedRollbackResult.ErrorMessage, Does.Not.Contain("rollback handler failure"));
                Assert.That(failedRollback.Session.IsReady, Is.True);
                Assert.That(failedRollback.Session.RoundState, Is.EqualTo(SessionRoundState.Idle));
                Assert.That(failedRollback.Restore.Requests, Has.Count.EqualTo(2));
            }
        }

        [Test]
        public void GameLoadedPublisherFailure_DoesNotRollbackCommittedTransaction()
        {
            using TestContext context = CreateContext(CreateSnapshot(0.5f, 4L));
            context.LoadedPublisher.PublishException = new InvalidOperationException("publish failed");

            InvalidOperationException exception = Assert.Throws<InvalidOperationException>(
                () => context.UseCase.Invoke(new LoadGameRequestDTO(PersistenceReason.Startup)));

            Assert.That(exception.Message, Is.EqualTo("publish failed"));
            Assert.That(context.Session.IsReady, Is.True);
            Assert.That(context.Session.RoundState, Is.EqualTo(SessionRoundState.Running));
            Assert.That(context.Restore.Requests, Has.Count.EqualTo(1));
        }

        private static TestContext CreateContext(
            SurfaceStateSnapshotDTO savedSurface,
            SurfaceStateSnapshotDTO? rollbackSurface = null)
        {
            var savedSession = new GameSessionStateData(RoundState.Running, 10d, 3L);
            var saveData = new GameSaveData(
                GameSaveData.CurrentSchemaVersion,
                123L,
                savedSurface,
                savedSession);
            var repository = new RepositoryStub(
                new GameSaveReadResult(PersistenceStatus.Success, saveData, string.Empty));
            var session = new GameSessionModel(10d);
            var capture = new CaptureHandlerStub(rollbackSurface ?? CreateSnapshot(0.25f, 2L));
            var restore = new RestoreHandlerStub { Handler = Success };
            var loadedPublisher = new RecordingPublisher<GameLoadedEventDTO>();
            var failedPublisher = new RecordingPublisher<GamePersistenceFailedEventDTO>();
            var useCase = new LoadGameUseCase(
                session,
                repository,
                capture,
                restore,
                loadedPublisher,
                failedPublisher);
            return new TestContext(useCase, session, restore, loadedPublisher);
        }

        private static RestoreSurfaceStateResultDTO Success(SurfaceStateSnapshotDTO snapshot)
        {
            return new RestoreSurfaceStateResultDTO(
                SurfaceOperationStatus.Success,
                snapshot.SurfaceRevision,
                CalculateExpectedVolume(snapshot));
        }

        private static SurfaceStateSnapshotDTO CreateSnapshot(float uniformHeight, long revision)
        {
            return new SurfaceStateSnapshotDTO(
                2,
                2,
                new Vector2(2f, 2f),
                Vector2.zero,
                1f,
                new[] { uniformHeight, uniformHeight, uniformHeight, uniformHeight },
                Vector2.zero,
                0d,
                revision);
        }

        private static double CalculateExpectedVolume(SurfaceStateSnapshotDTO snapshot)
        {
            double cellArea =
                (snapshot.WorldSize.x / (snapshot.Width - 1)) *
                (snapshot.WorldSize.y / (snapshot.Height - 1));
            double volume = 0d;
            for (int z = 0; z < snapshot.Height; z++)
            {
                double zWeight = z == 0 || z == snapshot.Height - 1 ? 0.5d : 1d;
                for (int x = 0; x < snapshot.Width; x++)
                {
                    double xWeight = x == 0 || x == snapshot.Width - 1 ? 0.5d : 1d;
                    volume += snapshot.GetHeight((z * snapshot.Width) + x) * cellArea * xWeight * zWeight;
                }
            }

            return volume;
        }

        private static void AssertSnapshotsEqual(
            SurfaceStateSnapshotDTO expected,
            SurfaceStateSnapshotDTO actual)
        {
            Assert.That(actual.WorldSize, Is.EqualTo(expected.WorldSize));
            Assert.That(actual.GridOrigin, Is.EqualTo(expected.GridOrigin));
            Assert.That(actual.BrushPosition, Is.EqualTo(expected.BrushPosition));
            Assert.That(actual.BrushRadiusPhase, Is.EqualTo(expected.BrushRadiusPhase));
            Assert.That(actual.SurfaceRevision, Is.EqualTo(expected.SurfaceRevision));
            Assert.That(actual.ConfigurationVersion, Is.EqualTo(expected.ConfigurationVersion));
            Assert.That(actual.CopyHeights(), Is.EqualTo(expected.CopyHeights()));
        }

        private sealed class TestContext : IDisposable
        {
            public TestContext(
                LoadGameUseCase useCase,
                GameSessionModel session,
                RestoreHandlerStub restore,
                RecordingPublisher<GameLoadedEventDTO> loadedPublisher)
            {
                UseCase = useCase;
                Session = session;
                Restore = restore;
                LoadedPublisher = loadedPublisher;
            }

            public LoadGameUseCase UseCase { get; }
            public GameSessionModel Session { get; }
            public RestoreHandlerStub Restore { get; }
            public RecordingPublisher<GameLoadedEventDTO> LoadedPublisher { get; }

            public void Dispose()
            {
                Session.Dispose();
            }
        }

        private sealed class RepositoryStub : IGameSaveRepository
        {
            private readonly GameSaveReadResult _readResult;

            public RepositoryStub(GameSaveReadResult readResult)
            {
                _readResult = readResult;
            }

            public GameSaveWriteResult Write(GameSaveData data)
            {
                throw new NotSupportedException();
            }

            public GameSaveReadResult Read()
            {
                return _readResult;
            }
        }

        private sealed class CaptureHandlerStub :
            IRequestHandler<CaptureSurfaceStateRequestDTO, SurfaceStateSnapshotDTO>
        {
            private readonly SurfaceStateSnapshotDTO _snapshot;

            public CaptureHandlerStub(SurfaceStateSnapshotDTO snapshot)
            {
                _snapshot = snapshot;
            }

            public SurfaceStateSnapshotDTO Invoke(CaptureSurfaceStateRequestDTO request) => _snapshot;
        }

        private sealed class RestoreHandlerStub :
            IRequestHandler<RestoreSurfaceStateRequestDTO, RestoreSurfaceStateResultDTO>
        {
            public readonly List<SurfaceStateSnapshotDTO> Requests = new List<SurfaceStateSnapshotDTO>();
            public Func<SurfaceStateSnapshotDTO, RestoreSurfaceStateResultDTO> Handler { get; set; }

            public RestoreSurfaceStateResultDTO Invoke(RestoreSurfaceStateRequestDTO request)
            {
                Requests.Add(request.Snapshot);
                return Handler(request.Snapshot);
            }
        }

        private sealed class RecordingPublisher<T> : IPublisher<T>
        {
            public Exception PublishException { get; set; }

            public void Publish(T message)
            {
                if (PublishException != null)
                {
                    throw PublishException;
                }
            }
        }
    }
}
