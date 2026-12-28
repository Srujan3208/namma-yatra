using UnityEngine;

namespace NammaYatra.CameraSystem
{
    public sealed class CameraModeSwitcher : MonoBehaviour
    {
        [SerializeField] private Camera chaseCamera;
        [SerializeField] private Camera cockpitCamera;

        public bool IsCockpitView { get; private set; }

        private void Start() => SetCockpitView(false);

        public void ToggleView() => SetCockpitView(!IsCockpitView);

        public void SetCockpitView(bool cockpit)
        {
            IsCockpitView = cockpit;
            if (chaseCamera != null) chaseCamera.enabled = !cockpit;
            if (cockpitCamera != null) cockpitCamera.enabled = cockpit;
        }
    }
}
