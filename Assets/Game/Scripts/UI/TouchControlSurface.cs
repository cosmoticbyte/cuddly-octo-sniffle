using SheruBhai.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SheruBhai.UI
{
    public enum TouchControlKind { Joystick, Look, Jump, Sprint, Interact }

    public sealed class TouchControlSurface : MonoBehaviour, IPointerDownHandler, IPointerUpHandler,
        IDragHandler, IInitializePotentialDragHandler
    {
        private InputManager input;
        private TouchControlKind kind;
        private RectTransform knob, area;
        private Vector2 previous;
        private Image image;
        private Color restingColor;
        private const int Unowned = int.MinValue;
        public int OwnerId { get; private set; } = Unowned;
        public void Bind(InputManager source, TouchControlKind control, RectTransform joystickKnob = null)
        {
            input = source; kind = control; knob = joystickKnob;
            area = GetComponent<RectTransform>(); image = GetComponent<Image>();
            if (image != null) restingColor = image.color;
        }
        public void OnInitializePotentialDrag(PointerEventData eventData) => eventData.useDragThreshold = false;
        public void OnPointerDown(PointerEventData eventData)
        {
            if (input == null || !input.GameplayEnabled || OwnerId != Unowned) return;
            OwnerId = eventData.pointerId; previous = eventData.position;
            if (kind != TouchControlKind.Look && image != null) image.color = Color.Lerp(restingColor, Color.white, 0.2f);
            switch (kind)
            {
                case TouchControlKind.Joystick: UpdateJoystick(eventData); break;
                case TouchControlKind.Jump: input.QueueMobileJump(); break;
                case TouchControlKind.Sprint: input.SetMobileSprint(true); break;
                case TouchControlKind.Interact: input.QueueMobileInteraction(); break;
            }
        }
        public void OnDrag(PointerEventData eventData)
        {
            if (eventData.pointerId != OwnerId || input == null || !input.GameplayEnabled) return;
            if (kind == TouchControlKind.Joystick) UpdateJoystick(eventData);
            else if (kind == TouchControlKind.Look)
            {
                input.AddMobileLook((eventData.position - previous) * (115.2f / Mathf.Max(1, Screen.height)));
                previous = eventData.position;
            }
        }
        private void UpdateJoystick(PointerEventData eventData)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(area, eventData.position, eventData.pressEventCamera, out var local)) return;
            float radius = Mathf.Max(1f, area.rect.width * 0.34f);
            Vector2 normalized = Vector2.ClampMagnitude(local / radius, 1f);
            float magnitude = normalized.magnitude;
            input.SetMobileMove(magnitude <= 0.12f ? Vector2.zero : normalized.normalized * ((magnitude - 0.12f) / 0.88f));
            if (knob != null) knob.anchoredPosition = normalized * radius;
        }
        public void OnPointerUp(PointerEventData eventData) { if (eventData.pointerId == OwnerId) Release(); }
        private void Release()
        {
            OwnerId = Unowned;
            if (input != null)
            {
                if (kind == TouchControlKind.Joystick) input.SetMobileMove(Vector2.zero);
                if (kind == TouchControlKind.Sprint) input.SetMobileSprint(false);
                if (kind == TouchControlKind.Look) input.ClearMobileLook();
            }
            if (knob != null) knob.anchoredPosition = Vector2.zero;
            if (image != null) image.color = restingColor;
        }
        private void OnDisable() => Release();
        private void OnApplicationFocus(bool focused) { if (!focused) Release(); }
        private void OnApplicationPause(bool paused) { if (paused) Release(); }
    }
}
