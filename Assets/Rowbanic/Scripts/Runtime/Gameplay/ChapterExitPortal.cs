using System;
using Rowbanic.Core;
using UnityEngine;

namespace Rowbanic.Gameplay
{
    /// <summary>
    /// End-of-chapter waystone portal that completes the active Story Mode chapter when unlocked.
    /// </summary>
    public sealed class ChapterExitPortal : MonoBehaviour, IInteractable
    {
        [SerializeField] private string portalName = "Eastern Waystone";
        [SerializeField] private string requiredStoryFlag = "met_elder_rowan";
        [SerializeField] private string lockedHintMessage = "Speak with Elder Rowan first to attune the Waystone.";
        [SerializeField] private string portalObjectiveFlag = "entered_eastern_waystone";

        public event Action<string> OnPortalLockedFeedback;

        public string DisplayPrompt =>
            IsUnlocked() ? $"Enter {portalName}" : $"{portalName} (Locked)";

        public Transform InteractionTransform => transform;

        public void Configure(string displayName, string requiredFlag, string objectiveFlag)
        {
            portalName = displayName;
            requiredStoryFlag = requiredFlag;
            portalObjectiveFlag = objectiveFlag;
        }

        public bool CanInteract(GameObject interactor)
        {
            return GameServices.Bootstrapper == null ||
                   GameServices.Bootstrapper.CurrentState == GameState.Playing;
        }

        public bool IsUnlocked()
        {
            if (string.IsNullOrWhiteSpace(requiredStoryFlag))
                return true;

            return GameServices.Story != null && GameServices.Story.HasFlag(requiredStoryFlag);
        }

        public void Interact(GameObject interactor)
        {
            if (!IsUnlocked())
            {
                GameServices.Audio?.PlaySfx(AssetCatalog.Audio.SfxUiClick);
                OnPortalLockedFeedback?.Invoke(lockedHintMessage);
                return;
            }

            if (!string.IsNullOrWhiteSpace(portalObjectiveFlag))
                GameServices.Story?.SetFlag(portalObjectiveFlag, true);

            GameServices.Audio?.PlaySfx(AssetCatalog.Audio.SfxChapterClear);
            GameServices.Story?.CompleteActiveChapter();
            GameServices.Bootstrapper?.SaveCurrentProgress(0, interactor.transform.position);
            GameServices.Bootstrapper?.SetState(GameState.ChapterComplete);
        }
    }
}
