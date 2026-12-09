using System;
using UnityEngine;

namespace Rowbanic.Input
{
    /// <summary>
    /// Unified cross-platform input contract supporting PC Keyboard/Mouse, Gamepad, and Mobile Touch controls.
    /// </summary>
    public interface IGameInputSource
    {
        Vector2 MoveVector { get; }
        bool IsSprintHeld { get; }

        event Action OnInteractPressed;
        event Action OnAttackPressed;
        event Action OnPausePressed;
        event Action OnSubmitPressed;
        event Action OnCancelPressed;

        void Enable();
        void Disable();
        void TriggerVirtualPause();
    }
}
