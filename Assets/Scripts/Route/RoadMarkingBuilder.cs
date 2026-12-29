using System.Collections.Generic;
using UnityEngine;

namespace NammaYatra.Route
{
    /// <summary>Builds continuous edge lines, broken centre markings and roadside delineators from the final road spline.</summary>
    [DisallowMultipleComponent]
    public sealed class RoadMarkingBuilder : MonoBehaviour
    {
        [SerializeField] private float edgeLineWidth = .10f;
        [SerializeField] private float centreLineWidth = .11f;
        [SerializeField] private float dashLength = 3f;
        [SerializeField] private float dashGap = 5f;
        [SerializeField] private float lineLift = .055f;
        [SerializeField] private float delineatorSpacing = 24f;
        private readonly List<Vector3> edgeVertices = new List<Vector3>();
        private readonly List<int> edgeTriangles = new List<int>();
        private readonly List<Vector3> centreVertices = new List<Vector3>();
        private readonly List<int> centreTriangles = new List<int>();

        public void Build(IReadOnlyList<Vector3> points, IReadOnlyList<float> widths)
        {
            if (points == null || widths == null || points.Count < 2 || points.Count != widths.Count) return;
            for (int i = transform.childCount - 1; i >= 0; i--) { var child = transform.GetChild(i); if (child.name.StartsWith("Road edge lines") || child.name.StartsWith("Broken centre line") || child.name.StartsWith("Reflective roadside")) Destroy(child.gameObject); }
            BuildEdges(points, widths);
            BuildCentre(points, widths);
            CreateSurface("Road edge lines - warm white", edgeVertices, edgeTriangles,
                new Color(.88f,.86f,.72f), .025f);
            CreateSurface("Broken centre line - safety yellow", centreVertices, centreTriangles,
                new Color(1f,.67f,.06f), .035f);
            BuildDelineators(points, widths);
        }

        private void BuildEdges(IReadOnlyList<Vector3> p, IReadOnlyList<float> w)
        {
            for (int i = 0; i < p.Count - 1; i++)
            {
                Vector3 side = Side(p, i);
                AddStrip(edgeVertices, edgeTriangles,
                    p[i] - side * (w[i] * .5f - .20f) + Vector3.up * lineLift,
                    p[i + 1] - Side(p, i + 1) * (w[i + 1] * .5f - .20f) + Vector3.up * lineLift,
                    edgeLineWidth);
                AddStrip(edgeVertices, edgeTriangles,
                    p[i] + side * (w[i] * .5f - .20f) + Vector3.up * lineLift,
                    p[i + 1] + Side(p, i + 1) * (w[i + 1] * .5f - .20f) + Vector3.up * lineLift,
                    edgeLineWidth);
            }
        }

        private void BuildCentre(IReadOnlyList<Vector3> p, IReadOnlyList<float> w)
        {
            float nextDash = 0f;
            bool draw = true;
            for (int i = 0; i < p.Count - 1; i++)
            {
                Vector3 a = p[i] + Vector3.up * lineLift;
                Vector3 b = p[i + 1] + Vector3.up * lineLift;
                float length = Vector3.Distance(a, b);
                if (length < .001f) continue;
                float consumed = 0f;
                while (consumed < length)
                {
                    float remaining = draw ? dashLength - nextDash : dashGap - nextDash;
                    float step = Mathf.Min(length - consumed, remaining);
                    if (draw && step > .001f)
                        AddStrip(centreVertices, centreTriangles,
                            Vector3.Lerp(a,b,consumed/length), Vector3.Lerp(a,b,(consumed+step)/length),
                            centreLineWidth);
                    consumed += step; nextDash += step;
                    float limit = draw ? dashLength : dashGap;
                    if (nextDash >= limit - .0001f) { draw = !draw; nextDash = 0f; }
                }

            }
        }

        private void BuildDelineators(IReadOnlyList<Vector3> p, IReadOnlyList<float> w)
        {
            float travelled = 0f, next = 8f;
            for (int i = 1; i < p.Count - 1; i++)
            {
                travelled += Vector3.Distance(p[i-1],p[i]);
                if (travelled < next) continue;
                next += delineatorSpacing;
                Vector3 tangent = (p[i+1]-p[i-1]).normalized;
                Vector3 side = Vector3.Cross(Vector3.up,tangent).normalized;
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Vector3 pos = p[i] + side * sign * (w[i]*.5f + .48f) + Vector3.up * .42f;
                    GameObject post = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    post.name = "Reflective roadside delineator";
                    post.transform.SetParent(transform,false);
                    post.transform.localPosition = pos;
                    post.transform.rotation = Quaternion.LookRotation(tangent,Vector3.up);
                    post.transform.localScale = new Vector3(.10f,.78f,.10f);
                    Collider c = post.GetComponent<Collider>();
                    if (c) Destroy(c);
                    Renderer r = post.GetComponent<Renderer>();
                    Shader s = Shader.Find("Standard");
                    if (s) { var m = new Material(s); m.color = sign < 0 ? Color.white : new Color(.92f,.92f,.82f); r.sharedMaterial = m; }
                }
            }
        }

        private void CreateSurface(string objectName, List<Vector3> vertices, List<int> triangles, Color color, float offset)
        {
            if (vertices.Count == 0) return;
            var mesh = new Mesh { name = objectName };
            mesh.SetVertices(vertices); mesh.SetTriangles(triangles,0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject(objectName);
            go.transform.SetParent(transform,false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            if (shader) { var material = new Material(shader); material.color = color; renderer.sharedMaterial = material; }
        }

        private static void AddStrip(List<Vector3> v, List<int> t, Vector3 a, Vector3 b, float width)
        {
            Vector3 direction = b-a; direction.y=0f;
            if (direction.sqrMagnitude < .000001f) return;
            Vector3 side = Vector3.Cross(Vector3.up,direction.normalized) * (width*.5f);
            int start = v.Count;
            v.Add(a-side); v.Add(a+side); v.Add(b-side); v.Add(b+side);
            t.Add(start); t.Add(start+2); t.Add(start+1);
            t.Add(start+1); t.Add(start+2); t.Add(start+3);
        }

        private static Vector3 Side(IReadOnlyList<Vector3> p, int i)
        {
            Vector3 d = i==0 ? p[1]-p[0] : i==p.Count-1 ? p[i]-p[i-1] : p[i+1]-p[i-1];
            d.y=0f;
            return d.sqrMagnitude < .0001f ? Vector3.right : Vector3.Cross(Vector3.up,d.normalized);
        }
    }
}