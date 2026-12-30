using UnityEngine;

namespace NammaYatra.World
{
    /// <summary>Left-hand traffic following the route. Vehicles ease to a stop behind the player.</summary>
    public sealed class Traffic : MonoBehaviour
    {
        private sealed class Car { public Transform body; public float at, speed, cruise; public int direction; }
        private readonly Car[] cars = new Car[6];
        private Vector3[] path;
        private float[] length;
        private Transform player;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot() => new GameObject("Traffic").AddComponent<Traffic>();

        private bool Setup()
        {
            var road = GameObject.Find("REAL ROUTE - OSM Someshwara to Agumbe to Sringeri");
            var input = FindFirstObjectByType<NammaYatra.Vehicle.RickshawInput>();
            if (!road || !input) return false;
            player = input.transform;
            var v = road.GetComponent<MeshFilter>().sharedMesh.vertices;
            int count = Mathf.Min(400, v.Length / 3);
            path = new Vector3[count];
            length = new float[count];
            for (int i = 0; i < count; i++)
            {
                path[i] = road.transform.TransformPoint(v[i * 3 + 1]);
                if (i > 0) length[i] = length[i - 1] + Vector3.Distance(path[i - 1], path[i]);
            }
            for (int i = 0; i < cars.Length; i++)
            {
                var prefab = Resources.Load<GameObject>(i % 3 == 0 ? "Models/bus" : "Models/car");
                if (!prefab) return false;
                var body = Instantiate(prefab, transform).transform;
                var box = body.gameObject.AddComponent<BoxCollider>();
                box.center = new Vector3(0f, 1.1f, 0f);
                box.size = i % 3 == 0 ? new Vector3(2.3f, 2.4f, 7.6f) : new Vector3(1.7f, 1.4f, 3.8f);
                body.gameObject.AddComponent<Rigidbody>().isKinematic = true;
                cars[i] = new Car { body = body, direction = i % 2 == 0 ? -1 : 1, at = 60f + i * 110f, cruise = i % 3 == 0 ? 7f : 10f };
            }
            return true;
        }

        private void FixedUpdate()
        {
            if (path == null && !Setup()) return;
            float total = length[length.Length - 1];
            foreach (var car in cars)
            {
                if (car == null) return;
                Vector3 toPlayer = player.position - car.body.position;
                bool blocked = Vector3.Dot(car.body.forward, toPlayer.normalized) > .9f && toPlayer.magnitude < 12f;
                car.speed = Mathf.MoveTowards(car.speed, blocked ? 0f : car.cruise, (blocked ? 8f : 2f) * Time.fixedDeltaTime);
                car.at = Mathf.Repeat(car.at + car.direction * car.speed * Time.fixedDeltaTime, total);
                int i = System.Array.BinarySearch(length, car.at);
                i = Mathf.Clamp(i < 0 ? ~i - 1 : i, 0, path.Length - 2);
                Vector3 step = path[i + 1] - path[i];
                Vector3 forward = step.normalized * car.direction;
                Vector3 left = Vector3.Cross(forward, Vector3.up).normalized;
                Vector3 position = Vector3.Lerp(path[i], path[i + 1], Mathf.InverseLerp(length[i], length[i + 1], car.at)) + left * 1.1f;
                car.body.SetPositionAndRotation(position, Quaternion.Slerp(car.body.rotation, Quaternion.LookRotation(forward), 6f * Time.fixedDeltaTime));
            }
        }
    }
}
