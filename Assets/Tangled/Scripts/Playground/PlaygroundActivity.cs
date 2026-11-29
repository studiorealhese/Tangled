using System;
using Tangled.Characters;
using Tangled.Interaction;
using Tangled.Progress;
using Tangled.Tangling;
using UnityEngine;

namespace Tangled.Playground
{
    /// <summary>
    /// A positive playground activity (test version). Using it loosens the character's strings
    /// and adds progress. The swing is the first one; a drawing corner or jumping area can reuse it
    /// until they get their own, richer mechanics.
    /// </summary>
    public class PlaygroundActivity : Interactable
    {
        public enum Motion { None, Swing, Bounce }

        [Header("Effect")]
        [SerializeField] private string activityName = "Swing";
        [Tooltip("How much entanglement each use loosens.")]
        [SerializeField] private float loosenAmount = 12f;
        [SerializeField] private int progressPoints = 1;
        [Tooltip("Seconds before the activity can help again, so it's a moment rather than button mashing.")]
        [SerializeField] private float cooldown = 3f;

        [Header("Placeholder feedback")]
        [SerializeField] private Motion motion = Motion.Swing;
        [Tooltip("The part that moves, e.g. the swing seat's pivot.")]
        [SerializeField] private Transform animatedPart;
        [SerializeField] private float motionDuration = 2.5f;
        [SerializeField] private float swingAngle = 35f;

        /// <summary>Raised each time the activity is used (for activity-specific feedback such as drawing marks).</summary>
        public event Action Used;

        public bool IsCoolingDown => Time.time < _readyAt;
        public override string Prompt => activityName;

        private float _readyAt;
        private float _motionStart = -100f;
        private Quaternion _baseRotation;
        private Vector3 _basePosition;

        private void Awake()
        {
            if (animatedPart != null)
            {
                _baseRotation = animatedPart.localRotation;
                _basePosition = animatedPart.localPosition;
            }
        }

        public override bool CanInteract(PlayerCharacter character) => base.CanInteract(character) && !IsCoolingDown;

        public override void Interact(PlayerCharacter character)
        {
            if (IsCoolingDown) return;
            _readyAt = Time.time + cooldown;
            _motionStart = Time.time;

            var tangle = character.GetComponent<TangleSystem>();
            if (tangle != null) tangle.Loosen(loosenAmount, activityName);

            var progress = ProgressTracker.Find();
            if (progress != null) progress.AddProgress(progressPoints, activityName);

            Used?.Invoke();
            FeedbackLog.Post($"{activityName}: the strings loosen a little.");
        }

        private void Update()
        {
            if (animatedPart == null || motion == Motion.None) return;
            float t = Time.time - _motionStart;
            if (t > motionDuration)
            {
                animatedPart.localRotation = _baseRotation;
                animatedPart.localPosition = _basePosition;
                return;
            }

            float fade = 1f - t / motionDuration; // gently settles
            float wave = Mathf.Sin(t * Mathf.PI * 2f * 0.8f) * fade;
            if (motion == Motion.Swing)
                animatedPart.localRotation = _baseRotation * Quaternion.Euler(wave * swingAngle, 0f, 0f);
            else
                animatedPart.localPosition = _basePosition + Vector3.up * Mathf.Abs(wave) * 0.3f;
        }
    }
}
