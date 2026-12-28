using UnityEngine;

namespace NammaYatra.Vehicle
{
    /// <summary>Three-wheel, rear-drive rickshaw controller. Assign all three WheelColliders.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class AutoRickshawController : MonoBehaviour
    {
        [Header("Wheel colliders")]
        [SerializeField] private WheelCollider frontWheel;
        [SerializeField] private WheelCollider rearLeftWheel;
        [SerializeField] private WheelCollider rearRightWheel;
        [Header("Wheel meshes")]
        [SerializeField] private Transform frontVisual;
        [SerializeField] private Transform rearLeftVisual;
        [SerializeField] private Transform rearRightVisual;
        [Header("Vehicle tuning")]
        [SerializeField, Min(50f)] private float driveTorque = 520f;
        [SerializeField, Min(100f)] private float serviceBrakeTorque = 1300f;
        [SerializeField, Range(10f, 40f)] private float steeringAngle = 29f;
        [SerializeField, Min(10f)] private float topSpeedKph = 55f;
        [SerializeField, Range(.1f, 1f)] private float highSpeedSteerScale = .55f;
        [SerializeField, Range(0f, 1f)] private float reverseTorqueScale = .55f;
        [SerializeField, Range(0f, 1f)] private float lateralStability = .35f;
        [SerializeField] private Vector3 centreOfMassOffset = new Vector3(0f, -.42f, -.08f);

        private Rigidbody body;
        private float throttle, steer;
        private bool braking;
        public float SpeedKph => body ? body.linearVelocity.magnitude * 3.6f : 0f;
        public float SignedSpeedKph => body ? Vector3.Dot(body.linearVelocity, transform.forward) * 3.6f : 0f;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.centerOfMass += centreOfMassOffset;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        }

        public void SetInput(float acceleration, float steering, bool brake)
        {
            throttle = Mathf.Clamp(acceleration, -1f, 1f);
            steer = Mathf.Clamp(steering, -1f, 1f);
            braking = brake;
        }

        private void FixedUpdate()
        {
            if (!frontWheel || !rearLeftWheel || !rearRightWheel) return;

            float speed01 = Mathf.Clamp01(SpeedKph / topSpeedKph);
            frontWheel.steerAngle = steer * steeringAngle * Mathf.Lerp(1f, highSpeedSteerScale, speed01);

            bool movingForward = SignedSpeedKph >= -.5f;
            bool opposingDirection = Mathf.Abs(throttle) > .05f &&
                ((throttle > 0f && !movingForward) || (throttle < 0f && movingForward));
            float drive = opposingDirection ? 0f : throttle * driveTorque *
                (throttle < 0f ? reverseTorqueScale : 1f);
            if (SignedSpeedKph > topSpeedKph && drive > 0f) drive = 0f;
            rearLeftWheel.motorTorque = drive * .5f;
            rearRightWheel.motorTorque = drive * .5f;

            float brake = braking || opposingDirection ? serviceBrakeTorque : 0f;
            frontWheel.brakeTorque = brake;
            rearLeftWheel.brakeTorque = brake * .8f;
            rearRightWheel.brakeTorque = brake * .8f;

            // A gentle yaw damper helps the tall, narrow three-wheeler remain controllable.
            Vector3 localVelocity = transform.InverseTransformDirection(body.linearVelocity);
            body.AddRelativeTorque(Vector3.up * (-body.angularVelocity.y * lateralStability), ForceMode.Acceleration);
            if (SpeedKph < 2f && Mathf.Abs(throttle) < .05f)
                body.AddForce(-transform.right * localVelocity.x * 1.5f, ForceMode.Acceleration);
        }

        private void LateUpdate()
        {
            SyncWheel(frontWheel, frontVisual);
            SyncWheel(rearLeftWheel, rearLeftVisual);
            SyncWheel(rearRightWheel, rearRightVisual);
        }

        private static void SyncWheel(WheelCollider wheel, Transform visual)
        {
            if (!wheel || !visual) return;
            wheel.GetWorldPose(out Vector3 p, out Quaternion q);
            visual.SetPositionAndRotation(p, q);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            topSpeedKph = Mathf.Max(10f, topSpeedKph);
            driveTorque = Mathf.Max(50f, driveTorque);
        }
#endif
    }
}
