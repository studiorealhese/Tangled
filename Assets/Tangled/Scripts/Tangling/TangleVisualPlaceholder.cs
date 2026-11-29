using UnityEngine;

namespace Tangled.Tangling
{
    /// <summary>
    /// Temporary in-world hint of entanglement until the real string visuals exist:
    /// tints the placeholder body from a muted tone (tangled) to a warm tone (free),
    /// and wraps it in a simple ring whose thickness follows entanglement.
    /// Delete this component when real strings are added.
    /// </summary>
    public class TangleVisualPlaceholder : MonoBehaviour
    {
        [SerializeField] private TangleSystem tangle;
        [SerializeField] private Renderer bodyRenderer;
        [Tooltip("Optional ring/band object scaled with entanglement.")]
        [SerializeField] private Transform ring;
        [SerializeField] private Color freeColor = new Color(1f, 0.78f, 0.55f);
        [SerializeField] private Color tangledColor = new Color(0.45f, 0.47f, 0.58f);
        [SerializeField] private float smoothing = 4f;

        private MaterialPropertyBlock _block;
        private float _shown;
        private Vector3 _ringBaseScale;

        private void Awake()
        {
            if (tangle == null) tangle = GetComponentInParent<TangleSystem>();
            _block = new MaterialPropertyBlock();
            if (ring != null) _ringBaseScale = ring.localScale;
        }

        private void Start()
        {
            if (tangle != null) _shown = tangle.Normalized;
        }

        private void Update()
        {
            if (tangle == null) return;
            _shown = Mathf.Lerp(_shown, tangle.Normalized, 1f - Mathf.Exp(-smoothing * Time.deltaTime));

            if (bodyRenderer != null)
            {
                Color c = Color.Lerp(freeColor, tangledColor, _shown);
                bodyRenderer.GetPropertyBlock(_block);
                _block.SetColor("_BaseColor", c); // URP Lit
                _block.SetColor("_Color", c);     // Built-in fallback
                bodyRenderer.SetPropertyBlock(_block);
            }

            if (ring != null)
            {
                bool visible = _shown > 0.02f;
                if (ring.gameObject.activeSelf != visible) ring.gameObject.SetActive(visible);
                // Thicker and tighter band when more tangled.
                float t = Mathf.Max(0.05f, _shown);
                ring.localScale = new Vector3(_ringBaseScale.x * Mathf.Lerp(1.25f, 1f, t),
                                              _ringBaseScale.y * t,
                                              _ringBaseScale.z * Mathf.Lerp(1.25f, 1f, t));
            }
        }
    }
}
