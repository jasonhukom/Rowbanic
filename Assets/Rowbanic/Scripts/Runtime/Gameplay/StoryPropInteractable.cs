using Rowbanic.Core;
using UnityEngine;

namespace Rowbanic.Gameplay
{
    /// <summary>Interactive story object with optional flag gates and a one-time dialogue.</summary>
    public sealed class StoryPropInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "Story Object";
        [SerializeField] private string interactVerb = "Inspect";
        [SerializeField] private string dialogueSequenceId = string.Empty;
        [SerializeField] private string requiredStoryFlag = string.Empty;
        [SerializeField] private string setFlagOnInteract = string.Empty;
        [SerializeField] private string completeObjectiveId = string.Empty;
        [SerializeField] private string lockedMessage = "You are not ready for this yet.";
        [SerializeField] private string resultMessage = string.Empty;

        public string DisplayPrompt => IsUsed()
            ? $"{displayName} (Done)"
            : IsLocked() ? $"{displayName} (Not ready)" : $"{interactVerb} {displayName}";
        public Transform InteractionTransform => transform;

        public void Configure(
            string objectName,
            string sequenceId,
            string requiredFlag = "",
            string setFlag = "",
            string objectiveId = "",
            string verb = "Inspect",
            string lockedHint = "")
        {
            displayName = objectName;
            dialogueSequenceId = sequenceId ?? string.Empty;
            requiredStoryFlag = requiredFlag ?? string.Empty;
            setFlagOnInteract = setFlag ?? string.Empty;
            completeObjectiveId = objectiveId ?? string.Empty;
            interactVerb = verb;
            if (!string.IsNullOrWhiteSpace(lockedHint))
                lockedMessage = lockedHint;
        }

        public bool CanInteract(GameObject interactor)
        {
            return !IsUsed() &&
                   (GameServices.Bootstrapper == null ||
                    GameServices.Bootstrapper.CurrentState == GameState.Playing);
        }

        public void Interact(GameObject interactor)
        {
            if (IsLocked())
            {
                ShowToast(lockedMessage);
                return;
            }

            if (!string.IsNullOrWhiteSpace(dialogueSequenceId) &&
                GameServices.Dialogue != null &&
                !GameServices.Dialogue.StartDialogue(dialogueSequenceId))
            {
                ShowToast("That story moment is unavailable right now.");
                return;
            }

            if (!string.IsNullOrWhiteSpace(setFlagOnInteract))
                GameServices.Story?.SetFlag(setFlagOnInteract, true);

            if (!string.IsNullOrWhiteSpace(completeObjectiveId))
                GameServices.Story?.CompleteObjective(completeObjectiveId);

            if (!string.IsNullOrWhiteSpace(resultMessage))
                ShowToast(resultMessage);
        }

        private bool IsLocked()
        {
            return !string.IsNullOrWhiteSpace(requiredStoryFlag) &&
                   (GameServices.Story == null || !GameServices.Story.HasFlag(requiredStoryFlag));
        }

        private bool IsUsed()
        {
            return !string.IsNullOrWhiteSpace(setFlagOnInteract) &&
                   GameServices.Story != null &&
                   GameServices.Story.HasFlag(setFlagOnInteract);
        }

        private static void ShowToast(string message)
        {
            FindFirstObjectByType<Rowbanic.UI.HudController>()?.ShowToast(message);
        }
    }
}
