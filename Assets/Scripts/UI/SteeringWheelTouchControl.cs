using UnityEngine;
using UnityEngine.EventSystems;
using NammaYatra.Vehicle;

namespace NammaYatra.UI
{
    /// <summary>Continuous horizontal drag steering for the on-screen rickshaw wheel.</summary>
    public sealed class SteeringWheelTouchControl : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private RickshawInput input;
        [SerializeField, Range(.25f, 1f)] private float steeringSensitivity = .82f;
        private RectTransform rect;

        public bool IsConfigured => input != null;
        public void Configure(RickshawInput target) { input = target; rect = transform as RectTransform; }
        public void OnPointerDown(PointerEventData eventData) => UpdateSteering(eventData);
        public void OnDrag(PointerEventData eventData) => UpdateSteering(eventData);
        public void OnPointerUp(PointerEventData eventData) => Release();
        public void OnPointerExit(PointerEventData eventData) => Release();
        private void OnDisable() => Release();

        private void UpdateSteering(PointerEventData eventData)
        {
            if (!input) return;
            if (!rect) rect = transform as RectTransform;
            if (!rect || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                rect, eventData.position, eventData.pressEventCamera, out Vector2 local)) return;
            float halfWidth = Mathf.Max(1f, rect.rect.width * .5f);
            input.SetAnalogSteering(Mathf.Clamp(local.x / halfWidth, -1f, 1f) * steeringSensitivity);
        }

        private void Release() { if (input) input.SetAnalogSteering(0f); }
    }
}