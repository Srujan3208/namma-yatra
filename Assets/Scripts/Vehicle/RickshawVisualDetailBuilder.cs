using System.Collections.Generic;
using UnityEngine;

namespace NammaYatra.Vehicle
{
    /// <summary>Builds inspectable mechanical and trim details for the three-wheel Indian auto-rickshaw.</summary>
    public static class RickshawVisualDetailBuilder
    {
        private static readonly Color Tyre = new Color(.025f,.028f,.03f);
        private static readonly Color Rubber = new Color(.055f,.06f,.062f);
        private static readonly Color Alloy = new Color(.42f,.45f,.47f);
        private static readonly Color DarkMetal = new Color(.12f,.14f,.15f);
        private static readonly Color Body = new Color(.98f,.55f,.015f);
        private static readonly Color BodyBlack = new Color(.025f,.032f,.036f);

        public static void Build(Transform root, Transform frontWheel, Transform rearLeft, Transform rearRight)
        {
            if (!root || !frontWheel || !rearLeft || !rearRight) return;
            BuildWheel(frontWheel, true);
            BuildWheel(rearLeft, false);
            BuildWheel(rearRight, false);
            BuildFrontFork(root, frontWheel);
            BuildRearSuspension(root);
            BuildEngineAndDrivetrain(root);
            BuildBodyTrim(root);
            BuildLightingAndMirrors(root);
            BuildCabin(root);
        }

        private static void BuildWheel(Transform wheel, bool front)
        {
            // Tyre mesh is a rounded annulus with circumferential sidewalls and raised tread blocks.
            var tyre = new GameObject(front ? "Front pneumatic tyre - tread and sidewall" : "Rear pneumatic tyre - tread and sidewall");
            tyre.transform.SetParent(wheel,false);
            var mf=tyre.AddComponent<MeshFilter>(); var mr=tyre.AddComponent<MeshRenderer>();
            mf.sharedMesh=CreateTyreMesh(.31f,front?.105f:.125f,front?28:32,front?7:8);
            mr.sharedMaterial=Mat(Tyre,.12f);
            // Raised shoulder and centre tread blocks provide a visible patterned contact surface.
            Material treadMaterial=Mat(Rubber,.08f);
            int treadCount=front?28:32;
            for(int i=0;i<treadCount;i++)
            {
                float angle=i*Mathf.PI*2f/treadCount;
                Vector3 radial=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                Quaternion treadRotation=Quaternion.Euler(0,angle*Mathf.Rad2Deg,0);
                for(int row=-1;row<=1;row+=2)
                {
                    var block=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    block.name="Moulded tyre tread block";
                    block.transform.SetParent(tyre.transform,false);
                    block.transform.localPosition=radial*.309f+Vector3.up*(row*(front?.045f:.055f));
                    block.transform.localRotation=treadRotation;
                    block.transform.localScale=new Vector3(.045f,.042f,.012f);
                    block.GetComponent<Renderer>().sharedMaterial=treadMaterial;
                    Collider treadCollider=block.GetComponent<Collider>();
                    if(treadCollider)Object.Destroy(treadCollider);
                }
            }
            AddCylinder(wheel,"Alloy wheel rim",.205f,front?.105f:.125f,Alloy,new Vector3(0,0,0),Quaternion.identity,24);
            AddCylinder(wheel,"Brake hub",.105f,front?.13f:.15f,DarkMetal,Vector3.zero,Quaternion.identity,20);
            for(int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4f;
                Vector3 p=new Vector3(Mathf.Cos(a)*.145f,0,Mathf.Sin(a)*.145f);
                AddBeam(wheel,"Rim spoke "+(i+1),p,new Vector3(Mathf.Cos(a+.12f)*.065f,0,Mathf.Sin(a+.12f)*.065f),.018f,Alloy);
            }
            for(int i=0;i<5;i++)
            {
                float a=i*Mathf.PI*2f/5f;
                AddCylinder(wheel,"Wheel lug nut "+(i+1),.012f,.018f,DarkMetal,
                    new Vector3(Mathf.Cos(a)*.082f,front?.075f:.09f,Mathf.Sin(a)*.082f),Quaternion.identity,8);
            }
            AddCylinder(wheel,"Hub centre cap",.045f,front?.14f:.16f,Alloy,Vector3.zero,Quaternion.identity,16);
            AddCylinder(wheel,"Brake drum / disc visual",.145f,.018f,DarkMetal,
                new Vector3(0,front?-.07f:-.085f,0),Quaternion.identity,24);
        }

