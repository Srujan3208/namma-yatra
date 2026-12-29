using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NammaYatra.Traffic
{
    /// <summary>
    /// Route-following Indian left-hand traffic. Vehicles are low-cost, detailed procedural
    /// meshes so the complete route can be populated without importing heavyweight models.
    /// Dimensions are visual class approximations, not homologated vehicle specifications.
    /// </summary>
    public sealed class RouteTrafficDirector : MonoBehaviour
    {
        [SerializeField, Range(5, 18)] private int vehicleCount = 7;
        private readonly List<Vector3> centreline = new List<Vector3>();
        private Transform player;
        private const string RoadName = "REAL ROUTE - OSM Someshwara to Agumbe to Sringeri";

        private static Material dark, glass, rubber, alloy, chrome, lampWarm, lampRed, lampAmber;
        private static readonly Color[] CarPaint =
        {
            new Color(.12f,.27f,.48f), new Color(.72f,.72f,.66f),
            new Color(.12f,.32f,.22f), new Color(.55f,.12f,.08f)
        };

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (!FindFirstObjectByType<RouteTrafficDirector>())
                new GameObject("Namma Yatra - Route traffic director").AddComponent<RouteTrafficDirector>();
        }

        private IEnumerator Start()
        {
            float timeout = 20f;
            GameObject road = null;
            while (timeout > 0f)
            {
                road = GameObject.Find(RoadName);
                GameObject rickshaw = GameObject.Find("Indian Auto Rickshaw - physics prototype");
                if (road && road.GetComponent<MeshFilter>()?.sharedMesh && rickshaw)
                { player = rickshaw.transform; break; }
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            if (!road || !player)
            { Debug.LogWarning("[Namma Yatra Traffic] Route/player not ready; traffic not spawned."); yield break; }

            Vector3[] vertices = road.GetComponent<MeshFilter>().sharedMesh.vertices;
            for (int i = 1; i < vertices.Length; i += 3)
                centreline.Add(road.transform.TransformPoint(vertices[i]));
            if (centreline.Count < 40)
            { Debug.LogWarning("[Namma Yatra Traffic] Route centreline is too short."); yield break; }

            EnsureMaterials();
            SpawnTraffic();
            Debug.Log($"[Namma Yatra Traffic] Spawned {vehicleCount} detailed route-following vehicles across the full route.");
        }

        private static void EnsureMaterials()
        {
            if (dark) return;
            Shader shader = Shader.Find("Standard");
            if (!shader) shader = Shader.Find("Diffuse");
            dark = Make(shader, new Color(.075f,.085f,.09f), .25f);
            glass = Make(shader, new Color(.055f,.12f,.15f), .72f);
            rubber = Make(shader, new Color(.018f,.02f,.022f), .08f);
            alloy = Make(shader, new Color(.43f,.46f,.48f), .68f);
            chrome = Make(shader, new Color(.68f,.70f,.69f), .82f);
            lampWarm = Make(shader, new Color(1f,.83f,.48f), .5f, true);
            lampRed = Make(shader, new Color(.62f,.018f,.012f), .35f, true);
            lampAmber = Make(shader, new Color(1f,.32f,.015f), .35f, true);
        }

        private void SpawnTraffic()
        {
            int count = Mathf.Clamp(vehicleCount, 5, 18);
            for (int i = 0; i < count; i++)
            {
                float fraction = (i + 1f) / (count + 1f);
                int index = Mathf.Clamp(Mathf.RoundToInt(fraction * (centreline.Count - 1)), 10, centreline.Count - 12);
                bool opposite = i % 3 == 2;
                var go = CreateVehicle(i, opposite, index);
                go.transform.position = centreline[index] + SideAt(index) * (opposite ? .82f : -.82f) + Vector3.up * .35f;
                go.AddComponent<RouteTrafficVehicle>().Configure(centreline, index, -.82f, opposite, player);
            }
        }

        private Vector3 SideAt(int index)
        {
            Vector3 tangent = (centreline[Mathf.Min(index + 1, centreline.Count - 1)] -
                centreline[Mathf.Max(0, index - 1)]).normalized;
            return Vector3.Cross(Vector3.up, tangent).normalized;
        }

        private GameObject CreateVehicle(int index, bool opposite, int routeIndex)
        {
            bool bus = index % 7 == 5;
            bool truck = !bus && index % 7 == 3;
            bool bike = !bus && !truck && index % 7 == 1;
            string kind = bus ? "KSRTC-style coach" : truck ? "Goods lorry" :
                bike ? "Indian motorcycle" : "Passenger car";
            float length = bus ? 8.4f : truck ? 6.5f : bike ? 2.05f : 4.15f;
            float width = bus ? 2.42f : truck ? 2.18f : bike ? .78f : 1.78f;
            float height = bus ? 3.12f : truck ? 2.72f : bike ? 1.32f : 1.53f;
            Color paintColor = bus ? new Color(.70f,.12f,.075f) :
                truck ? new Color(.76f,.48f,.13f) :
                bike ? new Color(.07f,.075f,.08f) : CarPaint[index % CarPaint.Length];
            Material paint = Make(Shader.Find("Standard") ?? Shader.Find("Diffuse"), paintColor, .48f);

            var root = new GameObject("Traffic " + kind + " " + (index + 1));
            root.transform.SetParent(transform, false);
            if (bike) BuildMotorcycle(root.transform, width, height, length, paint);
            else if (bus) BuildBus(root.transform, width, height, length, paint);
            else if (truck) BuildTruck(root.transform, width, height, length, paint);
            else BuildCar(root.transform, width, height, length, paint);

            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            var box = root.AddComponent<BoxCollider>();
            box.center = new Vector3(0, height * .5f, 0);
            box.size = new Vector3(width, height, length);
            root.transform.rotation = Quaternion.LookRotation(opposite ? -ForwardAt(routeIndex) : ForwardAt(routeIndex), Vector3.up);
            return root;
        }

        private static void BuildCar(Transform root, float w, float h, float l, Material paint)
        {
            Box(root,"Unibody chassis",new Vector3(0,h*.31f,0),new Vector3(w*.94f,h*.30f,l*.94f),dark);
            Box(root,"Painted passenger cabin",new Vector3(0,h*.67f,-l*.035f),new Vector3(w*.88f,h*.48f,l*.53f),paint);
            Box(root,"Front windscreen",new Vector3(0,h*.72f,l*.245f),new Vector3(w*.78f,h*.32f,.035f),glass,Quaternion.Euler(-16,0,0));
            Box(root,"Rear windscreen",new Vector3(0,h*.72f,-l*.31f),new Vector3(w*.76f,h*.29f,.035f),glass,Quaternion.Euler(16,0,0));
            for(int side=-1;side<=1;side+=2)
            {
                Box(root,"Front side glazing",new Vector3(side*w*.445f,h*.70f,l*.105f),new Vector3(.025f,h*.29f,l*.19f),glass);
                Box(root,"Rear side glazing",new Vector3(side*w*.445f,h*.70f,-l*.13f),new Vector3(.025f,h*.29f,l*.18f),glass);
                Box(root,"Door sill",new Vector3(side*w*.46f,h*.40f,-l*.02f),new Vector3(.035f,.045f,l*.43f),chrome);
                Box(root,"Wing mirror",new Vector3(side*w*.53f,h*.76f,l*.22f),new Vector3(.14f,.10f,.12f),dark);
                Box(root,"Front headlamp",new Vector3(side*w*.34f,h*.43f,l*.485f),new Vector3(.24f,.14f,.035f),lampWarm);
                Box(root,"Rear tail lamp",new Vector3(side*w*.35f,h*.42f,-l*.485f),new Vector3(.20f,.17f,.035f),lampRed);
                Wheel(root,side*w*.49f,h*.20f,l*.31f,.31f);
                Wheel(root,side*w*.49f,h*.20f,-l*.31f,.31f);
            }
            Box(root,"Front grille",new Vector3(0,h*.39f,l*.486f),new Vector3(w*.34f,.15f,.025f),dark);
            Box(root,"Front bumper",new Vector3(0,h*.25f,l*.49f),new Vector3(w*1.02f,.12f,.10f),chrome);
            Box(root,"Rear bumper",new Vector3(0,h*.25f,-l*.49f),new Vector3(w*1.02f,.12f,.10f),chrome);
            Box(root,"Roof panel",new Vector3(0,h*.91f,-l*.025f),new Vector3(w*.78f,.055f,l*.48f),paint);
            for(int side=-1;side<=1;side+=2)
                Box(root,"Door handle",new Vector3(side*w*.47f,h*.55f,-l*.02f),new Vector3(.025f,.035f,.13f),chrome);
        }

        private static void BuildBus(Transform root,float w,float h,float l,Material paint)
        {
            Box(root,"Bus ladder chassis",new Vector3(0,h*.27f,0),new Vector3(w*.94f,h*.25f,l*.94f),dark);
            Box(root,"Coach body shell",new Vector3(0,h*.62f,0),new Vector3(w,h*.68f,l*.90f),paint);
            Box(root,"Front panoramic windscreen",new Vector3(0,h*.76f,l*.456f),new Vector3(w*.84f,h*.31f,.035f),glass);
            Box(root,"Rear glass",new Vector3(0,h*.76f,-l*.456f),new Vector3(w*.78f,h*.24f,.035f),glass);
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<6;i++)
                    Box(root,"Passenger window "+i,new Vector3(side*w*.505f,h*.72f,-l*.34f+i*l*.125f),
                        new Vector3(.028f,h*.25f,l*.095f),glass);
                Box(root,"Lower luggage bay",new Vector3(side*w*.505f,h*.34f,0),new Vector3(.035f,.28f,l*.62f),dark);
                Box(root,"Large coach mirror",new Vector3(side*w*.62f,h*.78f,l*.39f),new Vector3(.12f,.24f,.17f),dark);
                Box(root,"Front lamp cluster",new Vector3(side*w*.36f,h*.43f,l*.47f),new Vector3(.24f,.22f,.04f),lampWarm);
                Box(root,"Tail lamp cluster",new Vector3(side*w*.38f,h*.42f,-l*.47f),new Vector3(.22f,.25f,.04f),lampRed);
                for(int axle=0;axle<3;axle++)
                    Wheel(root,side*w*.51f,h*.19f,-l*.34f+axle*l*.34f,.43f);
            }
            Box(root,"Destination display",new Vector3(0,h*.91f,l*.47f),new Vector3(w*.56f,.20f,.035f),dark);
            Box(root,"Front bumper",new Vector3(0,h*.28f,l*.49f),new Vector3(w*1.03f,.14f,.12f),chrome);
            Box(root,"Rear bumper",new Vector3(0,h*.28f,-l*.49f),new Vector3(w*1.03f,.14f,.12f),chrome);
            for(int i=0;i<3;i++)
                Box(root,"Roof ventilation pod",new Vector3(0,h*.98f,-l*.25f+i*l*.22f),new Vector3(w*.38f,.07f,.34f),dark);
        }

        private static void BuildTruck(Transform root,float w,float h,float l,Material paint)
        {
            Box(root,"Lorry ladder chassis",new Vector3(0,h*.27f,0),new Vector3(w*.94f,h*.23f,l*.95f),dark);
            Box(root,"Cab shell",new Vector3(0,h*.64f,l*.29f),new Vector3(w,h*.62f,l*.39f),paint);
            Box(root,"Cab windscreen",new Vector3(0,h*.73f,l*.49f),new Vector3(w*.78f,h*.30f,.035f),glass);
            for(int side=-1;side<=1;side+=2)
            {
                Box(root,"Cab side glass",new Vector3(side*w*.505f,h*.72f,l*.30f),new Vector3(.03f,h*.27f,l*.20f),glass);
                Box(root,"Cargo side panel",new Vector3(side*w*.50f,h*.56f,-l*.19f),new Vector3(.06f,h*.60f,l*.53f),paint);
                Box(root,"Cargo top rail",new Vector3(side*w*.51f,h*.88f,-l*.19f),new Vector3(.08f,.08f,l*.56f),chrome);
                for(int i=0;i<5;i++)
                    Box(root,"Cargo rib",new Vector3(side*w*.535f,h*.56f,-l*.43f+i*l*.12f),new Vector3(.035f,h*.54f,.045f),dark);
                Box(root,"Headlamp",new Vector3(side*w*.36f,h*.42f,l*.50f),new Vector3(.22f,.15f,.04f),lampWarm);
                Box(root,"Tail lamp",new Vector3(side*w*.38f,h*.40f,-l*.48f),new Vector3(.18f,.18f,.04f),lampRed);
                Wheel(root,side*w*.51f,h*.19f,l*.30f,.39f);
                Wheel(root,side*w*.51f,h*.19f,-l*.30f,.39f);
                Wheel(root,side*w*.51f,h*.19f,-l*.43f,.39f);
            }
            Box(root,"Front grille",new Vector3(0,h*.43f,l*.50f),new Vector3(w*.42f,.18f,.035f),dark);
            Box(root,"Front steel bumper",new Vector3(0,h*.25f,l*.51f),new Vector3(w*1.04f,.15f,.12f),chrome);
            Box(root,"Cargo load cover",new Vector3(0,h*.88f,-l*.18f),new Vector3(w*.94f,.06f,l*.55f),dark);
        }

        private static void BuildMotorcycle(Transform root,float w,float h,float l,Material paint)
        {
            Wheel(root,0,.34f,l*.39f,.34f);
            Wheel(root,0,.34f,-l*.39f,.34f);
            Box(root,"Motorcycle engine casing",new Vector3(0,.48f,-.03f),new Vector3(.42f,.38f,.48f),alloy);
            Box(root,"Fuel tank",new Vector3(0,.83f,.08f),new Vector3(.46f,.34f,.60f),paint);
            Box(root,"Rider seat",new Vector3(0,.82f,-.43f),new Vector3(.38f,.14f,.55f),dark);
            Box(root,"Headlamp housing",new Vector3(0,.91f,l*.43f),new Vector3(.25f,.23f,.16f),dark);
            Box(root,"Headlamp lens",new Vector3(0,.91f,l*.51f),new Vector3(.18f,.16f,.025f),lampWarm);
            Box(root,"Tail lamp",new Vector3(0,.82f,-l*.50f),new Vector3(.15f,.12f,.04f),lampRed);
            Box(root,"Handlebar",new Vector3(0,1.08f,l*.27f),new Vector3(w*1.8f,.035f,.04f),alloy);
            for(int side=-1;side<=1;side+=2)
                Box(root,"Handle grip",new Vector3(side*w*.88f,1.08f,l*.27f),new Vector3(.13f,.045f,.06f),dark);
            Box(root,"Front fork",new Vector3(0,.66f,l*.34f),new Vector3(.10f,.62f,.12f),alloy);
            Box(root,"Rear mudguard",new Vector3(0,.58f,-l*.36f),new Vector3(.44f,.07f,.62f),paint);
        }

        private static void Wheel(Transform root,float x,float y,float z,float radius)
        {
            var wheel=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wheel.name="Traffic rubber tyre";wheel.transform.SetParent(root,false);
            wheel.transform.localPosition=new Vector3(x,y,z);
            wheel.transform.localRotation=Quaternion.Euler(0,0,90);
            wheel.transform.localScale=new Vector3(radius*2,.13f,radius*2);
            wheel.GetComponent<Renderer>().sharedMaterial=rubber;
            Collider c=wheel.GetComponent<Collider>();if(c)Object.Destroy(c);
            var hub=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hub.name="Traffic alloy wheel hub";hub.transform.SetParent(wheel.transform,false);
            hub.transform.localPosition=new Vector3(0,.53f,0);
            hub.transform.localRotation=Quaternion.identity;
            hub.transform.localScale=new Vector3(.48f,.12f,.48f);
            hub.GetComponent<Renderer>().sharedMaterial=alloy;
            Collider hc=hub.GetComponent<Collider>();if(hc)Object.Destroy(hc);
        }

        private Vector3 ForwardAt(int i) =>
            (centreline[Mathf.Min(i+1,centreline.Count-1)] - centreline[Mathf.Max(0,i-1)]).normalized;

        private static void Box(Transform parent,string name,Vector3 position,Vector3 size,Material material,Quaternion rotation=default)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name=name;go.transform.SetParent(parent,false);
            go.transform.localPosition=position;go.transform.localRotation=rotation;
            go.transform.localScale=size;go.GetComponent<Renderer>().sharedMaterial=material;
            Collider c=go.GetComponent<Collider>();if(c)Object.Destroy(c);
        }

        private static Material Make(Shader shader,Color color,float smooth,bool emission=false)
        {
            var material=new Material(shader){color=color};
            if(material.HasProperty("_Glossiness"))material.SetFloat("_Glossiness",smooth);
            if(emission && material.HasProperty("_EmissionColor"))
            { material.EnableKeyword("_EMISSION");material.SetColor("_EmissionColor",color*.35f); }
            return material;
        }
    }

    public sealed class RouteTrafficVehicle : MonoBehaviour
    {
        private List<Vector3> path;
        private int index;
        private float lane;
        private bool opposite;
        private Transform player;
        private float speed;
        private Renderer[] brakeLights;
        private MaterialPropertyBlock block;
        private float wheelDistance;
        private float currentSpeed;
        private Transform[] wheels;
        private Quaternion[] wheelBaseRotations;
        private float[] wheelRadii;
        private float steeringVisual;

        public void Configure(List<Vector3> points,int start,float offset,bool reverse,Transform target)
        {
            path=points;index=start;lane=offset;opposite=reverse;player=target;
            speed=Random.Range(7f,13f); currentSpeed=speed;
            var found=new List<Transform>();
            foreach(Transform child in GetComponentsInChildren<Transform>(true))
                if(child.name=="Traffic rubber tyre") found.Add(child);
            wheels=found.ToArray(); wheelBaseRotations=new Quaternion[wheels.Length]; wheelRadii=new float[wheels.Length];
            for(int i=0;i<wheels.Length;i++)
            { wheelBaseRotations[i]=wheels[i].localRotation; wheelRadii[i]=Mathf.Max(.05f,wheels[i].localScale.x*.5f); }
        }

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
            if(Physics.SphereCast(transform.position+Vector3.up*.55f,.48f,transform.forward,
                out RaycastHit obstacle,10f,~0,QueryTriggerInteraction.Ignore))
            {
                RouteTrafficVehicle other=obstacle.collider.GetComponentInParent<RouteTrafficVehicle>();
                bool isPlayer=player&&obstacle.collider.transform.IsChildOf(player);
                if((other&&other!=this)||isPlayer)
                    desired=Mathf.Min(desired,Mathf.Lerp(0f,speed,Mathf.Clamp01((obstacle.distance-2f)/8f)));
            }
            // Timing and slow-in/slow-out: traffic accelerates and brakes instead of changing speed instantly.
            float response = desired < currentSpeed ? 3.8f : 1.25f;
            currentSpeed = Mathf.MoveTowards(currentSpeed, desired, response * Time.deltaTime);
            float step = currentSpeed * Time.deltaTime;
            transform.position += delta.normalized * step;
            wheelDistance += step;
            if(delta.magnitude<1.4f)index=next;
            if(delta.sqrMagnitude>.02f)
            {
                Vector3 routeDirection = (path[next]-path[index]);
                routeDirection.y = 0f;
                if(routeDirection.sqrMagnitude>.001f)
                {
                    Quaternion desiredRotation=Quaternion.LookRotation(routeDirection.normalized,Vector3.up);
                    steeringVisual = Mathf.Clamp(Vector3.SignedAngle(transform.forward,routeDirection.normalized,Vector3.up)/35f,-1f,1f);
                    transform.rotation=Quaternion.Slerp(transform.rotation,desiredRotation,1f-Mathf.Exp(-4.5f*Time.deltaTime));
                }
            }
            AnimateWheels();
            if(brakeLights==null)
            {
                var found=new List<Renderer>();
                foreach(var r in GetComponentsInChildren<Renderer>())
                    if(r.gameObject.name=="Tail lamp"||r.gameObject.name=="Tail lamp cluster")found.Add(r);
                brakeLights=found.ToArray();
            }
            bool braking=currentSpeed<speed*.75f;
            // Unity may recreate native MonoBehaviours without preserving non-serialized
            // managed field initializers. Lazily create the block before first use.
            if (block == null) block = new MaterialPropertyBlock();
            foreach(var r in brakeLights)
            {
                if(!r)continue;
                block.Clear();
                block.SetColor("_Color",braking?new Color(1f,.015f,.005f):new Color(.62f,.018f,.012f));
                if(r.sharedMaterial && r.sharedMaterial.HasProperty("_EmissionColor"))
                    block.SetColor("_EmissionColor",braking?new Color(1f,.01f,.005f)*1.8f:Color.black);
                r.SetPropertyBlock(block);
            }
        }

        private void AnimateWheels()
        {
            if(wheels==null)return;
            float steer = Mathf.Clamp(steeringVisual,-1f,1f);
            for(int i=0;i<wheels.Length;i++)
            {
                if(!wheels[i])continue;
                float roll = wheelDistance / wheelRadii[i] * Mathf.Rad2Deg;
                // Front axle receives a subtle steering arc; all wheels roll from travelled distance.
                bool front = wheels[i].localPosition.z > 0f;
                wheels[i].localRotation = wheelBaseRotations[i] * Quaternion.Euler(roll,front?steer*18f:0f,0f);
            }
        }
    }
}
