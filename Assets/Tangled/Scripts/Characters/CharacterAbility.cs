using Tangled.Input;
using UnityEngine;

namespace Tangled.Characters
{
    /// <summary>
    /// Base class for anything a character can do: walk/run, jump, interact, and later
    /// story-specific moves (a ballerina's spin or leap, the boy's play actions...).
    /// Add or remove ability components on a character to change what they can do.
    /// Disable an ability component to lock it temporarily (e.g. during a story moment).
    /// </summary>
    public abstract class CharacterAbility : MonoBehaviour
    {
        protected PlayerCharacter Character { get; private set; }
        protected CharacterMotor Motor => Character.Motor;
        protected CharacterProfile Profile => Character.Profile;

        public virtual void Initialize(PlayerCharacter character)
        {
            Character = character;
        }

        /// <summary>Called every frame by PlayerCharacter, before the motor moves.</summary>
        public abstract void Tick(ICharacterInput input, float dt);
    }
}