        private static Mesh CreateTyreMesh(float radius,float halfWidth,int around,int across)
        {
            var v=new List<Vector3>(); var t=new List<int>(); var uv=new List<Vector2>();
            for(int x=0;x<=across;x++)
            {
                float side=-halfWidth+2f*halfWidth*x/across;
                float shoulder=1f-Mathf.Pow(Mathf.Abs(side/halfWidth),2f)*.055f;
                for(int i=0;i<=around;i++)
                {
                    float a=i*Mathf.PI*2f/around;
                    float groove=(i%4==0)?.003f:0f;
                    float r=radius*shoulder-groove;
                    v.Add(new Vector3(Mathf.Sin(a)*r,side,Mathf.Cos(a)*r));
                    uv.Add(new Vector2(i/(float)around,x/(float)across));
                }
            }
            for(int x=0;x<across;x++) for(int i=0;i<around;i++)
            {
                int a=x*(around+1)+i,b=a+around+1;
                t.Add(a);t.Add(b);t.Add(a+1);t.Add(a+1);t.Add(b);t.Add(b+1);
            }
            var mesh=new Mesh{name="Procedural rounded pneumatic tyre casing"};
            mesh.SetVertices(v);mesh.SetTriangles(t,0);mesh.SetUVs(0,uv);mesh.RecalculateNormals();mesh.RecalculateBounds();
            return mesh;
        }

        private static void BuildFrontFork(Transform root,Transform wheel)
        {
            Vector3 top=new Vector3(0,1.45f,.98f), bottom=wheel.localPosition+new Vector3(0,.12f,0);
            AddBeam(root,"Front steering stem",top,bottom,.075f,DarkMetal);
            AddBeam(root,"Front fork left leg",top+new Vector3(-.105f,0,0),bottom+new Vector3(-.105f,0,0),.052f,Alloy);
            AddBeam(root,"Front fork right leg",top+new Vector3(.105f,0,0),bottom+new Vector3(.105f,0,0),.052f,Alloy);
            AddBeam(root,"Front mudguard arch support",bottom+Vector3.up*.22f,bottom+Vector3.up*.34f,.025f,DarkMetal);
            AddCylinder(root,"Front mudguard",.37f,.035f,Body,bottom+Vector3.up*.28f,Quaternion.identity,24);
        }

        private static void BuildRearSuspension(Transform root)
        {
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 lower=new Vector3(side*.55f,.43f,-.78f), upper=new Vector3(side*.49f,1.05f,-.62f);
                AddBeam(root,side<0?"Left rear shock absorber":"Right rear shock absorber",lower,upper,.055f,Alloy);
                AddBeam(root,"Rear suspension spring",Vector3.Lerp(lower,upper,.25f),Vector3.Lerp(lower,upper,.75f),.082f,DarkMetal);
                AddBeam(root,"Rear axle arm",new Vector3(0,.48f,-.78f),lower,.065f,DarkMetal);
            }
        }

