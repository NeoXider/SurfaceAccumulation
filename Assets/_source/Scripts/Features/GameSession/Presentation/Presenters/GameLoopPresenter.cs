using System;
using MessagePipe;
using SurfaceTool.GameSession.DTO;
using SurfaceTool.GameSession.DTO.Events;
using SurfaceTool.GameSession.DTO.Requests;
using SurfaceTool.GameSession.DTO.Results;
using SurfaceTool.GameSession.Domain.Models;
using SurfaceTool.GameSession.Presentation.Input;
using SurfaceTool.SurfaceAccumulation.DTO.Requests;
using SurfaceTool.SurfaceAccumulation.DTO.Results;
using UnityEngine;

namespace SurfaceTool.GameSession.Presentation.Presenters
{
    /// <summary>Translates deterministic input steps into one MessagePipe request per gameplay action.</summary>
    public sealed class GameLoopPresenter : IFixedStepInputConsumer
    {
        private readonly GameSessionModel _session;
        private readonly FixedStepScheduler _scheduler;
        private readonly PersistencePresenter _persistence;
        private readonly IRequestHandler<MoveBrushRequestDTO, MoveBrushResultDTO> _moveBrush;
        private readonly IRequestHandler<AdvanceBrushRadiusRequestDTO, AdvanceBrushRadiusResultDTO> _advanceBrushRadius;
        private readonly IRequestHandler<ApplyAccumulationRequestDTO, ApplyAccumulationResultDTO> _applyAccumulation;
        private readonly IRequestHandler<RestartGameRequestDTO, RestartGameResultDTO> _restartGame;
        private readonly IPublisher<InputBufferOverflowEventDTO> _inputBufferOverflowPublisher;
        private bool _inputBufferOverflowPublished;

        public GameLoopPresenter(
            GameSessionModel session,
            FixedStepScheduler scheduler,
            PersistencePresenter persistence,
            IRequestHandler<MoveBrushRequestDTO, MoveBrushResultDTO> moveBrush,
            IRequestHandler<AdvanceBrushRadiusRequestDTO, AdvanceBrushRadiusResultDTO> advanceBrushRadius,
            IRequestHandler<ApplyAccumulationRequestDTO, ApplyAccumulationResultDTO> applyAccumulation,
            IRequestHandler<RestartGameRequestDTO, RestartGameResultDTO> restartGame,
            IPublisher<InputBufferOverflowEventDTO> inputBufferOverflowPublisher)
        {
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
            _persistence = persistence ?? throw new ArgumentNullException(nameof(persistence));
            _moveBrush = moveBrush ?? throw new ArgumentNullException(nameof(moveBrush));
            _advanceBrushRadius = advanceBrushRadius ?? throw new ArgumentNullException(nameof(advanceBrushRadius));
            _applyAccumulation = applyAccumulation ?? throw new ArgumentNullException(nameof(applyAccumulation));
            _restartGame = restartGame ?? throw new ArgumentNullException(nameof(restartGame));
            _inputBufferOverflowPublisher = inputBufferOverflowPublisher ??
                throw new ArgumentNullException(nameof(inputBufferOverflowPublisher));
        }

        public long StepCount => _scheduler.StepCount;
        public long DroppedInputCount => _scheduler.DroppedInputCount;

        public void ResetTimeline()
        {
            _scheduler.Reset();
            _inputBufferOverflowPublished = false;
        }

        public bool EnqueueInput(GameInputSignal signal, double timestamp, Vector2 value = default)
        {
            bool accepted = _scheduler.Enqueue(signal, timestamp, value);
            if (!accepted && !_inputBufferOverflowPublished)
            {
                _inputBufferOverflowPublished = true;
                _inputBufferOverflowPublisher.Publish(
                    new InputBufferOverflowEventDTO(_scheduler.Capacity, _scheduler.DroppedInputCount));
            }

            return accepted;
        }

        public int AdvanceTo(double frameTimestamp)
        {
            return _scheduler.AdvanceTo(frameTimestamp, this);
        }

        /// <inheritdoc />
        public void ExecuteFixedStep(FixedStepInput input)
        {
            if (input.RestartRequested)
            {
                _restartGame.Invoke(default);
                return;
            }

            if (input.LoadRequested)
            {
                _persistence.Load(PersistenceReason.Manual);
                return;
            }

            if (_session.IsReady)
            {
                _moveBrush.Invoke(new MoveBrushRequestDTO(input.Movement, input.DeltaTime));
                _advanceBrushRadius.Invoke(new AdvanceBrushRadiusRequestDTO(input.DeltaTime));
                if (_session.RoundState == SessionRoundState.Running && input.Accumulate)
                {
                    _applyAccumulation.Invoke(new ApplyAccumulationRequestDTO(input.DeltaTime));
                }
            }

            if (input.SaveRequested)
            {
                _persistence.Save(PersistenceReason.Manual);
            }
        }
    }
}
