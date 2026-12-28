using System;
using System.Collections;
using System.Globalization;
using UnityEngine;

namespace NammaYatra.Environment
{
    /// <summary>
    /// Builds only source-tagged OSM roadside features. Default dimensions are explicitly
    /// visual placeholders where OSM does not publish a measured height/width.
    /// </summary>
    public sealed class OsmRoadsideFeatureRuntime : MonoBehaviour
    {
        [Serializable] private sealed class Root { public Feature[] features; }
        [Serializable] private sealed class Feature
        {
            public string osmId, kind, name, reference, highway, surface, shoulder, bridge;
            public string barrier, waterway, manMade, trafficSign, height;
            public float widthM, shoulderWidthM;
            public Point[] geometry;
        }
        [Serializable] private sealed class Point { public double[] coordinates; public double lon, lat; }

        private const double OriginLon=75.067682d, OriginLat=13.490491d;
        private Material steel, concrete, asphalt, drain, signMaterial;
        private Transform root;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => new GameObject("Namma Yatra - OSM roadside reconstruction")
            .AddComponent<OsmRoadsideFeatureRuntime>();

        private IEnumerator Start()
        {
            TextAsset asset=Resources.Load<TextAsset>("RouteData/route_osm_features");
            if (!asset) { Debug.LogWarning("[Namma Yatra OSM] Roadside extract not generated yet."); Destroy(gameObject); yield break; }
            Root data;
            try { data=JsonUtility.FromJson<Root>(asset.text); }
            catch(Exception e) { Debug.LogError("[Namma Yatra OSM] Invalid feature extract: "+e.Message); Destroy(gameObject); yield break; }
            if(data==null || data.features==null) { Debug.LogWarning("[Namma Yatra OSM] No source features in extract."); Destroy(gameObject); yield break; }

            // Wait briefly for the terrain loader; geometry remains tied to georeferenced OSM points.
            float wait=5f;
            while(!Terrain.activeTerrain && wait>0f) { wait-=Time.unscaledDeltaTime; yield return null; }
            root=new GameObject("OSM source-tagged roadside features").transform;
            root.SetParent(transform,false);
            steel=MakeMaterial(new Color(.34f,.38f,.40f),.72f);
            concrete=MakeMaterial(new Color(.43f,.43f,.40f),.28f);
            asphalt=MakeMaterial(new Color(.12f,.13f,.12f),.2f);
            drain=MakeMaterial(new Color(.035f,.05f,.045f),.05f);
            signMaterial=MakeMaterial(new Color(.88f,.84f,.68f),.15f);

            int built=0;
            foreach(Feature feature in data.features)
            {
                if(feature.geometry==null || feature.geometry.Length==0) continue;
                switch(feature.kind)
                {
                    case "guardrail": BuildGuardrail(feature); built++; break;
                    case "retaining_wall": BuildWall(feature); built++; break;
                    case "drainage": BuildDrain(feature); built++; break;
                    case "bridge": BuildBridge(feature); built++; break;
                    case "sign": BuildSign(feature); built++; break;
                    case "landmark": BuildLandmark(feature); built++; break;
                }
            }
            Debug.Log($"[Namma Yatra OSM] Built {built} roadside features from OSM-tagged geometry. Untagged dimensions use visual placeholders.");
        }

        private void BuildGuardrail(Feature f)
        {
            Vector3[] p=Positions(f); if(p.Length<2) return;
            // OSM identifies the exact guardrail section. Rail dimensions below are visual defaults,
            // replaced by source height/width tags if those are published.
            float height=Parse(f.height,.78f);
            for(int i=0;i<p.Length-1;i++)
            {
                AddBeam("OSM guardrail upper rail "+f.osmId,p[i]+Vector3.up*height,p[i+1]+Vector3.up*height,.055f,steel);
                AddBeam("OSM guardrail lower rail "+f.osmId,p[i]+Vector3.up*(height*.48f),p[i+1]+Vector3.up*(height*.48f),.045f,steel);
                int posts=Mathf.Max(1,Mathf.CeilToInt(Vector3.Distance(p[i],p[i+1])/3f));
                for(int j=0;j<posts;j++)
                {
                    Vector3 at=Vector3.Lerp(p[i],p[i+1],j/(float)posts);
                    AddBeam("OSM guardrail post "+f.osmId,at,at+Vector3.up*height,.07f,steel);
                }
            }
        }

        private void BuildWall(Feature f)
        {
            Vector3[] p=Positions(f); if(p.Length<2) return;
            float height=Parse(f.height,.85f);
            for(int i=0;i<p.Length-1;i++)
                AddBeam("OSM retaining wall "+f.osmId,p[i],p[i+1]+Vector3.up*height,.28f,concrete,height);
        }

        private void BuildDrain(Feature f)
        {
            Vector3[] p=Positions(f); if(p.Length<2) return;
            float width=f.widthM>0?Mathf.Clamp(f.widthM,.2f,3f):.45f;
            for(int i=0;i<p.Length-1;i++)
                AddBeam("OSM drainage "+f.osmId,p[i]-Vector3.up*.08f,p[i+1]-Vector3.up*.08f,width,drain,.12f);
        }

        private void BuildBridge(Feature f)
        {
            Vector3[] p=Positions(f); if(p.Length<2) return;
            float width=f.widthM>0?Mathf.Clamp(f.widthM,2.5f,12f):4.2f;
            for(int i=0;i<p.Length-1;i++)
            {
                Vector3 a=p[i]+Vector3.up*.22f,b=p[i+1]+Vector3.up*.22f;
                AddBeam("OSM mapped bridge deck "+f.osmId,a,b,width,asphalt,.24f);
            }
        }

