using System.Collections.Generic;
using UnityEngine;

namespace NammaYatra.World
{
    /// <summary>Turns GhatGeometry into Unity meshes along the first 220 m of the route.</summary>
    public static class GhatBuilder
    {
        private const int Samples = 110; // 2 m apart

        public static void Build(GameObject road, Vector3[] ribbon, Transform parent, Material rock, Material moss, Material bark, Material leaf)
        {
            var path = new List<Vector3> { road.transform.TransformPoint(ribbon[1]) };
            for (int i = 1; i < ribbon.Length / 3 && path.Count < Samples; i++)
            {
                Vector3 next = road.transform.TransformPoint(ribbon[i * 3 + 1]);
                while (Vector3.Distance(path[path.Count - 1], next) >= 2f && path.Count < Samples)
                    path.Add(Vector3.MoveTowards(path[path.Count - 1], next, 2f));
            }
            var geometry = new GhatGeometry();
            geometry.Build(path.ToArray());
            geometry.Details(path.ToArray());
            var waterShader = Resources.Load<Shader>("Shaders/Waterfall");
            foreach (var pair in geometry.Parts)
            {
                var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(pair.Value.V);
                mesh.SetUVs(0, pair.Value.UV);
                mesh.SetTriangles(pair.Value.T, 0);
                mesh.RecalculateNormals();
                mesh.RecalculateTangents();
                var go = new GameObject("Ghat " + pair.Key, typeof(MeshFilter), typeof(MeshRenderer));
                go.transform.SetParent(parent, true);
                go.GetComponent<MeshFilter>().sharedMesh = mesh;
                go.GetComponent<MeshRenderer>().sharedMaterial = Pick(pair.Key, rock, moss, bark, leaf, waterShader);
            }
        }

        private static Material Pick(string name, Material rock, Material moss, Material bark, Material leaf, Shader water)
        {
            switch (name)
            {
                case "rock": return rock;
                case "moss": return moss;
                case "bark": return bark;
                case "leaf": return leaf;
                case "leafLight": return new Material(leaf) { color = new Color(1.5f, 1.45f, .8f) };
                case "leafFar": return new Material(leaf) { color = new Color(.9f, 1.1f, 1.15f) };
                case "water": if (water) return new Material(water); break;
            }
            var m = new Material(Shader.Find("Standard"));
            if (name == "galvanised" || name == "river" || name == "reflector" || name == "yellow" || name == "black")
            {
                m.color = name == "galvanised" ? new Color(.62f, .65f, .68f) : name == "river" ? new Color(.12f, .22f, .22f)
                    : name == "reflector" ? new Color(1f, .35f, .05f) : name == "yellow" ? new Color(.95f, .7f, .03f) : new Color(.03f, .03f, .03f);
                m.SetFloat("_Metallic", name == "galvanised" ? .85f : 0f);
                m.SetFloat("_Glossiness", name == "river" ? .95f : .6f);
                if (name == "reflector") { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", m.color * .6f); }
                return m;
            }
            m.color = name == "soil" ? new Color(.07f, .065f, .045f) : name == "fallen" ? new Color(.55f, .33f, .07f)
                : name == "steel" ? new Color(.55f, .58f, .6f) : new Color(.7f, .7f, .64f);
            m.SetFloat("_Metallic", name == "steel" ? .9f : 0f);
            m.SetFloat("_Glossiness", name == "steel" ? .75f : .35f);
            return m;
        }
    }
}
