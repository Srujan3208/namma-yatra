using UnityEngine;
using UnityEngine.EventSystems;

namespace NammaYatra.Vehicle
{
    /// <summary>Attach to a UI control and assign its shared DriveTouchInput.</summary>
    public sealed class DriveTouchButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
    {
        public enum Control { Throttle, Reverse, SteerLeft, SteerRight, Brake }
        [SerializeField] private DriveTouchInput input;
        [SerializeField] private Control control;

        public void OnPointerDown(PointerEventData eventData) => Apply(true);
        public void OnPointerUp(PointerEventData eventData) => Apply(false);
        public void OnPointerExit(PointerEventData eventData) => Apply(false);

        private void Apply(bool pressed)
        {
            if (!input) return;
            switch (control)
            {
                case Control.Throttle: input.SetThrottle(pressed ? 1f : 0f); break;
                case Control.Reverse: input.SetThrottle(pressed ? -1f : 0f); break;
                case Control.SteerLeft: input.SetSteering(pressed ? -1f : 0f); break;
                case Control.SteerRight: input.SetSteering(pressed ? 1f : 0f); break;
                case Control.Brake: input.SetBrake(pressed); break;
            }
        }
    }
}