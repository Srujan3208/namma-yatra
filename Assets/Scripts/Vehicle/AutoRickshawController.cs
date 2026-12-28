using UnityEngine;

namespace NammaYatra.Vehicle
{
    /// <summary>
    /// Initial WheelCollider-based auto-rickshaw controller.
    /// Configure the four wheel colliders and visual wheel transforms in the Inspector.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class AutoRickshawController : MonoBehaviour
    {
        [Header("Wheel colliders")]
        [SerializeField] private WheelCollider frontWheel;
        [SerializeField] private WheelCollider rearLeftWheel;
        [SerializeField] private WheelCollider rearRightWheel;

        [Header("Wheel visuals")]
        [SerializeField] private Transform frontWheelVisual;
        [SerializeField] private Transform rearLeftWheelVisual;
        [SerializeField] private Transform rearRightWheelVisual;

        [Header("Handling")]
        [SerializeField, Min(0f)] private float motorTorque = 850f;
        [SerializeField, Min(0f)] private float brakeTorque = 1600f;
        [SerializeField, Range(5f, 45f)] private float maxSteerAngle = 28f;
        [SerializeField, Min(1f)] private float maxSpeedKph = 65f;
        [SerializeField, Range(0f, 1f)] private float steeringAtSpeed = 0.55f;

        private Rigidbody body;
        private float throttleInput;
        private float steeringInput;
        private bool brakeInput;

        public float SpeedKph => body != null ? body.linearVelocity.magnitude * 3.6f : 0f;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.centerOfMass = new Vector3(0f, -0.35f, 0f);
        }

        /// <summary>Call from keyboard, UI buttons, or a future input-system adapter.</summary>
        public void SetInput(float throttle, float steering, bool braking)
        {
            throttleInput = Mathf.Clamp(throttle, -1f, 1f);
            steeringInput = Mathf.Clamp(steering, -1f, 1f);
            brakeInput = braking;
        }

        private void FixedUpdate()
        {
            if (frontWheel == null || rearLeftWheel == null || rearRightWheel == null)
                return;

            float speedFactor = Mathf.InverseLerp(0f, maxSpeedKph, SpeedKph);
            float steerLimit = maxSteerAngle * Mathf.Lerp(1f, steeringAtSpeed, speedFactor);
            frontWheel.steerAngle = steeringInput * steerLimit;

            float speedLimiter = SpeedKph >= maxSpeedKph && throttleInput > 0f ? 0f : 1f;
            float torque = throttleInput * motorTorque * speedLimiter;
            rearLeftWheel.motorTorque = torque * 0.5f;
            rearRightWheel.motorTorque = torque * 0.5f;

            float brake = brakeInput ? brakeTorque : 0f;
            frontWheel.brakeTorque = brake;
            rearLeftWheel.brakeTorque = brake;
            rearRightWheel.brakeTorque = brake;
        }

        private void LateUpdate()
        {
            UpdateWheelVisual(frontWheel, frontWheelVisual);
            UpdateWheelVisual(rearLeftWheel, rearLeftWheelVisual);
            UpdateWheelVisual(rearRightWheel, rearRightWheelVisual);
        }

        private static void UpdateWheelVisual(WheelCollider wheel, Transform visual)
        {
            if (wheel == null || visual == null) return;
            wheel.GetWorldPose(out Vector3 position, out Quaternion rotation);
            visual.SetPositionAndRotation(position, rotation);
        }
    }
}
