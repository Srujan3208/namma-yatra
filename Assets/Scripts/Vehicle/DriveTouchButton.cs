using UnityEngine;
using UnityEngine.EventSystems;

namespace NammaYatra.Vehicle
{
    /// <summary>Attach to a UI image/button to send press-and-release driving controls.</summary>
    public sealed class DriveTouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        [SerializeField] private RickshawInput input;
        [SerializeField] private RickshawInput.TouchControl control;

        public RickshawInput.TouchControl Control => control;
        public bool IsConfigured => input != null;

        public void Configure(RickshawInput target, RickshawInput.TouchControl action)
        {
            input = target;
            control = action;
        }

        public void OnPointerDown(PointerEventData eventData) => SetPressed(true);
        public void OnPointerUp(PointerEventData eventData) => SetPressed(false);
        public void OnPointerExit(PointerEventData eventData) => SetPressed(false);
        private void OnDisable() => SetPressed(false);

        private void SetPressed(bool pressed)
        {
            if (input) input.SetTouch(control, pressed);
        }
    }
}
