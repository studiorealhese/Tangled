using System;
using Tangled.Characters;
using UnityEngine;

namespace Tangled.Tangling
{
    /// <summary>What changed and why, sent with every TangleSystem.Changed event.</summary>
    public readonly struct TangleChange
    {
        public readonly float Previous;
        public readonly float Current;
        public readonly string Source;
        public float Delta => Current - Previous;

        public TangleChange(float previous, float current, string source)
        {
            Previous = previous; Current = current; Source = source;
        }
    }

    /// <summary>
    /// Tracks how tangled a character is. Knows nothing about movement or input.
    ///
    /// Entanglement is made of two parts:
    ///   * Lasting entanglement - the deeper knots. Loosened by meaningful positive moments.
    ///   * Tension - the extra tightness of a setback. It eases back by itself once the
    ///     source of distress is gone, so a setback is real but temporary.
    /// Total = lasting + tension, clamped to MaxEntanglement.
    ///
    /// Reaching the maximum is never a fail state: nothing listens for it to end the game,
    /// and movement modifiers keep a minimum level of control.
    /// </summary>
    [DisallowMultipleComponent]
    public class TangleSystem : MonoBehaviour
    {
        [Header("Range (overridden by the character's profile if one is assigned)")]
        [SerializeField] private float maxEntanglement = 100f;
        [SerializeField] private float startingEntanglement = 60f;
        [Tooltip("Lasting entanglement never drops below this. Keep at 0 for now; " +
                 "whether a story can ever end completely 'untangled' is an open design question.")]
        [SerializeField] private float minimumLasting = 0f;

        [Header("Setback tension")]
        [Tooltip("Seconds after the last tightening before tension starts easing.")]
        [SerializeField] private float tensionReleaseDelay = 1.5f;
        [Tooltip("Tension released per second once easing has started.")]
        [SerializeField] private float tensionReleasePerSecond = 6f;

        public float MaxEntanglement => maxEntanglement;
        public float Lasting { get; private set; }
        public float Tension { get; private set; }
        public float Current => Mathf.Min(Lasting + Tension, maxEntanglement);
        /// <summary>0 = free, 1 = as tangled as possible.</summary>
        public float Normalized => maxEntanglement > 0f ? Current / maxEntanglement : 0f;
        public bool IsAtMaximum => Current >= maxEntanglement - 0.001f;

        /// <summary>Raised whenever the total entanglement changes noticeably.</summary>
        public event Action<TangleChange> Changed;

        private float _holdTensionUntil;
        private float _lastReported;

        private void Awake()
        {
            var character = GetComponent<PlayerCharacter>();
            if (character != null && character.Profile != null)
            {
                maxEntanglement = character.Profile.maxEntanglement;
                startingEntanglement = character.Profile.startingEntanglement;
            }
            ResetTo(startingEntanglement);
        }

        /// <summary>Set lasting entanglement directly and clear tension (e.g. on story start).</summary>
        public void ResetTo(float value)
        {
            float before = Current;
            Lasting = Mathf.Clamp(value, minimumLasting, maxEntanglement);
            Tension = 0f;
            Report(before, "reset");
        }

        /// <summary>A positive moment loosens the strings. Eases current tension first, then lasting knots.</summary>
        public void Loosen(float amount, string source)
        {
            if (amount <= 0f) return;
            float before = Current;
            float fromTension = Mathf.Min(Tension, amount);
            Tension -= fromTension;
            Lasting = Mathf.Max(minimumLasting, Lasting - (amount - fromTension));
            Report(before, source);
        }

        /// <summary>
        /// A setback tightens the strings. <paramref name="lastingPortion"/> (0..1) of the amount
        /// becomes lasting entanglement; the rest is tension that eases back over time.
        /// </summary>
        public void Tighten(float amount, string source, float lastingPortion = 0f)
        {
            if (amount <= 0f) return;
            float before = Current;
            lastingPortion = Mathf.Clamp01(lastingPortion);
            Lasting = Mathf.Min(maxEntanglement, Lasting + amount * lastingPortion);
            // Tension can only fill the remaining room up to the maximum.
            float room = Mathf.Max(0f, maxEntanglement - Lasting);
            Tension = Mathf.Min(room, Tension + amount * (1f - lastingPortion));
            _holdTensionUntil = Time.time + tensionReleaseDelay;
            Report(before, source);
        }

        /// <summary>Call every frame while a source of distress is still present to stop tension easing.</summary>
        public void SustainTension()
        {
            _holdTensionUntil = Time.time + tensionReleaseDelay;
        }

        private void Update()
        {
            if (Tension > 0f && Time.time >= _holdTensionUntil)
            {
                float before = Current;
                Tension = Mathf.Max(0f, Tension - tensionReleasePerSecond * Time.deltaTime);
                // Report gradual easing in whole-point steps to avoid spamming listeners.
                if (Mathf.Abs(Current - _lastReported) >= 1f || Tension <= 0f) Report(before, "tension easing");
            }
        }

        private void Report(float before, string source)
        {
            if (Mathf.Approximately(before, Current) && source != "reset") return;
            _lastReported = Current;
            Changed?.Invoke(new TangleChange(before, Current, source));
        }

        // Handy right-click actions on the component header for testing in Play mode.
        [ContextMenu("Debug/Tighten to maximum")]
        private void DebugTightenToMax() => Tighten(maxEntanglement, "debug", 1f);

        [ContextMenu("Debug/Loosen by 20")]
        private void DebugLoosen() => Loosen(20f, "debug");

        [ContextMenu("Debug/Reset to starting value")]
        private void DebugReset() => ResetTo(startingEntanglement);
    }
}
