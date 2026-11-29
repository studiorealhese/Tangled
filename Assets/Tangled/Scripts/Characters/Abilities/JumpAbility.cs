using Tangled.Input;
using UnityEngine;

namespace Tangled.Characters
{
    /// <summary>
    /// Simple jump with a short input buffer, so pressing jump just before landing still works.
    /// Height comes from the profile and is scaled by movement modifiers (e.g. entanglement),
    /// but never below the motor's safety floor.
    /// </summary>
    public class JumpAbility : CharacterAbility
    {
        [Tooltip("Seconds a jump press is remembered before landing.")]
        [SerializeField] private float jumpBuffer = 0.12f;

        private float _bufferedUntil = -1f;

        public override void Tick(ICharacterInput input, float dt)
        {
            if (input.JumpPressed) _bufferedUntil = Time.time + jumpBuffer;

            if (_bufferedUntil >= Time.time && Motor.CanJump)
            {
                if (Motor.TryJump(Profile.jumpHeight * Motor.JumpMultiplier))
                    _bufferedUntil = -1f;
            }
        }
    }
}
