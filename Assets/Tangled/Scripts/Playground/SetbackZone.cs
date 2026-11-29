using Tangled.Interaction;
using Tangled.Tangling;
using UnityEngine;

namespace Tangled.Playground
{
    /// <summary>
    /// A test emotional setback: entering it tightens the strings. Most of that tightening is
    /// temporary tension that eases once the character leaves; a small part can stay.
    /// It never blocks movement and never ends the game.
    ///
    /// Placeholder only. What a real setback is, and how it is shown, is still to be designed.
    /// Needs a Collider set to "Is Trigger" on this GameObject.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class SetbackZone : MonoBehaviour
    {
        [SerializeField] private string setbackName = "Setback";
        [SerializeField] private float tightenAmount = 18f;
        [Tooltip("Share of the tightening that stays after leaving (0 = fully temporary).")]
        [Range(0f, 1f)] [SerializeField] private float lastingPortion = 0.2f;
        [Tooltip("Seconds before re-entering can tighten again.")]
        [SerializeField] private float retriggerDelay = 4f;
        [Tooltip("While inside, tension does not ease.")]
        [SerializeField] private bool holdTensionWhileInside = true;

        private TangleSystem _inside;
        private float _readyAt;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerEnter(Collider other)
        {
            var tangle = other.GetComponentInParent<TangleSystem>();
            if (tangle == null) return;
            _inside = tangle;

            if (Time.time < _readyAt) return;
            _readyAt = Time.time + retriggerDelay;
            tangle.Tighten(tightenAmount, setbackName, lastingPortion);
            FeedbackLog.Post($"{setbackName}: the strings pull tighter.");
        }

        private void OnTriggerExit(Collider other)
        {
            var tangle = other.GetComponentInParent<TangleSystem>();
            if (tangle != null && tangle == _inside)
            {
                _inside = null;
                FeedbackLog.Post("Away from it, the tension slowly eases.");
            }
        }

        private void Update()
        {
            if (_inside != null && holdTensionWhileInside) _inside.SustainTension();
        }

        private void OnDisable() => _inside = null;
    }
}
