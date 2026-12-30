using UnityEngine;
using NammaYatra.World;

namespace NammaYatra.Vehicle
{
    /// <summary>Core three-wheel rear-drive auto-rickshaw physics and vehicle systems.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class RickshawVehicleController : MonoBehaviour
    {
        [Header("Wheel colliders")]
        [SerializeField] private WheelCollider frontWheel;
        [SerializeField] private WheelCollider rearLeftWheel;
        [SerializeField] private WheelCollider rearRightWheel;
        [Header("Wheel visuals")]
        [SerializeField] private Transform frontWheelVisual;
        [SerializeField] private Transform rearLeftWheelVisual;
        [SerializeField] private Transform rearRightWheelVisual;
        [SerializeField] private Transform steeringVisual;
        [Header("Powertrain")]
        [SerializeField, Min(0f)] private float driveTorque = 430f;
        [SerializeField, Min(0f)] private float reverseTorque = 250f;
        [SerializeField, Min(5f)] private float maxForwardSpeedKph = 55f;
        [SerializeField, Min(3f)] private float maxReverseSpeedKph = 22f;
        [SerializeField, Min(0f)] private float serviceBrakeTorque = 1700f;
        [SerializeField, Min(0f)] private float handbrakeTorque = 2400f;
        [SerializeField, Range(5f, 40f)] private float maxSteerAngle = 30f;
        [SerializeField, Range(.2f, 1f)] private float highSpeedSteerFactor = .55f;
        [Header("Stability")]
        [SerializeField] private Vector3 centreOfMassOffset = new Vector3(0f, -.48f, -.08f);
        [SerializeField, Range(0f, 12f)] private float uprightStrength = 5.5f;
        [SerializeField, Range(0f, 8f)] private float angularDamping = 1.35f;
        [SerializeField, Range(0f, 8f)] private float lateralDamping = 1.15f;
        [SerializeField, Range(0f, 12000f)] private float rearAntiRoll = 4600f;
        [SerializeField, Range(.1f, 2f)] private float forwardGrip = 1.15f;
        [SerializeField, Range(.1f, 2f)] private float sidewaysGrip = 1.35f;
        [Header("Vehicle effects")]
        [SerializeField] private Light[] headlamps;
        [SerializeField] private AudioSource hornAudio;

        private Rigidbody body;
        private float throttleInput;
        private float steeringInput;
        private float filteredThrottle;
        private float filteredSteering;
        private bool serviceBrakeInput;
        private bool handbrakeInput;
        private bool hornHeld;
        private bool headlightsOn;
        private float distanceTravelledMetres;
        private float fuelPercent = 100f;

        public float SpeedKph => body ? body.linearVelocity.magnitude * 3.6f : 0f;
        public float SignedSpeedKph => body ? Vector3.Dot(body.linearVelocity, transform.forward) * 3.6f : 0f;
        public bool HeadlightsOn => headlightsOn;
        public float DistanceTravelledMetres => distanceTravelledMetres;
        public float FuelPercent => fuelPercent;
        public float CurrentThrottleInput => throttleInput;
        public float CurrentSteeringInput => steeringInput;
        public bool IsServiceBraking => serviceBrakeInput;
        public bool IsHandbraking => handbrakeInput;
        public Rigidbody Body => body;
        public bool IsConfigured => body != null && frontWheel != null && rearLeftWheel != null && rearRightWheel != null && frontWheelVisual != null && rearLeftWheelVisual != null && rearRightWheelVisual != null && steeringVisual != null;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.centerOfMass += centreOfMassOffset;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.maxAngularVelocity = 2.2f;
            body.solverIterations = 12;
            body.solverVelocityIterations = 8;
        }

        public void Configure(WheelCollider front, WheelCollider rearLeft, WheelCollider rearRight,
            Transform frontVisual, Transform rearLeftVisual, Transform rearRightVisual, Transform steeringHandlebar)
        {
            frontWheel = front;
            rearLeftWheel = rearLeft;
            rearRightWheel = rearRight;
            frontWheelVisual = frontVisual;
            rearLeftWheelVisual = rearLeftVisual;
            rearRightWheelVisual = rearRightVisual;
            steeringVisual = steeringHandlebar;
            ConfigureWheel(frontWheel, true);
            ConfigureWheel(rearLeftWheel, false);
            ConfigureWheel(rearRightWheel, false);
        }

