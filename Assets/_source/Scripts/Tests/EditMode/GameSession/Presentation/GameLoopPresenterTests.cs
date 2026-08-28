using System.Collections.Generic;
using MessagePipe;
using NUnit.Framework;
using SurfaceTool.GameSession.DTO;
using SurfaceTool.GameSession.DTO.Events;
using SurfaceTool.GameSession.DTO.Requests;
using SurfaceTool.GameSession.DTO.Results;
using SurfaceTool.GameSession.Domain.Models;
using SurfaceTool.GameSession.Presentation.Input;
using SurfaceTool.GameSession.Presentation.Presenters;
using SurfaceTool.SurfaceAccumulation.DTO;
using SurfaceTool.SurfaceAccumulation.DTO.Requests;
using SurfaceTool.SurfaceAccumulation.DTO.Results;
using UnityEngine;

namespace SurfaceTool.Tests.EditMode.GameSession.Presentation
{
    public sealed class GameLoopPresenterTests
    {
        [Test]
        public void FixedStep_RestartIsExclusiveAndInputOverflowIsDeduplicated()
        {
            using var model = new GameSessionModel(5d);
            var fixture = new LoopFixture(model);

            fixture.Presenter.ExecuteFixedStep(CreateStep(
                movement: Vector2.one,
                accumulate: true,
                strokeEnded: true,
                restartRequested: true,
                saveRequested: true,
                loadRequested: true));

            Assert.That(fixture.Restart.CallCount, Is.EqualTo(1));
            Assert.That(fixture.Move.CallCount, Is.Zero);
            Assert.That(fixture.Advance.CallCount, Is.Zero);
            Assert.That(fixture.Accumulate.CallCount, Is.Zero);
            Assert.That(fixture.Load.CallCount, Is.Zero);
            Assert.That(fixture.Initialize.CallCount, Is.Zero);
            Assert.That(fixture.Save.CallCount, Is.Zero);

            for (int i = 0; i < fixture.Scheduler.Capacity; i++)
            {
                Assert.That(fixture.Presenter.EnqueueInput(GameInputSignal.MoveChanged, 0d), Is.True);
            }

            Assert.That(fixture.Presenter.EnqueueInput(GameInputSignal.MoveChanged, 0d), Is.False);
            Assert.That(fixture.Presenter.EnqueueInput(GameInputSignal.MoveChanged, 0d), Is.False);
            Assert.That(fixture.InputBufferOverflow.Messages, Has.Count.EqualTo(1));
            Assert.That(fixture.InputBufferOverflow.Messages[0].Capacity, Is.EqualTo(fixture.Scheduler.Capacity));
            Assert.That(fixture.InputBufferOverflow.Messages[0].DroppedInputCount, Is.EqualTo(1L));

            fixture.Presenter.ResetTimeline();
            for (int i = 0; i < fixture.Scheduler.Capacity; i++)
            {
                fixture.Presenter.EnqueueInput(GameInputSignal.MoveChanged, 0d);
            }

            fixture.Presenter.EnqueueInput(GameInputSignal.MoveChanged, 0d);
            Assert.That(fixture.InputBufferOverflow.Messages, Has.Count.EqualTo(2));
        }

        [Test]
        public void CompletedStep_KeepsMovementAndRadiusResponsiveWithoutFurtherAccumulation()
        {
            using var model = new GameSessionModel(5d);
            model.StartRound();
            model.RecordAccumulatedVolume(5d, out _);
            model.CompleteRound();
            var fixture = new LoopFixture(model);

            fixture.Presenter.ExecuteFixedStep(CreateStep(
                movement: Vector2.right,
                accumulate: true,
                strokeEnded: true));

            Assert.That(fixture.Move.CallCount, Is.EqualTo(1));
            Assert.That(fixture.Advance.CallCount, Is.EqualTo(1));
            Assert.That(fixture.Accumulate.CallCount, Is.Zero);
            Assert.That(fixture.Save.CallCount, Is.Zero, "Finishing a stroke must not overwrite the manual checkpoint.");
        }

        [Test]
        public void NotReadyStep_DoesNotInvokeSimulationHandlers()
        {
            using var model = new GameSessionModel(5d);
            model.StartRound();
            model.BeginRestore();
            var fixture = new LoopFixture(model);

            fixture.Presenter.ExecuteFixedStep(CreateStep(
                movement: Vector2.right,
                accumulate: true));

            Assert.That(fixture.Move.CallCount, Is.Zero);
            Assert.That(fixture.Advance.CallCount, Is.Zero);
            Assert.That(fixture.Accumulate.CallCount, Is.Zero);
        }

