using UnityEngine;
using UnityEngine.EventSystems;

namespace NammaYatra.Vehicle
{
    /// <summary>Shared state for touch controls. Put one instance on the vehicle.</summary>
    [RequireComponent(typeof(AutoRickshawController))]
    public sealed class DriveTouchInput : MonoBehaviour
    {
        private AutoRickshawController vehicle;
        private float throttle, steering;
        private bool brake;

        private void Awake() => vehicle = GetComponent<AutoRickshawController>();

        public void SetThrottle(float value) => throttle = Mathf.Clamp(value, -1f, 1f);
        public void SetSteering(float value) => steering = Mathf.Clamp(value, -1f, 1f);
        public void SetBrake(bool pressed) => brake = pressed;

        private void Update() => vehicle.SetInput(throttle, steering, brake);

        private void OnDisable()
        {
            throttle = steering = 0f;
            brake = true;
            if (vehicle) vehicle.SetInput(0f, 0f, true);
        }
    }

    /// <summary>Attach to a UI Button. Configure its action and value in the Inspector.</summary>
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
