using System.Collections.Generic;
using Tangled.Input;
using Tangled.Interaction;
using UnityEngine;

namespace Tangled.Characters
{
    /// <summary>
    /// Finds the nearest usable interactable around the character and uses it when Interact is pressed.
    /// Every character can share this ability; what happens is decided by the interactable itself.
    /// </summary>
    public class InteractAbility : CharacterAbility
    {
        [SerializeField] private float radius = 1.6f;
        [SerializeField] private LayerMask layers = ~0;
        [Tooltip("Seconds between scans for nearby interactables.")]
        [SerializeField] private float scanInterval = 0.1f;

        /// <summary>The interactable the prompt is currently showing for (may be null).</summary>
        public IInteractable CurrentTarget { get; private set; }

        private readonly Collider[] _hits = new Collider[32];
        private readonly List<IInteractable> _found = new List<IInteractable>();
        private float _nextScan;

        public override void Tick(ICharacterInput input, float dt)
        {
            if (Time.time >= _nextScan)
            {
                _nextScan = Time.time + scanInterval;
                CurrentTarget = FindBest();
            }

            if (input.InteractPressed)
            {
                CurrentTarget = FindBest(); // fresh check on press
                if (CurrentTarget != null) CurrentTarget.Interact(Character);
            }
        }

        private IInteractable FindBest()
        {
            Vector3 origin = transform.position + Vector3.up * 0.5f;
            int count = Physics.OverlapSphereNonAlloc(origin, radius, _hits, layers, QueryTriggerInteraction.Collide);

            IInteractable best = null;
            float bestDist = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                _found.Clear();
                _hits[i].GetComponentsInParent(false, _found);
                foreach (var candidate in _found)
                {
                    if (candidate == null || !candidate.CanInteract(Character)) continue;
                    Vector3 p = candidate.InteractionPoint;
                    p.y = origin.y;
                    float d = (p - origin).sqrMagnitude;
                    if (d < bestDist) { bestDist = d; best = candidate; }
                }
            }
            return best;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.85f, 0.4f, 0.5f);
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.5f, radius);
        }
    }
}
