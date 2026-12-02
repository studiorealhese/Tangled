using UnityEngine;

namespace Tangled.CameraSystem
{
    /// <summary>
    /// The forest scene's camera: a fixed orthographic view at the angle the user picked in the
    /// interactive camera study (orbit +23 deg, elevation 30 deg). In Unity that is Euler(30, -23, 0).
    ///
    /// It never follows, pans, scrolls or rotates during play. The orthographic size is chosen so the
    /// whole playable area fits a 16:9 frame; on narrower screens (4:3, 16:10) the size grows so the
    /// same width stays visible (more forest shows above and below). The angle is never changed to fit.
    /// Works in edit mode as well, so the Scene/Game view always shows the real framing.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(UnityEngine.Camera))]
    public class FixedAngleCamera : MonoBehaviour
    {
        [Header("Angle (fixed, from the approved camera study)")]
        [SerializeField] private float pitch = 30f;
        [SerializeField] private float yaw = -23f;

        [Header("Framing")]
        [Tooltip("Ground point the camera looks at (centre of the playable area on screen).")]
        [SerializeField] private Vector3 target = Vector3.zero;
        [Tooltip("Distance from the target. Has no effect on the image size (orthographic), only on clipping.")]
        [SerializeField] private float distance = 25f;
        [Tooltip("Orthographic size at the reference aspect. 6.154 matches the viewer at 130% zoom; " +
                 "the layout uses a slightly smaller value so the 16 x 9.5 playable area fills the frame.")]
        [SerializeField] private float orthographicSize = 5.44f;
        [SerializeField] private float referenceAspect = 16f / 9f;

        private UnityEngine.Camera _camera;
        private float _lastAspect = -1f;

        public float Pitch => pitch;
        public float Yaw => yaw;

        public void Configure(float pitchDeg, float yawDeg, Vector3 lookTarget, float dist, float size, float refAspect)
        {
            pitch = pitchDeg; yaw = yawDeg; target = lookTarget; distance = dist;
            orthographicSize = size; referenceAspect = refAspect;
            Apply();
        }

        private void OnEnable()
        {
            _camera = GetComponent<UnityEngine.Camera>();
            Apply();
        }

        private void OnValidate() => _lastAspect = -1f;

        private void LateUpdate()
        {
            if (_camera == null) _camera = GetComponent<UnityEngine.Camera>();
            if (!Application.isPlaying || !Mathf.Approximately(_camera.aspect, _lastAspect)) Apply();
        }

        public void Apply()
        {
            if (_camera == null) _camera = GetComponent<UnityEngine.Camera>();
            if (_camera == null) return;
            _lastAspect = _camera.aspect;

            Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
            transform.SetPositionAndRotation(target - rot * Vector3.forward * distance, rot);

            _camera.orthographic = true;
            float aspect = Mathf.Max(0.1f, _camera.aspect);
            float refAspect = Mathf.Max(0.1f, referenceAspect);
            // Keep the full 16:9 composition visible: narrower screens get a taller view, wider screens
            // simply show more forest at the sides.
            _camera.orthographicSize = aspect < refAspect ? orthographicSize * refAspect / aspect : orthographicSize;
            _camera.nearClipPlane = 0.3f;
            _camera.farClipPlane = distance + 80f;
        }
    }
}