        private static void BuildEngineAndDrivetrain(Transform root)
        {
            AddCylinder(root,"Air-cooled single-cylinder engine block",.25f,.42f,DarkMetal,
                new Vector3(0,.54f,-.96f),Quaternion.Euler(90,0,0),20);
            for(int i=0;i<7;i++)
                AddBeam(root,"Engine cooling fin "+(i+1),new Vector3(-.22f,.42f+i*.035f,-.96f),
                    new Vector3(.22f,.42f+i*.035f,-.96f),.018f,Alloy);
            AddCylinder(root,"Clutch and transmission casing",.28f,.16f,Alloy,
                new Vector3(.35f,.48f,-.9f),Quaternion.Euler(90,0,0),20);
            AddBeam(root,"Exhaust header pipe",new Vector3(.22f,.56f,-.94f),new Vector3(.55f,.38f,-1.42f),.045f,Alloy);
            AddCylinder(root,"Exhaust silencer",.075f,.58f,DarkMetal,
                new Vector3(.56f,.35f,-1.48f),Quaternion.Euler(90,0,0),16);
            AddBeam(root,"Rear axle housing",new Vector3(-.78f,.42f,-.78f),new Vector3(.78f,.42f,-.78f),.075f,DarkMetal);
            AddCylinder(root,"Fuel tank",.19f,.36f,Body,new Vector3(0,.88f,-.25f),Quaternion.identity,20);
        }

        private static void BuildBodyTrim(Transform root)
        {
            AddBeam(root,"Front bumper tubular bar",new Vector3(-.72f,.48f,1.28f),new Vector3(.72f,.48f,1.28f),.045f,Alloy);
            AddBeam(root,"Rear bumper tubular bar",new Vector3(-.76f,.48f,-1.42f),new Vector3(.76f,.48f,-1.42f),.045f,Alloy);
            AddBeam(root,"Left side step",new Vector3(-.78f,.42f,.1f),new Vector3(-.78f,.42f,-.75f),.055f,DarkMetal);
            AddBeam(root,"Right side step",new Vector3(.78f,.42f,.1f),new Vector3(.78f,.42f,-.75f),.055f,DarkMetal);
            for(int side=-1;side<=1;side+=2)
            {
                AddBeam(root,"Cabin side window lower frame",new Vector3(side*.72f,1.18f,.15f),new Vector3(side*.72f,1.18f,-.85f),.025f,Alloy);
                AddBeam(root,"Cabin side window upper frame",new Vector3(side*.72f,1.72f,.15f),new Vector3(side*.72f,1.72f,-.85f),.025f,Alloy);
                AddBeam(root,"Door grab rail",new Vector3(side*.75f,1.35f,-.15f),new Vector3(side*.75f,1.35f,-.62f),.025f,Alloy);
            }
            AddBox(root,"Front registration plate",new Vector3(0,.63f,1.34f),new Vector3(.42f,.13f,.025f),Color.white);
            AddBox(root,"Rear registration plate",new Vector3(0,.65f,-1.39f),new Vector3(.42f,.13f,.025f),Color.white);
            AddBox(root,"Dashboard instrument cluster",new Vector3(0,1.42f,.78f),new Vector3(.52f,.16f,.16f),DarkMetal);
            AddBox(root,"Yellow front apron accent",new Vector3(0,.93f,1.26f),new Vector3(.72f,.20f,.045f),Body);
            AddBox(root,"Black lower front apron",new Vector3(0,.72f,1.25f),new Vector3(.68f,.18f,.055f),BodyBlack);
            AddBox(root,"Yellow left waist livery",new Vector3(-.735f,1.18f,-.32f),new Vector3(.035f,.16f,.78f),Body);
            AddBox(root,"Yellow right waist livery",new Vector3(.735f,1.18f,-.32f),new Vector3(.035f,.16f,.78f),Body);
        }

