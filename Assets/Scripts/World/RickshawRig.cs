using UnityEngine;

namespace NammaYatra.World
{
    /// <summary>
    /// Visual vehicle physics on top of the gameplay Rigidbody: per-wheel suspension rays, rolling,
    /// front-wheel steering, a sprung body with weight transfer, and a driver who reacts late.
    /// </summary>
    public sealed class RickshawRig : MonoBehaviour
    {
        private const float Radius = .23f, Travel = .09f;
        private static readonly Vector3[] Mounts = { new Vector3(0f, Radius, 1.02f), new Vector3(-.6f, Radius, -.72f), new Vector3(.6f, Radius, -.72f) };

        private struct Spring
        {
            public float x, v;
            // Damped spring: gives slow-in, slow-out and overshoot without hand-made curves.
            public float Step(float target, float stiffness, float damping, float dt)
            {
                v += ((target - x) * stiffness - v * damping) * dt;
                return x += v * dt;
            }
        }

        private readonly Transform[] wheels = new Transform[3];
        private readonly Spring[] suspension = new Spring[3];
        private Spring heave, pitch, roll, driverPitch, driverRoll, steer;
        private Rigidbody body;
        private Transform shell, driver;
        private Vector3 lastVelocity, acceleration;
        private float spin;
        private readonly RaycastHit[] hits = new RaycastHit[8];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot() => new GameObject("Rickshaw rig finder").AddComponent<Finder>();

        private sealed class Finder : MonoBehaviour
        {
            private void Update()
            {
                var input = FindFirstObjectByType<NammaYatra.Vehicle.RickshawInput>();
                if (!input) return;
                var shell = input.transform.Find("rickshaw(Clone)");
                if (!shell) return;
                input.gameObject.AddComponent<RickshawRig>().Assemble(shell);
                Destroy(gameObject);
            }
        }

        private void Assemble(Transform model)
        {
            body = GetComponent<Rigidbody>();
            shell = model;
            var wheelPrefab = Resources.Load<GameObject>("Models/wheel");
            for (int i = 0; i < 3 && wheelPrefab; i++)
            {
                wheels[i] = Instantiate(wheelPrefab, transform).transform;
                wheels[i].localPosition = Mounts[i];
            }
            var driverPrefab = Resources.Load<GameObject>("Models/driver");
            if (driverPrefab) driver = Instantiate(driverPrefab, shell).transform;
        }

        private float Ground(Vector3 mount)
        {
            Vector3 origin = transform.TransformPoint(mount) + transform.up * .5f;
            int count = Physics.RaycastNonAlloc(origin, -transform.up, hits, 1.5f, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            for (int i = 0; i < count; i++)
                if (hits[i].rigidbody != body && hits[i].distance < best) best = hits[i].distance;
            return best == float.MaxValue ? 0f : Mathf.Clamp(.5f + Radius - best, -Travel, Travel);
        }

        private void FixedUpdate()
        {
            if (!body) return;
            float dt = Time.fixedDeltaTime;
            Vector3 world = (body.linearVelocity - lastVelocity) / dt;
            lastVelocity = body.linearVelocity;
            acceleration = Vector3.Lerp(acceleration, transform.InverseTransformDirection(world), 12f * dt);
        }

        private void LateUpdate()
        {
            float dt = Mathf.Min(Time.deltaTime, .033f);
            if (!body || dt <= 0f) return;
            float forward = Vector3.Dot(body.linearVelocity, transform.forward);
            float speed = Mathf.Abs(forward);
            spin = Mathf.Repeat(spin + forward * dt / Radius * Mathf.Rad2Deg, 360f);

            // Bicycle model: the steer angle that would produce the current yaw rate.
            float wanted = speed > .4f ? Mathf.Atan(1.74f * body.angularVelocity.y / forward) * Mathf.Rad2Deg : 0f;
            float steerAngle = steer.Step(Mathf.Clamp(wanted, -35f, 35f), 120f, 18f, dt);

            float total = 0f;
            for (int i = 0; i < 3; i++)
            {
                // Rough tarmac: small bumps that grow with speed.
                float bump = (Mathf.PerlinNoise(Time.time * speed * .9f, i * 7.3f) - .5f) * Mathf.Min(speed, 14f) * .0022f;
                float y = suspension[i].Step(Ground(Mounts[i]) + bump, 420f, 24f, dt);
                total += y;
                if (!wheels[i]) continue;
                wheels[i].localPosition = Mounts[i] + Vector3.up * Mathf.Clamp(y, -Travel, Travel);
                wheels[i].localRotation = Quaternion.Euler(0f, i == 0 ? steerAngle : 0f, 0f) * Quaternion.Euler(spin, 0f, 0f);
            }

            // Weight transfer: squat on throttle, dive on braking, lean away from the corner.
            float dive = pitch.Step(Mathf.Clamp(-acceleration.z * .5f, -3.5f, 4.5f), 60f, 8f, dt);
            float lean = roll.Step(Mathf.Clamp(acceleration.x * .7f + body.angularVelocity.y * speed * .5f, -7f, 7f), 45f, 6f, dt);
            float lift = heave.Step(total / 3f, 180f, 14f, dt);
            float engine = Mathf.Sin(Time.time * (55f + speed * 3f)) * (speed < .5f ? .004f : .0015f);
            shell.localPosition = Vector3.up * (lift + engine);
            shell.localRotation = Quaternion.Euler(dive, 0f, lean);

            // Follow through: the driver's body keeps moving after the vehicle changes.
            if (driver)
                driver.localRotation = Quaternion.Euler(driverPitch.Step(-dive * .8f, 25f, 5f, dt), steerAngle * .15f, driverRoll.Step(-lean * .7f, 25f, 5f, dt));
        }
    }
}
