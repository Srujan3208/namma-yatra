using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NammaYatra.Traffic
{
    /// <summary>Lightweight route-following traffic with lane discipline, speed variation and brake lights.</summary>
    public sealed class RouteTrafficDirector : MonoBehaviour
    {
        [SerializeField] private int vehicleCount=7;
        private readonly List<Vector3> centreline=new List<Vector3>();
        private Transform player;
        private const string RoadName="REAL ROUTE - OSM Someshwara to Agumbe to Sringeri";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if(!FindFirstObjectByType<RouteTrafficDirector>())
                new GameObject("Namma Yatra - Route traffic director").AddComponent<RouteTrafficDirector>();
        }

        private IEnumerator Start()
        {
            float timeout=20f;GameObject road=null;
            while(timeout>0f)
            {
                road=GameObject.Find(RoadName);
                GameObject r=GameObject.Find("Indian Auto Rickshaw - physics prototype");
                if(road&&road.GetComponent<MeshFilter>()?.sharedMesh&&r){player=r.transform;break;}
                timeout-=Time.unscaledDeltaTime;yield return null;
            }
            if(!road||!player){Debug.LogWarning("[Namma Yatra Traffic] Route/player not ready; traffic not spawned.");yield break;}
            Mesh mesh=road.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] v=mesh.vertices;
            // The route ribbon stores left/centre/right vertices for each control point.
            for(int i=1;i<v.Length;i+=3) centreline.Add(road.transform.TransformPoint(v[i]));
            if(centreline.Count<40){Debug.LogWarning("[Namma Yatra Traffic] Route centreline is too short.");yield break;}
            SpawnTraffic();
            Debug.Log($"[Namma Yatra Traffic] Spawned {vehicleCount} route-following traffic vehicles with lane offsets and brake-light logic.");
        }

        private void SpawnTraffic()
        {
            // Distribute traffic across the full 36 km corridor. The previous fixed offsets
            // placed every actor within roughly the first two kilometres, leaving the rest
            // of the route empty.
            int safeCount = Mathf.Max(1, vehicleCount);
            for(int i=0;i<safeCount;i++)
            {
                float fraction = (i + 1f) / (safeCount + 1f);
                int index = Mathf.Clamp(Mathf.RoundToInt(fraction * (centreline.Count - 1)),
                    10, centreline.Count - 12);
                bool opposite=i%3==2;
                // India uses left-hand traffic: each vehicle stays to its left relative to its travel direction.
                float lane=-.82f;
                var go=CreateVehicle(i,opposite,index);
                go.transform.position=centreline[index]+SideAt(index)*(opposite?.82f:-.82f)+Vector3.up*.35f;
                go.AddComponent<RouteTrafficVehicle>().Configure(centreline,index,lane,opposite,player);
            }
        }

        private Vector3 SideAt(int index)
        {
            Vector3 tangent=(centreline[Mathf.Min(index+1,centreline.Count-1)]-
                centreline[Mathf.Max(0,index-1)]).normalized;
            return Vector3.Cross(Vector3.up,tangent).normalized;
        }

        private GameObject CreateVehicle(int index,bool opposite,int routeIndex)
        {
            bool bus=index%5==4, bike=index%5==3, truck=index%5==2;
            string type=bus?"KSRTC-style bus (generic)":truck?"Goods truck (generic)":bike?"Motorcycle (generic)":"Indian passenger car (generic)";
            var root=new GameObject("Traffic "+type+" "+(index+1));
            root.transform.SetParent(transform,false);
            float length=bus?8.2f:truck?6.2f:bike?1.9f:4.1f;
            float width=bus?2.35f:truck?2.15f:bike?.72f:1.75f;
            float height=bus?3.05f:truck?2.7f:bike?1.25f:1.55f;
            Color paint=bus?new Color(.72f,.12f,.08f):truck?new Color(.78f,.48f,.12f):
                bike?new Color(.07f,.08f,.09f):new Color(.12f,.27f,.55f);
            AddBox(root.transform,"Chassis",new Vector3(0,height*.38f,0),new Vector3(width*.92f,height*.35f,length*.9f),new Color(.12f,.13f,.14f));
            AddBox(root.transform,bus?"Bus body":truck?"Cargo body":bike?"Motorcycle body":"Car body",
                new Vector3(0,height*.68f,-.03f),new Vector3(width,height*.58f,length*.72f),paint);
            AddBox(root.transform,"Front windscreen",new Vector3(0,height*.72f,length*.34f),
                new Vector3(width*.78f,height*.3f,.025f),new Color(.13f,.22f,.26f));
            AddBox(root.transform,"Rear window",new Vector3(0,height*.72f,-length*.38f),
                new Vector3(width*.72f,height*.26f,.025f),new Color(.13f,.22f,.26f));
            for(int side=-1;side<=1;side+=2)
            {
                AddBox(root.transform,"Side window",new Vector3(side*width*.49f,height*.72f,0),
                    new Vector3(.025f,height*.24f,length*.38f),new Color(.12f,.2f,.24f));
                AddBox(root.transform,"Headlamp",new Vector3(side*width*.32f,height*.49f,length*.46f),
                    new Vector3(width*.15f,.12f,.035f),new Color(.95f,.91f,.72f));
                AddBox(root.transform,"Tail lamp",new Vector3(side*width*.36f,height*.46f,-length*.46f),
                    new Vector3(width*.13f,.16f,.04f),new Color(.7f,.025f,.02f));
            }
            if(!bike)
            {
                int axles=bus||truck?3:2;
                for(int axle=0;axle<axles;axle++)
                {
                    float z=(axle-(axles-1)*.5f)*length*.32f;
                    for(int side=-1;side<=1;side+=2)
                    {
                        var wheel=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                        wheel.name="Rubber tyre";wheel.transform.SetParent(root.transform,false);
                        wheel.transform.localPosition=new Vector3(side*(width*.5f+.025f),height*.2f,z);
                        wheel.transform.localRotation=Quaternion.Euler(0,0,90);
                        wheel.transform.localScale=new Vector3(height*.32f,.12f,height*.32f);
                        wheel.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.025f,.025f,.025f));
                        Object.Destroy(wheel.GetComponent<Collider>());
                    }
                }
            }
            var body=root.AddComponent<Rigidbody>();body.isKinematic=true;
            var box=root.AddComponent<BoxCollider>();box.center=new Vector3(0,height*.5f,0);box.size=new Vector3(width,height,length);
            root.transform.rotation=Quaternion.LookRotation(opposite?-ForwardAt(routeIndex):ForwardAt(routeIndex),Vector3.up);
            return root;
        }

        private Vector3 ForwardAt(int i)=>(centreline[Mathf.Min(i+1,centreline.Count-1)]-centreline[Mathf.Max(0,i-1)]).normalized;
        private static void AddBox(Transform p,string name,Vector3 pos,Vector3 size,Color color)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(p,false);
            go.transform.localPosition=pos;go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=Mat(color);
            Object.Destroy(go.GetComponent<Collider>());
        }
        private static Material Mat(Color c){var s=Shader.Find("Standard");return new Material(s){color=c};}
    }

    public sealed class RouteTrafficVehicle : MonoBehaviour
    {
        private List<Vector3> path;private int index;private float lane;private bool opposite;private Transform player;
        private float speed;private Renderer[] brakeLights;private float indicatorTimer;
        public void Configure(List<Vector3> points,int start,float offset,bool reverse,Transform target)
        {path=points;index=start;lane=offset;opposite=reverse;player=target;speed=Random.Range(7f,13f);}
        private void Update()
        {
            if(path==null||path.Count<2)return;
            int next=Mathf.Clamp(index+(opposite?-1:1),0,path.Count-1);
            Vector3 tangent=(path[next]-path[index]).normalized;
            Vector3 side=Vector3.Cross(Vector3.up,tangent).normalized;
            Vector3 target=path[index]+side*lane;
            Vector3 delta=target-transform.position;delta.y=0;
            float desired=speed;
            if(player)
            {
                float distance=Vector3.Distance(transform.position,player.position);
                if(distance<13f)desired=Mathf.Min(desired,Mathf.Lerp(0f,speed,Mathf.Clamp01((distance-4f)/9f)));
            }
            // Forward collision sensing makes traffic brake for a vehicle or the player in its lane.
            if(Physics.SphereCast(transform.position+Vector3.up*.55f,.48f,transform.forward,
                out RaycastHit obstacle,10f,~0,QueryTriggerInteraction.Ignore))
            {
                RouteTrafficVehicle other=obstacle.collider.GetComponentInParent<RouteTrafficVehicle>();
                bool isPlayer=player && obstacle.collider.transform.IsChildOf(player);
                if((other && other!=this)||isPlayer)
                    desired=Mathf.Min(desired,Mathf.Lerp(0f,speed,Mathf.Clamp01((obstacle.distance-2f)/8f)));
            }
            transform.position+=delta.normalized*desired*Time.deltaTime;
            if(delta.magnitude<1.4f)index=next;
            if(delta.sqrMagnitude>.02f)
                transform.rotation=Quaternion.Slerp(transform.rotation,Quaternion.LookRotation(delta.normalized,Vector3.up),Time.deltaTime*3.5f);
            if(brakeLights==null)
            {
                var found=new List<Renderer>();
                foreach(var r in GetComponentsInChildren<Renderer>())
                    if(r.gameObject.name=="Tail lamp")found.Add(r);
                brakeLights=found.ToArray();
            }
            bool braking=desired<speed*.75f;
            foreach(var r in brakeLights)if(r)r.material.color=braking?Color.red:new Color(.7f,.025f,.02f);
        }
    }
}