        private void ConfigureWheel(WheelCollider wheel, bool steering)
        {
            if (!wheel) return;
            wheel.suspensionDistance = steering ? .20f : .23f;
            JointSpring spring = wheel.suspensionSpring;
            spring.spring = steering ? 24000f : 28500f;
            spring.damper = steering ? 3600f : 4200f;
            spring.targetPosition = .52f;
            wheel.suspensionSpring = spring;
            wheel.forceAppPointDistance = .12f;
            wheel.mass = steering ? 18f : 22f;
            wheel.wheelDampingRate = 1.1f;
            WheelFrictionCurve f = wheel.forwardFriction;
            f.extremumSlip = .38f; f.extremumValue = 1f; f.asymptoteSlip = .8f; f.asymptoteValue = .72f; f.stiffness = forwardGrip;
            wheel.forwardFriction = f;
            WheelFrictionCurve s = wheel.sidewaysFriction;
            s.extremumSlip = .24f; s.extremumValue = 1f; s.asymptoteSlip = .55f; s.asymptoteValue = .78f; s.stiffness = sidewaysGrip;
            wheel.sidewaysFriction = s;
        }

        public void ConfigureEffects(Light[] lamps, AudioSource horn)
        {
            headlamps = lamps;
            hornAudio = horn;
            SetHeadlights(false);
        }

        public void SetDriveInput(float throttle, float steering, bool serviceBrake, bool handbrake)
        {
            throttleInput = Mathf.Clamp(throttle, -1f, 1f);
            steeringInput = Mathf.Clamp(steering, -1f, 1f);
            serviceBrakeInput = serviceBrake;
            handbrakeInput = handbrake;
        }

        public void SetHorn(bool pressed)
        {
            if (pressed && !hornHeld && hornAudio) hornAudio.Play();
            if (!pressed && hornHeld && hornAudio) hornAudio.Stop();
            hornHeld = pressed;
        }

        public void ToggleHeadlights() => SetHeadlights(!headlightsOn);

        public void SetHeadlights(bool enabled)
        {
            headlightsOn = enabled;
            if (headlamps == null) return;
            foreach (Light lamp in headlamps)
                if (lamp) lamp.enabled = enabled;
        }

        public void ResetVehicle(Transform resetPoint = null)
        {
            if (body == null) return;
            Transform point = resetPoint ? resetPoint : transform;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.position = point.position + Vector3.up * .12f;
            body.rotation = Quaternion.Euler(0f, point.eulerAngles.y, 0f);
            SetDriveInput(0f, 0f, false, false);
            SetHorn(false);
        }

        private void FixedUpdate()
        {
            if (body) distanceTravelledMetres += body.linearVelocity.magnitude * Time.fixedDeltaTime;
            if (!frontWheel || !rearLeftWheel || !rearRightWheel) return;

            // Real control response: power and steering build smoothly; brakes remain immediate for safety.
            filteredThrottle = Mathf.MoveTowards(filteredThrottle, throttleInput, Time.fixedDeltaTime * 2.8f);
            filteredSteering = Mathf.MoveTowards(filteredSteering, steeringInput, Time.fixedDeltaTime * 4.5f);
            float speed = SignedSpeedKph;
            float activeSpeedLimit = speed < 0f ? maxReverseSpeedKph : maxForwardSpeedKph;
            float speed01 = Mathf.Clamp01(Mathf.Abs(speed) / Mathf.Max(1f, activeSpeedLimit));
            frontWheel.steerAngle = filteredSteering * maxSteerAngle *
                Mathf.Lerp(1f, highSpeedSteerFactor, speed01);

            bool wantsOpposite = (filteredThrottle > .05f && speed < -1f) ||
                                 (filteredThrottle < -.05f && speed > 1f);
            bool forwardLimitReached = filteredThrottle > 0f && speed >= maxForwardSpeedKph;
            bool reverseLimitReached = filteredThrottle < 0f && speed <= -maxReverseSpeedKph;

            float motor = 0f;
            if (!wantsOpposite && !forwardLimitReached && !reverseLimitReached)
            {
                if (filteredThrottle > 0f)
                    motor = filteredThrottle * driveTorque;
                else if (filteredThrottle < 0f)
                    motor = filteredThrottle * reverseTorque;
            }

            rearLeftWheel.motorTorque = motor * .5f;
            rearRightWheel.motorTorque = motor * .5f;

            float brake = serviceBrakeInput || wantsOpposite ? serviceBrakeTorque : 0f;
            if (forwardLimitReached || reverseLimitReached)
                brake = Mathf.Max(brake, 350f);
            frontWheel.brakeTorque = brake;
            rearLeftWheel.brakeTorque = Mathf.Max(brake, handbrakeInput ? handbrakeTorque : 0f);
            rearRightWheel.brakeTorque = Mathf.Max(brake, handbrakeInput ? handbrakeTorque : 0f);

            ApplyAntiRoll(rearLeftWheel, rearRightWheel, rearAntiRoll);
            ApplyWetSurfaceGrip();
            ApplyStability();
        }

