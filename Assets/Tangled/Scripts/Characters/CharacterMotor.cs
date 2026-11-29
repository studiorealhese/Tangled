using System.Collections.Generic;
using UnityEngine;

namespace Tangled.Characters
{
    /// <summary>
    /// Low-level body: gravity, ground detection, collisions, acceleration and turning.
    /// It knows nothing about input or about which character it is. Abilities tell it what they
    /// want (a planar velocity, a facing direction, a jump) and PlayerCharacter calls Simulate once per frame.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    [DisallowMultipleComponent]
    public class CharacterMotor : MonoBehaviour
    {
        [Header("Gravity")]
        [SerializeField] private float gravity = -22f;
        [SerializeField] private float maxFallSpeed = 30f;
        [Tooltip("Small downward push while grounded so the controller stays glued to slopes and steps.")]
        [SerializeField] private float groundStickVelocity = -2f;

        [Header("Ground detection")]
        [SerializeField] private LayerMask groundLayers = ~0;
        [Tooltip("Extra distance below the feet that still counts as grounded.")]
        [SerializeField] private float groundProbeDistance = 0.12f;
        [Tooltip("Seconds after leaving an edge during which a jump is still allowed.")]
        [SerializeField] private float coyoteTime = 0.12f;

        public CharacterController Controller { get; private set; }
        public bool IsGrounded { get; private set; }
        public Vector3 Velocity { get; private set; }
        public Vector3 PlanarVelocity => new Vector3(Velocity.x, 0f, Velocity.z);

        /// <summary>Product of all IMovementModifier speed multipliers on this character.</summary>
        public float SpeedMultiplier { get; private set; } = 1f;
        public float JumpMultiplier { get; private set; } = 1f;

        // Requests for this frame, written by abilities.
        private Vector3 _desiredPlanarVelocity;
        private float _acceleration = 20f;
        private float _deceleration = 25f;
        private float _airControl = 0.6f;
        private Vector3 _desiredFacing;
        private float _turnSpeed = 720f;
        private float _pendingJumpVelocity;

        private Vector3 _planarVelocity;
        private float _verticalVelocity;
        private float _lastGroundedTime = -10f;
        private readonly List<IMovementModifier> _modifiers = new List<IMovementModifier>();

        private void Awake()
        {
            Controller = GetComponent<CharacterController>();
            RefreshModifiers();
        }

        /// <summary>Call if modifier components are added or removed at runtime.</summary>
        public void RefreshModifiers()
        {
            _modifiers.Clear();
            GetComponents(_modifiers);
        }

        public void ConfigureMovement(float acceleration, float deceleration, float turnSpeed, float airControl)
        {
            _acceleration = acceleration;
            _deceleration = deceleration;
            _turnSpeed = turnSpeed;
            _airControl = airControl;
        }

        /// <summary>The planar velocity an ability wants this frame (already includes SpeedMultiplier if the ability applied it).</summary>
        public void RequestPlanarVelocity(Vector3 velocity)
        {
            velocity.y = 0f;
            _desiredPlanarVelocity = velocity;
        }

        /// <summary>Turn smoothly toward a world direction (y ignored). Zero vector keeps current facing.</summary>
        public void RequestFacing(Vector3 direction)
        {
            direction.y = 0f;
            if (direction.sqrMagnitude > 0.0001f) _desiredFacing = direction.normalized;
        }

        /// <summary>True if a jump would be accepted right now (grounded or within coyote time).</summary>
        public bool CanJump => IsGrounded || Time.time - _lastGroundedTime <= coyoteTime;

        /// <summary>Start a jump that reaches roughly the given height. Returns false if not possible.</summary>
        public bool TryJump(float height)
        {
            if (!CanJump || height <= 0f) return false;
            _pendingJumpVelocity = Mathf.Sqrt(2f * height * -gravity);
            _lastGroundedTime = -10f; // consume coyote time
            return true;
        }

        /// <summary>Advance the body one step. Called by PlayerCharacter after abilities have ticked.</summary>
        public void Simulate(float dt)
        {
            UpdateModifiers();
            UpdateGrounded();

            // Horizontal: accelerate toward the requested velocity.
            float control = IsGrounded ? 1f : _airControl;
            bool hasInput = _desiredPlanarVelocity.sqrMagnitude > 0.0001f;
            float rate = (hasInput ? _acceleration : _deceleration) * control;
            _planarVelocity = Vector3.MoveTowards(_planarVelocity, _desiredPlanarVelocity, rate * dt);

            // Vertical.
            if (_pendingJumpVelocity > 0f)
            {
                _verticalVelocity = _pendingJumpVelocity;
                _pendingJumpVelocity = 0f;
                IsGrounded = false;
            }
            else if (IsGrounded && _verticalVelocity <= 0f)
            {
                _verticalVelocity = groundStickVelocity;
            }
            else
            {
                _verticalVelocity = Mathf.Max(_verticalVelocity + gravity * dt, -maxFallSpeed);
            }

            Vector3 motion = (_planarVelocity + Vector3.up * _verticalVelocity) * dt;
            CollisionFlags flags = Controller.Move(motion);

            // Bonk head on ceilings.
            if ((flags & CollisionFlags.Above) != 0 && _verticalVelocity > 0f) _verticalVelocity = 0f;

            Velocity = Controller.velocity;

            // Turning.
            if (_desiredFacing.sqrMagnitude > 0.0001f)
            {
                Quaternion target = Quaternion.LookRotation(_desiredFacing, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, target, _turnSpeed * dt);
            }

            // Requests are per-frame.
            _desiredPlanarVelocity = Vector3.zero;
        }

        private void UpdateModifiers()
        {
            float speed = 1f, jump = 1f;
            for (int i = 0; i < _modifiers.Count; i++)
            {
                var m = _modifiers[i];
                if (m is Behaviour b && !b.isActiveAndEnabled) continue;
                speed *= m.SpeedMultiplier;
                jump *= m.JumpMultiplier;
            }
            // Safety net: whatever modifiers say, the character can always move and hop a little.
            SpeedMultiplier = Mathf.Max(0.25f, speed);
            JumpMultiplier = Mathf.Max(0.25f, jump);
        }

        private void UpdateGrounded()
        {
            bool grounded = Controller.isGrounded;
            if (!grounded && _verticalVelocity <= 0f)
            {
                // Short sphere cast for robustness on edges and small bumps.
                float radius = Controller.radius * 0.9f;
                Vector3 centre = transform.position + Controller.center;
                float castFrom = Controller.height * 0.5f - radius;
                Vector3 origin = centre + Vector3.down * (castFrom - 0.05f);
                grounded = Physics.SphereCast(origin, radius, Vector3.down, out _, 0.05f + groundProbeDistance + Controller.skinWidth,
                    groundLayers, QueryTriggerInteraction.Ignore);
            }
            IsGrounded = grounded;
            if (grounded) _lastGroundedTime = Time.time;
        }
    }
}
