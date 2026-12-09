using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rowbanic.Input
{
    /// <summary>
    /// Wraps Unity's Input System actions (Player & UI maps) with seamless support for PC, Gamepad,
    /// and Mobile OnScreenControls.
    /// </summary>
    public sealed class UnityGameInputSource : IGameInputSource, IDisposable
    {
        private readonly InputActionAsset _ownedFallbackAsset;
        private readonly InputAction _moveAction;
        private readonly InputAction _interactAction;
        private readonly InputAction _attackAction;
        private readonly InputAction _sprintAction;
        private readonly InputAction _pauseAction;
        private readonly InputAction _submitAction;
        private readonly InputAction _cancelAction;

        public Vector2 MoveVector => _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
        public bool IsSprintHeld => _sprintAction != null && _sprintAction.IsPressed();

        public event Action OnInteractPressed;
        public event Action OnAttackPressed;
        public event Action OnPausePressed;
        public event Action OnSubmitPressed;
        public event Action OnCancelPressed;

        public UnityGameInputSource(InputActionAsset assetOverride = null)
        {
            InputActionAsset sourceAsset = assetOverride != null ? assetOverride : InputSystem.actions;
            if (sourceAsset == null)
            {
                _ownedFallbackAsset = CreateFallbackActions();
                sourceAsset = _ownedFallbackAsset;
            }

            InputActionMap playerMap = sourceAsset.FindActionMap("Player", throwIfNotFound: false);
            InputActionMap uiMap = sourceAsset.FindActionMap("UI", throwIfNotFound: false);

            _moveAction = playerMap?.FindAction("Move", throwIfNotFound: false);
            _interactAction = playerMap?.FindAction("Interact", throwIfNotFound: false);
            _attackAction = playerMap?.FindAction("Attack", throwIfNotFound: false);
            _sprintAction = playerMap?.FindAction("Sprint", throwIfNotFound: false);
            _pauseAction = playerMap?.FindAction("Pause", throwIfNotFound: false);
            _submitAction = uiMap?.FindAction("Submit", throwIfNotFound: false);
            _cancelAction = uiMap?.FindAction("Cancel", throwIfNotFound: false);

            Subscribe();
        }

        public void Enable()
        {
            _moveAction?.actionMap?.Enable();
            _submitAction?.actionMap?.Enable();
        }

        public void Disable()
        {
            _moveAction?.actionMap?.Disable();
        }

        public void TriggerVirtualPause()
        {
            OnPausePressed?.Invoke();
        }

        public void Dispose()
        {
            Unsubscribe();
            if (_ownedFallbackAsset != null)
            {
                _ownedFallbackAsset.Disable();
                UnityEngine.Object.Destroy(_ownedFallbackAsset);
            }
        }

        private void Subscribe()
        {
            if (_interactAction != null) _interactAction.performed += HandleInteract;
            if (_attackAction != null) _attackAction.performed += HandleAttack;
            if (_pauseAction != null) _pauseAction.performed += HandlePause;
            if (_submitAction != null) _submitAction.performed += HandleSubmit;
            if (_cancelAction != null) _cancelAction.performed += HandleCancel;
        }

        private void Unsubscribe()
        {
            if (_interactAction != null) _interactAction.performed -= HandleInteract;
            if (_attackAction != null) _attackAction.performed -= HandleAttack;
            if (_pauseAction != null) _pauseAction.performed -= HandlePause;
            if (_submitAction != null) _submitAction.performed -= HandleSubmit;
            if (_cancelAction != null) _cancelAction.performed -= HandleCancel;
        }

        private void HandleInteract(InputAction.CallbackContext _) => OnInteractPressed?.Invoke();
        private void HandleAttack(InputAction.CallbackContext _) => OnAttackPressed?.Invoke();
        private void HandlePause(InputAction.CallbackContext _) => OnPausePressed?.Invoke();
        private void HandleSubmit(InputAction.CallbackContext _) => OnSubmitPressed?.Invoke();
        private void HandleCancel(InputAction.CallbackContext _) => OnCancelPressed?.Invoke();

        private static InputActionAsset CreateFallbackActions()
        {
            var asset = ScriptableObject.CreateInstance<InputActionAsset>();
            InputActionMap player = asset.AddActionMap("Player");

            InputAction move = player.AddAction("Move", InputActionType.Value);
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            move.AddBinding("<Gamepad>/leftStick");

            InputAction interact = player.AddAction("Interact", InputActionType.Button);
            interact.AddBinding("<Keyboard>/e");
            interact.AddBinding("<Gamepad>/buttonNorth");

            InputAction attack = player.AddAction("Attack", InputActionType.Button);
            attack.AddBinding("<Keyboard>/enter");
            attack.AddBinding("<Gamepad>/buttonWest");

            InputAction sprint = player.AddAction("Sprint", InputActionType.Button);
            sprint.AddBinding("<Keyboard>/leftShift");
            sprint.AddBinding("<Gamepad>/leftStickPress");

            InputAction pause = player.AddAction("Pause", InputActionType.Button);
            pause.AddBinding("<Keyboard>/escape");
            pause.AddBinding("<Gamepad>/start");

            InputActionMap ui = asset.AddActionMap("UI");
            ui.AddAction("Submit", InputActionType.Button).AddBinding("*/{Submit}");
            ui.AddAction("Cancel", InputActionType.Button).AddBinding("*/{Cancel}");

            return asset;
        }
    }
}
