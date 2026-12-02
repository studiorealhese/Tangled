using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Tangled.Input
{
    /// <summary>
    /// PC input for v0.1: WASD / arrows to move, Shift to run, Space to jump, E to interact.
    /// Gamepad bindings are included for free (left stick, south button, west button, left trigger).
    ///
    /// Actions are built in code so the prototype needs no extra asset. If the scene has
    /// TouchControls (on-screen joystick + jump button), their values are merged in here.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)] // read input before PlayerCharacter ticks abilities
    public class KeyboardGamepadInput : MonoBehaviour, ICharacterInput
    {
        public Vector2 Move { get; private set; }
        public bool RunHeld { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool InteractPressed { get; private set; }

#if ENABLE_INPUT_SYSTEM
        private InputAction _move;
        private InputAction _run;
        private InputAction _jump;
        private InputAction _interact;

        private void Awake()
        {
            _move = new InputAction("Move", InputActionType.Value);
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _move.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            _move.AddBinding("<Gamepad>/leftStick");

            _run = new InputAction("Run", InputActionType.Button);
            _run.AddBinding("<Keyboard>/leftShift");
            _run.AddBinding("<Keyboard>/rightShift");
            _run.AddBinding("<Gamepad>/leftTrigger");

            _jump = new InputAction("Jump", InputActionType.Button);
            _jump.AddBinding("<Keyboard>/space");
            _jump.AddBinding("<Gamepad>/buttonSouth");

            _interact = new InputAction("Interact", InputActionType.Button);
            _interact.AddBinding("<Keyboard>/e");
            _interact.AddBinding("<Gamepad>/buttonWest");
        }

        private void OnEnable()
        {
            _move.Enable(); _run.Enable(); _jump.Enable(); _interact.Enable();
        }

        private void OnDisable()
        {
            _move.Disable(); _run.Disable(); _jump.Disable(); _interact.Disable();
        }

        private void OnDestroy()
        {
            _move?.Dispose(); _run?.Dispose(); _jump?.Dispose(); _interact?.Dispose();
        }

        private void Update()
        {
            Move = Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f);
            RunHeld = _run.IsPressed();
            JumpPressed = _jump.WasPressedThisFrame();
            InteractPressed = _interact.WasPressedThisFrame();
            MergeTouch();
        }
#else
        // Fallback if "Active Input Handling" is set to the old Input Manager only.
        private void Update()
        {
            var raw = new Vector2(UnityEngine.Input.GetAxisRaw("Horizontal"), UnityEngine.Input.GetAxisRaw("Vertical"));
            Move = Vector2.ClampMagnitude(raw, 1f);
            RunHeld = UnityEngine.Input.GetKey(KeyCode.LeftShift) || UnityEngine.Input.GetKey(KeyCode.RightShift);
            JumpPressed = UnityEngine.Input.GetKeyDown(KeyCode.Space);
            InteractPressed = UnityEngine.Input.GetKeyDown(KeyCode.E);
            MergeTouch();
        }
#endif

        /// <summary>Adds the on-screen touch controls (if the scene has them): the stronger stick wins, buttons combine.</summary>
        private void MergeTouch()
        {
            var touch = TouchControls.Current;
            if (touch == null) return;
            if (touch.Move.sqrMagnitude > Move.sqrMagnitude) Move = touch.Move;
            RunHeld |= touch.RunHeld;
            JumpPressed |= touch.JumpPressed;
        }
    }
}
