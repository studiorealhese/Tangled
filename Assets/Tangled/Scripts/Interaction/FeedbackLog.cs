using System;
using UnityEngine;

namespace Tangled.Interaction
{
    /// <summary>
    /// Tiny message bus for placeholder text feedback ("The swing loosens the strings").
    /// The debug HUD listens to it. Later this can be replaced by sound, animation and world changes,
    /// since the game should express more than it shows.
    /// </summary>
    public static class FeedbackLog
    {
        public static event Action<string> Posted;

        public static void Post(string message)
        {
            Debug.Log($"[Tangled] {message}");
            Posted?.Invoke(message);
        }
    }
}
