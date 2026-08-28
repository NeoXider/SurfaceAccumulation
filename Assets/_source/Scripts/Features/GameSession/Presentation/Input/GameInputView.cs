using System;
using SurfaceTool.GameSession.Presentation.Presenters;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace SurfaceTool.GameSession.Presentation.Input
{
    /// <summary>Adapts keyboard callbacks to the presenter's timestamped input queue.</summary>
    public sealed class GameInputView : MonoBehaviour
    {
        private InputAction _moveAction;
        private InputAction _accumulateAction;
        private InputAction _restartAction;
        private InputAction _saveAction;
        private InputAction _loadAction;
        private GameLoopPresenter _presenter;
        private double _timeOrigin;
        private bool _isPaused;
        private bool _hasFocus = true;

        /// <summary>Binds a plain presenter without exposing a DI framework to this assembly.</summary>
        public void Bind(GameLoopPresenter presenter)
        {
            _presenter = presenter ?? throw new ArgumentNullException(nameof(presenter));
            StartFreshTimeline();
        }

        public void Unbind()
        {
            _presenter = null;
        }

        private void Awake()
        {
            CreateActions();
        }

        private void OnEnable()
        {
            _isPaused = false;
            _hasFocus = Application.isFocused;
            StartFreshTimeline();
            SetActionsEnabled(true);
        }

        private void Update()
        {
            if (_presenter != null)
            {
                _presenter.AdvanceTo(Math.Max(0d, InputState.currentTime - _timeOrigin));
            }
        }

        private void OnDisable()
        {
            SetActionsEnabled(false);
        }

        private void OnApplicationPause(bool isPaused)
        {
            _isPaused = isPaused;
            if (!isPaused && _hasFocus)
            {
                StartFreshTimeline();
            }
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            _hasFocus = hasFocus;
            if (hasFocus && !_isPaused)
            {
                StartFreshTimeline();
            }
        }

        private void OnDestroy()
        {
            DisposeActions();
        }

        private void CreateActions()
        {
            _moveAction = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _moveAction.performed += OnMovePerformed;
            _moveAction.canceled += OnMoveCancelled;

            _accumulateAction = CreateButtonAction("Accumulate", "<Keyboard>/space", OnAccumulatePerformed);
            _accumulateAction.canceled += OnAccumulateCancelled;
            _restartAction = CreateButtonAction("Restart", "<Keyboard>/r", OnRestartPerformed);
            _saveAction = CreateButtonAction("Save", "<Keyboard>/f5", OnSavePerformed);
            _loadAction = CreateButtonAction("Load", "<Keyboard>/f9", OnLoadPerformed);
        }

        private static InputAction CreateButtonAction(
            string name,
            string binding,
            Action<InputAction.CallbackContext> performed)
        {
            var action = new InputAction(name, InputActionType.Button, binding);
            action.performed += performed;
            return action;
        }

        private void SetActionsEnabled(bool isEnabled)
        {
            SetActionEnabled(_moveAction, isEnabled);
            SetActionEnabled(_accumulateAction, isEnabled);
            SetActionEnabled(_restartAction, isEnabled);
            SetActionEnabled(_saveAction, isEnabled);
            SetActionEnabled(_loadAction, isEnabled);
        }

        private static void SetActionEnabled(InputAction action, bool isEnabled)
        {
            if (isEnabled)
            {
                action.Enable();
            }
            else
            {
                action.Disable();
            }
        }

        private void DisposeActions()
        {
            _moveAction?.Dispose();
            _accumulateAction?.Dispose();
            _restartAction?.Dispose();
            _saveAction?.Dispose();
            _loadAction?.Dispose();
        }

        private void StartFreshTimeline()
        {
            _timeOrigin = InputState.currentTime;
            _presenter?.ResetTimeline();
        }

        private void OnMovePerformed(InputAction.CallbackContext context)
        {
            Queue(GameInputSignal.MoveChanged, context, context.ReadValue<Vector2>());
        }

        private void OnMoveCancelled(InputAction.CallbackContext context)
        {
            Queue(GameInputSignal.MoveChanged, context, Vector2.zero);
        }

        private void OnAccumulatePerformed(InputAction.CallbackContext context)
        {
            Queue(GameInputSignal.AccumulateStarted, context);
        }

        private void OnAccumulateCancelled(InputAction.CallbackContext context)
        {
            Queue(GameInputSignal.AccumulateEnded, context);
        }

        private void OnRestartPerformed(InputAction.CallbackContext context)
        {
            Queue(GameInputSignal.RestartRequested, context);
        }

        private void OnSavePerformed(InputAction.CallbackContext context)
        {
            Queue(GameInputSignal.SaveRequested, context);
        }

        private void OnLoadPerformed(InputAction.CallbackContext context)
        {
            Queue(GameInputSignal.LoadRequested, context);
        }

        private void Queue(GameInputSignal signal, InputAction.CallbackContext context, Vector2 value = default)
        {
            if (_presenter == null)
            {
                return;
            }

            double timestamp = Math.Max(0d, context.time - _timeOrigin);
            _presenter.EnqueueInput(signal, timestamp, value);
        }
    }
}
