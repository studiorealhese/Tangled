using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Tangled.Input
{
    /// <summary>
    /// Minimal on-screen touch controls, built in code (no prefabs, no EventSystem needed):
    ///  * a floating joystick: touch anywhere on the left 55% of the screen and drag. Pushing the
    ///    stick all the way out runs.
    ///  * a round jump button in the bottom-right corner.
    ///  * a quiet controls hint at the bottom that fades once the player moves.
    /// KeyboardGamepadInput merges these values with the keyboard/gamepad, so movement code doesn't change.
    /// In the Editor, holding the left mouse button emulates one finger, so touch can be tested
    /// in the Game view without a device.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public class TouchControls : MonoBehaviour
    {
        public static TouchControls Current { get; private set; }

        [SerializeField] private float stickRadius = 110f;          // reference pixels at 1920x1080
        [SerializeField] private float runThreshold = 0.92f;
        [SerializeField] private bool mouseEmulationInEditor = true;
        [SerializeField] private bool alwaysShowJumpButton = false;
        [SerializeField] private string keyboardHint = "WASD / Arrows  move     Shift  run     Space  jump";
        [SerializeField] private string touchHint = "Drag on the left to move     Tap the circle to jump";

        public Vector2 Move { get; private set; }
        public bool RunHeld { get; private set; }
        public bool JumpPressed { get; private set; }
        public bool HasBeenTouched { get; private set; }

        private RectTransform _canvasRect, _stickBase, _stickKnob, _jumpButton;
        private CanvasGroup _stickGroup, _jumpGroup, _hintGroup;
        private Text _hint;
        private int _stickFinger = -1;
        private Vector2 _stickOrigin;
        private bool _jumpWasDown;
        private float _hintFadeStart = -1f;

        private void OnEnable() => Current = this;
        private void OnDisable() { if (Current == this) Current = null; }

        private void Start() => Build();

        // ------------------------------------------------------------------ input

        private struct Pointer { public int id; public Vector2 pos; public bool began; }
        private readonly System.Collections.Generic.List<Pointer> _pointers = new System.Collections.Generic.List<Pointer>(8);

        private void CollectPointers()
        {
            _pointers.Clear();
#if ENABLE_INPUT_SYSTEM
            var ts = Touchscreen.current;
            if (ts != null)
            {
                foreach (var t in ts.touches)
                {
                    if (!t.press.isPressed) continue;
                    _pointers.Add(new Pointer { id = t.touchId.ReadValue(), pos = t.position.ReadValue(), began = t.press.wasPressedThisFrame });
                }
            }
            if (Application.isEditor && mouseEmulationInEditor && Mouse.current != null && Mouse.current.leftButton.isPressed)
                _pointers.Add(new Pointer { id = -100, pos = Mouse.current.position.ReadValue(), began = Mouse.current.leftButton.wasPressedThisFrame });
#else
            for (int i = 0; i < UnityEngine.Input.touchCount; i++)
            {
                var t = UnityEngine.Input.GetTouch(i);
                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) continue;
                _pointers.Add(new Pointer { id = t.fingerId, pos = t.position, began = t.phase == TouchPhase.Began });
            }
            if (Application.isEditor && mouseEmulationInEditor && UnityEngine.Input.GetMouseButton(0))
                _pointers.Add(new Pointer { id = -100, pos = UnityEngine.Input.mousePosition, began = UnityEngine.Input.GetMouseButtonDown(0) });
#endif
        }

        private void Update()
        {
            CollectPointers();
            float scale = _canvasRect != null ? _canvasRect.lossyScale.x : 1f;
            float radiusPx = stickRadius * scale;

            bool stickAlive = false, jumpDown = false;
            foreach (var p in _pointers)
            {
                if (p.id != -100) HasBeenTouched = true;
                if (p.id == _stickFinger) { stickAlive = true; UpdateStick(p.pos, radiusPx); continue; }
                if (IsOverJump(p.pos)) { jumpDown = true; continue; }
                if (_stickFinger == -1 && p.began && p.pos.x < Screen.width * 0.55f)
                {
                    _stickFinger = p.id; _stickOrigin = p.pos; stickAlive = true;
                    UpdateStick(p.pos, radiusPx);
                }
            }
            if (!stickAlive) { _stickFinger = -1; Move = Vector2.zero; RunHeld = false; }

            JumpPressed = jumpDown && !_jumpWasDown;
            _jumpWasDown = jumpDown;
            UpdateVisuals(scale);
        }

        private void UpdateStick(Vector2 pos, float radiusPx)
        {
            Vector2 delta = pos - _stickOrigin;
            Vector2 v = Vector2.ClampMagnitude(delta / Mathf.Max(1f, radiusPx), 1f);
            Move = v.magnitude < 0.12f ? Vector2.zero : v;
            RunHeld = v.magnitude >= runThreshold;
        }

        private bool IsOverJump(Vector2 screenPos)
        {
            if (_jumpButton == null || !_jumpGroup.gameObject.activeInHierarchy || _jumpGroup.alpha < 0.05f) return false;
            return RectTransformUtility.RectangleContainsScreenPoint(_jumpButton, screenPos, null);
        }

        // ------------------------------------------------------------------ visuals

        private void UpdateVisuals(float scale)
        {
            if (_stickBase == null) return;
            bool stickVisible = _stickFinger != -1;
            _stickGroup.alpha = Mathf.MoveTowards(_stickGroup.alpha, stickVisible ? 1f : 0f, Time.unscaledDeltaTime * 6f);
            if (stickVisible)
            {
                _stickBase.position = _stickOrigin;
                _stickKnob.anchoredPosition = Move * stickRadius;
            }

            bool touchDevice = alwaysShowJumpButton || HasBeenTouched || Application.isMobilePlatform;
            _jumpGroup.alpha = Mathf.MoveTowards(_jumpGroup.alpha, touchDevice ? 1f : 0f, Time.unscaledDeltaTime * 4f);
            _jumpButton.localScale = Vector3.one * (_jumpWasDown ? 0.92f : 1f);

            if (_hint != null)
            {
                _hint.text = touchDevice ? touchHint : keyboardHint;
                bool moved = Move.sqrMagnitude > 0.01f || KeyboardMoved();
                if (moved && _hintFadeStart < 0f) _hintFadeStart = Time.unscaledTime + 2.5f;
                if (_hintFadeStart > 0f && Time.unscaledTime > _hintFadeStart)
                    _hintGroup.alpha = Mathf.MoveTowards(_hintGroup.alpha, 0f, Time.unscaledDeltaTime * 0.8f);
            }
        }

        private static bool KeyboardMoved()
        {
            var input = FindFirstInput();
            return input != null && input.Move.sqrMagnitude > 0.01f;
        }

        private static ICharacterInput _cachedInput;
        private static ICharacterInput FindFirstInput()
        {
            if (_cachedInput is Object o && o != null) return _cachedInput;
            _cachedInput = FindAnyObjectByType<KeyboardGamepadInput>();
            return _cachedInput;
        }

        private void Build()
        {
            var canvasGo = new GameObject("Touch Controls Canvas", typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;
            _canvasRect = (RectTransform)canvasGo.transform;

            Sprite disc = Circle(128, false), ring = Circle(128, true);

            // Floating joystick.
            var baseGo = new GameObject("Stick", typeof(RectTransform), typeof(CanvasGroup));
            baseGo.transform.SetParent(canvasGo.transform, false);
            _stickBase = (RectTransform)baseGo.transform;
            _stickBase.sizeDelta = Vector2.one * stickRadius * 2f;
            _stickGroup = baseGo.GetComponent<CanvasGroup>();
            _stickGroup.alpha = 0f; _stickGroup.blocksRaycasts = false; _stickGroup.interactable = false;
            Img(_stickBase, ring, new Color(1f, 1f, 1f, 0.35f), Vector2.one * stickRadius * 2f);
            _stickKnob = Img(_stickBase, disc, new Color(1f, 1f, 1f, 0.55f), Vector2.one * stickRadius * 0.9f);

            // Jump button, bottom-right.
            var jumpGo = new GameObject("Jump", typeof(RectTransform), typeof(CanvasGroup));
            jumpGo.transform.SetParent(canvasGo.transform, false);
            _jumpButton = (RectTransform)jumpGo.transform;
            _jumpButton.anchorMin = _jumpButton.anchorMax = new Vector2(1f, 0f);
            _jumpButton.pivot = new Vector2(0.5f, 0.5f);
            _jumpButton.anchoredPosition = new Vector2(-190f, 180f);
            _jumpButton.sizeDelta = Vector2.one * 170f;
            _jumpGroup = jumpGo.GetComponent<CanvasGroup>();
            _jumpGroup.alpha = 0f; _jumpGroup.blocksRaycasts = false;
            Img(_jumpButton, disc, new Color(1f, 1f, 1f, 0.16f), Vector2.one * 170f);
            Img(_jumpButton, ring, new Color(1f, 1f, 1f, 0.5f), Vector2.one * 170f);
            Img(_jumpButton, disc, new Color(1f, 1f, 1f, 0.55f), Vector2.one * 34f);

            // Controls hint.
            var hintGo = new GameObject("Hint", typeof(RectTransform), typeof(CanvasGroup), typeof(Text));
            hintGo.transform.SetParent(canvasGo.transform, false);
            var hr = (RectTransform)hintGo.transform;
            hr.anchorMin = new Vector2(0.5f, 0f); hr.anchorMax = new Vector2(0.5f, 0f);
            hr.pivot = new Vector2(0.5f, 0f);
            hr.anchoredPosition = new Vector2(0f, 36f);
            hr.sizeDelta = new Vector2(1400f, 44f);
            _hintGroup = hintGo.GetComponent<CanvasGroup>();
            _hintGroup.blocksRaycasts = false;
            _hint = hintGo.GetComponent<Text>();
            _hint.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            _hint.fontSize = 26;
            _hint.alignment = TextAnchor.MiddleCenter;
            _hint.color = new Color(1f, 1f, 1f, 0.75f);
            _hint.raycastTarget = false;
            var shadow = hintGo.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.45f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            _hint.text = keyboardHint;
        }

        private static RectTransform Img(RectTransform parent, Sprite sprite, Color color, Vector2 size)
        {
            var go = new GameObject("Image", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.sprite = sprite; img.color = color; img.raycastTarget = false;
            return rt;
        }

        private static Sprite Circle(int size, bool ring)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = ring ? "TouchRing" : "TouchDisc" };
            var px = new Color32[size * size];
            float r = size * 0.5f - 1f;
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f));
                float a = Mathf.Clamp01(r - d + 0.5f);
                if (ring) a *= Mathf.Clamp01(d - (r - 6f) + 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
