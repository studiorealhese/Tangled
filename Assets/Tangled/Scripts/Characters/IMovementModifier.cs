namespace Tangled.Characters
{
    /// <summary>
    /// Anything that wants to influence how a character moves (entanglement, a story-specific state,
    /// a calm moment...) implements this on the character's GameObject. The motor multiplies all of them.
    /// Modifiers should never return 0: the player must always keep control.
    /// </summary>
    public interface IMovementModifier
    {
        float SpeedMultiplier { get; }
        float JumpMultiplier { get; }
    }
}
