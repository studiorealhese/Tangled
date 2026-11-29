using Tangled.Characters;
using UnityEngine;

namespace Tangled.Interaction
{
    /// <summary>Anything a character can approach and use with the interact button.</summary>
    public interface IInteractable
    {
        /// <summary>Short verb shown in the prompt, e.g. "Swing".</summary>
        string Prompt { get; }

        /// <summary>Where the prompt/selection is measured from.</summary>
        Vector3 InteractionPoint { get; }

        bool CanInteract(PlayerCharacter character);

        void Interact(PlayerCharacter character);
    }
}
