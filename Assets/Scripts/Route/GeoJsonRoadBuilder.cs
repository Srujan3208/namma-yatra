using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using NammaYatra.Rendering;
using NammaYatra.Environment;

namespace NammaYatra.Route
{
    [RequireComponent(typeof(MeshFilter),typeof(MeshRenderer))]
    public sealed class GeoJsonRoadBuilder : MonoBehaviour
    {
        [SerializeField] private TextAsset geoJson;
        [SerializeField] private double originLongitude,originLatitude;
        [SerializeField,Min(2f)] private float roadWidthMetres=4.2f;
        [SerializeField] private bool addMeshCollider=true;
        [SerializeField] private float verticalOffset=.03f;
        [SerializeField] private Material roadMaterial;
        private double originUtmX, originUtmY;
        public bool IsBuilt { get; private set; }
        public Vector3 RouteStartPosition { get; private set; }
        public Vector3 RouteStartForward { get; private set; }

        [Serializable] private sealed class OSMRoot { public OSMFeature[] features; }
        [Serializable] private sealed class OSMFeature
        {
            public string kind,highway,lanes,shoulder;
            public float widthM,shoulderWidthM;
            public GeoPoint[] geometry;
        }
        [Serializable] private sealed class GeoPoint { public double lon,lat; }
        private struct WidthSegment
        {
            public Vector3 a,b;
            public float width,shoulder;
            public bool measuredWidth,measuredShoulder;
        }

        public void Configure(TextAsset source,double longitude,double latitude,float widthMetres)
        {
            geoJson=source; originLongitude=longitude; originLatitude=latitude;
            roadWidthMetres=Mathf.Max(2f,widthMetres);
            SetOriginUtm();
        }

        [ContextMenu("Build road from GeoJSON")]
        public void Build()
        {
            IsBuilt=false;
            SetOriginUtm();
            if(!geoJson){Debug.LogError("Assign a GeoJSON TextAsset first.",this);return;}
            List<Vector3> points=ReadPoints(geoJson.text);
            if(points.Count<2){Debug.LogError("Expected GeoJSON LineString features with at least two coordinates.",this);return;}

            float[] widths,shoulders;
            int measuredWidths,estimatedWidths,measuredShoulders,estimatedShoulders;
            BuildWidthProfiles(points,out widths,out shoulders,out measuredWidths,out estimatedWidths,
                out measuredShoulders,out estimatedShoulders);
            DensifyProfile(ref points,ref widths,ref shoulders,8f);
            RouteStartPosition=points[0];
            Vector3 direction=Vector3.ProjectOnPlane(points[1]-points[0],Vector3.up);
            RouteStartForward=direction.sqrMagnitude>.0001f?direction.normalized:Vector3.forward;
            Mesh mesh=CreateRibbon(points,widths);
            mesh.name="OSM Someshwara–Agumbe–Sringeri variable-width road mesh";
            GetComponent<MeshFilter>().sharedMesh=mesh;
            MeshRenderer mr=GetComponent<MeshRenderer>();
            if(roadMaterial)mr.sharedMaterial=roadMaterial;
            else if(!mr.sharedMaterial)mr.sharedMaterial=ProceduralRoadMaterialFactory.Create();
            BuildShoulders(points,widths,shoulders);
            RoadMarkingBuilder markings=GetComponent<RoadMarkingBuilder>();
            if(!markings)markings=gameObject.AddComponent<RoadMarkingBuilder>();
            markings.Build(points,widths);
            if(addMeshCollider)
            {
                MeshCollider collider=GetComponent<MeshCollider>();
                if(!collider)collider=gameObject.AddComponent<MeshCollider>();
                collider.sharedMesh=null;collider.sharedMesh=mesh;
            }
            IsBuilt=true;
            Debug.Log($"[Namma Yatra Route] Built {points.Count} road vertices; measured widths: {measuredWidths}, OSM-class width estimates: {estimatedWidths}, measured shoulder widths: {measuredShoulders}, tagged shoulder estimates: {estimatedShoulders}; unmatched sections retain {roadWidthMetres:F1}m fallback.",this);
        }

