using UnityEngine;

namespace Rowbanic.Gameplay
{
    /// <summary>
    /// Contract for world entities (NPCs, waystones, story objects) that the player can interact with.
    /// </summary>
    public interface IInteractable
    {
        string DisplayPrompt { get; }
        Transform InteractionTransform { get; }
        bool CanInteract(GameObject interactor);
        void Interact(GameObject interactor);
    }
}
