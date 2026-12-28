using System;
using System.Collections.Generic;
using UnityEngine;

namespace NammaYatra.Route
{
    /// <summary>
    /// Builds a road ribbon from a surveyed GeoJSON LineString/MultiLineString.
    /// Coordinates must be WGS84 [longitude, latitude, elevationMetres].
    /// No route points are invented: provide a trace exported from the documented source dataset.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class GeoJsonRoadBuilder : MonoBehaviour
    {
        [SerializeField] private TextAsset geoJson;
        [SerializeField] private double originLongitude;
        [SerializeField] private double originLatitude;
        [SerializeField, Min(2f)] private float roadWidthMetres = 4.2f;
        [SerializeField, Min(1)] private int pointsPerSegment = 1;
        [SerializeField] private bool addMeshCollider = true;
        [SerializeField] private float verticalOffset = .03f;

        [Serializable] private sealed class FeatureCollection { public Feature[] features; }
        [Serializable] private sealed class Feature { public Geometry geometry; }
        [Serializable] private sealed class Geometry { public string type; public double[][] coordinates; public double[][][] coordinatesMulti; }

        [ContextMenu("Build road from GeoJSON")]
        public void Build()
        {
            if (!geoJson) { Debug.LogError("Assign a GeoJSON TextAsset first.", this); return; }
            List<Vector3> points = ReadPoints(geoJson.text);
            if (points.Count < 2) { Debug.LogError("GeoJSON needs at least two valid LineString coordinates.", this); return; }

            Mesh mesh = CreateRibbon(points, roadWidthMetres);
            mesh.name = "Surveyed road surface";
            MeshFilter filter = GetComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            if (addMeshCollider)
            {
                MeshCollider collider = GetComponent<MeshCollider>();
                if (!collider) collider = gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = null;
                collider.sharedMesh = mesh;
            }
            Debug.Log($"Built road from {points.Count} source coordinates. Verify scale and elevation against source data.", this);
        }

        private List<Vector3> ReadPoints(string json)
        {
            FeatureCollection collection = JsonUtility.FromJson<FeatureCollection>(json);
            var result = new List<Vector3>();
            if (collection?.features == null) return result;
            foreach (Feature feature in collection.features)
            {
                if (feature?.geometry == null) continue;
                if (feature.geometry.type == "LineString")
                    AppendLine(feature.geometry.coordinates, result);
                else if (feature.geometry.type == "MultiLineString" && feature.geometry.coordinatesMulti != null)
                    foreach (double[][] line in feature.geometry.coordinatesMulti) AppendLine(line, result);
            }
            return result;
        }

        private void AppendLine(double[][] coordinates, List<Vector3> output)
        {
            if (coordinates == null) return;
            foreach (double[] c in coordinates)
            {
                if (c == null || c.Length < 2) continue;
                double lon = c[0], lat = c[1], elevation = c.Length > 2 ? c[2] : 0d;
                double x = (lon - originLongitude) * 111320d * Math.Cos(originLatitude * Math.PI / 180d);
                double z = (lat - originLatitude) * 110540d;
                output.Add(new Vector3((float)x, (float)elevation + verticalOffset, (float)z));
            }
        }

        private static Mesh CreateRibbon(List<Vector3> points, float width)
        {
            int count = points.Count;
            var vertices = new Vector3[count * 2];
            var uv = new Vector2[count * 2];
            var triangles = new int[(count - 1) * 6];
            float distance = 0f;
            for (int i = 0; i < count; i++)
            {
                Vector3 tangent;
                if (i == 0) tangent = points[1] - points[0];
                else if (i == count - 1) tangent = points[i] - points[i - 1];
                else tangent = points[i + 1] - points[i - 1];
                tangent.y = 0f;
                if (tangent.sqrMagnitude < .0001f) tangent = Vector3.forward;
                Vector3 side = Vector3.Cross(Vector3.up, tangent.normalized) * (width * .5f);
                vertices[i * 2] = points[i] - side;
                vertices[i * 2 + 1] = points[i] + side;
                if (i > 0) distance += Vector3.Distance(points[i - 1], points[i]);
                uv[i * 2] = new Vector2(0f, distance / 8f);
                uv[i * 2 + 1] = new Vector2(1f, distance / 8f);
                if (i < count - 1)
                {
                    int t = i * 6, v = i * 2;
                    triangles[t] = v; triangles[t + 1] = v + 2; triangles[t + 2] = v + 1;
                    triangles[t + 3] = v + 1; triangles[t + 4] = v + 2; triangles[t + 5] = v + 3;
                }
            }
            var mesh = new Mesh { indexFormat = count * 2 > 65535 ?
                UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 };
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
