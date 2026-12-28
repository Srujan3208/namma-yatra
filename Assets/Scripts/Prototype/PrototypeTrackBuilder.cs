using System.Collections.Generic;
using UnityEngine;

namespace NammaYatra.Prototype
{
    /// <summary>Temporary physics test road only. It is NOT the real Someshwara–Agumbe route.</summary>
    public static class PrototypeTrackBuilder
    {
        public static GameObject Build(Transform parent)
        {
            var root = new GameObject("TEMP - Driving physics test road (not real route)");
            root.transform.SetParent(parent, false);
            var points = new List<Vector3>();
            for (int i = 0; i <= 120; i++)
            {
                float t = i / 120f;
                float z = t * 420f;
                float x = Mathf.Sin(t * Mathf.PI * 2f) * 18f + Mathf.Sin(t * Mathf.PI * 5f) * 3f;
                float y = Mathf.Sin(t * Mathf.PI * 2f) * 1.2f;
                points.Add(new Vector3(x, y, z));
            }

            var vertices = new Vector3[points.Count * 2];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[(points.Count - 1) * 6];
            float length = 0f;
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 tangent = i == 0 ? points[1] - points[0] :
                    i == points.Count - 1 ? points[i] - points[i - 1] : points[i + 1] - points[i - 1];
                Vector3 side = Vector3.Cross(Vector3.up, tangent.normalized) * 3.1f;
                vertices[i * 2] = points[i] - side + Vector3.up * .04f;
                vertices[i * 2 + 1] = points[i] + side + Vector3.up * .04f;
                if (i > 0) length += Vector3.Distance(points[i - 1], points[i]);
                uv[i * 2] = new Vector2(0f, length / 10f);
                uv[i * 2 + 1] = new Vector2(1f, length / 10f);
                if (i < points.Count - 1)
                {
                    int v = i * 2, t = i * 6;
                    triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
                    triangles[t + 3] = v + 1; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
                }
            }

            var mesh = new Mesh { name = "Temporary driving test road" };
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var road = new GameObject("Test road surface");
            road.transform.SetParent(root.transform, false);
            road.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = road.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = MakeMaterial(new Color(.16f, .17f, .18f));
            road.AddComponent<MeshCollider>().sharedMesh = mesh;

            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Temporary test ground";
            ground.transform.SetParent(root.transform, false);
            ground.transform.position = new Vector3(0f, -1.8f, 210f);
            ground.transform.localScale = new Vector3(55f, 1f, 55f);
            ground.GetComponent<Renderer>().sharedMaterial = MakeMaterial(new Color(.20f, .27f, .17f));
            return root;
        }

        private static Material MakeMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            var material = new Material(shader) { color = color };
            return material;
        }
    }
}
