using Rowbanic.Core;
using Rowbanic.PackTools;
using UnityEngine;

namespace Rowbanic.Gameplay
{
    /// <summary>
    /// Story trigger volume that fires when the player enters to set flags, complete objectives,
    /// or trigger a narrative sequence. Supports both legacy fields and RowbanicStoryBinding.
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
            if (other.isTrigger || other.GetComponent<TopDownPlayerController2D>() == null)
                return;

            RowbanicStoryBinding binding = GetComponent<RowbanicStoryBinding>();
            if (binding != null)
            {
                HandlePackBindingTrigger(binding);
                return;
            }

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

        private void HandlePackBindingTrigger(RowbanicStoryBinding binding)
        {
            if (!binding.autoStart)
                return;

            if (GameServices.Story == null)
                return;

            if (!binding.IsVisible(GameServices.Story.HasFlag))
                return;

            string onceFlag = !string.IsNullOrWhiteSpace(binding.id) ? "zone_fired_" + binding.id : string.Empty;
            if (binding.once && (_hasTriggered || (!string.IsNullOrEmpty(onceFlag) && GameServices.Story.HasFlag(onceFlag))))
                return;

            if (GameServices.Dialogue != null && GameServices.Dialogue.IsRunning)
                return;

            _hasTriggered = true;
            if (binding.once && !string.IsNullOrEmpty(onceFlag))
                GameServices.Story.SetFlag(onceFlag, true);

            if (binding.onEnterSetFlags != null)
            {
                foreach (string flag in binding.onEnterSetFlags)
                {
                    if (!string.IsNullOrWhiteSpace(flag))
                        GameServices.Story.SetFlag(flag, true);
                }
            }

            if (!string.IsNullOrWhiteSpace(binding.startNode) && GameServices.Story.ActiveChapter != null)
            {
                string seqId = "pack_" + GameServices.Story.ActiveChapter.chapterId;
                GameServices.Dialogue?.StartDialogue(seqId, binding.startNode);
            }
        }
    }
}
