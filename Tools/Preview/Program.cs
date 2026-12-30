using System.Globalization;
using System.Text;
using NammaYatra.World;
using UnityEngine;

CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
// Gently curving test road, 2 m between points.
var path = Enumerable.Range(0, 90).Select(i => { float z = i * 2f - 14f; float t = Math.Max(z - 6f, 0f); return new Vector3((float)(9 * Math.Sin(t / 34.0)) - .0f, 0, z); }).ToArray();
var geometry = new GhatGeometry();
geometry.Build(path);
geometry.Details(path);
var road = new GhatGeometry.Part();
var o = new StringBuilder(); int total = 1;
void Write(string name, GhatGeometry.Part p)
{
    o.Append($"o {name}\nusemtl {name}\n");
    foreach (var v in p.V) o.Append($"v {v.x:F3} {v.y:F3} {v.z:F3}\n");
    for (int i = 0; i < p.T.Count; i += 3) o.Append($"f {p.T[i] + total} {p.T[i + 1] + total} {p.T[i + 2] + total}\n");
    total += p.V.Count;
}
foreach (var pair in geometry.Parts) Write(pair.Key, pair.Value);
File.WriteAllText("ghat.obj", o.ToString());
File.WriteAllLines("path.csv", path.Select(p => $"{p.x},{p.z}"));
Console.WriteLine("triangles " + geometry.Parts.Values.Sum(p => p.T.Count / 3));
