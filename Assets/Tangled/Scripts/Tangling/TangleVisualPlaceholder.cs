using UnityEngine;

namespace Tangled.Tangling
{
    /// <summary>
    /// Temporary in-world hint of entanglement until the real string visuals exist:
    /// a few thin loops around the boy's torso. More loops show, and they sit tighter,
    /// the more tangled he is; as he loosens they widen and disappear one by one.
    /// Deliberately abstract and kept to the torso. Replace when the real strings are designed.
    /// </summary>
    public class TangleVisualPlaceholder : MonoBehaviour
    {
        [SerializeField] private TangleSystem tangle;
        [Tooltip("Thin loop objects, ordered from first-to-appear to last.")]
        [SerializeField] private Transform[] loops;
        [SerializeField] private float smoothing = 4f;
        [Tooltip("How much wider a loop gets just before it disappears.")]
        [SerializeField] private float looseScale = 1.35f;

        private float _shown;
        private Vector3[] _baseScales;

        private void Awake()
        {
            if (tangle == null) tangle = GetComponentInParent<TangleSystem>();
            _baseScales = new Vector3[loops != null ? loops.Length : 0];
            for (int i = 0; i < _baseScales.Length; i++)
                if (loops[i] != null) _baseScales[i] = loops[i].localScale;
        }

        private void Start()
        {
            if (tangle != null) _shown = tangle.Normalized;
        }

        private void Update()
        {
            if (tangle == null || loops == null) return;
            _shown = Mathf.Lerp(_shown, tangle.Normalized, 1f - Mathf.Exp(-smoothing * Time.deltaTime));

            int n = loops.Length;
            for (int i = 0; i < n; i++)
            {
                var loop = loops[i];
                if (loop == null) continue;
                // Each loop owns a slice of the 0..1 range.
                float amount = Mathf.Clamp01(_shown * n - i);
                bool visible = amount > 0.02f;
                if (loop.gameObject.activeSelf != visible) loop.gameObject.SetActive(visible);
                if (!visible) continue;
                float widen = Mathf.Lerp(looseScale, 1f, amount);
                Vector3 b = _baseScales[i];
                loop.localScale = new Vector3(b.x * widen, b.y, b.z * widen);
            }
        }
    }
}
