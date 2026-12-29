using UnityEngine;
using NammaYatra.Vehicle;

namespace NammaYatra.CameraSystem
{
    /// <summary>Single-camera chase/cockpit rig with smooth follow and wall avoidance.</summary>
    [RequireComponent(typeof(Camera))]
    public sealed class VehicleCameraRig : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 chaseOffset = new Vector3(0f, 3.55f, -8.4f);
        [SerializeField] private Vector3 cockpitOffset = new Vector3(0f, 1.72f, .38f);
        [SerializeField, Min(.05f)] private float smoothTime = .22f;
        [SerializeField, Min(.1f)] private float rotationSpeed = 7f;
        [SerializeField, Min(.1f)] private float collisionRadius = .2f;
        [Header("Driving camera behaviour")]
        [SerializeField, Range(0f, 2f)] private float lookAheadAtSpeed = .85f;
        [SerializeField, Range(0f, 12f)] private float speedOffset = 2.4f;
        [SerializeField, Range(55f, 82f)] private float chaseFieldOfView = 62f;
        [SerializeField, Range(55f, 82f)] private float maxFieldOfView = 70f;
        [SerializeField, Min(.1f)] private float fieldOfViewResponse = 3f;
        [SerializeField, Range(0f, 1f)] private float cornerLean = .18f;
        private RickshawVehicleController vehicle;
        [SerializeField] private LayerMask collisionMask = ~0;
        private Vector3 positionVelocity;
        private enum CameraView { Chase, Cockpit, Rear }
        [SerializeField] private CameraView view = CameraView.Chase;
        private bool cockpit;
        private bool rearView;
        private Camera cam;
        private float baseFov;
        private float fovVelocity;
        private bool menuPresentation;
        private float menuOrbitAngle;

        public void SetMenuPresentation(bool enabled) { menuPresentation = enabled; }

        public bool IsCockpit => cockpit;
        public bool IsRearView => rearView;
        public string CurrentViewName => rearView ? "REAR" : cockpit ? "COCKPIT" : "CHASE";
        public bool IsConfigured => target != null && cam != null;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            if (cam) baseFov = cam.fieldOfView;
        }
        public void SetTarget(Transform value)
        {
            target = value;
            vehicle = target ? target.GetComponent<RickshawVehicleController>() : null;
            if (target) collisionMask &= ~(1 << target.gameObject.layer);
        }
        public void ToggleMode()
        {
            view = (CameraView)(((int)view + 1) % 3);
            cockpit = view == CameraView.Cockpit;
            rearView = view == CameraView.Rear;
            positionVelocity = Vector3.zero;
        }

        public void SetCockpit(bool value)
        {
            cockpit = value;
            rearView = false;
            view = cockpit ? CameraView.Cockpit : CameraView.Chase;
            positionVelocity = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (!target) return;
            if (menuPresentation)
            {
                menuOrbitAngle += Time.unscaledDeltaTime * 1.8f;
                Vector3 focusPoint = target.position + Vector3.up * 1.38f;
                Vector3 orbit = Quaternion.Euler(0f, menuOrbitAngle, 0f) * new Vector3(0f, 3.15f, -8.2f);
                Vector3 menuPosition = target.position + orbit;
                transform.position = Vector3.SmoothDamp(transform.position, menuPosition,
                    ref positionVelocity, .45f, Mathf.Infinity, Time.unscaledDeltaTime);
                Quaternion menuLook = Quaternion.LookRotation(focusPoint - transform.position, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, menuLook,
                    1f - Mathf.Exp(-2.1f * Time.unscaledDeltaTime));
                if (cam) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 58f, 1f - Mathf.Exp(-2f * Time.unscaledDeltaTime));
                return;
            }
            float speed01 = vehicle ? Mathf.Clamp01(vehicle.SpeedKph / 90f) : 0f;
            Vector3 focus = target.position + Vector3.up * (cockpit ? 1.55f : 1.15f);
            if (!cockpit) focus += target.forward * (lookAheadAtSpeed * speed01);
            Vector3 offset = cockpit ? cockpitOffset :
                rearView ? new Vector3(0f, 3.15f, 7.2f) : chaseOffset + Vector3.back * (speedOffset * speed01);
            if (rearView) focus = target.position + Vector3.up * 1.25f - target.forward * 4.5f;
            Vector3 desired = target.TransformPoint(offset);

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
                rearView ? -target.forward + target.up * .04f : cockpit ? target.forward + target.up * .04f : focus - transform.position,
                Vector3.up);
            float lateralMotion = vehicle && vehicle.Body ? vehicle.Body.angularVelocity.y : 0f;
            if (!cockpit && cornerLean > 0f)
                look *= Quaternion.Euler(0f, 0f, Mathf.Clamp(-lateralMotion * cornerLean * 5f, -8f, 8f));
            transform.rotation = Quaternion.Slerp(transform.rotation, look,
                1f - Mathf.Exp(-rotationSpeed * Time.deltaTime));
            if (cam)
            {
                float targetFov = Mathf.Lerp(chaseFieldOfView, maxFieldOfView, speed01);
                if (cockpit || rearView) targetFov = chaseFieldOfView;
                cam.fieldOfView = Mathf.SmoothDamp(cam.fieldOfView, targetFov, ref fovVelocity, 0.28f);
            }
        }
    }
}
