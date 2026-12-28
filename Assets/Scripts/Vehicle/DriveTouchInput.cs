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
}