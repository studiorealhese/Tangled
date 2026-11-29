using UnityEngine;

namespace Tangled.CameraSystem
{
    /// <summary>
    /// Fixed-rotation three-quarter perspective camera that smoothly follows a target.
    /// Starting values follow "Tangled Camera Preset 01": perspective, FOV 30, pitch 40,
    /// yaw -35 (seen from the right), distance 12. All values are prototype values.
    ///
    /// Runs in the editor too, so you can tweak values in the Inspector and see the framing
    /// immediately without pressing Play.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(UnityEngine.Camera))]
    public class ThreeQuarterCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;

        [Header("Framing (prototype values)")]
        [Range(10f, 60f)] [SerializeField] private float fieldOfView = 30f;
        [Tooltip("Downward angle in degrees. Higher = more top-down.")]
        [Range(5f, 85f)] [SerializeField] private float pitch = 40f;
        [Tooltip("Horizontal angle in degrees. Negative views the scene from the right, positive from the left.")]
        [Range(-180f, 180f)] [SerializeField] private float yaw = -35f;
        [SerializeField] private float distance = 12f;
        [Tooltip("Point on the character the camera looks at, relative to its feet.")]
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 0.8f, 0f);

        [Header("Follow")]
        [Tooltip("Seconds to catch up with the target. 0 = locked.")]
        [SerializeField] private float followSmoothTime = 0.25f;
        [Tooltip("Vertical follow is softer so jumps don't bounce the view.")]
        [SerializeField] private float verticalSmoothTime = 0.45f;

        public Transform Target { get => target; set => target = value; }
        public float Pitch { get => pitch; set => pitch = value; }
        public float Yaw { get => yaw; set => yaw = value; }
        public float Distance { get => distance; set => distance = value; }
        public float FieldOfView { get => fieldOfView; set => fieldOfView = value; }

        private UnityEngine.Camera _camera;
        private Vector3 _focus;
        private Vector3 _velocity;
        private float _verticalVelocity;
        private bool _initialised;

        private void OnEnable()
        {
            _camera = GetComponent<UnityEngine.Camera>();
            _initialised = false;
        }

        private void LateUpdate()
        {
            if (target == null) return;

            Vector3 desiredFocus = target.position + targetOffset;
            bool snap = !_initialised || !Application.isPlaying || followSmoothTime <= 0f;
            if (snap)
            {
                _focus = desiredFocus;
                _velocity = Vector3.zero;
                _verticalVelocity = 0f;
                _initialised = true;
            }
            else
            {
                float dt = Time.deltaTime;
                Vector3 planarCurrent = new Vector3(_focus.x, 0f, _focus.z);
                Vector3 planarTarget = new Vector3(desiredFocus.x, 0f, desiredFocus.z);
                Vector3 planar = Vector3.SmoothDamp(planarCurrent, planarTarget, ref _velocity, followSmoothTime, Mathf.Infinity, dt);
                float y = Mathf.SmoothDamp(_focus.y, desiredFocus.y, ref _verticalVelocity, verticalSmoothTime, Mathf.Infinity, dt);
                _focus = new Vector3(planar.x, y, planar.z);
            }

            Apply();
        }

        private void Apply()
        {
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(_focus - rotation * Vector3.forward * distance, rotation);
            if (_camera == null) _camera = GetComponent<UnityEngine.Camera>();
            _camera.orthographic = false;
            _camera.fieldOfView = fieldOfView;
        }

        /// <summary>Jump straight to the target (e.g. after a teleport or scene start).</summary>
        public void SnapToTarget() => _initialised = false;
    }
}
