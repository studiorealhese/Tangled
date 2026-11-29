using Tangled.Input;
using UnityEngine;

namespace Tangled.Characters
{
    /// <summary>
    /// Free camera-relative movement on the ground in any direction (4 keys give 8 directions,
    /// a stick gives full analogue), with walk and run speeds from the CharacterProfile.
    /// </summary>
    public class GroundMoveAbility : CharacterAbility
    {
        [Tooltip("Stick input below this is ignored.")]
        [SerializeField] private float deadZone = 0.1f;

        public bool IsRunning { get; private set; }
        public bool IsMoving { get; private set; }

        public override void Tick(ICharacterInput input, float dt)
        {
            Vector2 move = input.Move;
            IsMoving = move.magnitude > deadZone;
            if (!IsMoving)
            {
                IsRunning = false;
                return; // motor decelerates on its own
            }

            IsRunning = input.RunHeld;
            float speed = (IsRunning ? Profile.runSpeed : Profile.walkSpeed) * Motor.SpeedMultiplier;

            Vector3 direction = Character.CameraRelative(move);
            Motor.RequestPlanarVelocity(direction * speed);   // magnitude of move keeps analogue sticks gentle
            Motor.RequestFacing(direction);
        }
    }
}
