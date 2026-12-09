using Rowbanic.Core;
using UnityEngine;
using UnityEngine.InputSystem.OnScreen;
using UnityEngine.UI;

namespace Rowbanic.Input
{
    /// <summary>
    /// Displays a mobile virtual joystick and touch action buttons on mobile/touch devices
    /// (or when toggled to AlwaysShow in Settings for testing on PC).
    /// </summary>
    public sealed class MobileControlsOverlay : MonoBehaviour
    {
        [SerializeField] private GameObject controlsContainer;
        [SerializeField] private OnScreenStick virtualStick;
        [SerializeField] private OnScreenButton interactButton;
        [SerializeField] private OnScreenButton attackButton;
        [SerializeField] private OnScreenButton sprintButton;
        [SerializeField] private Button pauseTouchButton;

        public void BindRuntimeElements(
            GameObject container,
            OnScreenStick stick,
            OnScreenButton interact,
            OnScreenButton attack,
            OnScreenButton sprint,
            Button pauseButton)
        {
            controlsContainer = container;
            virtualStick = stick;
            interactButton = interact;
            attackButton = attack;
            sprintButton = sprint;
            pauseTouchButton = pauseButton;

            if (pauseTouchButton != null)
            {
                pauseTouchButton.onClick.RemoveListener(HandlePauseClicked);
                pauseTouchButton.onClick.AddListener(HandlePauseClicked);
            }

            RefreshVisibility();
        }

        private void OnEnable()
        {
            if (GameServices.Platform != null)
                GameServices.Platform.OnTouchVisibilityChanged += RefreshVisibility;

            if (GameServices.Bootstrapper != null)
                GameServices.Bootstrapper.OnGameStateChanged += HandleGameStateChanged;

            if (pauseTouchButton != null)
            {
                pauseTouchButton.onClick.RemoveListener(HandlePauseClicked);
                pauseTouchButton.onClick.AddListener(HandlePauseClicked);
            }

            RefreshVisibility();
        }

        private void OnDisable()
        {
            if (GameServices.Platform != null)
                GameServices.Platform.OnTouchVisibilityChanged -= RefreshVisibility;

            if (GameServices.Bootstrapper != null)
                GameServices.Bootstrapper.OnGameStateChanged -= HandleGameStateChanged;
        }

        private void HandleGameStateChanged(GameState _)
        {
            RefreshVisibility();
        }

        private void HandlePauseClicked()
        {
            GameServices.Input?.TriggerVirtualPause();
        }

        public void RefreshVisibility()
        {
            if (controlsContainer == null)
                return;

            bool touchAllowed = GameServices.Platform != null && GameServices.Platform.ShouldShowTouchControls;
            bool isPlayingState = GameServices.Bootstrapper == null ||
                                  GameServices.Bootstrapper.CurrentState == GameState.Playing;

            controlsContainer.SetActive(touchAllowed && isPlayingState);
        }
    }
}
