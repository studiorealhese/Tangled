using Tangled.Characters;
using Tangled.Interaction;
using Tangled.Tangling;
using UnityEngine;
using UnityEngine.UI;

namespace Tangled.UI
{
    /// <summary>
    /// Minimal in-game UI for the prototype, built in code (no prefabs needed):
    ///  * a small, quiet tangle indicator in the top-left that brightens briefly when it changes,
    ///  * a compact interaction prompt that floats above the nearest interactable,
    ///  * a soft line of feedback text near the bottom,
    ///  * a controls hint that fades away once the player starts moving.
    /// Everything scales with screen size (reference 1920x1080) and stays out of the way of the world.
    /// </summary>
    public class TangledHUD : MonoBehaviour
    {
        [SerializeField] private PlayerCharacter player;
        [SerializeField] private string controlsHint = "WASD  move     Shift  run     Space  jump     E  interact";

        [Header("Colours")]
        [SerializeField] private Color textColor = new Color(1f, 1f, 1f, 0.92f);
        [SerializeField] private Color trackColor = new Color(1f, 1f, 1f, 0.18f);
        [SerializeField] private Color lastingColor = new Color(0.72f, 0.7f, 0.95f, 1f);
        [SerializeField] private Color tensionColor = new Color(1f, 0.66f, 0.6f, 1f);
        [SerializeField] private Color panelColor = new Color(0.12f, 0.12f, 0.18f, 0.55f);

        private const float BarWidth = 220f;

        private TangleSystem _tangle;
        private InteractAbility _interact;
        private Font _font;
        private Sprite _rounded;

        private CanvasGroup _tangleGroup, _promptGroup, _messageGroup, _hintGroup;
        private RectTransform _lastingFill, _tensionFill, _prompt, _canvasRect;
        private Text _promptLabel, _message;
        private float _tangleHighlightUntil, _messageTime = -100f;
        private float _hintFadeAt = 12f;
        private float _lastShown = -1f;

        private void Start()
        {
            if (player == null) player = FindAnyObjectByType<PlayerCharacter>();
            if (player != null)
            {
                _tangle = player.GetComponent<TangleSystem>();
                _interact = player.GetAbility<InteractAbility>();
            }
            if (_tangle != null) _tangle.Changed += OnTangleChanged;
            FeedbackLog.Posted += OnFeedback;

            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _rounded = UiSprites.Rounded(32, 12);
            Build();
            _tangleHighlightUntil = Time.time + 4f;
        }

        private void OnDestroy()
        {
            if (_tangle != null) _tangle.Changed -= OnTangleChanged;
            FeedbackLog.Posted -= OnFeedback;
        }

        private void OnTangleChanged(TangleChange change)
        {
            if (change.Source != "tension easing") _tangleHighlightUntil = Time.time + 2.5f;
        }

        private void OnFeedback(string text)
        {
            _message.text = text;
            _messageTime = Time.time;
        }

        // ------------------------------------------------------------------ build

        private void Build()
        {
            var canvasGo = new GameObject("HUD Canvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            _canvasRect = (RectTransform)canvasGo.transform;

            // Tangle indicator (top-left).
            var tangle = Rect("Tangle", _canvasRect, new Vector2(0, 1), new Vector2(0, 1), new Vector2(56, -44), new Vector2(BarWidth, 40));
            _tangleGroup = tangle.gameObject.AddComponent<CanvasGroup>();
            var label = Label("Label", tangle, "tangled", 20, TextAnchor.LowerLeft);
            Place(label.rectTransform, new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(BarWidth, 24));
            var track = ImageRect("Track", tangle, trackColor, new Vector2(0, 1), new Vector2(0, -30), new Vector2(BarWidth, 6));
            _lastingFill = ImageRect("Lasting", track, lastingColor, new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, 6));
            _tensionFill = ImageRect("Tension", track, tensionColor, new Vector2(0, 0.5f), Vector2.zero, new Vector2(0, 6));

            // Interaction prompt (follows the target on screen).
            _prompt = ImageRect("Prompt", _canvasRect, panelColor, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(180, 46));
            _prompt.anchorMin = _prompt.anchorMax = Vector2.zero;
            _promptGroup = _prompt.gameObject.AddComponent<CanvasGroup>();
            _promptGroup.alpha = 0f;
            var key = ImageRect("Key", _prompt, new Color(1f, 1f, 1f, 0.95f), new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(30, 30));
            key.pivot = new Vector2(0, 0.5f);
            var keyText = Label("KeyText", key, "E", 18, TextAnchor.MiddleCenter);
            keyText.color = new Color(0.15f, 0.15f, 0.2f);
            keyText.fontStyle = FontStyle.Bold;
            Stretch(keyText.rectTransform);
            _promptLabel = Label("Text", _prompt, "", 21, TextAnchor.MiddleLeft);
            Place(_promptLabel.rectTransform, new Vector2(0, 0), new Vector2(1, 1), Vector2.zero, Vector2.zero);
            _promptLabel.rectTransform.offsetMin = new Vector2(50, 0);
            _promptLabel.rectTransform.offsetMax = new Vector2(-14, 0);

            // Feedback message (bottom centre).
            _message = Label("Message", _canvasRect, "", 24, TextAnchor.MiddleCenter);
            Place(_message.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 70), new Vector2(1200, 40));
            _message.fontStyle = FontStyle.Italic;
            _message.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.35f);
            _messageGroup = _message.gameObject.AddComponent<CanvasGroup>();
            _messageGroup.alpha = 0f;

