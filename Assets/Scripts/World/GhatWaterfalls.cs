using UnityEngine;

namespace NammaYatra.World
{
    /// <summary>Places animated waterfalls beside the route, keeping clear of every road vertex.
    /// Positions are artistic, not surveyed.</summary>
    public sealed class GhatWaterfalls : MonoBehaviour
    {
        private float timeout = 10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => new GameObject("Ghat waterfalls").AddComponent<GhatWaterfalls>();

        private void Update()
        {
            timeout -= Time.deltaTime;
            var road = GameObject.Find("REAL ROUTE - OSM Someshwara to Agumbe to Sringeri");
            if (!road) { if (timeout <= 0f) enabled = false; return; }
            enabled = false;
            var filter = road.GetComponent<MeshFilter>();
            var shader = Resources.Load<Shader>("Shaders/Waterfall");
            if (!filter || !filter.sharedMesh || !shader) return;
            var material = new Material(shader);
            Vector3[] v = filter.sharedMesh.vertices;
            int step = Mathf.Max(8, v.Length / 14);
            for (int i = step; i + 4 < v.Length; i += step)
            {
                Vector3 a = road.transform.TransformPoint(v[i]);
                Vector3 along = road.transform.TransformPoint(v[i + 4]) - a;
                Vector3 side = Vector3.Cross(Vector3.up, along).normalized;
                if (side == Vector3.zero) continue;
                Vector3 at = a + side * 14f;
                bool clear = true;
                foreach (var other in v)
                {
                    Vector3 d = road.transform.TransformPoint(other) - at;
                    d.y = 0f;
                    if (d.sqrMagnitude < 81f) { clear = false; break; }
                }
                if (!clear) continue;
                var fall = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Destroy(fall.GetComponent<Collider>());
                fall.transform.SetParent(transform, false);
                fall.transform.position = at + Vector3.up * 6f;
                fall.transform.rotation = Quaternion.LookRotation(side, Vector3.up);
                fall.transform.localScale = new Vector3(5f, 13f, 1f);
                fall.GetComponent<Renderer>().sharedMaterial = material;
            }
        }
    }
}