        private void ApplyWetSurfaceGrip()
        {
            // Rain progressively reduces available tyre grip; the change is smoothed by
            // the world weather director and applied to all three wheel colliders.
            float wetGripScale = Mathf.Lerp(1f, .68f, WesternGhatsWorldDirector.SurfaceWetness);
            ApplyWheelGrip(frontWheel, wetGripScale);
            ApplyWheelGrip(rearLeftWheel, wetGripScale);
            ApplyWheelGrip(rearRightWheel, wetGripScale);
        }

        private void ApplyWheelGrip(WheelCollider wheel, float wetGripScale)
        {
            if (!wheel) return;
            WheelFrictionCurve forward = wheel.forwardFriction;
            forward.stiffness = forwardGrip * wetGripScale;
            wheel.forwardFriction = forward;
            WheelFrictionCurve sideways = wheel.sidewaysFriction;
            sideways.stiffness = sidewaysGrip * wetGripScale;
            wheel.sidewaysFriction = sideways;
        }

        private void ApplyAntiRoll(WheelCollider left, WheelCollider right, float force)
        {
            if (force <= 0f || !left) return;
            float leftTravel = GetSuspensionTravel(left);
            float rightTravel = right ? GetSuspensionTravel(right) : leftTravel;
            float antiRollForce = (leftTravel - rightTravel) * force;
            if (left.GetGroundHit(out WheelHit leftHit)) body.AddForceAtPosition(left.transform.up * -antiRollForce, leftHit.point, ForceMode.Force);
            if (right && right.GetGroundHit(out WheelHit rightHit)) body.AddForceAtPosition(right.transform.up * antiRollForce, rightHit.point, ForceMode.Force);
        }

        private static float GetSuspensionTravel(WheelCollider wheel)
        {
            if (!wheel || !wheel.GetGroundHit(out WheelHit hit)) return 1f;
            Vector3 local = wheel.transform.InverseTransformPoint(hit.point);
            return Mathf.Clamp01((-local.y - wheel.radius) / Mathf.Max(.01f, wheel.suspensionDistance));
        }

        private void ApplyStability()
        {
            Vector3 localAngular = transform.InverseTransformDirection(body.angularVelocity);
            body.AddRelativeTorque(new Vector3(
                -localAngular.x * angularDamping, 0f, -localAngular.z * angularDamping),
                ForceMode.Acceleration);

            Vector3 uprightAxis = Vector3.Cross(transform.up, Vector3.up);
            body.AddTorque(uprightAxis * uprightStrength, ForceMode.Acceleration);

            Vector3 localVelocity = transform.InverseTransformDirection(body.linearVelocity);
            float speedBlend = Mathf.Clamp01(SpeedKph / 8f);
            body.AddForce(-transform.right * localVelocity.x * lateralDamping * speedBlend,
                ForceMode.Acceleration);
        }

        private void LateUpdate()
        {
            SyncWheel(frontWheel, frontWheelVisual);
            SyncWheel(rearLeftWheel, rearLeftWheelVisual);
            SyncWheel(rearRightWheel, rearRightWheelVisual);
            if (frontWheel && steeringVisual)
                steeringVisual.localRotation = Quaternion.Euler(0f, frontWheel.steerAngle, 0f);
        }

        private static void SyncWheel(WheelCollider wheel, Transform visual)
        {
            if (!wheel || !visual) return;
            wheel.GetWorldPose(out Vector3 position, out Quaternion rotation);
            visual.SetPositionAndRotation(position, rotation);
        }

        private void OnDisable()
        {
            if (hornAudio && hornAudio.isPlaying) hornAudio.Stop();
        }
    }
}