            // Controls hint (bottom-left, fades out).
            var hint = Label("ControlsHint", _canvasRect, controlsHint, 18, TextAnchor.LowerLeft);
            Place(hint.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(56, 36), new Vector2(900, 30));
            hint.color = new Color(1f, 1f, 1f, 0.7f);
            hint.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.3f);
            _hintGroup = hint.gameObject.AddComponent<CanvasGroup>();
        }

        // ------------------------------------------------------------------ update

        private void LateUpdate()
        {
            if (_canvasRect == null) return;
            float dt = Time.unscaledDeltaTime;

            // Tangle bar.
            if (_tangle != null)
            {
                float max = Mathf.Max(1f, _tangle.MaxEntanglement);
                float lasting = Mathf.Clamp01(_tangle.Lasting / max);
                float tension = Mathf.Clamp01(Mathf.Min(_tangle.Tension / max, 1f - lasting));
                float shown = lasting + tension;
                _lastShown = _lastShown < 0f ? shown : Mathf.Lerp(_lastShown, shown, 1f - Mathf.Exp(-6f * dt));
                float lastingW = BarWidth * Mathf.Min(lasting, _lastShown);
                _lastingFill.sizeDelta = new Vector2(lastingW, 6f);
                _tensionFill.anchoredPosition = new Vector2(lastingW, 0f);
                _tensionFill.sizeDelta = new Vector2(Mathf.Max(0f, BarWidth * _lastShown - lastingW), 6f);
            }
            float tangleTarget = Time.time < _tangleHighlightUntil ? 1f : 0.45f;
            _tangleGroup.alpha = Mathf.MoveTowards(_tangleGroup.alpha, tangleTarget, dt * 1.5f);

            // Prompt.
            IInteractable target = _interact != null ? _interact.CurrentTarget : null;
            var cam = UnityEngine.Camera.main;
            bool showPrompt = target != null && cam != null;
            if (showPrompt)
            {
                _promptLabel.text = target.Prompt;
                float w = 50f + _promptLabel.preferredWidth + 18f;
                _prompt.sizeDelta = new Vector2(Mathf.Max(120f, w), 46f);
                Vector3 sp = cam.WorldToScreenPoint(target.InteractionPoint + Vector3.up * 1.6f);
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRect, sp, null, out var local))
                {
                    // Convert from canvas-centre space to bottom-left anchored space.
                    Vector2 size = _canvasRect.rect.size;
                    Vector2 pos = local + size * 0.5f;
                    float half = _prompt.sizeDelta.x * 0.5f;
                    pos.x = Mathf.Clamp(pos.x, half + 16f, size.x - half - 16f);
                    pos.y = Mathf.Clamp(pos.y, 40f, size.y - 40f);
                    _prompt.anchoredPosition = pos;
                }
            }
            _promptGroup.alpha = Mathf.MoveTowards(_promptGroup.alpha, showPrompt ? 1f : 0f, dt * 6f);

            // Message.
            float age = Time.time - _messageTime;
            _messageGroup.alpha = age < 3f ? Mathf.Clamp01(age * 4f) : Mathf.Clamp01(1f - (age - 3f));

            // Controls hint fades once the player has had time to start moving.
            if (player != null && player.Input != null && player.Input.Move.sqrMagnitude > 0.01f)
                _hintFadeAt = Mathf.Min(_hintFadeAt, Time.time + 4f);
            if (Time.time > _hintFadeAt) _hintGroup.alpha = Mathf.MoveTowards(_hintGroup.alpha, 0f, dt * 0.8f);
        }

        // ------------------------------------------------------------------ helpers

        private static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        private RectTransform ImageRect(string name, Transform parent, Color color, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var rt = Rect(name, parent, anchor, anchor, pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = _rounded;
            img.type = Image.Type.Sliced;
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        private Text Label(string name, Transform parent, string text, int size, TextAnchor align)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>();
            t.font = _font;
            t.text = text;
            t.fontSize = size;
            t.alignment = align;
            t.color = textColor;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        private static void Place(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = new Vector2((anchorMin.x + anchorMax.x) * 0.5f, (anchorMin.y + anchorMax.y) * 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }
}
