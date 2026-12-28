using UnityEngine;

namespace NammaYatra.Vehicle
{
    /// <summary>Desktop development input. Mobile UI can call the same controller.SetInput API.</summary>
    [RequireComponent(typeof(AutoRickshawController))]
    public sealed class KeyboardDriveInput : MonoBehaviour
    {
        [SerializeField] private AutoRickshawController vehicle;
        private void Awake()
        {
            if (!vehicle) vehicle = GetComponent<AutoRickshawController>();
        }

        private void Update()
        {
            float throttle = Input.GetAxisRaw("Vertical");
            float steering = Input.GetAxisRaw("Horizontal");
            bool brake = Input.GetKey(KeyCode.Space);
            vehicle.SetInput(throttle, steering, brake);
        }

        private void OnDisable()
        {
            if (vehicle) vehicle.SetInput(0f, 0f, true);
        }
    }
}
