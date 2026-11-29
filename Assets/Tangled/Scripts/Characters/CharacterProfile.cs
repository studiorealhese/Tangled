using UnityEngine;

namespace Tangled.Characters
{
    /// <summary>
    /// Per-character tuning data. Each story's character (boy, ballerina, ...) gets its own asset,
    /// so the same scripts can drive very different characters.
    /// Create via Assets > Create > Tangled > Character Profile.
    /// </summary>
    [CreateAssetMenu(menuName = "Tangled/Character Profile", fileName = "CharacterProfile")]
    public class CharacterProfile : ScriptableObject
    {
        [Header("Identity")]
        public string displayName = "Character";

        [Header("Ground movement")]
        [Tooltip("Walking speed in metres per second.")]
        public float walkSpeed = 2.6f;
        [Tooltip("Running speed in metres per second (while Run is held).")]
        public float runSpeed = 4.8f;
        [Tooltip("Metres per second gained per second (higher = snappier).")]
        public float acceleration = 20f;
        [Tooltip("How fast the character slows down when input is released.")]
        public float deceleration = 25f;
        [Tooltip("Turning speed in degrees per second.")]
        public float turnSpeed = 720f;

        [Header("Jumping")]
        public float jumpHeight = 1.0f;
        [Tooltip("Steering strength while airborne, 0..1 of ground control.")]
        [Range(0f, 1f)] public float airControl = 0.6f;

        [Header("Tangling (0 = free, max = fully tangled)")]
        [Tooltip("How tangled this character is at the start of their story.")]
        public float startingEntanglement = 60f;
        public float maxEntanglement = 100f;
    }
}