        private void BuildWidthProfiles(List<Vector3> points,out float[] widths,out float[] shoulders,
            out int measuredWidthCount,out int estimatedWidthCount,
            out int measuredShoulderCount,out int estimatedShoulderCount)
        {
            widths=new float[points.Count];shoulders=new float[points.Count];
            for(int i=0;i<widths.Length;i++)widths[i]=roadWidthMetres;
            measuredWidthCount=estimatedWidthCount=measuredShoulderCount=estimatedShoulderCount=0;

            TextAsset asset=Resources.Load<TextAsset>("RouteData/route_osm_features");
            if(!asset)return;
            OSMRoot root;
            try{root=JsonUtility.FromJson<OSMRoot>(asset.text);}
            catch(Exception e){Debug.LogWarning("[Namma Yatra Route] OSM width profile parse failed: "+e.Message);return;}
            if(root==null||root.features==null)return;

            var segments=new List<WidthSegment>();
            foreach(OSMFeature feature in root.features)
            {
                if(feature.kind!="road"||feature.geometry==null||feature.geometry.Length<2)continue;
                float width=feature.widthM>=2f&&feature.widthM<=20f
                    ? Mathf.Clamp(feature.widthM,2.5f,12f) : EstimateRoadWidth(feature.highway,feature.lanes);
                if(width<=0f)continue;

                bool measuredWidth=feature.widthM>=2f&&feature.widthM<=20f;
                bool measuredShoulder=feature.shoulderWidthM>.02f;
                float shoulder=measuredShoulder
                    ? Mathf.Clamp(feature.shoulderWidthM,0f,2f)
                    : string.Equals(feature.shoulder,"both",StringComparison.OrdinalIgnoreCase) ? .45f : 0f;

                for(int j=0;j<feature.geometry.Length-1;j++)
                {
                    Vector3 a=ToLocalPosition(feature.geometry[j].lon,feature.geometry[j].lat,0);
                    Vector3 b=ToLocalPosition(feature.geometry[j+1].lon,feature.geometry[j+1].lat,0);
                    segments.Add(new WidthSegment
                    {
                        a=a,b=b,width=width,shoulder=shoulder,
                        measuredWidth=measuredWidth,measuredShoulder=measuredShoulder
                    });
                }
            }
            if(segments.Count==0)return;

            for(int i=0;i<points.Count;i++)
            {
                float best=8f;WidthSegment selected=default;
                for(int j=0;j<segments.Count;j++)
                {
                    float d=DistanceToSegmentXZ(points[i],segments[j].a,segments[j].b);
                    if(d<best){best=d;selected=segments[j];}
                }
                if(best<8f)
                {
                    widths[i]=selected.width;
                    if(selected.measuredWidth)measuredWidthCount++;else estimatedWidthCount++;
                    if(selected.shoulder>0f)
                    {
                        shoulders[i]=selected.shoulder;
                        if(selected.measuredShoulder)measuredShoulderCount++;else estimatedShoulderCount++;
                    }
                }
            }

            // Smooth classification changes without erasing section-specific width transitions.
            float[] smoothed=(float[])widths.Clone();
            for(int i=1;i<widths.Length-1;i++)
            {
                smoothed[i]=widths[i]*.6f+(widths[i-1]+widths[i+1])*.2f;
                shoulders[i]=Mathf.Max(shoulders[i],Mathf.Min(shoulders[i-1],shoulders[i+1]));
            }
            widths=smoothed;
        }

        private static float EstimateRoadWidth(string highway,string lanes)
        {
            if(int.TryParse(lanes,NumberStyles.Integer,CultureInfo.InvariantCulture,out int laneCount) &&
               laneCount>0 && laneCount<=4)
                return laneCount==1?3.25f:laneCount==2?5.5f:laneCount==3?9f:12f;

            switch((highway??string.Empty).ToLowerInvariant())
            {
                case "trunk":
                case "primary": return 5.5f;
                case "secondary": return 5.0f;
                case "tertiary": return 4.5f;
                case "unclassified":
                case "residential": return 3.8f;
                case "service": return 3.2f;
                case "track": return 3.0f;
                default: return 0f; // footways, paths and unknown classes are not carriageways.
            }
        }

        private static void DensifyProfile(ref List<Vector3> points,ref float[] widths,
            ref float[] shoulders,float maxSpacing)
        {
            var densePoints=new List<Vector3>(points.Count*4);
            var denseWidths=new List<float>(points.Count*4);
            var denseShoulders=new List<float>(points.Count*4);
            for(int i=0;i<points.Count-1;i++)
            {
                float length=Vector3.Distance(points[i],points[i+1]);
                int steps=Mathf.Max(1,Mathf.CeilToInt(length/Mathf.Max(2f,maxSpacing)));
                for(int j=0;j<steps;j++)
                {
                    float t=j/(float)steps;
                    densePoints.Add(Vector3.Lerp(points[i],points[i+1],t));
                    denseWidths.Add(Mathf.Lerp(widths[i],widths[i+1],t));
                    denseShoulders.Add(Mathf.Lerp(shoulders[i],shoulders[i+1],t));
                }
            }
            int last=points.Count-1;
            densePoints.Add(points[last]);denseWidths.Add(widths[last]);denseShoulders.Add(shoulders[last]);
            points=densePoints;widths=denseWidths.ToArray();shoulders=denseShoulders.ToArray();
        }

