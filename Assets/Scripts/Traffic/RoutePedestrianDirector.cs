using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NammaYatra.Traffic
{
    /// <summary>Lightweight roadside pedestrians with route-aware walking, pauses and safe crossing behaviour.</summary>
    public sealed class RoutePedestrianDirector : MonoBehaviour
    {
        [SerializeField, Range(6, 36)] private int pedestrianCount = 18;
        [SerializeField] private float shoulderOffset = 2.8f;
        private readonly List<Vector3> route = new List<Vector3>();
        private Transform player;
        private const string RoadName = "REAL ROUTE - OSM Someshwara to Agumbe to Sringeri";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!FindFirstObjectByType<RoutePedestrianDirector>())
                new GameObject("Namma Yatra - roadside pedestrian director").AddComponent<RoutePedestrianDirector>();
        }

        private IEnumerator Start()
        {
            float timeout = 30f;
            GameObject road = null;
            while (timeout > 0f)
            {
                road = GameObject.Find(RoadName);
                GameObject vehicle = GameObject.Find("Indian Auto Rickshaw - physics prototype");
                if (road && road.GetComponent<MeshFilter>()?.sharedMesh && vehicle)
                {
                    player = vehicle.transform;
                    break;
                }
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            if (!road || !player)
            {
                Debug.LogWarning("[Namma Yatra Pedestrians] Route/player unavailable; pedestrian simulation was not started.");
                yield break;
            }

            Mesh mesh = road.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] vertices = mesh.vertices;
            for (int i = 1; i < vertices.Length; i += 3)
                route.Add(road.transform.TransformPoint(vertices[i]));

            if (route.Count < 40)
            {
                Debug.LogWarning("[Namma Yatra Pedestrians] Route centreline is too short.");
                yield break;
            }

            SpawnPedestrians();
            Debug.Log("[Namma Yatra Pedestrians] Spawned " + pedestrianCount +
                      " route-aware roadside pedestrians with idle, walking and crossing states.");
        }

        private void SpawnPedestrians()
        {
            int count = Mathf.Clamp(pedestrianCount, 6, 36);
            for (int i = 0; i < count; i++)
            {
                int index = Mathf.Clamp(Mathf.RoundToInt((i + 1f) / (count + 1f) * (route.Count - 1)),
                    8, route.Count - 9);
                float side = (i % 2 == 0) ? -1f : 1f;
                GameObject person = new GameObject("Roadside pedestrian " + (i + 1).ToString("00"));
                person.transform.SetParent(transform, true);
                person.transform.position = route[index] + SideAt(index) * side * shoulderOffset;
                var walker = person.AddComponent<RoutePedestrian>();
                walker.Configure(route, index, side, shoulderOffset, player, i);
                BuildCharacter(person.transform, i);
            }
        }

        private Vector3 SideAt(int index)
        {
            Vector3 tangent = (route[Mathf.Min(index + 1, route.Count - 1)] -
                               route[Mathf.Max(index - 1, 0)]).normalized;
            return Vector3.Cross(Vector3.up, tangent).normalized;
        }

        private static void BuildCharacter(Transform root, int seed)
        {
            Color[] shirts =
            {
                new Color(.12f,.28f,.48f), new Color(.55f,.18f,.12f),
                new Color(.18f,.38f,.22f), new Color(.55f,.42f,.16f),
                new Color(.34f,.20f,.42f), new Color(.68f,.35f,.12f)
            };
            Color shirt = shirts[seed % shirts.Length];
            Color skin = new Color(.57f,.36f,.24f);
            Color trousers = new Color(.12f,.14f,.17f);
            Transform torso = CreatePart(root, "Torso", PrimitiveType.Capsule,
                new Vector3(0f,1.05f,0f), new Vector3(.34f,.48f,.20f), shirt);
            CreatePart(root, "Head", PrimitiveType.Sphere, new Vector3(0f,1.72f,0f),
                new Vector3(.24f,.27f,.24f), skin);
            CreatePart(root, "Left leg", PrimitiveType.Capsule, new Vector3(-.105f,.48f,0f),
                new Vector3(.12f,.34f,.13f), trousers);
            CreatePart(root, "Right leg", PrimitiveType.Capsule, new Vector3(.105f,.48f,0f),
                new Vector3(.12f,.34f,.13f), trousers);
            CreatePart(root, "Left arm", PrimitiveType.Capsule, new Vector3(-.25f,1.08f,0f),
                new Vector3(.10f,.31f,.11f), skin);
            CreatePart(root, "Right arm", PrimitiveType.Capsule, new Vector3(.25f,1.08f,0f),
                new Vector3(.10f,.31f,.11f), skin);
            CreatePart(root, "Hair", PrimitiveType.Sphere, new Vector3(0f,1.83f,-.015f),
                new Vector3(.245f,.12f,.245f), new Color(.055f,.045f,.035f));
            var animator = root.gameObject.AddComponent<RoutePedestrianAnimator>();
            animator.Configure(root.Find("Left leg"), root.Find("Right leg"),
                root.Find("Left arm"), root.Find("Right arm"), seed * .73f);
        }

        private static Transform CreatePart(Transform parent, string name, PrimitiveType type,
            Vector3 position, Vector3 scale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(type);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = position;
            part.transform.localScale = scale;
            Collider collider = part.GetComponent<Collider>();
            if (collider) Object.Destroy(collider);
            Renderer renderer = part.GetComponent<Renderer>();
            Shader shader = Shader.Find("Standard");
            if (shader)
            {
                var material = new Material(shader);
                material.color = color;
                material.SetFloat("_Glossiness", .18f);
                renderer.sharedMaterial = material;
            }
            return part.transform;
        }
    }

    public sealed class RoutePedestrian : MonoBehaviour
    {
        private List<Vector3> path;
        private Transform player;
        private int index;
        private float side;
        private float shoulder;
        private float speed;
        private float pauseTimer;
        private float crossingProgress;
        private bool crossing;
        private Vector3 crossingStart;
        private Vector3 crossingEnd;
        private RoutePedestrianAnimator animator;
        private float crossingAnticipation;

        public void Configure(List<Vector3> points, int start, float initialSide,
            float shoulderOffset, Transform target, int seed)
        {
            path = points;
            index = start;
            side = initialSide;
            shoulder = shoulderOffset;
            player = target;
            speed = Random.Range(.75f, 1.35f);
            pauseTimer = Random.Range(0f, 8f);
            transform.rotation = Quaternion.LookRotation(Tangent(index), Vector3.up);
            animator = GetComponent<RoutePedestrianAnimator>();
        }

        private void Update()
        {
            // Configure runs before the procedural character parts are attached; resolve the animator lazily.
            if (!animator) animator = GetComponent<RoutePedestrianAnimator>();
            if (path == null || path.Count < 2) return;
            if (player && (player.position - transform.position).sqrMagnitude > 180f * 180f)
            {
                if (animator) animator.SetMotion(0f);
                return;
            }

            if (pauseTimer > 0f)
            {
                pauseTimer -= Time.deltaTime;
                if (animator) animator.SetMotion(0f);
                return;
            }

            // Anticipation: briefly settle before stepping into the carriageway.
            if (!crossing && crossingAnticipation > 0f)
            {
                crossingAnticipation -= Time.deltaTime;
                if (animator) animator.SetMotion(0f);
                if (crossingAnticipation <= 0f) BeginCrossing();
                return;
            }
            if (!crossing && index > 0 && index % 95 == 0 && Random.value < .25f)
                crossingAnticipation = .45f;

            Vector3 target;
            if (crossing)
            {
                crossingProgress = Mathf.MoveTowards(crossingProgress, 1f,
                    Time.deltaTime * speed / (shoulder * 2f + 4.2f));
                // Smooth-step acceleration/deceleration avoids robotic constant-speed starts/stops.
                target = Vector3.Lerp(crossingStart, crossingEnd,
                    Mathf.SmoothStep(0f, 1f, crossingProgress));
                if (crossingProgress >= 1f)
                {
                    crossing = false;
                    index = Mathf.Min(index + 1, path.Count - 1);
                    side = -side;
                    pauseTimer = Random.Range(1f, 4f);
                }
            }
            else
            {
                // Advance deterministically along the route; the old random expression
                // selected +1 on both branches and could never produce varied behaviour.
                int stride = Random.value < .88f ? 1 : 2;
                int next = Mathf.Clamp(index + stride, 0, path.Count - 1);
                Vector3 tangent = (path[next] - path[index]).normalized;
                Vector3 roadside = path[index] + Side(tangent) * side * shoulder;
                target = roadside;
                Vector3 delta = target - transform.position;
                delta.y = 0f;
                if (delta.magnitude < .8f)
                {
                    index = next;
                    if (Random.value < .025f) pauseTimer = Random.Range(2f, 7f);
                }
            }

            Vector3 movement = target - transform.position;
            movement.y = 0f;
            float travelled = 0f;
            if (movement.sqrMagnitude > .01f)
            {
                float distance = movement.magnitude;
                // Ease in/out over the final metre rather than snapping at each route sample.
                float approach = Mathf.Clamp01(distance / 1.2f);
                float moveSpeed = speed * Mathf.SmoothStep(.35f, 1f, approach);
                travelled = Mathf.Min(distance, moveSpeed * Time.deltaTime);
                Vector3 direction = movement / distance;
                transform.position += direction * travelled;
                Quaternion look = Quaternion.LookRotation(direction, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, look,
                    1f - Mathf.Exp(-5f * Time.deltaTime));
            }
            if (animator) animator.SetMotion(Mathf.Clamp01(travelled / Mathf.Max(.001f, speed * Time.deltaTime)));
        }

        private void BeginCrossing()
        {
            Vector3 tangent = Tangent(index);
            Vector3 sideVector = Side(tangent);
            crossingStart = path[index] + sideVector * side * shoulder;
            crossingEnd = path[index] - sideVector * side * shoulder;
            crossingProgress = 0f;
            crossing = true;
        }

        private Vector3 Tangent(int i) =>
            (path[Mathf.Min(i + 1, path.Count - 1)] -
             path[Mathf.Max(i - 1, 0)]).normalized;

        private static Vector3 Side(Vector3 tangent) => Vector3.Cross(Vector3.up, tangent).normalized;
    }

    public sealed class RoutePedestrianAnimator : MonoBehaviour
    {
        private Transform leftLeg, rightLeg, leftArm, rightArm;
        private float phase;
        private float motion;
        private float gaitBlend;
        public void Configure(Transform ll, Transform rl, Transform la, Transform ra, float offset)
        { leftLeg = ll; rightLeg = rl; leftArm = la; rightArm = ra; phase = offset; }

        public void SetMotion(float value) => motion = Mathf.Clamp01(value);

        private void Update()
        {
            gaitBlend = Mathf.MoveTowards(gaitBlend, motion, Time.deltaTime * 5f);
            phase += Time.deltaTime * Mathf.Lerp(1.2f, 5.2f, gaitBlend);
            // Small opposing arm/leg arcs with a grounded idle pose; no perpetual foot cycling while stopped.
            float swing = Mathf.Sin(phase) * .28f * gaitBlend;
            float counterSwing = Mathf.Sin(phase + Mathf.PI) * .28f * gaitBlend;
            if (leftLeg) leftLeg.localRotation = Quaternion.Euler(swing * Mathf.Rad2Deg, 0f, 0f);
            if (rightLeg) rightLeg.localRotation = Quaternion.Euler(counterSwing * Mathf.Rad2Deg, 0f, 0f);
            if (leftArm) leftArm.localRotation = Quaternion.Euler(counterSwing * Mathf.Rad2Deg, 0f, 0f);
            if (rightArm) rightArm.localRotation = Quaternion.Euler(swing * Mathf.Rad2Deg, 0f, 0f);
        }
    }
}