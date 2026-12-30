using System;
using UnityEngine;

namespace NammaYatra.Environment
{
    /// <summary>Loads broad landscape relief from the generated Copernicus GLO-30 heightmap.</summary>
    public sealed class CopernicusTerrainRuntime : MonoBehaviour
    {
        [Serializable] private sealed class Metadata
        {
            public int width,height;
            public float west_utm_m,south_utm_m,east_utm_m,north_utm_m;
            public float min_elevation_m,max_elevation_m;
            public string source_type;
        }
        private const double OriginLon=75.067682d,OriginLat=13.490491d;
        private static Terrain activeTerrain;
        public static bool IsReady => activeTerrain != null;
        public static float SampleWorldHeight(Vector3 worldPosition)
        {
            if (!activeTerrain) return worldPosition.y;
            return activeTerrain.SampleHeight(worldPosition) + activeTerrain.transform.position.y;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()=>new GameObject("Namma Yatra - Copernicus terrain").AddComponent<CopernicusTerrainRuntime>();

        private void Start()
        {
            TextAsset raw=Resources.Load<TextAsset>("RouteData/copernicus_route_terrain_1025");
            TextAsset json=Resources.Load<TextAsset>("RouteData/copernicus_route_terrain");
            if(!raw||!json){Debug.LogWarning("[Namma Yatra Terrain] Copernicus heightmap not generated. Run the GitHub Actions terrain workflow.");Destroy(gameObject);return;}
            Metadata m;
            try{m=JsonUtility.FromJson<Metadata>(json.text);}
            catch(Exception e){Debug.LogError("[Namma Yatra Terrain] Metadata parse failed: "+e.Message);Destroy(gameObject);return;}
            if(m.width!=1025||m.height!=1025||raw.bytes.Length!=1025*1025*2)
            {Debug.LogError("[Namma Yatra Terrain] Invalid heightmap dimensions/bytes.");Destroy(gameObject);return;}
            var heights=new float[m.height,m.width];byte[] bytes=raw.bytes;
            for(int z=0;z<m.height;z++)for(int x=0;x<m.width;x++)
            {int i=(z*m.width+x)*2;ushort v=(ushort)(bytes[i]|(bytes[i+1]<<8));heights[z,x]=v/65535f;}
            var data=new TerrainData{heightmapResolution=m.width,
              size=new Vector3(m.east_utm_m-m.west_utm_m,m.max_elevation_m-m.min_elevation_m,m.north_utm_m-m.south_utm_m)};
            data.SetHeights(0,0,heights);data.baseMapResolution=1024;data.SetDetailResolution(1024,16);
            BuildProceduralTerrainLayers(data);
            GameObject go=Terrain.CreateTerrainGameObject(data);go.name="Copernicus GLO-30 - Western Ghats landscape";
            go.transform.SetParent(transform,false);
            go.transform.position=new Vector3((float)(m.west_utm_m-UtmX(OriginLon,OriginLat)),m.min_elevation_m,
              (float)(m.south_utm_m-UtmY(OriginLon,OriginLat)));
            Terrain terrain=go.GetComponent<Terrain>();terrain.drawInstanced=true;terrain.heightmapPixelError=8f;terrain.basemapDistance=1500f;
            activeTerrain=terrain;
            var builders=FindObjectsByType<NammaYatra.Route.GeoJsonRoadBuilder>(FindObjectsSortMode.None);
            foreach(var builder in builders) builder.Build();
            Debug.Log($"[Namma Yatra Terrain] Loaded {m.width}x{m.height} Copernicus GLO-30 ({m.source_type}).");
        }

        private static void BuildProceduralTerrainLayers(TerrainData data)
        {
            Texture2D grass=CreateTerrainTexture(new Color(.17f,.25f,.11f),new Color(.31f,.34f,.18f),.075f);
            Texture2D soil=CreateTerrainTexture(new Color(.22f,.16f,.10f),new Color(.39f,.29f,.18f),.055f);
            Texture2D rock=CreateTerrainTexture(new Color(.25f,.25f,.23f),new Color(.48f,.45f,.39f),.09f);
            TerrainLayer grassLayer=CreateLayer(grass,18f);
            TerrainLayer soilLayer=CreateLayer(soil,14f);
            TerrainLayer rockLayer=CreateLayer(rock,22f);
            data.terrainLayers=new[]{grassLayer,soilLayer,rockLayer};
            const int resolution=256;
            data.alphamapResolution=resolution;
            var maps=new float[resolution,resolution,3];
            for(int y=0;y<resolution;y++)
            for(int x=0;x<resolution;x++)
            {
                float u=x/(float)(resolution-1),v=y/(float)(resolution-1);
                Vector3 normal=data.GetInterpolatedNormal(u,v);
                float slope=1f-Mathf.Clamp01(normal.y);
                float altitude=data.GetInterpolatedHeight(u,v)/Mathf.Max(1f,data.size.y);
                float rockWeight=Mathf.Clamp01(Mathf.InverseLerp(.20f,.62f,slope)*.92f+
                    Mathf.InverseLerp(.72f,.96f,altitude)*.18f);
                float soilWeight=Mathf.Clamp01((1f-rockWeight)*(.16f+Mathf.InverseLerp(.32f,.78f,altitude)*.16f));
                float grassWeight=Mathf.Max(.02f,1f-rockWeight-soilWeight);
                float total=grassWeight+soilWeight+rockWeight;
                maps[y,x,0]=grassWeight/total;
                maps[y,x,1]=soilWeight/total;
                maps[y,x,2]=rockWeight/total;
            }
            data.SetAlphamaps(0,0,maps);
        }

        private static TerrainLayer CreateLayer(Texture2D texture,float tileMetres)
        {
            var layer=new TerrainLayer();
            layer.diffuseTexture=texture;
            layer.tileSize=new Vector2(tileMetres,tileMetres);
            layer.tileOffset=Vector2.zero;
            return layer;
        }

        private static Texture2D CreateTerrainTexture(Color dark,Color light,float scale)
        {
            const int size=256;
            var texture=new Texture2D(size,size,TextureFormat.RGB24,true)
            {name="NammaYatra procedural terrain layer",wrapMode=TextureWrapMode.Repeat,filterMode=FilterMode.Bilinear};
            var pixels=new Color[size*size];
            for(int y=0;y<size;y++)
            for(int x=0;x<size;x++)
            {
                float n=Mathf.PerlinNoise(x*scale,y*scale)*.62f+
                    Mathf.PerlinNoise(x*scale*.23f+19.1f,y*scale*.23f+7.7f)*.38f;
                pixels[y*size+x]=Color.Lerp(dark,light,n);
            }
            texture.SetPixels(pixels);texture.Apply(true,true);
            return texture;
        }

        private static double UtmX(double lon,double lat)=>Utm(lon,lat).x;
        private static double UtmY(double lon,double lat)=>Utm(lon,lat).y;
        private static (double x,double y) Utm(double lon,double lat)
        {
            const double a=6378137d,e=.00669438d,k=.9996d;
            double p=lat*Math.PI/180d,l=lon*Math.PI/180d,l0=75d*Math.PI/180d;
            double ep=e/(1-e),n=a/Math.Sqrt(1-e*Math.Sin(p)*Math.Sin(p));
            double t=Math.Tan(p)*Math.Tan(p),c=ep*Math.Cos(p)*Math.Cos(p),aa=Math.Cos(p)*(l-l0);
            double mm=a*((1-e/4-3*e*e/64)*p-(3*e/8+3*e*e/32)*Math.Sin(2*p)+(15*e*e/256)*Math.Sin(4*p));
            double x=500000+k*n*(aa+(1-t+c)*Math.Pow(aa,3)/6+(5-18*t+t*t+72*c-58*ep)*Math.Pow(aa,5)/120);
            double y=k*(mm+n*Math.Tan(p)*(aa*aa/2+(5-t+9*c+4*c*c)*Math.Pow(aa,4)/24+(61-58*t+t*t+600*c-330*ep)*Math.Pow(aa,6)/720));
            return(x,y);
        }
    }
}