        private void BuildShoulders(List<Vector3> points,float[] widths,float[] shoulders)
        {
            Transform old=transform.Find("OSM tagged shoulder strips (measured or class-estimated)");
            if(old)Destroy(old.gameObject);
            bool any=false;for(int i=0;i<shoulders.Length;i++)if(shoulders[i]>.02f){any=true;break;}
            if(!any)return;
            Mesh mesh=CreateShoulderRibbon(points,widths,shoulders);
            var go=new GameObject("OSM tagged shoulder strips (measured or class-estimated)");
            go.transform.SetParent(transform,false);
            go.AddComponent<MeshFilter>().sharedMesh=mesh;
            go.AddComponent<MeshCollider>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();
            Shader shader=Shader.Find("Standard");
            var material=new Material(shader){color=new Color(.20f,.19f,.16f)};
            material.SetFloat("_Glossiness",.12f);
            renderer.sharedMaterial=material;
        }

        private List<Vector3> ReadPoints(string json)
        {
            var result=new List<Vector3>();int searchFrom=0;
            while(searchFrom<json.Length)
            {
                int key=json.IndexOf("\"coordinates\"",searchFrom,StringComparison.Ordinal);
                if(key<0)break;
                int typeKey=json.LastIndexOf("\"type\"",key,StringComparison.Ordinal);
                if(typeKey>=0)
                {
                    int colon=json.IndexOf(':',typeKey);
                    int q1=colon>=0?json.IndexOf('"',colon+1):-1;
                    int q2=q1>=0?json.IndexOf('"',q1+1):-1;
                    if(q2>q1)
                    {
                        string type=json.Substring(q1+1,q2-q1-1);
                        if(type!="LineString"&&type!="MultiLineString"){searchFrom=key+13;continue;}
                    }
                }
                int start=json.IndexOf('[',key);if(start<0)break;
                int cursor=start;
                if(!ParseCoordinateArray(json,ref cursor,result)){searchFrom=start+1;continue;}
                searchFrom=cursor;
            }
            for(int i=result.Count-1;i>0;i--)if((result[i]-result[i-1]).sqrMagnitude<.0025f)result.RemoveAt(i);
            return result;
        }

        private bool ParseCoordinateArray(string json,ref int index,List<Vector3> output)
        {
            SkipWhitespace(json,ref index);if(index>=json.Length||json[index]!='[')return false;
            index++;SkipWhitespace(json,ref index);
            if(index<json.Length&&json[index]=='[')
            {
                while(index<json.Length)
                {
                    SkipWhitespace(json,ref index);if(index>=json.Length||json[index]==']')break;
                    if(json[index]==','){index++;continue;}
                    if(json[index]=='[')ParseCoordinateArray(json,ref index,output);else index++;
                }
                if(index<json.Length&&json[index]==']')index++;
                return true;
            }
            var values=new List<double>(4);
            while(index<json.Length)
            {
                SkipWhitespace(json,ref index);if(index>=json.Length||json[index]==']')break;
                int begin=index;while(index<json.Length&&json[index]!=','&&json[index]!=']')index++;
                string token=json.Substring(begin,index-begin).Trim();
                if(double.TryParse(token,NumberStyles.Float,CultureInfo.InvariantCulture,out double v))values.Add(v);
                SkipWhitespace(json,ref index);if(index<json.Length&&json[index]==',')index++;
            }
            if(index<json.Length&&json[index]==']')index++;
            if(values.Count>=2)
            {
                double elevation=values.Count>=3?values[2]:0;
                Vector3 p=ToLocalPosition(values[0],values[1],elevation);
                if(output.Count==0||(output[output.Count-1]-p).sqrMagnitude>=.0025f)output.Add(p);
            }
            return true;
        }

        private static void SkipWhitespace(string s,ref int i){while(i<s.Length&&char.IsWhiteSpace(s[i]))i++;}

        private Vector3 ToLocalPosition(double lon,double lat,double elevation)
        {
            var projected=ProjectUtm43(lon,lat);
            float x=(float)(projected.x-originUtmX), z=(float)(projected.y-originUtmY);
            float y=(float)elevation+verticalOffset;
            if(CopernicusTerrainRuntime.IsReady)
            {
                Vector3 world=transform.TransformPoint(new Vector3(x,0f,z));
                y=CopernicusTerrainRuntime.SampleWorldHeight(world)-transform.position.y+verticalOffset;
            }
            return new Vector3(x,y,z);
        }

