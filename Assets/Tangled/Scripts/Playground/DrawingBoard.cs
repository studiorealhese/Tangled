using UnityEngine;

namespace Tangled.Playground
{
    /// <summary>
    /// Placeholder feedback for the drawing activity: each use adds a soft coloured mark
    /// to the paper, so the board slowly fills with the boy's drawing.
    /// </summary>
    [RequireComponent(typeof(PlaygroundActivity))]
    public class DrawingBoard : MonoBehaviour
    {
        [Tooltip("The paper surface. Marks are placed on its local XY plane, slightly in front (-Z).")]
        [SerializeField] private Transform paper;
        [SerializeField] private int maxMarks = 12;
        [SerializeField] private Color[] palette =
        {
            new Color(0.98f, 0.62f, 0.55f), new Color(0.55f, 0.75f, 0.98f), new Color(0.98f, 0.85f, 0.45f),
            new Color(0.6f, 0.85f, 0.6f), new Color(0.8f, 0.65f, 0.95f)
        };

        private PlaygroundActivity _activity;
        private int _count;

        private void Awake()
        {
            _activity = GetComponent<PlaygroundActivity>();
            _activity.Used += AddMark;
        }

        private void OnDestroy()
        {
            if (_activity != null) _activity.Used -= AddMark;
        }

        private void AddMark()
        {
            if (paper == null || _count >= maxMarks) return;
            _count++;

            var mark = GameObject.CreatePrimitive(PrimitiveType.Cube);
            mark.name = $"Mark_{_count}";
            Destroy(mark.GetComponent<Collider>());
            mark.transform.SetParent(paper, false);
            // Paper is a unit cube scaled; marks live in its local space (-0.5..0.5).
            mark.transform.localPosition = new Vector3(Random.Range(-0.32f, 0.32f), Random.Range(-0.32f, 0.32f), -0.6f);
            mark.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-40f, 40f));
            mark.transform.localScale = new Vector3(Random.Range(0.2f, 0.4f), Random.Range(0.05f, 0.09f), 0.2f);

            var r = mark.GetComponent<Renderer>();
            var source = paper.GetComponent<Renderer>();
            if (source != null) r.sharedMaterial = source.sharedMaterial;
            var block = new MaterialPropertyBlock();
            Color c = palette.Length > 0 ? palette[Random.Range(0, palette.Length)] : Color.white;
            block.SetColor("_BaseColor", c);
            block.SetColor("_Color", c);
            r.SetPropertyBlock(block);
        }
    }
}
