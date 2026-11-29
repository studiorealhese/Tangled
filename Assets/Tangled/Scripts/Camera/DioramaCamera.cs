using System.Collections.Generic;
using Tangled.World;
using UnityEngine;

namespace Tangled.CameraSystem
{
    /// <summary>
    /// Fixed camera for a miniature world: it never follows the character and never scrolls.
    /// It keeps a fixed slightly-elevated three-quarter angle (looking from the right) and
    /// automatically fits the whole DioramaFrame on screen for the current aspect ratio,
    /// so nothing leaves the frame on 16:9, 21:9, 4:3 or phone landscape ratios.
    /// Works in edit mode too, so changes show immediately.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(UnityEngine.Camera))]
    public class DioramaCamera : MonoBehaviour
    {
        public enum Projection { Orthographic, Perspective }

        [SerializeField] private DioramaFrame frame;

        [Header("Angle (fixed)")]
        [SerializeField] private Projection projection = Projection.Orthographic;
        [Tooltip("Downward angle in degrees.")]
        [Range(15f, 75f)] [SerializeField] private float pitch = 38f;
        [Tooltip("Horizontal angle. Negative = looking from the right side of the world.")]
        [Range(-90f, 90f)] [SerializeField] private float yaw = -35f;
        [Tooltip("Only used for Perspective. Narrow keeps the miniature look.")]
        [Range(10f, 45f)] [SerializeField] private float perspectiveFov = 24f;

        [Header("Framing")]
        [Tooltip("Empty space around the world, as a fraction of the screen (0.08 = 8%).")]
        [Range(0f, 0.3f)] [SerializeField] private float padding = 0.07f;
        [Tooltip("Extra space at the top for the minimal UI.")]
        [Range(0f, 0.2f)] [SerializeField] private float topSpace = 0.04f;

        public float Pitch { get => pitch; set { pitch = value; Fit(); } }
        public float Yaw { get => yaw; set { yaw = value; Fit(); } }
        public DioramaFrame Frame { get => frame; set { frame = value; Fit(); } }

        private UnityEngine.Camera _camera;
        private float _lastAspect = -1f;

        private void OnEnable()
        {
            _camera = GetComponent<UnityEngine.Camera>();
            Fit();
        }

        private void OnValidate() => _lastAspect = -1f;

        private void LateUpdate()
        {
            if (_camera == null) _camera = GetComponent<UnityEngine.Camera>();
            // Only refit when the screen shape changes (rotation, window resize) or in the editor.
            if (!Application.isPlaying || !Mathf.Approximately(_camera.aspect, _lastAspect)) Fit();
        }

        /// <summary>Recompute position/size so the whole frame is visible.</summary>
        public void Fit()
        {
            if (frame == null) return;
            if (_camera == null) _camera = GetComponent<UnityEngine.Camera>();
            if (_camera == null) return;
            _lastAspect = _camera.aspect;

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            Quaternion inv = Quaternion.Inverse(rot);
            IReadOnlyList<Vector3> points = frame.GetFramePoints();
            if (points.Count == 0) return;

            // Bounds of the frame points in camera-aligned space.
            Vector3 min = Vector3.positiveInfinity, max = Vector3.negativeInfinity;
            foreach (var p in points)
            {
                Vector3 c = inv * p;
                min = Vector3.Min(min, c);
                max = Vector3.Max(max, c);
            }
            Vector3 centreCam = (min + max) * 0.5f;
            float halfW = (max.x - min.x) * 0.5f;
            float halfH = (max.y - min.y) * 0.5f;
            float aspect = Mathf.Max(0.1f, _camera.aspect);
            float scale = 1f + padding * 2f;

            // Shift the view down a touch so the world sits slightly below the top-edge UI.
            centreCam.y += halfH * topSpace;
            halfH *= 1f + topSpace;

            if (projection == Projection.Orthographic)
            {
                _camera.orthographic = true;
                _camera.orthographicSize = Mathf.Max(halfH, halfW / aspect) * scale;
                float distance = (max.z - min.z) + 20f;
                Vector3 camPosCam = new Vector3(centreCam.x, centreCam.y, min.z - distance);
                transform.SetPositionAndRotation(rot * camPosCam, rot);
                _camera.nearClipPlane = 0.3f;
                _camera.farClipPlane = distance + (max.z - min.z) + 20f;
            }
            else
            {
                _camera.orthographic = false;
                _camera.fieldOfView = perspectiveFov;
                float tanV = Mathf.Tan(perspectiveFov * 0.5f * Mathf.Deg2Rad) / scale;
                float tanH = tanV * aspect;
                // Distance from the centre plane so every point fits inside the frustum.
                float d = 0f;
                foreach (var p in points)
                {
                    Vector3 c = inv * p - centreCam;
                    d = Mathf.Max(d, Mathf.Abs(c.x) / tanH - c.z, Mathf.Abs(c.y) / tanV - c.z);
                }
                Vector3 camPosCam = centreCam - Vector3.forward * d;
                transform.SetPositionAndRotation(rot * camPosCam, rot);
                _camera.nearClipPlane = 0.3f;
                _camera.farClipPlane = d + (max.z - min.z) + 20f;
            }
        }
    }
}
