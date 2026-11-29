using UnityEngine;

namespace Tangled.Input
{
    /// <summary>
    /// What any character needs to know from the player's hands, independent of device.
    /// Keyboard, gamepad and (later) the mobile joystick/touch buttons all implement this,
    /// so movement and abilities never talk to a specific device.
    /// </summary>
    public interface ICharacterInput
    {
        /// <summary>Raw 2D move input, x = right, y = up on screen. Magnitude 0..1.</summary>
        Vector2 Move { get; }

        /// <summary>True while the run modifier is held.</summary>
        bool RunHeld { get; }

        /// <summary>True only on the frame jump was pressed.</summary>
        bool JumpPressed { get; }

        /// <summary>True only on the frame interact was pressed.</summary>
        bool InteractPressed { get; }
    }
}