        private void BuildSign(Feature f)
        {
            Vector3[] p=Positions(f); if(p.Length==0) return;
            Vector3 at=p[0];
            AddBeam("OSM traffic sign post "+f.osmId,at,at+Vector3.up*1.75f,.055f,steel);
            GameObject board=GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name="OSM traffic sign "+f.osmId; board.transform.SetParent(root,false);
            board.transform.position=at+Vector3.up*1.58f;
            board.transform.localScale=new Vector3(.62f,.42f,.045f);
            board.GetComponent<Renderer>().sharedMaterial=signMaterial;
            TextMesh text=new GameObject("OSM sign tag").AddComponent<TextMesh>();
            text.transform.SetParent(board.transform,false); text.transform.localPosition=new Vector3(0,0,-.53f);
            text.transform.localRotation=Quaternion.Euler(0,180,0);
            text.text=string.IsNullOrEmpty(f.trafficSign)?f.highway:f.trafficSign;
            text.fontSize=40; text.characterSize=.035f; text.anchor=TextAnchor.MiddleCenter;
            text.color=Color.black;
        }

        private void BuildLandmark(Feature f)
        {
            Vector3[] p=Positions(f); if(p.Length==0 || string.IsNullOrEmpty(f.name)) return;
            Vector3 at=Centroid(p)+Vector3.up*.15f;
            GameObject marker=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            marker.name="OSM landmark marker "+f.osmId; marker.transform.SetParent(root,false);
            marker.transform.position=at; marker.transform.localScale=new Vector3(.28f,.22f,.28f);
            marker.GetComponent<Renderer>().sharedMaterial=concrete;
            TextMesh label=new GameObject("OSM landmark label").AddComponent<TextMesh>();
            label.transform.SetParent(root,false); label.transform.position=at+Vector3.up*.8f;
            label.text=f.name; label.fontSize=48; label.characterSize=.055f;
            label.anchor=TextAnchor.MiddleCenter; label.alignment=TextAlignment.Center;
            label.color=new Color(.08f,.10f,.08f);
        }

        private Vector3[] Positions(Feature f)
        {
            var result=new Vector3[f.geometry.Length];
            for(int i=0;i<result.Length;i++)
            {
                Point q=f.geometry[i];
                double lon=q.lon,lat=q.lat;
                if(q.coordinates!=null && q.coordinates.Length>=2){lon=q.coordinates[0];lat=q.coordinates[1];}
                var projected=ProjectUtm43(lon,lat);
                var origin=ProjectUtm43(OriginLon,OriginLat);
                Vector3 world=new Vector3((float)(projected.x-origin.x),0,(float)(projected.y-origin.y));
                if(Terrain.activeTerrain)
                    world.y=Terrain.activeTerrain.transform.position.y+Terrain.activeTerrain.SampleHeight(world)+.025f;
                result[i]=world;
            }
            return result;
        }


        private static (double x,double y) ProjectUtm43(double lon,double lat)
        {
            const double a=6378137d,e=.00669438d,k=.9996d;
            double p=lat*Math.PI/180d,l=lon*Math.PI/180d,l0=75d*Math.PI/180d;
            double ep=e/(1-e),n=a/Math.Sqrt(1-e*Math.Sin(p)*Math.Sin(p));
            double t=Math.Tan(p)*Math.Tan(p),c=ep*Math.Cos(p)*Math.Cos(p),aa=Math.Cos(p)*(l-l0);
            double mm=a*((1-e/4-3*e*e/64)*p-(3*e/8+3*e*e/32)*Math.Sin(2*p)+(15*e*e/256)*Math.Sin(4*p));
            double x=500000+k*n*(aa+(1-t+c)*Math.Pow(aa,3)/6+(5-18*t+t*t+72*c-58*ep)*Math.Pow(aa,5)/120);
            double y=k*(mm+n*Math.Tan(p)*(aa*aa/2+(5-t+9*c+4*c*c)*Math.Pow(aa,4)/24+
                (61-58*t+t*t+600*c-330*ep)*Math.Pow(aa,6)/720));
            return(x,y);
        }

        private void AddBeam(string name,Vector3 a,Vector3 b,float width,Material material,float height=0f)
        {
            Vector3 delta=b-a; float length=delta.magnitude; if(length<.05f)return;
            GameObject beam=GameObject.CreatePrimitive(PrimitiveType.Cube);
            beam.name=name; beam.transform.SetParent(root,false);
            beam.transform.position=(a+b)*.5f;
            beam.transform.rotation=Quaternion.LookRotation(delta.normalized,Vector3.up);
            beam.transform.localScale=new Vector3(width,height>0?height:width,length);
            beam.GetComponent<Renderer>().sharedMaterial=material;
            Collider collider=beam.GetComponent<Collider>(); if(collider) Destroy(collider);
        }

        private static Vector3 Centroid(Vector3[] p)
        { Vector3 c=Vector3.zero; foreach(Vector3 v in p)c+=v; return c/Mathf.Max(1,p.Length); }

        private static float Parse(string value,float fallback)
        { return float.TryParse(value,NumberStyles.Float,CultureInfo.InvariantCulture,out float n)&&n>0?Mathf.Clamp(n,.15f,5f):fallback; }

        private static Material MakeMaterial(Color color,float smoothness)
        {
            Shader shader=Shader.Find("Standard");
            var m=new Material(shader); m.color=color; m.SetFloat("_Glossiness",smoothness); return m;
        }
    }
}
