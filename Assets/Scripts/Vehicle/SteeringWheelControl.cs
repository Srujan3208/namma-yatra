using UnityEngine;
using UnityEngine.EventSystems;

namespace NammaYatra.Vehicle
{
    /// <summary>Drag-to-rotate on-screen steering wheel, generated in code. Springs back on release.</summary>
    public sealed class SteeringWheelControl : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
    {
        private const float MaxAngle = 120f;
        private RickshawInput input;
        private RectTransform rect;
        private float angle, spin, lastPointer;
        private bool held;

        public void Bind(RickshawInput target) => input = target;

        private void Awake() => rect = (RectTransform)transform;

        private float PointerAngle(PointerEventData e)
        {
            // Use the actual overlay RectTransform so CanvasScaler and browser zoom are respected.
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, e.position,
                e.pressEventCamera, out Vector2 local)) return lastPointer;
            return Mathf.Atan2(local.y, local.x) * Mathf.Rad2Deg;
        }

        public void OnPointerDown(PointerEventData e) { held = true; lastPointer = PointerAngle(e); }
        public void OnPointerUp(PointerEventData e) => held = false;
        private void OnDisable() { held = false; angle = 0f; spin = 0f; if (input) input.SetWheel(0f); }

        public void OnDrag(PointerEventData e)
        {
            float now = PointerAngle(e);
            angle = Mathf.Clamp(angle - Mathf.DeltaAngle(lastPointer, now), -MaxAngle, MaxAngle);
            lastPointer = now;
        }

        private void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, .033f);
            if (held) spin = 0f;
            else
            {
                // Damped spring: the released wheel swings past centre, then settles.
                spin += (-angle * 90f - spin * 11f) * dt;
                angle += spin * dt;
            }
            rect.localEulerAngles = new Vector3(0f, 0f, -angle);
            if (input) input.SetWheel(angle / MaxAngle);
        }
    }
}
