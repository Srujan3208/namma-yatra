using UnityEngine;\nusing NammaYatra.Vehicle;

namespace NammaYatra.CameraSystem
{
    /// <summary>Single-camera chase/cockpit rig with smooth follow and wall avoidance.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class VehicleCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 chaseOffset = new Vector3(0f, 3.2f, -7f);
        [SerializeField] private Vector3 cockpitOffset = new Vector3(0f, 1.65f, .32f);
        [SerializeField, Min(.05f)] private float smoothTime = .18f;
        [SerializeField, Min(.1f)] private float rotationSpeed = 7f;
        [SerializeField, Min(.1f)] private float collisionRadius = .2f;
        [Header("Driving camera behaviour")]
        [SerializeField, Range(0f, 2f)] private float lookAheadAtSpeed = .65f;
        [SerializeField, Range(0f, 12f)] private float speedOffset = 3.5f;
        [SerializeField, Range(55f, 82f)] private float chaseFieldOfView = 66f;
        [SerializeField, Range(55f, 82f)] private float maxFieldOfView = 74f;
        [SerializeField, Min(.1f)] private float fieldOfViewResponse = 3f;
        [SerializeField, Range(0f, 1f)] private float cornerLean = .18f;
        private RickshawVehicleController vehicle;
        [SerializeField] private LayerMask collisionMask = ~0;
        private Vector3 positionVelocity;
        private bool cockpit;
        private Camera cam;

        public bool IsCockpit => cockpit;
        public bool IsConfigured => target != null && cam != null;

        private void Awake() => cam = GetComponent<Camera>();
        public void SetTarget(Transform value)
        {
            target = value;
            if (target) collisionMask &= ~(1 << target.gameObject.layer);
        }
        public void ToggleMode() => SetCockpit(!cockpit);

        public void SetCockpit(bool value)
        {
            cockpit = value;
            positionVelocity = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (!target) return;
            Vector3 focus = target.position + Vector3.up * (cockpit ? 1.55f : 1.15f);
            Vector3 desired = target.TransformPoint(cockpit ? cockpitOffset : chaseOffset);

            if (!cockpit)
            {
                Vector3 from = focus;
                Vector3 direction = desired - from;
                float distance = direction.magnitude;
                if (distance > .01f && Physics.SphereCast(from, collisionRadius, direction.normalized,
                    out RaycastHit hit, distance, collisionMask, QueryTriggerInteraction.Ignore))
                    desired = from + direction.normalized * Mathf.Max(.8f, hit.distance - .25f);
            }

            transform.position = Vector3.SmoothDamp(transform.position, desired,
                ref positionVelocity, cockpit ? .06f : smoothTime);
            Quaternion look = Quaternion.LookRotation(
                cockpit ? target.forward + target.up * .04f : focus - transform.position,
                Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, look,
                1f - Mathf.Exp(-rotationSpeed * Time.deltaTime));
        }
    }
}