        private static void BuildLightingAndMirrors(Transform root)
        {
            AddCylinder(root,"Main headlamp housing",.115f,.07f,DarkMetal,new Vector3(0,1.04f,1.31f),Quaternion.Euler(90,0,0),20);
            AddCylinder(root,"Main headlamp lens",.09f,.012f,new Color(.86f,.91f,.96f),new Vector3(0,1.04f,1.35f),Quaternion.Euler(90,0,0),20);
            for(int side=-1;side<=1;side+=2)
            {
                AddBox(root,"Front indicator amber lens",new Vector3(side*.58f,1.02f,1.26f),new Vector3(.12f,.07f,.035f),new Color(1f,.38f,.04f));
                AddBox(root,"Rear tail lamp red lens",new Vector3(side*.59f,.92f,-1.31f),new Vector3(.12f,.14f,.04f),new Color(.65f,.025f,.02f));
                AddBeam(root,"Mirror stalk",new Vector3(side*.62f,1.55f,.68f),new Vector3(side*1.02f,1.78f,.78f),.022f,DarkMetal);
                AddBox(root,"Rear view mirror housing",new Vector3(side*1.05f,1.79f,.79f),new Vector3(.18f,.12f,.055f),DarkMetal);
                AddBox(root,"Mirror glass",new Vector3(side*1.05f,1.79f,.825f),new Vector3(.145f,.085f,.008f),new Color(.42f,.58f,.65f));
            }
        }

        private static void BuildCabin(Transform root)
        {
            AddBox(root,"Passenger footwell floor",new Vector3(0,.63f,-.55f),new Vector3(1.22f,.08f,.95f),DarkMetal);
            AddBox(root,"Seat cushion",new Vector3(0,1.06f,-.82f),new Vector3(1.05f,.18f,.52f),new Color(.08f,.075f,.065f));
            AddBox(root,"Seat back cushion",new Vector3(0,1.35f,-1.05f),new Vector3(1.05f,.52f,.14f),new Color(.08f,.075f,.065f));
            AddBeam(root,"Grab handle passenger left",new Vector3(-.54f,1.55f,-.92f),new Vector3(-.54f,1.75f,-.92f),.025f,Alloy);
            AddBeam(root,"Grab handle passenger right",new Vector3(.54f,1.55f,-.92f),new Vector3(.54f,1.75f,-.92f),.025f,Alloy);
            AddCylinder(root,"Gear selector knob",.035f,.1f,DarkMetal,new Vector3(.28f,.88f,.18f),Quaternion.identity,12);
            AddCylinder(root,"Hand brake lever",.018f,.32f,Alloy,new Vector3(-.34f,.83f,.05f),Quaternion.Euler(0,0,-18),10);
        }

        private static void AddBox(Transform p,string name,Vector3 pos,Vector3 scale,Color color)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(p,false);
            go.transform.localPosition=pos;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=Mat(color,.28f);
            Collider c=go.GetComponent<Collider>();if(c)Object.Destroy(c);
        }
        private static void AddCylinder(Transform p,string name,float radius,float height,Color color,Vector3 pos,Quaternion rot,int sides)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=name;go.transform.SetParent(p,false);
            go.transform.localPosition=pos;go.transform.localRotation=rot;go.transform.localScale=new Vector3(radius*2,height,radius*2);
            go.GetComponent<Renderer>().sharedMaterial=Mat(color,.3f);Collider c=go.GetComponent<Collider>();if(c)Object.Destroy(c);
        }
        private static void AddBeam(Transform p,string name,Vector3 a,Vector3 b,float thickness,Color color)
        {
            Vector3 d=b-a;var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=name;go.transform.SetParent(p,false);
            go.transform.localPosition=(a+b)*.5f;go.transform.localRotation=Quaternion.FromToRotation(Vector3.up,d.normalized);
            go.transform.localScale=new Vector3(thickness,d.magnitude*.5f,thickness);
            go.GetComponent<Renderer>().sharedMaterial=Mat(color,.35f);Collider c=go.GetComponent<Collider>();if(c)Object.Destroy(c);
        }
        private static Material Mat(Color c,float smooth)
        {
            Shader s=Shader.Find("Standard");if(!s)s=Shader.Find("Diffuse");
            var m=new Material(s){color=c};if(m.HasProperty("_Glossiness"))m.SetFloat("_Glossiness",smooth);return m;
        }
    }
}