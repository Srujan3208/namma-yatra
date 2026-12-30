using System;
using UnityEngine;

namespace NammaYatra.World
{
    /// <summary>Second layer of detail: W-beam guardrail, grass, moss, river, rocks, chevrons and layered hills.</summary>
    public sealed partial class GhatGeometry
    {
        private void Blob(string m, Vector3 c, float rx, float ry, float rz)
        {
            const int lat = 5, lon = 8;
            var ring = new Vector3[lat + 1, lon];
            for (int i = 0; i <= lat; i++)
                for (int j = 0; j < lon; j++)
                {
                    float a = 3.14159f * i / lat, b = 6.28318f * j / lon, k = i == 0 || i == lat ? 1f : R(.7f, 1.3f);
                    ring[i, j] = c + new Vector3((float)(Math.Sin(a) * Math.Cos(b)) * rx * k, (float)Math.Cos(a) * ry * k, (float)(Math.Sin(a) * Math.Sin(b)) * rz * k);
                }
            for (int i = 0; i < lat; i++)
                for (int j = 0; j < lon; j++) Quad(m, ring[i, j], ring[i, (j + 1) % lon], ring[i + 1, (j + 1) % lon], ring[i + 1, j]);
        }

        private void Grass(Vector3 at, float height)
        {
            for (int b = 0; b < 9; b++)
            {
                Vector3 foot = at + new Vector3(R(-.15f, .15f), 0, R(-.15f, .15f)), lean = new Vector3(R(-.2f, .2f), R(.6f, 1.1f), R(-.2f, .2f)) * height;
                Vector3 w = new Vector3(R(-.02f, .02f), 0, R(.008f, .022f));
                Tri("leafLight", foot - w, foot + w, foot + lean); Tri("leafLight", foot + w, foot - w, foot + lean);
            }
        }

        public void Details(Vector3[] path)
        {
            int n = path.Length;
            var side = new Vector3[n];
            for (int i = 0; i < n; i++) side[i] = Vector3.Cross(Vector3.up, path[Math.Min(i + 1, n - 1)] - path[Math.Max(i - 1, 0)]).normalized;
            // Corrugated guardrail profile: (offset toward the road, height).
            float[] px = { 0f, .07f, 0f, .07f, 0f }, py = { .46f, .55f, .63f, .72f, .82f };
            for (int i = 0; i < n - 1; i++)
            {
                Vector3 step = path[i + 1] - path[i], a = path[i] + side[i] * 3.45f, b = path[i + 1] + side[i + 1] * 3.45f;
                for (int k = 0; k < 4; k++)
                    Quad("galvanised", a - side[i] * px[k] + Vector3.up * py[k], b - side[i + 1] * px[k] + Vector3.up * py[k],
                        b - side[i + 1] * px[k + 1] + Vector3.up * py[k + 1], a - side[i] * px[k + 1] + Vector3.up * py[k + 1]);
                Tube("galvanised", a + side[i] * .08f, a + side[i] * .08f + Vector3.up * .9f, .055f, .055f);
                if (i % 2 == 0) Blob("reflector", a - side[i] * .09f + Vector3.up * .64f, .03f, .04f, .03f);
                if (i % 11 == 5) // yellow and black end posts
                    for (int s = 0; s < 6; s++) Tube(s % 2 == 0 ? "yellow" : "black", a + side[i] * .25f + Vector3.up * s * .18f, a + side[i] * .25f + Vector3.up * (s + 1) * .18f, .09f, .09f);

                for (int k = 0; k < 7; k++) Grass(path[i] - side[i] * R(3.1f, 6.8f) + step * R(0, 1), R(.15f, .45f));
                for (int k = 0; k < 4; k++) Grass(path[i] + side[i] * R(3.7f, 4.6f) + step * R(0, 1), R(.25f, .6f));
                for (int k = 0; k < 3; k++) Blob("moss", path[i] - side[i] * R(6.2f, 7.4f) + step * R(0, 1) + Vector3.up * R(.05f, 2.5f), R(.2f, .5f), R(.1f, .3f), R(.2f, .5f));
                if (random.Next(3) == 0) Blob("rock", path[i] - side[i] * R(4.8f, 6.4f) + Vector3.up * .1f, R(.25f, .7f), R(.2f, .5f), R(.25f, .7f));

                // River on the valley floor, with boulders.
                Quad("river", path[i] + side[i] * 34 - Vector3.up * 17.5f, path[i] + side[i] * 52 - Vector3.up * 17.5f,
                    path[i + 1] + side[i + 1] * 52 - Vector3.up * 17.5f, path[i + 1] + side[i + 1] * 34 - Vector3.up * 17.5f);
                if (random.Next(3) == 0) Blob("rock", path[i] + side[i] * R(35, 51) - Vector3.up * 17.3f, R(.8f, 2.2f), R(.5f, 1.2f), R(.8f, 2.2f));
                for (int k = 0; k < 2; k++) // forest canopy lumps on both valley walls
                {
                    float off = k == 0 ? R(9, 30) : R(58, 125);
                    float y = k == 0 ? -4 - (off - 9) * .55f : -16 + (off - 58) * .48f;
                    Vector3 c = path[i] + side[i] * off + Vector3.up * y;
                    for (int l = 0; l < 22; l++) Leaf("leafFar", c + new Vector3(R(-2, 2), R(0, 3), R(-2, 2)), RandomDirection(), R(1.2f, 2.2f));
                }
                if (i % 14 == 10) // chevron board facing approaching traffic
                {
                    Vector3 c = path[i] + side[i] * 4.1f, f = step.normalized * -.03f, x = side[i] * .32f, up = Vector3.up;
                    Tube("galvanised", c, c + up * 1.1f, .04f, .04f);
                    Quad("black", c - x + up * 1.1f, c + x + up * 1.1f, c + x + up * 1.8f, c - x + up * 1.8f);
                    Quad("yellow", c - x * .6f + up * 1.2f + f, c - x * .1f + up * 1.2f + f, c + x * .7f + up * 1.45f + f, c + x * .2f + up * 1.45f + f);
                    Quad("yellow", c + x * .2f + up * 1.45f + f, c + x * .7f + up * 1.45f + f, c - x * .1f + up * 1.7f + f, c - x * .6f + up * 1.7f + f);
                }
            }
        }
    }
}
