using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using InputTouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace ApnaShehar.UI
{
    /// <summary>
    /// Self-contained on-screen controls: virtual joystick (move), jump / run /
    /// interact buttons and a drag-to-look area on the right half of the screen.
    ///
    /// Builds its own overlay Canvas at runtime (no scene wiring needed beyond
    /// adding this component) and reads raw touch input directly, so it does not
    /// depend on EventSystem / UI Input Modules. A mouse fallback lets you test
    /// the touch UI inside the Editor.
    /// </summary>
    public class MobileControls : MonoBehaviour
    {
        private const int MousePointerId = -1;

        public static MobileControls Instance { get; private set; }

        [Header("Layout (reference resolution units)")]
        [SerializeField] private int _referenceWidth = 1920;
        [SerializeField] private int _referenceHeight = 1080;
        [SerializeField] private Vector2 _joystickCenter = new Vector2(230f, 230f);
        [SerializeField] private float _joystickRadius = 95f;

        [Header("Look")]
        [Tooltip("Degrees of camera rotation per pixel of touch drag.")]
        [SerializeField] private float _lookSensitivity = 0.22f;
        [Tooltip("Touches starting right of this screen fraction control the camera.")]
        [Range(0f, 1f)]
        [SerializeField] private float _lookAreaMinX = 0.45f;

        [Header("Colours")]
        [SerializeField] private Color _panelColor = new Color(0f, 0f, 0f, 0.35f);
        [SerializeField] private Color _accentColor = new Color(1f, 0.84f, 0.31f, 0.9f);
        [SerializeField] private Color _labelColor = Color.white;

        // --- runtime state exposed to the input handler -----------------------

        /// <summary>Joystick output, magnitude 0..1.</summary>
        public Vector2 MoveVector { get; private set; }

        /// <summary>Camera look delta accumulated this frame (pixels * sensitivity).</summary>
        public Vector2 LookDelta { get; private set; }

        /// <summary>True while the run button is held.</summary>
        public bool RunHeld { get; private set; }

        // --- internals -------------------------------------------------------

        private RectTransform _joystickBg;
        private RectTransform _joystickKnob;
        private RectTransform _jumpButton;
        private RectTransform _runButton;
        private RectTransform _interactButton;
        private Image _jumpImage;
        private Image _runImage;
        private Image _interactImage;

        private readonly HashSet<int> _activeTouchIds = new HashSet<int>();
        private int _joystickTouchId = int.MinValue;
        private int _lookTouchId = int.MinValue;
        private int _runTouchId = int.MinValue;
        private int _jumpTouchId = int.MinValue;
        private int _interactTouchId = int.MinValue;
        private Vector2 _lookLastPosition;

        private bool _jumpQueued;
        private bool _interactQueued;
        private bool _mouseHeld;
        private Font _font;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            _font = LoadDefaultFont();
            BuildUI();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Update()
        {
            // Look delta is per-frame; consumers read it after both this component
            // and PlayerInputHandler have run at least once.
            LookDelta = Vector2.zero;

            var touchscreen = Touchscreen.current;
            if (touchscreen != null)
                ProcessTouchscreen(touchscreen);

            var mouse = Mouse.current;
            if (mouse != null)
                ProcessMouse(mouse);
        }

        private void OnDisable()
        {
            MoveVector = Vector2.zero;
            RunHeld = false;
            _jumpQueued = false;
            _interactQueued = false;
            _activeTouchIds.Clear();
            ResetPointerState();
            ResetJoystickVisual();
        }

        // --- one-shot consumption --------------------------------------------

        public bool ConsumeJump()
        {
            bool value = _jumpQueued;
            _jumpQueued = false;
            return value;
        }

        public bool ConsumeInteract()
        {
            bool value = _interactQueued;
            _interactQueued = false;
            return value;
        }

        // --- input processing -------------------------------------------------

        private void ProcessTouchscreen(Touchscreen touchscreen)
        {
            var touches = touchscreen.touches;
            for (int i = 0; i < touches.Count; i++)
            {
                var touch = touches[i];
                int id = touch.touchId.ReadValue();
                if (id == 0) continue;

                InputTouchPhase phase = touch.phase.ReadValue();
                Vector2 position = touch.position.ReadValue();

                switch (phase)
                {
                    case InputTouchPhase.Began:
                        // Ignore stale repeats of a touch id we already track.
                        if (_activeTouchIds.Add(id))
                            HandlePointerBegan(id, position);
                        break;

                    case InputTouchPhase.Moved:
                    case InputTouchPhase.Stationary:
                        if (_activeTouchIds.Contains(id))
                            HandlePointerMoved(id, position);
                        break;

                    case InputTouchPhase.Ended:
                    case InputTouchPhase.Canceled:
                        _activeTouchIds.Remove(id);
                        HandlePointerEnded(id, position);
                        break;
                }
            }
        }

        private void ProcessMouse(Mouse mouse)
        {
            Vector2 position = mouse.position.ReadValue();

            if (mouse.leftButton.wasPressedThisFrame)
            {
                _mouseHeld = true;
                HandlePointerBegan(MousePointerId, position);
            }
            else if (_mouseHeld)
            {
                if (mouse.leftButton.isPressed)
                {
                    HandlePointerMoved(MousePointerId, position);
                }
                else
                {
                    _mouseHeld = false;
                    HandlePointerEnded(MousePointerId, position);
                }
            }
        }

        private void HandlePointerBegan(int id, Vector2 position)
        {
            if (IsInside(_joystickBg, position))
            {
                _joystickTouchId = id;
                UpdateJoystick(position);
                return;
            }

            if (IsInside(_runButton, position))
            {
                _runTouchId = id;
                RunHeld = true;
                SetPressedVisual(_runImage, true);
                return;
            }

            if (IsInside(_jumpButton, position))
            {
                _jumpTouchId = id;
                _jumpQueued = true;
                SetPressedVisual(_jumpImage, true);
                return;
            }

            if (IsInside(_interactButton, position))
            {
                _interactTouchId = id;
                _interactQueued = true;
                SetPressedVisual(_interactImage, true);
                return;
            }

            if (position.x >= _lookAreaMinX * Screen.width)
            {
                _lookTouchId = id;
                _lookLastPosition = position;
            }
        }

        private void HandlePointerMoved(int id, Vector2 position)
        {
            if (id == _joystickTouchId)
            {
                UpdateJoystick(position);
            }
            else if (id == _lookTouchId)
            {
                Vector2 delta = position - _lookLastPosition;
                _lookLastPosition = position;
                LookDelta += delta * _lookSensitivity;
            }
        }

        private void HandlePointerEnded(int id, Vector2 position)
        {
            if (id == _joystickTouchId)
            {
                _joystickTouchId = int.MinValue;
                MoveVector = Vector2.zero;
                ResetJoystickVisual();
            }
            else if (id == _lookTouchId)
            {
                _lookTouchId = int.MinValue;
            }
            else if (id == _runTouchId)
            {
                _runTouchId = int.MinValue;
                RunHeld = false;
                SetPressedVisual(_runImage, false);
            }
            else if (id == _jumpTouchId)
            {
                _jumpTouchId = int.MinValue;
                SetPressedVisual(_jumpImage, false);
            }
            else if (id == _interactTouchId)
            {
                _interactTouchId = int.MinValue;
                SetPressedVisual(_interactImage, false);
            }
        }

        private void ResetPointerState()
        {
            _joystickTouchId = int.MinValue;
            _lookTouchId = int.MinValue;
            _runTouchId = int.MinValue;
            _jumpTouchId = int.MinValue;
            _interactTouchId = int.MinValue;
            _mouseHeld = false;

            SetPressedVisual(_jumpImage, false);
            SetPressedVisual(_runImage, false);
            SetPressedVisual(_interactImage, false);
        }

        // --- helpers ----------------------------------------------------------

        private void UpdateJoystick(Vector2 screenPosition)
        {
            if (_joystickBg == null) return;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _joystickBg, screenPosition, null, out Vector2 local))
                return;

            float radius = _joystickBg.rect.width * 0.5f;
            Vector2 clamped = Vector2.ClampMagnitude(local, radius);

            MoveVector = radius > 0.001f ? clamped / radius : Vector2.zero;
            if (_joystickKnob != null)
                _joystickKnob.anchoredPosition = clamped;
        }

        private void ResetJoystickVisual()
        {
            if (_joystickKnob != null)
                _joystickKnob.anchoredPosition = Vector2.zero;
        }

        private static bool IsInside(RectTransform rect, Vector2 screenPosition)
        {
            if (rect == null) return false;

            return RectTransformUtility.ScreenPointToLocalPointInRectangle(
                       rect, screenPosition, null, out Vector2 local)
                   && rect.rect.Contains(local);
        }

        private void SetPressedVisual(Image image, bool pressed)
        {
            if (image == null) return;

            if (pressed)
            {
                Color accent = _accentColor;
                accent.a = Mathf.Min(accent.a, 0.55f);
                image.color = accent;
            }
            else
            {
                image.color = _panelColor;
            }
        }

        // --- UI construction --------------------------------------------------

        private void BuildUI()
        {
            var canvasObject = new GameObject(
                "MobileControlsCanvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(_referenceWidth, _referenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            // Joystick (bottom-left).
            _joystickBg = CreateRect(
                "JoystickBackground", canvasObject.transform,
                new Vector2(0f, 0f), new Vector2(0f, 0f),
                _joystickCenter, new Vector2(_joystickRadius * 2f, _joystickRadius * 2f),
                _panelColor);

            _joystickKnob = CreateRect(
                "JoystickKnob", _joystickBg,
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                Vector2.zero, new Vector2(_joystickRadius * 1.1f, _joystickRadius * 1.1f),
                _accentColor);

            // Buttons (bottom-right cluster).
            _jumpButton = CreateButton(
                "JumpButton", canvasObject.transform, "JUMP",
                new Vector2(1f, 0f), new Vector2(-170f, 165f), out _jumpImage);
            _runButton = CreateButton(
                "RunButton", canvasObject.transform, "RUN",
                new Vector2(1f, 0f), new Vector2(-370f, 165f), out _runImage);
            _interactButton = CreateButton(
                "InteractButton", canvasObject.transform, "USE",
                new Vector2(1f, 0f), new Vector2(-170f, 355f), out _interactImage);
        }

        private RectTransform CreateButton(
            string name, Transform parent, string label,
            Vector2 anchor, Vector2 anchoredPosition, out Image image)
        {
            var rect = CreateRect(
                name, parent, anchor, anchor, anchoredPosition,
                new Vector2(150f, 150f), _panelColor);
            image = rect.GetComponent<Image>();

            var labelObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            labelObject.transform.SetParent(rect, false);

            var labelRect = (RectTransform)labelObject.transform;
            labelRect.anchorMin = Vector2.zero;
            labelRect.anchorMax = Vector2.one;
            labelRect.offsetMin = Vector2.zero;
            labelRect.offsetMax = Vector2.zero;

            var text = labelObject.GetComponent<Text>();
            text.font = _font;
            text.text = label;
            text.fontSize = 34;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = _labelColor;
            text.raycastTarget = false;

            return rect;
        }

        private static RectTransform CreateRect(
            string name, Transform parent,
            Vector2 anchorMin, Vector2 anchorMax,
            Vector2 anchoredPosition, Vector2 size, Color color)
        {
            var rectObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            rectObject.transform.SetParent(parent, false);

            var rect = (RectTransform)rectObject.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPosition;
            rect.sizeDelta = size;

            var image = rectObject.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false; // we hit-test manually against the rects

            return rect;
        }

        private static Font LoadDefaultFont()
        {
            Font font = null;
            try
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            catch
            {
                // Older editors used Arial.ttf.
            }

            if (font == null)
            {
                try
                {
                    font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                }
                catch
                {
                    // Labels will be invisible without a font; gameplay still works.
                }
            }

            return font;
        }
    }
}
