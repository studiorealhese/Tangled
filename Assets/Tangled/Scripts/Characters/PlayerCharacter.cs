using System.Collections.Generic;
using Tangled.Input;
using UnityEngine;

namespace Tangled.Characters
{
    /// <summary>
    /// The hub of a playable character. Finds its input source, motor, profile and abilities,
    /// ticks every enabled ability each frame, then lets the motor move the body.
    ///
    /// The boy and the ballerina will both use this same component. What makes them different
    /// is their CharacterProfile and which CharacterAbility components sit on the GameObject.
    /// </summary>
    [RequireComponent(typeof(CharacterMotor))]
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)]
    public class PlayerCharacter : MonoBehaviour
    {
        [SerializeField] private CharacterProfile profile;
        [Tooltip("Camera used for camera-relative movement. Defaults to Camera.main.")]
        [SerializeField] private Transform cameraTransform;

        public CharacterProfile Profile => profile;
        public CharacterMotor Motor { get; private set; }
        public ICharacterInput Input { get; private set; }
        public Transform CameraTransform => cameraTransform;

        private readonly List<CharacterAbility> _abilities = new List<CharacterAbility>();

        private void Awake()
        {
            Motor = GetComponent<CharacterMotor>();
            Input = GetComponent<ICharacterInput>();
            if (Input == null)
                Debug.LogError($"[Tangled] {name} has no ICharacterInput component (e.g. KeyboardGamepadInput).", this);

            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<CharacterProfile>();
                Debug.LogWarning($"[Tangled] {name} has no CharacterProfile; using defaults.", this);
            }

            Motor.ConfigureMovement(profile.acceleration, profile.deceleration, profile.turnSpeed, profile.airControl);

            GetComponents(_abilities);
            foreach (var ability in _abilities) ability.Initialize(this);
        }

        private void Start()
        {
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (Input != null)
            {
                for (int i = 0; i < _abilities.Count; i++)
                {
                    if (_abilities[i].isActiveAndEnabled) _abilities[i].Tick(Input, dt);
                }
            }
            Motor.Simulate(dt);
        }

        /// <summary>Find an ability of a given type, e.g. to enable/disable it from story logic.</summary>
        public T GetAbility<T>() where T : CharacterAbility
        {
            foreach (var a in _abilities) if (a is T t) return t;
            return null;
        }

        /// <summary>
        /// Converts screen-space stick input into a world direction on the ground plane,
        /// relative to the camera's yaw: "up" always means "toward the top of the screen".
        /// </summary>
        public Vector3 CameraRelative(Vector2 input)
        {
            Transform cam = cameraTransform;
            Vector3 forward = cam != null ? Vector3.ProjectOnPlane(cam.forward, Vector3.up) : Vector3.forward;
            if (forward.sqrMagnitude < 0.0001f && cam != null) forward = Vector3.ProjectOnPlane(cam.up, Vector3.up);
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            return forward * input.y + right * input.x;
        }
    }
}
