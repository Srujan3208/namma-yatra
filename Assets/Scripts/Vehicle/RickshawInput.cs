using UnityEngine;

namespace NammaYatra.Vehicle
{
    /// <summary>Combines keyboard and multi-button touch input into one deterministic control state.</summary>
    [RequireComponent(typeof(RickshawVehicleController))]
    public sealed class RickshawInput : MonoBehaviour
    {
        public enum TouchControl { Accelerate, Reverse, SteerLeft, SteerRight, Brake, Handbrake, Horn }

        [SerializeField] private RickshawVehicleController vehicle;
        [SerializeField] private bool enableKeyboard = true;
        private bool accelerate, reverse, left, right, brake, handbrake, horn;
        private float analogSteering;
        private bool paused;
        private bool inputLocked;
        public bool IsConfigured => vehicle != null;
        public bool IsInputLocked => paused || inputLocked;

        private void Awake()
        {
            if (!vehicle) vehicle = GetComponent<RickshawVehicleController>();
        }

        private void Update()
        {
            if (paused || inputLocked)
            {
                vehicle.SetDriveInput(0f, 0f, false, false);
                vehicle.SetHorn(false);
                return;
            }

            float keyThrottle = 0f;
            float keySteer = 0f;
            bool keyBrake = false;
            bool keyHandbrake = false;
            bool keyHorn = false;

            if (enableKeyboard)
            {
                keyThrottle = (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1f : 0f)
                    - (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? 1f : 0f);
                keySteer = (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1f : 0f)
                    - (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? 1f : 0f);
                keyBrake = Input.GetKey(KeyCode.Space);
                keyHandbrake = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
                keyHorn = Input.GetKey(KeyCode.H);
            }

            float touchThrottle = (accelerate ? 1f : 0f) - (reverse ? 1f : 0f);
            float touchSteer = (right ? 1f : 0f) - (left ? 1f : 0f);
            // Keyboard and touch can be used together. Clamp opposing or duplicate inputs
            // into one predictable vehicle command instead of allowing one device to override the other.
            float throttle = Mathf.Clamp(keyThrottle + touchThrottle, -1f, 1f);
            float steering = Mathf.Clamp(keySteer + touchSteer + analogSteering, -1f, 1f);

            vehicle.SetDriveInput(throttle, steering, brake || keyBrake,
                handbrake || keyHandbrake);
            vehicle.SetHorn(horn || keyHorn);
        }

        public void SetTouch(TouchControl control, bool pressed)
        {
            switch (control)
            {
                case TouchControl.Accelerate: accelerate = pressed; break;
                case TouchControl.Reverse: reverse = pressed; break;
                case TouchControl.SteerLeft: left = pressed; break;
                case TouchControl.SteerRight: right = pressed; break;
                case TouchControl.Brake: brake = pressed; break;
                case TouchControl.Handbrake: handbrake = pressed; break;
                case TouchControl.Horn: horn = pressed; break;
            }
        }

        public void SetAnalogSteering(float value) => analogSteering = Mathf.Clamp(value, -1f, 1f);

        public void ClearTouch()
        {
            accelerate = reverse = left = right = brake = handbrake = horn = false;
            analogSteering = 0f;
            if (vehicle)
            {
                vehicle.SetDriveInput(0f, 0f, false, false);
                vehicle.SetHorn(false);
            }
        }

        public void ToggleHeadlights() { if (vehicle) vehicle.ToggleHeadlights(); }
        public void ResetVehicle(Transform resetPoint) { if (vehicle) vehicle.ResetVehicle(resetPoint); }
        public void SetInputLocked(bool value)
        {
            inputLocked = value;
            if (inputLocked) ClearTouch();
        }

        public void SetPaused(bool value)
        {
            paused = value;
            if (paused) ClearTouch();
            Time.timeScale = paused ? 0f : 1f;
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            if (!hasFocus) ClearTouch();
        }

        private void OnDisable()
        {
            ClearTouch();
            if (vehicle) vehicle.SetHorn(false);
        }
    }
}
