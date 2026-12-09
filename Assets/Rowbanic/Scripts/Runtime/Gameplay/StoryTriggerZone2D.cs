using Rowbanic.Core;
using UnityEngine;

namespace Rowbanic.Gameplay
{
    /// <summary>
    /// Story trigger volume that fires once when the player enters to set a flag, complete an objective,
    /// or trigger a narrative sequence.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class StoryTriggerZone2D : MonoBehaviour
    {
        [SerializeField] private string triggerOnceFlag = string.Empty;
        [SerializeField] private string setFlagOnEnter = string.Empty;
        [SerializeField] private string completeObjectiveId = string.Empty;
        [SerializeField] private string dialogueSequenceId = string.Empty;
        [SerializeField] private string requiredStoryFlag = string.Empty;
        [SerializeField] private string toastMessage = string.Empty;
        [SerializeField] private bool triggerOnlyOnce = true;

        private bool _hasTriggered;

        public void Configure(
            string oneShotFlag,
            string setFlag = "",
            string objectiveId = "",
            string requiredFlag = "",
            string message = "",
            bool onlyOnce = true)
        {
            triggerOnceFlag = oneShotFlag ?? string.Empty;
            setFlagOnEnter = setFlag ?? string.Empty;
            completeObjectiveId = objectiveId ?? string.Empty;
            requiredStoryFlag = requiredFlag ?? string.Empty;
            toastMessage = message ?? string.Empty;
            triggerOnlyOnce = onlyOnce;
            _hasTriggered = false;
        }

        private void Awake()
        {
            Collider2D col = GetComponent<Collider2D>();
            col.isTrigger = true;
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponent<TopDownPlayerController2D>() == null)
                return;

            if (triggerOnlyOnce && _hasTriggered)
                return;

            if (!string.IsNullOrWhiteSpace(requiredStoryFlag) &&
                (GameServices.Story == null || !GameServices.Story.HasFlag(requiredStoryFlag)))
            {
                return;
            }

            if (!string.IsNullOrWhiteSpace(triggerOnceFlag) &&
                GameServices.Story != null &&
                GameServices.Story.HasFlag(triggerOnceFlag))
            {
                return;
            }

            _hasTriggered = true;

            if (GameServices.Story != null)
            {
                if (!string.IsNullOrWhiteSpace(triggerOnceFlag))
                    GameServices.Story.SetFlag(triggerOnceFlag, true);

                if (!string.IsNullOrWhiteSpace(setFlagOnEnter))
                    GameServices.Story.SetFlag(setFlagOnEnter, true);

                if (!string.IsNullOrWhiteSpace(completeObjectiveId))
                    GameServices.Story.CompleteObjective(completeObjectiveId);
            }

            if (!string.IsNullOrWhiteSpace(toastMessage))
                FindFirstObjectByType<Rowbanic.UI.HudController>()?.ShowToast(toastMessage, 1.8f);

            if (!string.IsNullOrWhiteSpace(dialogueSequenceId) &&
                (GameServices.Dialogue == null || !GameServices.Dialogue.IsRunning))
                GameServices.Dialogue?.StartDialogue(dialogueSequenceId);
        }
    }
}
