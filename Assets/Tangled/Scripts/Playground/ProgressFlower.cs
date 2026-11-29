using Tangled.Characters;
using Tangled.Interaction;
using Tangled.Progress;
using UnityEngine;

namespace Tangled.Playground
{
    /// <summary>
    /// Placeholder flower that opens in stages as story progress grows: closed, opening, open.
    /// It is a quiet environmental response to healing. Setbacks don't close it again
    /// (progress isn't erased), and you can walk up and interact with it to see it respond.
    /// </summary>
    public class ProgressFlower : Interactable
    {
        [Tooltip("Progress points needed for each stage after 'closed'. E.g. 2 = starts opening, 4 = fully open.")]
        [SerializeField] private int[] stageThresholds = { 2, 4 };

        [Header("Placeholder visuals")]
        [Tooltip("Petal pivots. Each rotates outward around its local X axis as the flower opens.")]
        [SerializeField] private Transform[] petalPivots;
        [SerializeField] private float closedAngle = 8f;
        [SerializeField] private float openAngle = 75f;
        [SerializeField] private Renderer[] petalRenderers;
        [SerializeField] private Color closedColor = new Color(0.55f, 0.6f, 0.5f);
        [SerializeField] private Color openColor = new Color(1f, 0.72f, 0.82f);
        [SerializeField] private float openingSpeed = 1.2f;

        public int Stage { get; private set; }
        public int StageCount => stageThresholds.Length + 1;
        public float OpenAmount => _open;

        private float _open;       // 0..1 as shown
        private float _wiggleStart = -100f;
        private ProgressTracker _progress;
        private MaterialPropertyBlock _block;
        private float[] _petalYaw;

        private void Start()
        {
            _block = new MaterialPropertyBlock();
            _petalYaw = new float[petalPivots != null ? petalPivots.Length : 0];
            for (int i = 0; i < _petalYaw.Length; i++)
                if (petalPivots[i] != null) _petalYaw[i] = petalPivots[i].localEulerAngles.y;
            _progress = ProgressTracker.Find();
            if (_progress != null)
            {
                _progress.Changed += OnProgressChanged;
                OnProgressChanged(_progress.Points);
            }
            ApplyVisuals();
        }

        private void OnDestroy()
        {
            if (_progress != null) _progress.Changed -= OnProgressChanged;
        }

        private void OnProgressChanged(int points)
        {
            int stage = 0;
            for (int i = 0; i < stageThresholds.Length; i++)
                if (points >= stageThresholds[i]) stage = i + 1;

            if (stage > Stage)
            {
                Stage = stage;
                FeedbackLog.Post(Stage == StageCount - 1 ? "A flower has opened." : "A flower begins to open.");
            }
        }

        public override void Interact(PlayerCharacter character)
        {
            _wiggleStart = Time.time;
            string text = Stage == 0 ? "The flower is still closed... but it's alive."
                        : Stage < StageCount - 1 ? "The flower is slowly opening."
                        : "The flower is open.";
            FeedbackLog.Post(text);
        }

        private void Update()
        {
            float target = StageCount > 1 ? (float)Stage / (StageCount - 1) : 0f;
            _open = Mathf.MoveTowards(_open, target, openingSpeed * 0.5f * Time.deltaTime);
            ApplyVisuals();
        }

        private void ApplyVisuals()
        {
            float wiggleT = Time.time - _wiggleStart;
            float wiggle = wiggleT < 1f ? Mathf.Sin(wiggleT * 25f) * (1f - wiggleT) * 6f : 0f;
            float angle = Mathf.Lerp(closedAngle, openAngle, Mathf.SmoothStep(0f, 1f, _open)) + wiggle;

            if (petalPivots != null && _petalYaw != null)
                for (int i = 0; i < petalPivots.Length && i < _petalYaw.Length; i++)
                    if (petalPivots[i] != null) petalPivots[i].localRotation = Quaternion.Euler(angle, _petalYaw[i], 0f);

            if (petalRenderers != null && _block != null)
            {
                Color c = Color.Lerp(closedColor, openColor, _open);
                foreach (var r in petalRenderers)
                {
                    if (r == null) continue;
                    r.GetPropertyBlock(_block);
                    _block.SetColor("_BaseColor", c);
                    _block.SetColor("_Color", c);
                    r.SetPropertyBlock(_block);
                }
            }
        }
    }
}
