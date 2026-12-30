using System;
using System.Collections.Generic;
using UnityEngine;

namespace NammaYatra.World
{
    /// <summary>Pure geometry for the rainy ghat. The same file runs in Unity and in Tools/Preview.</summary>
    public sealed partial class GhatGeometry
    {
        public sealed class Part { public readonly List<Vector3> V = new List<Vector3>(); public readonly List<Vector2> UV = new List<Vector2>(); public readonly List<int> T = new List<int>(); }
        public readonly Dictionary<string, Part> Parts = new Dictionary<string, Part>();
        private readonly System.Random random = new System.Random(36);

        private float R(float a, float b) => a + (b - a) * (float)random.NextDouble();
        private Part P(string name) { if (!Parts.TryGetValue(name, out var p)) Parts[name] = p = new Part(); return p; }

        private static float Hash(int x, int y) { unchecked { int n = x * 374761393 + y * 668265263; n = (n ^ (n >> 13)) * 1274126177; return (n & 0xffff) / 65535f; } }
        private static float Noise(float x, float y)
        {
            int i = (int)Math.Floor(x), j = (int)Math.Floor(y);
            float u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v);
            float a = Hash(i, j) + (Hash(i + 1, j) - Hash(i, j)) * u, b = Hash(i, j + 1) + (Hash(i + 1, j + 1) - Hash(i, j + 1)) * u;
            return a + (b - a) * v;
        }
        private static float Fbm(float x, float y) => Noise(x, y) * .55f + Noise(x * 2.3f, y * 2.3f) * .3f + Noise(x * 5.1f, y * 5.1f) * .15f;

        private void Tri(string m, Vector3 a, Vector3 b, Vector3 c)
        {
            var p = P(m); int n = p.V.Count;
            p.V.Add(a); p.V.Add(b); p.V.Add(c);
            p.UV.Add(new Vector2(0, 0)); p.UV.Add(new Vector2(1, 0)); p.UV.Add(new Vector2(.5f, 1));
            p.T.Add(n); p.T.Add(n + 1); p.T.Add(n + 2);
        }
        private void Quad(string m, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Tri(m, a, b, c); Tri(m, a, c, d);
            var uv = P(m).UV; int k = uv.Count - 6;
            uv[k] = new Vector2(0, 0); uv[k + 1] = new Vector2(1, 0); uv[k + 2] = new Vector2(1, 1);
            uv[k + 3] = new Vector2(0, 0); uv[k + 4] = new Vector2(1, 1); uv[k + 5] = new Vector2(0, 1);
        }

        private void Leaf(string m, Vector3 at, Vector3 dir, float size)
        {
            dir = dir.normalized;
            Vector3 side = Vector3.Cross(dir, Vector3.up).normalized * size * .32f;
            Vector3 mid = at + dir * size * .45f + Vector3.up * size * .1f, tip = at + dir * size - Vector3.up * size * .2f;
            Tri(m, at, mid + side, tip); Tri(m, at, tip, mid - side);
            Tri(m, at, tip, mid + side); Tri(m, at, mid - side, tip);
        }

        private void Tube(string m, Vector3 a, Vector3 b, float ra, float rb)
        {
            Vector3 d = (b - a).normalized, x = Vector3.Cross(d, Vector3.forward).normalized, y = Vector3.Cross(d, x);
            if (x.sqrMagnitude < .5f) { x = Vector3.right; y = Vector3.up; }
            const int n = 8;
            for (int i = 0; i < n; i++)
            {
                float s = i * 6.2831853f / n, t = (i + 1) * 6.2831853f / n;
                Vector3 p = x * (float)Math.Cos(s) + y * (float)Math.Sin(s), q = x * (float)Math.Cos(t) + y * (float)Math.Sin(t);
                Quad(m, a + p * ra, a + q * ra, b + q * rb, b + p * rb);
            }
        }

        private Vector3 RandomDirection() => new Vector3(R(-1, 1), R(-.5f, .5f), R(-1, 1));