        private void SetOriginUtm()
        {
            var origin=ProjectUtm43(originLongitude,originLatitude);
            originUtmX=origin.x;originUtmY=origin.y;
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
            return (x,y);
        }

        private static float DistanceToSegmentXZ(Vector3 p,Vector3 a,Vector3 b)
        {
            Vector2 pp=new Vector2(p.x,p.z),aa=new Vector2(a.x,a.z),bb=new Vector2(b.x,b.z);
            Vector2 ab=bb-aa;float t=ab.sqrMagnitude>.0001f?Mathf.Clamp01(Vector2.Dot(pp-aa,ab)/ab.sqrMagnitude):0;
            return Vector2.Distance(pp,aa+ab*t);
        }

        private static Vector3[] Frame(List<Vector3> points,int i,out Vector3 side)
        {
            Vector3 tangent=i==0?points[1]-points[0]:i==points.Count-1?points[i]-points[i-1]:points[i+1]-points[i-1];
            tangent.y=0;if(tangent.sqrMagnitude<.0001f)tangent=Vector3.forward;
            side=Vector3.Cross(Vector3.up,tangent.normalized);return new[]{tangent,side};
        }

        private static Mesh CreateRibbon(List<Vector3> points,float[] widths)
        {
            int n=points.Count;
            var vertices=new Vector3[n*3];
            var uv=new Vector2[n*3];
            var triangles=new int[(n-1)*12];
            float distance=0f;
            for(int i=0;i<n;i++)
            {
                Frame(points,i,out Vector3 side);
                float half=widths[i]*.5f;
                // A subtle centre crown sheds water towards both road edges.
                vertices[i*3]=points[i]-side*half+Vector3.down*.025f;
                vertices[i*3+1]=points[i]+Vector3.up*.04f;
                vertices[i*3+2]=points[i]+side*half+Vector3.down*.025f;
                if(i>0)distance+=Vector3.Distance(points[i-1],points[i]);
                uv[i*3]=new Vector2(0,distance/8f);
                uv[i*3+1]=new Vector2(.5f,distance/8f);
                uv[i*3+2]=new Vector2(1,distance/8f);
                if(i<n-1)
                {
                    int t=i*12,v=i*3;
                    triangles[t]=v;triangles[t+1]=v+3;triangles[t+2]=v+1;
                    triangles[t+3]=v+1;triangles[t+4]=v+3;triangles[t+5]=v+4;
                    triangles[t+6]=v+1;triangles[t+6+1]=v+4;triangles[t+6+2]=v+2;
                    triangles[t+9]=v+2;triangles[t+10]=v+4;triangles[t+11]=v+5;
                }
            }
            var mesh=new Mesh{indexFormat=n*3>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};
            mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;
            mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }

        private static Mesh CreateShoulderRibbon(List<Vector3> points,float[] widths,float[] shoulder)
        {
            int n=points.Count;var vertices=new Vector3[n*4];var triangles=new int[(n-1)*12];var uv=new Vector2[n*4];
            for(int i=0;i<n;i++)
            {
                Frame(points,i,out Vector3 side);float half=widths[i]*.5f,extra=shoulder[i];
                vertices[i*4]=points[i]-side*(half+extra)+Vector3.down*.10f;
                vertices[i*4+1]=points[i]-side*half+Vector3.down*.025f;
                vertices[i*4+2]=points[i]+side*half+Vector3.down*.025f;
                vertices[i*4+3]=points[i]+side*(half+extra)+Vector3.down*.10f;
                uv[i*4]=new Vector2(0,i);uv[i*4+1]=new Vector2(1,i);uv[i*4+2]=new Vector2(0,i);uv[i*4+3]=new Vector2(1,i);
                if(i<n-1)
                {
                    int t=i*12,v=i*4;
                    triangles[t]=v;triangles[t+1]=v+4;triangles[t+2]=v+1;
                    triangles[t+3]=v+1;triangles[t+4]=v+4;triangles[t+5]=v+5;
                    triangles[t+6]=v+2;triangles[t+7]=v+6;triangles[t+8]=v+3;
                    triangles[t+9]=v+3;triangles[t+10]=v+6;triangles[t+11]=v+7;
                }
            }
            var mesh=new Mesh{indexFormat=n*4>65535?UnityEngine.Rendering.IndexFormat.UInt32:UnityEngine.Rendering.IndexFormat.UInt16};
            mesh.vertices=vertices;mesh.uv=uv;mesh.triangles=triangles;mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;
        }
    }
}
