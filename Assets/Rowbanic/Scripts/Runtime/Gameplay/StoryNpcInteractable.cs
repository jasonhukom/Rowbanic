using Rowbanic.Core;
using Rowbanic.PackTools;
using UnityEngine;

namespace Rowbanic.Gameplay
{
    /// <summary>
    /// Interactive Story Mode NPC that starts a dialogue sequence when approached and interacted with.
    /// Supports both legacy DialogueSequenceData entries and PackTools RowbanicStoryBinding altStarts.
    /// </summary>
    public sealed class StoryNpcInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string npcDisplayName = "Luna";
        [SerializeField] private string dialogueSequenceId = "dlg_ch01_intro";
        [SerializeField] private string entryLineId = string.Empty;
        [SerializeField] private string interactVerb = "Talk to";

        public string DisplayPrompt => $"{interactVerb} {npcDisplayName}";
        public Transform InteractionTransform => transform;

        public void Configure(string displayName, string sequenceId, string verb = "Talk to", string startLineId = "")
        {
            npcDisplayName = displayName;
            dialogueSequenceId = sequenceId;
            interactVerb = verb;
            entryLineId = startLineId ?? string.Empty;
        }

        public bool CanInteract(GameObject interactor)
        {
            if (GameServices.Dialogue == null || GameServices.Dialogue.IsRunning)
                return false;

            RowbanicStoryBinding binding = GetComponent<RowbanicStoryBinding>();
            if (binding != null && GameServices.Story != null)
                return binding.IsVisible(GameServices.Story.HasFlag);

            return true;
        }

        public void Interact(GameObject interactor)
        {
            if (GameServices.Audio != null)
                GameServices.Audio.PlaySfx(AssetCatalog.Audio.SfxInteract);

            RowbanicStoryBinding binding = GetComponent<RowbanicStoryBinding>();
            if (binding != null && GameServices.Story != null)
            {
                string chapterSeq = GameServices.Story.ActiveChapter != null
                    ? "pack_" + GameServices.Story.ActiveChapter.chapterId
                    : dialogueSequenceId;
                string node = binding.ResolveStartNode(GameServices.Story.HasFlag);
                if (!string.IsNullOrEmpty(node) && GameServices.Dialogue != null &&
                    GameServices.Dialogue.StartDialogue(chapterSeq, node))
                {
                    return;
                }
            }

            if (!string.IsNullOrEmpty(entryLineId))
            {
                string chapterSeq = GameServices.Story?.ActiveChapter != null
                    ? "pack_" + GameServices.Story.ActiveChapter.chapterId
                    : dialogueSequenceId;
                if (GameServices.Dialogue != null && GameServices.Dialogue.StartDialogue(chapterSeq, entryLineId))
                    return;
            }

            GameServices.Dialogue?.StartDialogue(dialogueSequenceId);
        }
    }
}
