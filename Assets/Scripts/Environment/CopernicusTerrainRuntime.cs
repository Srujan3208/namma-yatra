using System;
using UnityEngine;

namespace NammaYatra.Environment
{
    /// <summary>Loads broad landscape relief from the generated Copernicus GLO-30 heightmap.</summary>
    public sealed class CopernicusTerrainRuntime : MonoBehaviour
    {
        [Serializable] private sealed class Metadata
        {
            public int width, height;
            public float west_utm_m, south_utm_m, east_utm_m, north_utm_m;
            public float min_elevation_m, max_elevation_m;
            public string source_type;
        }

        private const double OriginLon = 75.067682d, OriginLat = 13.490491d;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => new GameObject("Namma Yatra - Copernicus terrain")
            .AddComponent<CopernicusTerrainRuntime>();

        private void Start()
        {
            TextAsset raw = Resources.Load<TextAsset>("RouteData/copernicus_route_terrain_513");
            TextAsset json = Resources.Load<TextAsset>("RouteData/copernicus_route_terrain");
            if (!raw || !json)
            {
                Debug.LogWarning("[Namma Yatra Terrain] Copernicus heightmap not generated. Run the GitHub Actions terrain workflow.");
                Destroy(gameObject); return;
            }
            Metadata m;
            try { m = JsonUtility.FromJson<Metadata>(json.text); }
            catch (Exception e) { Debug.LogError("[Namma Yatra Terrain] Metadata parse failed: " + e.Message); Destroy(gameObject); return; }
            if (m.width != 513 || m.height != 513 || raw.bytes.Length != 513 * 513 * 2)
            { Debug.LogError("[Namma Yatra Terrain] Invalid heightmap dimensions/bytes."); Destroy(gameObject); return; }

            var heights = new float[m.height, m.width];
            byte[] bytes = raw.bytes;
            for (int z=0; z<m.height; z++)
            for (int x=0; x<m.width; x++)
            {
                int i=(z*m.width+x)*2;
                ushort v=(ushort)(bytes[i] | (bytes[i+1]<<8));
                heights[z,x]=v/65535f;
            }
            var data = new TerrainData
            {
                heightmapResolution=m.width,
                size=new Vector3(m.east_utm_m-m.west_utm_m,
                    m.max_elevation_m-m.min_elevation_m,
                    m.north_utm_m-m.south_utm_m)
            };
            data.SetHeights(0,0,heights);
            data.baseMapResolution=512;
            data.SetDetailResolution(512,16);
            GameObject go=Terrain.CreateTerrainGameObject(data);
            go.name="Copernicus GLO-30 - Western Ghats landscape";
            go.transform.SetParent(transform,false);
            go.transform.position=new Vector3(
                (float)(m.west_utm_m-UtmX(OriginLon,OriginLat)), m.min_elevation_m,
                (float)(m.south_utm_m-UtmY(OriginLon,OriginLat)));
            Terrain terrain=go.GetComponent<Terrain>();
            terrain.drawInstanced=true; terrain.heightmapPixelError=8f;
            terrain.basemapDistance=1500f;
            Debug.Log($"[Namma Yatra Terrain] Loaded {m.width}x{m.height} Copernicus GLO-30 ({m.source_type}).");
        }

        // WGS84 to UTM zone 43N, used only to place the heightmap in the road builder's local frame.
        private static double UtmX(double lon,double lat) => Utm(lon,lat).x;
        private static double UtmY(double lon,double lat) => Utm(lon,lat).y;
        private static (double x,double y) Utm(double lon,double lat)
        {
            const double a=6378137d,e=0.00669438d,k=0.9996d;
            double p=lat*Math.PI/180d,l=lon*Math.PI/180d,l0=75d*Math.PI/180d;
            double ep=e/(1-e),n=a/Math.Sqrt(1-e*Math.Sin(p)*Math.Sin(p));
            double t=Math.Tan(p)*Math.Tan(p),c=ep*Math.Cos(p)*Math.Cos(p),aa=Math.Cos(p)*(l-l0);
            double mm=a*((1-e/4-3*e*e/64)*p-(3*e/8+3*e*e/32)*Math.Sin(2*p)+(15*e*e/256)*Math.Sin(4*p));
            double x=500000+k*n*(aa+(1-t+c)*Math.Pow(aa,3)/6+(5-18*t+t*t+72*c-58*ep)*Math.Pow(aa,5)/120);
            double y=k*(mm+n*Math.Tan(p)*(aa*aa/2+(5-t+9*c+4*c*c)*Math.Pow(aa,4)/24+(61-58*t+t*t+600*c-330*ep)*Math.Pow(aa,6)/720));
            return (x,y);
        }
    }
}
