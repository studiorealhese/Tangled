using System.Collections.Generic;
using UnityEngine;

namespace Tangled.World
{
    /// <summary>
    /// Describes the small, self-contained world as an ellipse on the ground (plus a height),
    /// so the fixed camera can frame all of it on one screen. Also handy as the single place
    /// that says "this is the playable area".
    /// </summary>
    public class DioramaFrame : MonoBehaviour
    {
        [Tooltip("Half-width of the world along its local X axis (metres).")]
        [SerializeField] private float radiusX = 7f;
        [Tooltip("Half-depth of the world along its local Z axis (metres).")]
        [SerializeField] private float radiusZ = 4.2f;
        [Tooltip("Tallest things that must stay in frame (swing top, trees, a jumping boy).")]
        [SerializeField] private float height = 2.6f;
        [Tooltip("How far below the walking surface the visible base goes.")]
        [SerializeField] private float baseDepth = 0.5f;
        [SerializeField] private int samples = 48;

        public float RadiusX => radiusX;
        public float RadiusZ => radiusZ;

        private readonly List<Vector3> _points = new List<Vector3>();

        /// <summary>World-space points that must be visible: the ellipse at its base and at its top.</summary>
        public IReadOnlyList<Vector3> GetFramePoints()
        {
            _points.Clear();
            for (int i = 0; i < samples; i++)
            {
                float a = i * Mathf.PI * 2f / samples;
                var local = new Vector3(Mathf.Cos(a) * radiusX, 0f, Mathf.Sin(a) * radiusZ);
                _points.Add(transform.TransformPoint(local + Vector3.down * baseDepth));
                _points.Add(transform.TransformPoint(local + Vector3.up * height));
            }
            return _points;
        }

        /// <summary>True if a world position is inside the ground ellipse (ignores height).</summary>
        public bool Contains(Vector3 worldPosition, float margin = 0f)
        {
            Vector3 p = transform.InverseTransformPoint(worldPosition);
            float rx = Mathf.Max(0.01f, radiusX - margin), rz = Mathf.Max(0.01f, radiusZ - margin);
            return (p.x * p.x) / (rx * rx) + (p.z * p.z) / (rz * rz) <= 1f;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.9f, 0.5f, 0.6f);
            Vector3 prev = transform.TransformPoint(new Vector3(radiusX, 0f, 0f));
            for (int i = 1; i <= samples; i++)
            {
                float a = i * Mathf.PI * 2f / samples;
                Vector3 next = transform.TransformPoint(new Vector3(Mathf.Cos(a) * radiusX, 0f, Mathf.Sin(a) * radiusZ));
                Gizmos.DrawLine(prev, next);
                prev = next;
            }
        }
    }
}
