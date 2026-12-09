using Rowbanic.Core;
using UnityEngine;

namespace Rowbanic.Gameplay
{
    /// <summary>
    /// Interactive Story Mode NPC that starts a dialogue sequence when approached and interacted with.
    /// </summary>
    public sealed class StoryNpcInteractable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string npcDisplayName = "Elder Rowan";
        [SerializeField] private string dialogueSequenceId = "elder_greeting";
        [SerializeField] private string interactVerb = "Talk to";

        public string DisplayPrompt => $"{interactVerb} {npcDisplayName}";
        public Transform InteractionTransform => transform;

        public void Configure(string displayName, string sequenceId, string verb = "Talk to")
        {
            npcDisplayName = displayName;
            dialogueSequenceId = sequenceId;
            interactVerb = verb;
        }

        public bool CanInteract(GameObject interactor)
        {
            return GameServices.Dialogue != null && !GameServices.Dialogue.IsRunning;
        }

        public void Interact(GameObject interactor)
        {
            if (GameServices.Audio != null)
                GameServices.Audio.PlaySfx(AssetCatalog.Audio.SfxInteract);

            GameServices.Dialogue?.StartDialogue(dialogueSequenceId);
        }
    }
}