        private static FixedStepInput CreateStep(
            Vector2 movement = default,
            bool accumulate = false,
            bool strokeEnded = false,
            bool restartRequested = false,
            bool saveRequested = false,
            bool loadRequested = false)
        {
            return new FixedStepInput(
                0L,
                FixedStepScheduler.FixedStepSeconds,
                (float)FixedStepScheduler.FixedStepSeconds,
                movement,
                accumulate,
                strokeEnded,
                restartRequested,
                saveRequested,
                loadRequested);
        }

        private static HandlerSpy<TRequest, TResult> HandlerReturning<TRequest, TResult>(TResult result)
        {
            return new HandlerSpy<TRequest, TResult>(result);
        }

        private sealed class LoopFixture
        {
            public LoopFixture(GameSessionModel model)
            {
                Move = HandlerReturning<MoveBrushRequestDTO, MoveBrushResultDTO>(
                    new MoveBrushResultDTO(SurfaceOperationStatus.Success, Vector2.zero));
                Advance = HandlerReturning<AdvanceBrushRadiusRequestDTO, AdvanceBrushRadiusResultDTO>(
                    new AdvanceBrushRadiusResultDTO(SurfaceOperationStatus.Success, 1f, 0d));
                Accumulate = HandlerReturning<ApplyAccumulationRequestDTO, ApplyAccumulationResultDTO>(
                    new ApplyAccumulationResultDTO(SurfaceOperationStatus.Success, true, 1d, 1L));
                Restart = HandlerReturning<RestartGameRequestDTO, RestartGameResultDTO>(
                    new RestartGameResultDTO(SessionOperationStatus.Success, 1L, 1L));
                Load = HandlerReturning<LoadGameRequestDTO, LoadGameResultDTO>(
                    new LoadGameResultDTO(PersistenceStatus.Success, 1L, 1d, string.Empty));
                Save = HandlerReturning<SaveGameRequestDTO, SaveGameResultDTO>(
                    new SaveGameResultDTO(PersistenceStatus.Success, 1L, string.Empty));
                Initialize = HandlerReturning<InitializeGameRequestDTO, InitializeGameResultDTO>(
                    new InitializeGameResultDTO(
                        PersistenceStatus.Success,
                        SessionOperationStatus.Success,
                        1L,
                        0d,
                        false,
                        string.Empty));
                Scheduler = new FixedStepScheduler();
                InputBufferOverflow = new RecordingPublisher<InputBufferOverflowEventDTO>();
                var persistence = new PersistencePresenter(Initialize, Load, Save);
                Presenter = new GameLoopPresenter(
                    model,
                    Scheduler,
                    persistence,
                    Move,
                    Advance,
                    Accumulate,
                    Restart,
                    InputBufferOverflow);
            }

            public GameLoopPresenter Presenter { get; }
            public FixedStepScheduler Scheduler { get; }
            public HandlerSpy<MoveBrushRequestDTO, MoveBrushResultDTO> Move { get; }
            public HandlerSpy<AdvanceBrushRadiusRequestDTO, AdvanceBrushRadiusResultDTO> Advance { get; }
            public HandlerSpy<ApplyAccumulationRequestDTO, ApplyAccumulationResultDTO> Accumulate { get; }
            public HandlerSpy<RestartGameRequestDTO, RestartGameResultDTO> Restart { get; }
            public HandlerSpy<LoadGameRequestDTO, LoadGameResultDTO> Load { get; }
            public HandlerSpy<SaveGameRequestDTO, SaveGameResultDTO> Save { get; }
            public HandlerSpy<InitializeGameRequestDTO, InitializeGameResultDTO> Initialize { get; }
            public RecordingPublisher<InputBufferOverflowEventDTO> InputBufferOverflow { get; }
        }

        private sealed class HandlerSpy<TRequest, TResult> : IRequestHandler<TRequest, TResult>
        {
            private readonly TResult _result;

            public HandlerSpy(TResult result)
            {
                _result = result;
            }

            public List<TRequest> Requests { get; } = new List<TRequest>();
            public int CallCount => Requests.Count;
            public TRequest LastRequest => Requests[Requests.Count - 1];

            public TResult Invoke(TRequest request)
            {
                Requests.Add(request);
                return _result;
            }
        }

        private sealed class RecordingPublisher<T> : IPublisher<T>
        {
            public List<T> Messages { get; } = new List<T>();

            public void Publish(T message)
            {
                Messages.Add(message);
            }
        }
    }
}