        private void Tree(Vector3 foot, Vector3 lean, float height, int leaves)
        {
            Vector3 a = foot;
            float radius = R(.2f, .36f);
            Vector3 top = foot + Vector3.up * height + lean;
            for (int i = 1; i <= 4; i++)
            {
                float t = i / 4f;
                Vector3 b = foot + Vector3.up * height * t + lean * t * t + new Vector3(R(-.25f, .25f), 0, R(-.25f, .25f));
                Tube("bark", a, b, radius * (1 - (i - 1) * .17f), radius * (1 - i * .17f));
                a = b;
            }
            for (int k = 0; k < 6; k++)
            {
                Vector3 end = top + new Vector3(R(-2.8f, 2.8f), R(-1.8f, 1.6f), R(-2.8f, 2.8f));
                Tube("bark", a - Vector3.up * R(0, 2.5f), end, .08f, .025f);
                for (int l = 0; l < leaves; l++)
                    Leaf(l % 3 == 0 ? "leafLight" : "leaf", end + new Vector3(R(-1.3f, 1.3f), R(-.7f, .7f), R(-1.3f, 1.3f)), RandomDirection(), R(.35f, .65f));
            }
        }

        private void Plant(Vector3 at, float size)
        {
            string m = random.Next(3) == 0 ? "leafLight" : "leaf";
            if (random.Next(2) == 0) // fern: arching fronds with paired leaflets
                for (int f = 0; f < 8; f++)
                {
                    float angle = f * .785f + R(-.2f, .2f);
                    Vector3 dir = new Vector3((float)Math.Cos(angle), 0, (float)Math.Sin(angle)), side = Vector3.Cross(dir, Vector3.up);
                    for (int i = 1; i < 7; i++)
                    {
                        Vector3 p = at + dir * i * .13f * size + Vector3.up * (float)Math.Sin(i * .45f) * .5f * size;
                        Leaf(m, p, side + dir * .5f, .3f * size * (1 - i * .1f));
                        Leaf(m, p, side * -1 + dir * .5f, .3f * size * (1 - i * .1f));
                    }
                }
            else
                for (int i = 0; i < 16; i++) Leaf(m, at + new Vector3(R(-.3f, .3f), R(.05f, .7f), R(-.3f, .3f)) * size, RandomDirection(), R(.25f, .55f) * size);
        }

