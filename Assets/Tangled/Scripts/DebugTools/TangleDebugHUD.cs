using System.Collections.Generic;
using Tangled.Characters;
using Tangled.Interaction;
using Tangled.Playground;
using Tangled.Progress;
using Tangled.Tangling;
using UnityEngine;

namespace Tangled.DebugTools
{
    /// <summary>
    /// Developer-only overlay (IMGUI) for v0.1: entanglement bar, progress, interaction prompt,
    /// recent feedback and controls. Not the game's real UI - delete or disable for builds.
    /// Press F1 (or tick "Show") to hide/show.
    /// </summary>
    public class TangleDebugHUD : MonoBehaviour
    {
        [SerializeField] private bool show = false; // developer overlay, F1 to toggle
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private ProgressFlower flower;
        [SerializeField] private float messageLifetime = 4f;

        private TangleSystem _tangle;
        private InteractAbility _interact;
        private ProgressTracker _progress;
        private readonly List<(string text, float time)> _messages = new List<(string, float)>();
        private GUIStyle _label, _small, _prompt;
        private Texture2D _white;

        private void OnEnable() => FeedbackLog.Posted += OnFeedback;
        private void OnDisable() => FeedbackLog.Posted -= OnFeedback;

        private void Start()
        {
            if (player == null) player = FindAnyObjectByType<PlayerCharacter>();
            if (flower == null) flower = FindAnyObjectByType<ProgressFlower>();
            if (player != null)
            {
                _tangle = player.GetComponent<TangleSystem>();
                _interact = player.GetAbility<InteractAbility>();
            }
            _progress = ProgressTracker.Find();
        }

        private void OnFeedback(string text)
        {
            _messages.Add((text, Time.time));
            if (_messages.Count > 5) _messages.RemoveAt(0);
        }

        private void Update()
        {
#if ENABLE_INPUT_SYSTEM
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null && kb.f1Key.wasPressedThisFrame) show = !show;
#else
            if (UnityEngine.Input.GetKeyDown(KeyCode.F1)) show = !show;
#endif
        }

        private void EnsureStyles()
        {
            if (_label != null) return;
            _white = Texture2D.whiteTexture;
            _label = new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold };
            _label.normal.textColor = Color.white;
            _small = new GUIStyle(GUI.skin.label) { fontSize = 13 };
            _small.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
            _prompt = new GUIStyle(GUI.skin.box) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            _prompt.normal.textColor = Color.white;
        }

        private void OnGUI()
        {
            if (!show) return;
            EnsureStyles();

            // Panel
            GUI.color = new Color(0f, 0f, 0f, 0.45f);
            GUI.DrawTexture(new Rect(10, 10, 330, 190), _white);
            GUI.color = Color.white;

            float y = 18;
            if (_tangle != null)
            {
                GUI.Label(new Rect(20, y, 320, 24), $"Entanglement  {_tangle.Current:0} / {_tangle.MaxEntanglement:0}", _label);
                y += 26;
                // Bar: lasting (dark) + tension (lighter) on top.
                var bar = new Rect(20, y, 300, 16);
                GUI.color = new Color(1f, 1f, 1f, 0.15f); GUI.DrawTexture(bar, _white);
                float max = Mathf.Max(1f, _tangle.MaxEntanglement);
                float lw = bar.width * Mathf.Clamp01(_tangle.Lasting / max);
                float tw = bar.width * Mathf.Clamp01(_tangle.Tension / max);
                GUI.color = new Color(0.55f, 0.6f, 0.85f); GUI.DrawTexture(new Rect(bar.x, bar.y, lw, bar.height), _white);
                GUI.color = new Color(0.95f, 0.6f, 0.55f); GUI.DrawTexture(new Rect(bar.x + lw, bar.y, Mathf.Min(tw, bar.width - lw), bar.height), _white);
                GUI.color = Color.white;
                y += 20;
                GUI.Label(new Rect(20, y, 320, 20), $"lasting {_tangle.Lasting:0}   setback tension {_tangle.Tension:0}" +
                          (_tangle.IsAtMaximum ? "   (max - still free to move)" : ""), _small);
                y += 22;
            }
            if (_progress != null)
            {
                string flowerText = flower != null ? $"   flower stage {flower.Stage}/{flower.StageCount - 1}" : "";
                GUI.Label(new Rect(20, y, 320, 20), $"Progress {_progress.Points}{flowerText}", _small);
                y += 22;
            }
            if (player != null)
            {
                var m = player.Motor;
                GUI.Label(new Rect(20, y, 320, 20), $"speed x{m.SpeedMultiplier:0.00}  jump x{m.JumpMultiplier:0.00}  grounded {m.IsGrounded}", _small);
                y += 22;
            }
            GUI.Label(new Rect(20, y, 320, 40), "WASD/Arrows move · Shift run · Space jump · E interact · F1 hide", _small);

            // Interaction prompt
            if (_interact != null && _interact.CurrentTarget != null)
            {
                var r = new Rect(Screen.width / 2f - 140, Screen.height - 90, 280, 40);
                GUI.Box(r, $"[E]  {_interact.CurrentTarget.Prompt}", _prompt);
            }

            // Feedback messages
            float my = Screen.height - 140;
            for (int i = _messages.Count - 1; i >= 0; i--)
            {
                float age = Time.time - _messages[i].time;
                if (age > messageLifetime) { _messages.RemoveAt(i); continue; }
                GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(messageLifetime - age));
                GUI.Label(new Rect(Screen.width / 2f - 250, my, 500, 22), _messages[i].text, _label);
                my -= 24;
            }
            GUI.color = Color.white;
        }
    }
}
