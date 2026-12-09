using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Rowbanic.Core
{
    /// <summary>
    /// Target runtime platform family.
    /// </summary>
    public enum PlatformFamily
    {
        Desktop = 0,
        Mobile = 1
    }

    /// <summary>
    /// Controls visibility behavior for the on-screen mobile touch controls overlay.
    /// </summary>
    public enum MobileControlsVisibilityMode
    {
        Auto = 0,
        AlwaysShow = 1,
        AlwaysHide = 2
    }

    /// <summary>
    /// Abstracts PC vs Mobile runtime behavior, touch control visibility, and frame-rate defaults.
    /// </summary>
    public sealed class PlatformService
    {
        private readonly bool _isMobilePlatform;
        private bool _hasTouchDevice;
        private MobileControlsVisibilityMode _visibilityMode;

        public event Action OnTouchVisibilityChanged;

        /// <summary>
        /// Gets the active platform family (Desktop or Mobile).
        /// </summary>
        public PlatformFamily CurrentPlatform => _isMobilePlatform ? PlatformFamily.Mobile : PlatformFamily.Desktop;

        /// <summary>
        /// Gets or sets how on-screen touch controls should be displayed.
        /// </summary>
        public MobileControlsVisibilityMode VisibilityMode
        {
            get => _visibilityMode;
            set
            {
                if (_visibilityMode == value)
                    return;

                _visibilityMode = value;
                OnTouchVisibilityChanged?.Invoke();
            }
        }

        /// <summary>
        /// Gets whether touch hardware is currently present.
        /// </summary>
        public bool HasTouchDevice
        {
            get => _hasTouchDevice;
            set
            {
                if (_hasTouchDevice == value)
                    return;

                _hasTouchDevice = value;
                if (_visibilityMode == MobileControlsVisibilityMode.Auto)
                    OnTouchVisibilityChanged?.Invoke();
            }
        }

        /// <summary>
        /// Returns true when the on-screen virtual stick and touch action buttons should be visible.
        /// </summary>
        public bool ShouldShowTouchControls
        {
            get
            {
                switch (_visibilityMode)
                {
                    case MobileControlsVisibilityMode.AlwaysShow:
                        return true;
                    case MobileControlsVisibilityMode.AlwaysHide:
                        return false;
                    case MobileControlsVisibilityMode.Auto:
                    default:
                        return _isMobilePlatform || _hasTouchDevice;
                }
            }
        }

        /// <summary>
        /// Returns a human-readable interact prompt label tailored to the active input context.
        /// </summary>
        public string InteractPromptHint => ShouldShowTouchControls ? "Tap Interact" : "Press [E]";

        public PlatformService(
            bool isMobilePlatform,
            bool hasTouchDevice,
            MobileControlsVisibilityMode visibilityMode = MobileControlsVisibilityMode.Auto)
        {
            _isMobilePlatform = isMobilePlatform;
            _hasTouchDevice = hasTouchDevice;
            _visibilityMode = visibilityMode;
        }

        /// <summary>
        /// Creates a PlatformService reflecting the live Unity runtime environment.
        /// </summary>
        public static PlatformService CreateFromUnityEnvironment(
            MobileControlsVisibilityMode visibilityMode = MobileControlsVisibilityMode.Auto)
        {
            bool isMobile = Application.isMobilePlatform;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            isMobile = true;
#endif
            bool hasTouch = Touchscreen.current != null;
            return new PlatformService(isMobile, hasTouch, visibilityMode);
        }

        /// <summary>
        /// Applies sensible frame-rate and sleep defaults for PC or Mobile.
        /// </summary>
        public void ApplyPlatformPerformanceDefaults()
        {
            if (CurrentPlatform == PlatformFamily.Mobile)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = 60;
                Screen.sleepTimeout = SleepTimeout.NeverSleep;
            }
            else
            {
                Application.targetFrameRate = -1;
                Screen.sleepTimeout = SleepTimeout.SystemSetting;
            }
        }
    }
}