        /// <param name="path">Road centre points, about 2 m apart. Left of travel is the cliff, right is the valley.</param>
        public void Build(Vector3[] path)
        {
            int n = path.Length;
            var side = new Vector3[n];
            for (int i = 0; i < n; i++)
                side[i] = Vector3.Cross(Vector3.up, path[Math.Min(i + 1, n - 1)] - path[Math.Max(i - 1, 0)]).normalized; // points right

            Func<int, int, Vector3> cliff = (i, row) =>
            {
                float h = row * .75f;
                float bulge = Fbm(i * .23f, row * .24f) * 3f + Math.Abs(Noise(i * .8f, row * .9f) - .5f) * .7f;
                float ledge = (row % 6 == 0) ? .22f : 0f;
                return path[i] - side[i] * (7.6f + h * .22f - bulge - ledge) + Vector3.up * (h + (row > 0 ? Noise(i * .5f, row) * .5f : -.3f));
            };
            float[] across = { 3.2f, 4.6f, 8, 14, 24, 40, 62, 90, 130 }, drop = { 0, -.6f, -5, -12, -18, -20, -12, 4, 17 };
            Func<int, int, Vector3> valley = (i, k) => path[i] + side[i] * across[k] + Vector3.up * (drop[k] + (k > 2 ? (Fbm(i * .06f, k * .7f) - .5f) * k * 2.2f : -.06f));

            for (int i = 0; i < n - 1; i++)
            {
                for (int row = 0; row < 20; row++)
                {
                    Vector3 a = cliff(i, row), b = cliff(i + 1, row), c = cliff(i + 1, row + 1), d = cliff(i, row + 1);
                    Quad(Fbm(i * .17f + 9, row * .3f) > .46f ? "moss" : "rock", a, b, c, d);
                    if (random.Next(3) == 0) Plant(a + side[i] * .2f, R(.5f, 1.2f)); // growth on ledges
                    if (row > 8 && random.Next(5) == 0) // hanging vines and overhang
                        for (int l = 0; l < 14; l++) Leaf("leaf", a + side[i] * R(.2f, 1f) - Vector3.up * l * .17f, RandomDirection(), R(.2f, .45f));
                }
                Quad("soil", path[i] - side[i] * 7.8f, path[i] - side[i] * 2.95f, path[i + 1] - side[i + 1] * 2.95f, path[i + 1] - side[i + 1] * 7.8f);
                Quad("soil", path[i] + side[i] * 2.95f, path[i] + side[i] * 3.2f, path[i + 1] + side[i + 1] * 3.2f, path[i + 1] + side[i + 1] * 2.95f);
                for (int k = 0; k < across.Length - 1; k++) Quad("moss", valley(i, k), valley(i, k + 1), valley(i + 1, k + 1), valley(i + 1, k));

                for (int k = 0; k < 3; k++) Plant(path[i] - side[i] * R(3.5f, 6.2f) + (path[i + 1] - path[i]) * R(0, 1), R(.6f, 1.4f));
                for (int k = 0; k < 2; k++) Plant(path[i] + side[i] * R(3.8f, 5.6f) - Vector3.up * .3f, R(.7f, 1.5f));
                for (int k = 0; k < 9; k++) // wet fallen leaves along the edges
                {
                    float offset = (random.Next(2) == 0 ? -1 : 1) * R(1.9f, 3.3f);
                    Vector3 at = path[i] + side[i] * offset + (path[i + 1] - path[i]) * R(0, 1) + Vector3.up * .025f;
                    Vector3 x = new Vector3(R(-.1f, .1f), 0, R(-.1f, .1f));
                    Tri("fallen", at - x, at + Vector3.Cross(Vector3.up, x) * .6f, at + x);
                }
                if (i % 2 == 0) Tree(cliff(i, random.Next(10, 18)), side[i] * R(3, 6.5f), R(1.5f, 5), 90);
                if (i % 3 == 1) Tree(path[i] + side[i] * R(5.5f, 9) - Vector3.up * 3, side[i] * R(-4.5f, .5f), R(9, 14), 130);
                for (int k = 0; k < 3; k++) Plant(path[i] + side[i] * R(5, 11) - Vector3.up * R(1, 3), R(1.6f, 3f));
                for (int k = 3; k < across.Length - 1; k++) // distant forest on the hills
                    if (random.Next(2) == 0)
                    {
                        Vector3 at = Vector3.Lerp(valley(i, k), valley(i, k + 1), R(0, 1));
                        for (int l = 0; l < 14; l++) Leaf("leafFar", at + new Vector3(R(-2, 2), R(0, 3.5f), R(-2, 2)), RandomDirection(), R(1.8f, 3));
                    }

                if (i % 3 == 0) Tube("stone", path[i] - side[i] * 3.45f, path[i] - side[i] * 3.45f + Vector3.up * .62f, .3f, .25f);
            }

            foreach (int i in new[] { 9, 13, 34, 61 }) // waterfalls: many strands following the rock face
            {
                if (i + 3 >= n) continue;
                for (int strand = 0; strand < 26; strand++)
                {
                    float along = R(0, 1.6f), width = R(.02f, .09f);
                    Vector3 forward = (path[i + 1] - path[i]).normalized;
                    for (int row = 0; row < 16; row++)
                    {
                        Vector3 a = cliff(i, row) + forward * along + side[i] * (.35f + Noise(strand, row) * .25f);
                        Vector3 b = cliff(i, row + 1) + forward * (along + R(-.06f, .06f)) + side[i] * (.35f + Noise(strand, row + 1) * .25f);
                        Quad("water", a, a + forward * width, b + forward * width * .8f, b);
                    }
                    for (int s = 0; s < 3; s++) Leaf("water", cliff(i, 0) + forward * R(-.5f, 2) + side[i] * R(.3f, 1.4f) + Vector3.up * R(.1f, .8f), RandomDirection(), R(.08f, .2f));
                }
            }
        }
    }
}
