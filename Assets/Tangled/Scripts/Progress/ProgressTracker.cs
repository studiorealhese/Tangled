using System;
using System.Collections.Generic;
using UnityEngine;

namespace Tangled.Progress
{
    /// <summary>
    /// Counts meaningful positive moments in a story. Separate from entanglement on purpose:
    /// a setback can tighten the strings without erasing what the character has already experienced.
    /// (Whether setbacks should ever reduce progress is an open design question; for now they don't.)
    ///
    /// One per story scene. World responses such as the flowers listen to it.
    /// </summary>
    [DisallowMultipleComponent]
    public class ProgressTracker : MonoBehaviour
    {
        public int Points { get; private set; }

        /// <summary>Raised with the new total whenever progress is gained.</summary>
        public event Action<int> Changed;

        private readonly HashSet<string> _milestones = new HashSet<string>();

        public void AddProgress(int points, string source)
        {
            if (points <= 0) return;
            Points += points;
            Debug.Log($"[Tangled] Progress +{points} from {source} (total {Points})");
            Changed?.Invoke(Points);
        }

        /// <summary>Record a one-off milestone (e.g. "first time on the swing"). Returns true the first time.</summary>
        public bool MarkMilestone(string id) => _milestones.Add(id);

        public bool HasMilestone(string id) => _milestones.Contains(id);

        private static ProgressTracker _cached;

        /// <summary>Finds the tracker in the current scene (cached).</summary>
        public static ProgressTracker Find()
        {
            if (_cached == null) _cached = FindFirstObjectByType<ProgressTracker>();
            return _cached;
        }
    }
}
