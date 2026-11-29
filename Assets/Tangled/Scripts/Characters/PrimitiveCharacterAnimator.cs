using UnityEngine;

namespace Tangled.Characters
{
    /// <summary>
    /// Placeholder procedural motion for a character built from simple shapes:
    /// arms and legs swing while walking/running, a gentle breathing bob while idle,
    /// arms lift in the air. Reads the motor only, so it works for any character.
    /// Replace with an Animator once real models and animations exist.
    /// </summary>
    public class PrimitiveCharacterAnimator : MonoBehaviour
    {
        [SerializeField] private CharacterMotor motor;
        [SerializeField] private Transform body;      // everything above the hips
        [SerializeField] private Transform leftLeg, rightLeg, leftArm, rightArm;

        [SerializeField] private float strideFrequency = 2.4f;  // swings per metre-ish
        [SerializeField] private float legSwing = 32f;
        [SerializeField] private float armSwing = 28f;
        [SerializeField] private float runSpeedForFullSwing = 4f;

        private float _phase;
        private float _swingWeight;
        private Vector3 _bodyBase;

        private void Awake()
        {
            if (motor == null) motor = GetComponentInParent<CharacterMotor>();
            if (body != null) _bodyBase = body.localPosition;
        }

        private void Update()
        {
            if (motor == null) return;
            float dt = Time.deltaTime;
            float speed = motor.PlanarVelocity.magnitude;
            bool grounded = motor.IsGrounded;

            float targetWeight = grounded ? Mathf.Clamp01(speed / runSpeedForFullSwing) : 0f;
            _swingWeight = Mathf.MoveTowards(_swingWeight, targetWeight, dt * 6f);
            _phase += speed * strideFrequency * dt;

            float s = Mathf.Sin(_phase * Mathf.PI) * _swingWeight;
            float leg = s * legSwing;
            float arm = s * armSwing;

            // In the air: legs tuck a little, arms rise.
            float air = grounded ? 0f : 1f;
            SetX(leftLeg, leg - air * 18f);
            SetX(rightLeg, -leg - air * 6f);
            SetArm(leftArm, -arm - air * 70f, -6f - air * 15f);
            SetArm(rightArm, arm - air * 70f, 6f + air * 15f);

            if (body != null)
            {
                float bob = grounded
                    ? Mathf.Abs(Mathf.Sin(_phase * Mathf.PI)) * 0.03f * _swingWeight + Mathf.Sin(Time.time * 2f) * 0.006f * (1f - _swingWeight)
                    : 0f;
                body.localPosition = _bodyBase + Vector3.up * bob;
            }
        }

        private static void SetX(Transform t, float angle)
        {
            if (t != null) t.localRotation = Quaternion.Euler(angle, 0f, 0f);
        }

        private static void SetArm(Transform t, float angle, float outward)
        {
            if (t != null) t.localRotation = Quaternion.Euler(angle, 0f, outward);
        }
    }
}
