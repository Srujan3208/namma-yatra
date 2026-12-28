using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using NammaYatra.Rendering;

namespace NammaYatra.Route
{
    /// <summary>Builds a metric road ribbon from WGS84 GeoJSON coordinates with optional elevation.</summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class GeoJsonRoadBuilder : MonoBehaviour
    {
        [SerializeField] private TextAsset geoJson;
        [SerializeField] private double originLongitude;
        [SerializeField] private double originLatitude;
        [SerializeField, Min(2f)] private float roadWidthMetres = 4.2f;
        [SerializeField] private bool addMeshCollider = true;
        [SerializeField] private float verticalOffset = .03f;
        [SerializeField] private Material roadMaterial;

        public bool IsBuilt { get; private set; }
        public Vector3 RouteStartPosition { get; private set; }
        public Vector3 RouteStartForward { get; private set; }

        public void Configure(TextAsset source, double longitude, double latitude, float widthMetres)
        {
            geoJson = source;
            originLongitude = longitude;
            originLatitude = latitude;
            roadWidthMetres = Mathf.Max(2f, widthMetres);
        }

        [ContextMenu("Build road from GeoJSON")]
        public void Build()
        {
            IsBuilt = false;
            if (!geoJson) { Debug.LogError("Assign a GeoJSON TextAsset first.", this); return; }
            List<Vector3> points = ReadPoints(geoJson.text);
            if (points.Count < 2)
            {
                Debug.LogError("Expected GeoJSON LineString features with at least two coordinates.", this);
                return;
            }

            RouteStartPosition = points[0];
            Vector3 direction = Vector3.ProjectOnPlane(points[1] - points[0], Vector3.up);
            RouteStartForward = direction.sqrMagnitude > .0001f ? direction.normalized : Vector3.forward;
            Mesh mesh = CreateRibbon(points, roadWidthMetres);
            mesh.name = "OSM Someshwara–Agumbe–Sringeri road mesh";
            GetComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer meshRenderer = GetComponent<MeshRenderer>();
            if (roadMaterial) meshRenderer.sharedMaterial = roadMaterial;
            else if (!meshRenderer.sharedMaterial) meshRenderer.sharedMaterial = ProceduralRoadMaterialFactory.Create();

            if (addMeshCollider)
            {
                MeshCollider collider = GetComponent<MeshCollider>();
                if (!collider) collider = gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh = null;
                collider.sharedMesh = mesh;
            }
            IsBuilt = true;
            Debug.Log($"[Namma Yatra Route] Built OSM-derived road ribbon: {points.Count} vertices, provisional width {roadWidthMetres:F1}m. Elevation is SRTM90m interpolated, not survey-grade.", this);
        }

        private List<Vector3> ReadPoints(string json)
        {
            var result = new List<Vector3>();
            int searchFrom = 0;
            while (searchFrom < json.Length)
            {
                int key = json.IndexOf("\"coordinates\"", searchFrom, StringComparison.Ordinal);
                if (key < 0) break;
                int typeKey = json.LastIndexOf("\"type\"", key, StringComparison.Ordinal);
                if (typeKey >= 0)
                {
                    int colon = json.IndexOf(':', typeKey);
                    int firstQuote = colon >= 0 ? json.IndexOf('"', colon + 1) : -1;
                    int secondQuote = firstQuote >= 0 ? json.IndexOf('"', firstQuote + 1) : -1;
                    if (secondQuote > firstQuote)
                    {
                        string geometryType = json.Substring(firstQuote + 1, secondQuote - firstQuote - 1);
                        if (geometryType != "LineString" && geometryType != "MultiLineString")
                        {
                            searchFrom = key + 13;
                            continue;
                        }
                    }
                }
                int arrayStart = json.IndexOf('[', key);
                if (arrayStart < 0) break;
                int cursor = arrayStart;
                if (!ParseCoordinateArray(json, ref cursor, result))
                {
                    searchFrom = arrayStart + 1;
                    continue;
                }
                searchFrom = cursor;
            }
            for (int i = result.Count - 1; i > 0; i--)
                if ((result[i] - result[i - 1]).sqrMagnitude < .0025f)
                    result.RemoveAt(i);
            return result;
        }

        private bool ParseCoordinateArray(string json, ref int index, List<Vector3> output)
        {
            SkipWhitespace(json, ref index);
            if (index >= json.Length || json[index] != '[') return false;
            index++;
            SkipWhitespace(json, ref index);
            if (index < json.Length && json[index] == '[')
            {
                while (index < json.Length)
                {
                    SkipWhitespace(json, ref index);
                    if (index >= json.Length || json[index] == ']') break;
                    if (json[index] == ',') { index++; continue; }
                    if (json[index] == '[') ParseCoordinateArray(json, ref index, output);
                    else index++;
                }
                if (index < json.Length && json[index] == ']') index++;
                return true;
            }
            var values = new List<double>(4);
            while (index < json.Length)
            {
                SkipWhitespace(json, ref index);
                if (index >= json.Length || json[index] == ']') break;
                int numberStart = index;
                while (index < json.Length && json[index] != ',' && json[index] != ']') index++;
                string token = json.Substring(numberStart, index - numberStart).Trim();
                if (double.TryParse(token, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                    values.Add(value);
                SkipWhitespace(json, ref index);
                if (index < json.Length && json[index] == ',') index++;
            }
            if (index < json.Length && json[index] == ']') index++;
            if (values.Count >= 2)
            {
                double elevation = values.Count >= 3 ? values[2] : 0d;
                Vector3 point = ToLocalPosition(values[0], values[1], elevation);
                if (output.Count == 0 || (output[output.Count - 1] - point).sqrMagnitude >= .0025f)
                    output.Add(point);
            }
            return true;
        }

        private static void SkipWhitespace(string value, ref int index)
        {
            while (index < value.Length && char.IsWhiteSpace(value[index])) index++;
        }

        private Vector3 ToLocalPosition(double longitude, double latitude, double elevation)
        {
            double x = (longitude - originLongitude) * 111320d *
                Math.Cos(originLatitude * Math.PI / 180d);
            double z = (latitude - originLatitude) * 110540d;
            return new Vector3((float)x, (float)elevation + verticalOffset, (float)z);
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
                Vector3 tangent = i == 0 ? points[1] - points[0] :
                    i == count - 1 ? points[i] - points[i - 1] : points[i + 1] - points[i - 1];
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