using System.Collections;
using UnityEngine;

namespace NammaYatra.Environment
{
    /// <summary>Places the separately exported Blender temple model at its georeferenced Sringeri destination; source geometry is aligned to the Copernicus terrain UTM frame.</summary>
    public sealed class SringeriTempleBlenderLoader : MonoBehaviour
    {
        private const double OriginLon = 75.067682d;
        private const double OriginLat = 13.490491d;
        private const double TerrainWest = 505343.66617225145d;
        private const double TerrainSouth = 1476633.7125381124d;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (FindFirstObjectByType<SringeriTempleBlenderLoader>()) return;
            new GameObject("Namma Yatra - Blender Sringeri temple integration")
                .AddComponent<SringeriTempleBlenderLoader>();
        }

        private IEnumerator Start()
        {
            float timeout = 30f;
            while (!Terrain.activeTerrain && timeout > 0f)
            {
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            if (!Terrain.activeTerrain)
            {
                Debug.LogWarning("[Namma Yatra Blender] Terrain not ready; temple model integration skipped.");
                yield break;
            }

            GameObject source = Resources.Load<GameObject>("Generated/Blender/NammaYatra_Sringeri_Temple");
            if (!source)
            {
                Debug.LogWarning("[Namma Yatra Blender] Sringeri temple OBJ missing from Resources; OSM landmark markers remain active.");
                yield break;
            }

            GameObject temple = Instantiate(source);
            temple.name = "Blender georeferenced Sringeri temple architectural study";
            var origin = ProjectUtm43(OriginLon, OriginLat);
            temple.transform.position = new Vector3(
                (float)(TerrainWest - origin.x), 0f,
                (float)(TerrainSouth - origin.y));
            // Blender OBJ export maps Blender northing to negative Unity Z; reflect Z to align with the route's UTM frame.
            temple.transform.localScale = new Vector3(1f, 1f, -1f);

            var renderers = temple.GetComponentsInChildren<MeshRenderer>(true);
            if (renderers.Length == 0)
            {
                Destroy(temple);
                Debug.LogError("[Namma Yatra Blender] Temple OBJ imported without renderable meshes.");
                yield break;
            }
            foreach (var renderer in renderers)
            {
                renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
            Debug.Log("[Namma Yatra Blender] Integrated georeferenced Sringeri temple model: " +
                renderers.Length + " renderers at the route destination.");
        }

        private static (double x, double y) ProjectUtm43(double lon, double lat)
        {
            const double a = 6378137d, e = .00669438d, k = .9996d;
            double p = lat * System.Math.PI / 180d;
            double l = lon * System.Math.PI / 180d;
            double l0 = 75d * System.Math.PI / 180d;
            double ep = e / (1d - e);
            double n = a / System.Math.Sqrt(1d - e * System.Math.Sin(p) * System.Math.Sin(p));
            double t = System.Math.Tan(p) * System.Math.Tan(p);
            double c = ep * System.Math.Cos(p) * System.Math.Cos(p);
            double aa = System.Math.Cos(p) * (l - l0);
            double mm = a * ((1d - e / 4d - 3d * e * e / 64d) * p
                - (3d * e / 8d + 3d * e * e / 32d) * System.Math.Sin(2d * p)
                + (15d * e * e / 256d) * System.Math.Sin(4d * p));
            double x = 500000d + k * n * (aa + (1d - t + c) * System.Math.Pow(aa, 3) / 6d
                + (5d - 18d * t + t * t + 72d * c - 58d * ep) * System.Math.Pow(aa, 5) / 120d);
            double y = k * (mm + n * System.Math.Tan(p) * (aa * aa / 2d
                + (5d - t + 9d * c + 4d * c * c) * System.Math.Pow(aa, 4) / 24d
                + (61d - 58d * t + t * t + 600d * c - 330d * ep) * System.Math.Pow(aa, 6) / 720d));
            return (x, y);
        }
    }
}