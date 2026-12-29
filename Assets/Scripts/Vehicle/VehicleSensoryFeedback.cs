using UnityEngine;

namespace NammaYatra.Vehicle
{
    /// <summary>
    /// Speed and road-impact feedback for a physically simulated vehicle.
    /// Attach to the vehicle root, assign its Rigidbody, WheelColliders and the
    /// active chase/cockpit camera. This component does not replace suspension:
    /// WheelCollider spring/damper settings remain responsible for wheel travel.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(Rigidbody))]
    public sealed class VehicleSensoryFeedback : MonoBehaviour
    {
        [Header("Vehicle references")]
        [SerializeField] private Rigidbody vehicleBody;
        [SerializeField] private WheelCollider[] wheels;
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private Transform cameraRestPose;

        [Header("Speed sensation")]
        [SerializeField, Min(1f)] private float maximumSpeedKph = 90f;
        [SerializeField, Range(0f, 25f)] private float maximumFovIncrease = 8f;
        [SerializeField, Range(0f, 1f)] private float speedWindIntensity = .22f;
        [SerializeField, Min(.1f)] private float fovSmoothTime = .35f;

        [Header("Road and suspension feedback")]
        [SerializeField, Range(0f, 1f)] private float suspensionCameraInfluence = .28f;
        [SerializeField, Range(0f, 1f)] private float accelerationCameraInfluence = .12f;
        [SerializeField, Min(.1f)] private float impactThreshold = 4.5f;
        [SerializeField, Range(0f, 1f)] private float impactShake = .42f;
        [SerializeField, Min(.1f)] private float shakeRecovery = 7f;

        [Header("Optional audio feedback")]
        [SerializeField] private AudioSource windAudio;
        [SerializeField] private AudioSource impactAudio;
        [SerializeField] private AudioClip[] impactClips;

        private float baseFov;
        private float fovVelocity;
        private float shakeEnvelope;
        private Vector3 previousVelocity;
        private Vector3 cameraLocalRestPosition;
        private Quaternion cameraLocalRestRotation;
        private bool initialized;

        public float SpeedKph { get; private set; }
        public float SpeedNormalized { get; private set; }
        public float SuspensionActivity { get; private set; }

        private void Awake()
        {
            if (!vehicleBody) vehicleBody = GetComponent<Rigidbody>();
            if (!gameplayCamera) gameplayCamera = Camera.main;
            if (gameplayCamera)
            {
                baseFov = gameplayCamera.fieldOfView;
                cameraLocalRestPosition = cameraRestPose
                    ? cameraRestPose.localPosition : gameplayCamera.transform.localPosition;
                cameraLocalRestRotation = cameraRestPose
                    ? cameraRestPose.localRotation : gameplayCamera.transform.localRotation;
                initialized = true;
            }
            if (vehicleBody) previousVelocity = vehicleBody.velocity;
        }

        private void LateUpdate()
        {
            if (!vehicleBody) return;

            Vector3 velocity = vehicleBody.velocity;
            SpeedKph = velocity.magnitude * 3.6f;
            SpeedNormalized = Mathf.Clamp01(SpeedKph / maximumSpeedKph);

            if (initialized && gameplayCamera)
            {
                float targetFov = baseFov + maximumFovIncrease * SpeedNormalized * SpeedNormalized;
                gameplayCamera.fieldOfView = Mathf.SmoothDamp(
                    gameplayCamera.fieldOfView, targetFov, ref fovVelocity, fovSmoothTime);

                Vector3 acceleration = (velocity - previousVelocity) /
                    Mathf.Max(Time.deltaTime, .0001f);
                Vector3 localAcceleration = transform.InverseTransformDirection(acceleration);
                Vector3 suspensionOffset = SampleSuspensionOffset();
                float vibration = shakeEnvelope;

                Vector3 localOffset = suspensionOffset * suspensionCameraInfluence;
                localOffset += new Vector3(
                    Mathf.Clamp(-localAcceleration.x, -12f, 12f) * accelerationCameraInfluence,
                    Mathf.Clamp(localAcceleration.y, -12f, 12f) * accelerationCameraInfluence,
                    0f) * .008f;
                localOffset += new Vector3(
                    Mathf.Sin(Time.time * 37f), Mathf.Sin(Time.time * 43f + 1.7f), 0f)
                    * vibration * .012f;

                Transform cam = gameplayCamera.transform;
                cam.localPosition = Vector3.Lerp(cam.localPosition,
                    cameraLocalRestPosition + localOffset, 1f - Mathf.Exp(-12f * Time.deltaTime));
                Quaternion impactTilt = Quaternion.Euler(
                    -localAcceleration.z * .025f * accelerationCameraInfluence,
                    0f,
                    -localAcceleration.x * .04f * accelerationCameraInfluence);
                cam.localRotation = Quaternion.Slerp(cam.localRotation,
                    cameraLocalRestRotation * impactTilt, 1f - Mathf.Exp(-10f * Time.deltaTime));
            }

            if (windAudio)
            {
                windAudio.volume = speedWindIntensity * SpeedNormalized;
                windAudio.pitch = Mathf.Lerp(.75f, 1.25f, SpeedNormalized);
            }

            shakeEnvelope = Mathf.MoveTowards(shakeEnvelope, 0f,
                shakeRecovery * Time.deltaTime);
            previousVelocity = velocity;
        }

        private Vector3 SampleSuspensionOffset()
        {
            if (wheels == null || wheels.Length == 0) return Vector3.zero;
            float total = 0f;
            int grounded = 0;
            float frontRearDifference = 0f;

            for (int i = 0; i < wheels.Length; i++)
            {
                WheelCollider wheel = wheels[i];
                if (!wheel || !wheel.GetGroundHit(out WheelHit hit)) continue;
                float travel = 1f - ((wheel.transform.InverseTransformPoint(hit.point).y -
                    wheel.radius) / Mathf.Max(wheel.suspensionDistance, .001f));
                float compression = Mathf.Clamp01(travel);
                total += compression;
                grounded++;
                frontRearDifference += (wheel.transform.localPosition.z >= 0f ? 1f : -1f)
                    * compression;
            }

            SuspensionActivity = grounded > 0 ? total / grounded : 0f;
            return new Vector3(0f,
                (SuspensionActivity - .5f) * .018f,
                Mathf.Clamp(frontRearDifference, -2f, 2f) * .004f);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (collision == null || collision.contactCount == 0) return;
            float impact = collision.relativeVelocity.magnitude;
            if (impact < impactThreshold) return;

            float strength = Mathf.Clamp01((impact - impactThreshold) / 12f);
            shakeEnvelope = Mathf.Max(shakeEnvelope, strength * impactShake);
            if (impactAudio && impactClips != null && impactClips.Length > 0)
            {
                AudioClip clip = impactClips[Random.Range(0, impactClips.Length)];
                if (clip) impactAudio.PlayOneShot(clip, Mathf.Lerp(.25f, 1f, strength));
            }
        }

        private void OnDisable()
        {
            if (gameplayCamera && initialized) gameplayCamera.fieldOfView = baseFov;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            maximumSpeedKph = Mathf.Max(1f, maximumSpeedKph);
            impactThreshold = Mathf.Max(.1f, impactThreshold);
            shakeRecovery = Mathf.Max(.1f, shakeRecovery);
        }
#endif
    }
}
