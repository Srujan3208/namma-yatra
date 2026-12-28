using UnityEngine;

namespace NammaYatra.CameraSystem
{
    /// <summary>Stable chase camera with velocity-aware look-ahead; attach to the camera.</summary>
    public sealed class VehicleFollowCamera : MonoBehaviour
    {
        [SerializeField] private Rigidbody target;
        [SerializeField] private Vector3 localOffset = new Vector3(0f, 3.1f, -6.8f);
        [SerializeField, Min(0.1f)] private float positionSmoothTime = .22f;
        [SerializeField, Min(0.1f)] private float rotationSharpness = 5f;
        [SerializeField, Min(0f)] private float lookAhead = 2.2f;
        private Vector3 positionVelocity;

        private void LateUpdate()
        {
            if (!target) return;
            Transform vehicle = target.transform;
            Vector3 desired = vehicle.TransformPoint(localOffset);
            transform.position = Vector3.SmoothDamp(transform.position, desired,
                ref positionVelocity, positionSmoothTime);

            Vector3 velocityLook = Vector3.ProjectOnPlane(target.linearVelocity, Vector3.up);
            Vector3 focus = vehicle.position + Vector3.up * 1.25f +
                (velocityLook.sqrMagnitude > 1f ? velocityLook.normalized * lookAhead : vehicle.forward * lookAhead);
            Quaternion desiredRotation = Quaternion.LookRotation(focus - transform.position, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, desiredRotation,
                1f - Mathf.Exp(-rotationSharpness * Time.deltaTime));
        }

        public void SetTarget(Rigidbody newTarget) => target = newTarget;
    }
}
