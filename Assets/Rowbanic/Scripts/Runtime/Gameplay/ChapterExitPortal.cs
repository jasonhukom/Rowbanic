using System;
using Rowbanic.Core;
using Rowbanic.PackTools;
using Rowbanic.Story;
using UnityEngine;

namespace Rowbanic.Gameplay
{
    /// <summary>
    /// End-of-chapter portal that plays any completion dialogue and completes the active Story Mode chapter.
    /// </summary>
    public sealed class ChapterExitPortal : MonoBehaviour, IInteractable
    {
        [SerializeField] private string portalName = "Chapter Exit";
        [SerializeField] private string requiredStoryFlag = "ch01_bridge_complete";
        [SerializeField] private string lockedHintMessage = "Complete the current story conversation first.";
        [SerializeField] private string portalObjectiveFlag = string.Empty;

        private bool _awaitingCompletionDialogue;

        public event Action<string> OnPortalLockedFeedback;

        public string DisplayPrompt =>
            IsUnlocked() ? $"Enter {portalName}" : $"{portalName} (Locked)";

        public Transform InteractionTransform => transform;

        public void Configure(
            string displayName,
            string requiredFlag,
            string objectiveFlag = "",
            string lockedHint = "")
        {
            portalName = displayName;
            requiredStoryFlag = requiredFlag;
            portalObjectiveFlag = objectiveFlag ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(lockedHint))
                lockedHintMessage = lockedHint;
        }

        private void OnDisable()
        {
            if (_awaitingCompletionDialogue && GameServices.Dialogue != null)
            {
                GameServices.Dialogue.OnDialogueEnded -= HandleCompletionDialogueEnded;
                _awaitingCompletionDialogue = false;
            }
        }

        public bool CanInteract(GameObject interactor)
        {
            return !_awaitingCompletionDialogue &&
                   (GameServices.Bootstrapper == null ||
                    GameServices.Bootstrapper.CurrentState == GameState.Playing);
        }

        public bool IsUnlocked()
        {
            RowbanicStoryBinding binding = GetComponent<RowbanicStoryBinding>();
            if (binding != null)
            {
                if (binding.requireFlags == null || binding.requireFlags.Length == 0)
                    return true;

                if (GameServices.Story == null)
                    return false;

                foreach (string flag in binding.requireFlags)
                {
                    if (!string.IsNullOrWhiteSpace(flag) && !GameServices.Story.HasFlag(flag))
                        return false;
                }
                return true;
            }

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

            StoryChapterData active = GameServices.Story?.ActiveChapter;
            string outroId = active != null ? active.completionDialogueId : string.Empty;
            if (!string.IsNullOrWhiteSpace(outroId) && GameServices.Dialogue != null && !GameServices.Dialogue.IsRunning)
            {
                _awaitingCompletionDialogue = true;
                GameServices.Dialogue.OnDialogueEnded += HandleCompletionDialogueEnded;
                if (GameServices.Dialogue.StartDialogue(outroId))
                    return;

                GameServices.Dialogue.OnDialogueEnded -= HandleCompletionDialogueEnded;
                _awaitingCompletionDialogue = false;
            }

            FinalizeChapterCompletion(interactor != null ? interactor.transform.position : Vector3.zero);
        }

        private void HandleCompletionDialogueEnded()
        {
            if (!_awaitingCompletionDialogue)
                return;

            _awaitingCompletionDialogue = false;
            if (GameServices.Dialogue != null)
                GameServices.Dialogue.OnDialogueEnded -= HandleCompletionDialogueEnded;

            TopDownPlayerController2D player = FindFirstObjectByType<TopDownPlayerController2D>();
            FinalizeChapterCompletion(player != null ? player.transform.position : Vector3.zero);
        }

        private static void FinalizeChapterCompletion(Vector3 playerPos)
        {
            GameServices.Audio?.PlaySfx(AssetCatalog.Audio.SfxChapterClear);
            GameServices.Story?.CompleteActiveChapter();
            GameServices.Bootstrapper?.SaveCurrentProgress(0, playerPos);
            GameServices.Bootstrapper?.SetState(GameState.ChapterComplete);
        }
    }
}
