using Tangled.Characters;
using UnityEngine;

namespace Tangled.Interaction
{
    /// <summary>
    /// Convenience base class for interactable objects. Needs at least one Collider on this
    /// GameObject or its children so InteractAbility can find it.
    /// </summary>
    public abstract class Interactable : MonoBehaviour, IInteractable
    {
        [SerializeField] private string prompt = "Interact";
        [Tooltip("Optional point used for distance checks. Defaults to this transform.")]
        [SerializeField] private Transform interactionPoint;

        public virtual string Prompt => prompt;
        public Vector3 InteractionPoint => interactionPoint != null ? interactionPoint.position : transform.position;

        public virtual bool CanInteract(PlayerCharacter character) => isActiveAndEnabled;

        public abstract void Interact(PlayerCharacter character);
    }
}
