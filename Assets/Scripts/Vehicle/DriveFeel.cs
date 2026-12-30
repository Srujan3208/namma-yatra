using UnityEngine;

namespace NammaYatra.Vehicle
{
    /// <summary>Camera views, speed sensation, body motion (audio stays in VehicleSensoryFeedback).</summary>
    public sealed class DriveFeel : MonoBehaviour
    {
        public static int View; // 0 chase, 1 close, 2 wide, 3 side, 4 driver
        private static readonly Vector3[] Offsets =
        {
            new Vector3(.3f, 2.5f, -6f), new Vector3(0f, 1.9f, -3.8f),
            new Vector3(0f, 4.5f, -10f), new Vector3(-3.2f, 2.2f, -4.2f),
            new Vector3(0f, 1.55f, .75f)
        };
        private Camera cam;
        private Transform vehicle, model;
        private Rigidbody body;
        private Vector3 follow;
        private float lastSpeed, shake, roll;
        private bool ready;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot() => new GameObject("Drive feel").AddComponent<DriveFeel>();

        public static void NextView() => View = (View + 1) % Offsets.Length;

        private void LateUpdate()
        {
            if (!ready)
            {
                var input = FindFirstObjectByType<RickshawInput>();
                if (!input || !Camera.main) return;
                vehicle = input.transform; body = input.GetComponent<Rigidbody>(); cam = Camera.main;
                foreach (var script in cam.GetComponents<MonoBehaviour>())
                    if (script.GetType().Name == "VehicleCameraRig" || script.GetType().Name == "VehicleFollowCamera") script.enabled = false;
                follow = vehicle.position + vehicle.rotation * Offsets[0];
                ready = true;
            }
            if (!model) model = vehicle.Find("rickshaw(Clone)");
            if (Input.GetKeyDown(KeyCode.C)) NextView();
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            float speed = body ? body.linearVelocity.magnitude : 0f;
            float accel = (speed - lastSpeed) / dt;
            lastSpeed = speed;
            float yaw = body ? body.angularVelocity.y : 0f;

            // Body motion is handled by RickshawRig; only the camera bank uses roll here.
            roll = Mathf.Lerp(roll, Mathf.Clamp(yaw * speed * .9f, -7f, 7f), 6f * dt);

            shake = Mathf.MoveTowards(shake, accel < -6f ? .08f : speed * .0012f, dt * .4f);
            Vector3 offset = Offsets[View];
            Vector3 target = vehicle.position + vehicle.rotation * offset;
            follow = View == 2 ? target : Vector3.Lerp(follow, target, 1f - Mathf.Exp(-7f * dt));
            Vector3 jitter = new Vector3(Mathf.PerlinNoise(Time.time * 19f, 0f) - .5f, Mathf.PerlinNoise(0f, Time.time * 23f) - .5f, 0f) * shake;
            cam.transform.position = follow + jitter;
            Vector3 look = vehicle.position + vehicle.forward * (View == 3 ? 3.5f : 8f) + Vector3.up * (View == 4 ? 1.55f : 1.1f);
            cam.transform.rotation = Quaternion.LookRotation(look - cam.transform.position) * Quaternion.Euler(0f, 0f, -roll * .25f);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 58f + Mathf.Clamp01(speed / 16f) * 14f, 3f * dt);
            // Hide the body in driver view so it does not block the screen.
            if (model && model.gameObject.activeSelf == (View == 4)) model.gameObject.SetActive(View != 4);
        }
    }
}
