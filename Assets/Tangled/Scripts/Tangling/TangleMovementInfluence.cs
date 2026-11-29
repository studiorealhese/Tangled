using Tangled.Characters;
using UnityEngine;

namespace Tangled.Tangling
{
    /// <summary>
    /// Bridge between the tangling logic and movement: the more tangled, the heavier the
    /// character moves. Kept separate from both TangleSystem and the motor, so another
    /// character can react to entanglement differently (e.g. the ballerina losing spins instead).
    ///
    /// The floors guarantee that even fully tangled the character can still walk, run and hop,
    /// and therefore always reach something that helps.
    /// </summary>
    [RequireComponent(typeof(TangleSystem))]
    public class TangleMovementInfluence : MonoBehaviour, IMovementModifier
    {
        [Tooltip("Speed multiplier when completely tangled (1 = no effect). Keep well above 0.")]
        [Range(0.3f, 1f)] [SerializeField] private float speedAtMaximum = 0.6f;
        [Tooltip("Jump height multiplier when completely tangled.")]
        [Range(0.3f, 1f)] [SerializeField] private float jumpAtMaximum = 0.6f;
        [Tooltip("Below this normalised entanglement there is no effect at all.")]
        [Range(0f, 1f)] [SerializeField] private float effectStartsAt = 0.3f;

        private TangleSystem _tangle;

        private void Awake() => _tangle = GetComponent<TangleSystem>();

        private float Weight => Mathf.InverseLerp(effectStartsAt, 1f, _tangle != null ? _tangle.Normalized : 0f);

        public float SpeedMultiplier => Mathf.Lerp(1f, speedAtMaximum, Weight);
        public float JumpMultiplier => Mathf.Lerp(1f, jumpAtMaximum, Weight);
    }
}
