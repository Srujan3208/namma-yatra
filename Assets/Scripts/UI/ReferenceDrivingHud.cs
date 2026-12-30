using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using NammaYatra.CameraSystem;
using NammaYatra.Vehicle;
using NammaYatra.Platform;

namespace NammaYatra.UI
{
    /// <summary>Reference-led landscape driving cockpit: floating route HUD, tactile wheel/pedals and live instrument cluster.</summary>
    public sealed class ReferenceDrivingHud : MonoBehaviour
    {
        private static ReferenceDrivingHud instance;
        private static bool drivingMode;
        private static Sprite circleSprite;
        private RickshawInput input;
        private RickshawVehicleController vehicle;
        private VehicleCameraRig cameraRig;
        private Transform resetPoint;
        private Canvas canvas;
        private Canvas legacyCanvas;
        private Text speedLabel, gearLabel, distanceLabel, fuelLabel, cameraLabel;
        private Image speedArc, fuelArc, routeProgress;
        private bool paused;
        private GameObject pauseShade;
        private const float Gold = .98f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!FindFirstObjectByType<ReferenceDrivingHud>())
                new GameObject("Namma Yatra - Reference driving HUD").AddComponent<ReferenceDrivingHud>();
        }

        public static void SetDrivingMode(bool driving)
        {
            drivingMode = driving;
            if (instance) instance.SetVisible(driving);
        }

        private System.Collections.IEnumerator Start()
        {
            instance = this;
            float timeout = 25f;
            GameObject player = null;
            while (timeout > 0f && !player)
            {
                player = GameObject.Find("Indian Auto Rickshaw - physics prototype");
                if (!player) { timeout -= Time.unscaledDeltaTime; yield return null; }
            }
            if (!player) { Debug.LogWarning("[Namma Yatra HUD] Player not found; reference HUD was not built."); yield break; }
            input = player.GetComponent<RickshawInput>();
            vehicle = player.GetComponent<RickshawVehicleController>();
            cameraRig = FindFirstObjectByType<VehicleCameraRig>();
            resetPoint = GameObject.Find("Vehicle reset point")?.transform;
            Build();
            SetVisible(drivingMode);
        }

        private void Build()
        {
            var root = new GameObject("Namma Yatra Reference Driving Interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 80;
            var scaler = root.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920,1080); scaler.matchWidthOrHeight = .5f; scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;

            // Compact brand and journey progress remain outside the central driving view.
            Pill(root.transform,"Brand capsule",new Vector2(.018f,.91f),new Vector2(.205f,.985f),new Color(.025f,.035f,.038f,.76f));
            Label(root.transform,"Brand","🛺  NAMMA YATRA",27,new Vector2(.032f,.94f),new Vector2(.19f,.982f),TextAnchor.MiddleLeft,Color.white,true);
            Label(root.transform,"Brand route","SOMESHWARA  →  AGUMBE  →  SRINGERI",12,new Vector2(.034f,.912f),new Vector2(.19f,.942f),TextAnchor.MiddleLeft,new Color(1f,.78f,.24f),true);
            Pill(root.transform,"Route capsule",new Vector2(.355f,.925f),new Vector2(.645f,.988f),new Color(.025f,.035f,.038f,.72f));
            Label(root.transform,"Route stops","SOMESHWARA     •     AGUMBE     •     SRINGERI",16,new Vector2(.365f,.955f),new Vector2(.635f,.985f),TextAnchor.MiddleCenter,Color.white,true);
            RectImage(root.transform,"Route track",new Vector2(.385f,.939f),new Vector2(.615f,.944f),new Color(1f,1f,1f,.45f));
            routeProgress=RectImage(root.transform,"Route progress",new Vector2(.385f,.939f),new Vector2(.615f,.944f),new Color(1f,.72f,.05f,1f));
            routeProgress.type=Image.Type.Filled;routeProgress.fillMethod=Image.FillMethod.Horizontal;
            routeProgress.fillOrigin=(int)Image.OriginHorizontal.Left;routeProgress.fillAmount=0f;
            distanceLabel=Label(root.transform,"Route distance","0.0 km  /  36.3 km",12,new Vector2(.40f,.916f),new Vector2(.60f,.94f),TextAnchor.MiddleCenter,new Color(.94f,.95f,.92f),true);
            Pill(root.transform,"Pause capsule",new Vector2(.945f,.918f),new Vector2(.985f,.985f),new Color(.025f,.035f,.038f,.75f));
            ActionButton(root.transform,"Ⅱ",new Vector2(.948f,.922f),new Vector2(.982f,.981f),TogglePause,31);

            // Left-side round utility controls.
            RoundHold(root.transform,"HORN","◖",new Vector2(.025f,.385f),new Vector2(.075f,.455f),RickshawInput.TouchControl.Horn,34);
            RoundAction(root.transform,"LIGHTS","☼",new Vector2(.025f,.295f),new Vector2(.075f,.365f),()=>input.ToggleHeadlights(),32);
            RoundAction(root.transform,"CAMERA","◎",new Vector2(.925f,.385f),new Vector2(.975f,.455f),()=>{if(cameraRig)cameraRig.ToggleMode();},32);
            cameraLabel=Label(root.transform,"Camera mode label","CHASE",9,new Vector2(.915f,.365f),new Vector2(.985f,.385f),TextAnchor.MiddleCenter,new Color(.96f,.83f,.48f),true);
            RoundAction(root.transform,"RESET","↻",new Vector2(.925f,.36f),new Vector2(.982f,.45f),()=>input.ResetVehicle(resetPoint),38);

            // Steering wheel: visible ring, hub and spokes; the entire wheel accepts continuous drag.
            Circle(root.transform,"Steering wheel outer",new Vector2(.035f,.055f),new Vector2(.165f,.285f),new Color(.018f,.025f,.03f,.98f));
            Circle(root.transform,"Steering wheel rim highlight",new Vector2(.042f,.065f),new Vector2(.158f,.275f),new Color(.30f,.34f,.35f,1f));
            Circle(root.transform,"Steering wheel inner cutout",new Vector2(.052f,.085f),new Vector2(.148f,.255f),new Color(.035f,.045f,.05f,1f));
            Spoke(root.transform,new Vector2(.092f,.095f),new Vector2(.108f,.245f),new Color(.43f,.46f,.47f,1),0);
            Spoke(root.transform,new Vector2(.055f,.135f),new Vector2(.105f,.16f),new Color(.43f,.46f,.47f,1),-30);
            Spoke(root.transform,new Vector2(.095f,.135f),new Vector2(.145f,.16f),new Color(.43f,.46f,.47f,1),30);
            Circle(root.transform,"Steering wheel centre",new Vector2(.083f,.13f),new Vector2(.117f,.18f),new Color(.16f,.18f,.19f,1));
            var steer = CreateSurface(root.transform,"Steering wheel touch surface",new Vector2(.035f,.055f),new Vector2(.165f,.285f),new Color(1,1,1,.012f));
            steer.AddComponent<SteeringWheelTouchControl>().Configure(input);

            // Brake and throttle are tall, high-contrast pedals at the lower right.
            Pedal(root.transform,"BRAKE",new Vector2(.805f,.055f),new Vector2(.895f,.245f),RickshawInput.TouchControl.Brake,false);
            Pedal(root.transform,"ACCELERATE",new Vector2(.905f,.055f),new Vector2(.995f,.245f),RickshawInput.TouchControl.Accelerate,true);
            Pedal(root.transform,"REVERSE",new Vector2(.805f,.255f),new Vector2(.895f,.315f),RickshawInput.TouchControl.Reverse,false);
            Pedal(root.transform,"HANDBRAKE",new Vector2(.905f,.255f),new Vector2(.995f,.315f),RickshawInput.TouchControl.Handbrake,false);

            // Bottom-centre instrument binnacle with illuminated speed, fuel and gear.
            Pill(root.transform,"Instrument cluster housing",new Vector2(.405f,.018f),new Vector2(.595f,.165f),new Color(.012f,.02f,.025f,.96f));
            speedArc=Arc(root.transform,"Speedometer outer arc",new Vector2(.455f,.035f),new Vector2(.545f,.15f),new Color(.13f,.17f,.18f,1),.78f);
            Arc(root.transform,"Speedometer gold arc",new Vector2(.455f,.035f),new Vector2(.545f,.15f),new Color(.95f,.68f,.08f,1),.68f);
            speedLabel=Label(root.transform,"Speed readout","0",42,new Vector2(.465f,.065f),new Vector2(.535f,.125f),TextAnchor.MiddleCenter,Color.white,true);
            Label(root.transform,"Speed unit","km/h",12,new Vector2(.46f,.035f),new Vector2(.54f,.065f),TextAnchor.MiddleCenter,new Color(.75f,.80f,.81f),true);
            gearLabel=Label(root.transform,"Gear indicator","D",22,new Vector2(.55f,.07f),new Vector2(.585f,.13f),TextAnchor.MiddleCenter,new Color(.45f,1f,.30f),true);
            fuelLabel=Label(root.transform,"Fuel status","FUEL",10,new Vector2(.415f,.075f),new Vector2(.45f,.105f),TextAnchor.MiddleCenter,new Color(.82f,.87f,.84f),true);
            fuelArc=RectImage(root.transform,"Fuel gauge",new Vector2(.415f,.045f),new Vector2(.45f,.06f),new Color(.25f,.85f,.30f,1));
            fuelArc.type=Image.Type.Filled;fuelArc.fillMethod=Image.FillMethod.Horizontal;
            fuelArc.fillOrigin=(int)Image.OriginHorizontal.Left;fuelArc.fillAmount=1f;
            Label(root.transform,"Odometer","WESTERN GHATS  •  DRIVE SAFE",9,new Vector2(.445f,.018f),new Vector2(.555f,.04f),TextAnchor.MiddleCenter,new Color(.70f,.76f,.74f),true);

            pauseShade=CreateSurface(root.transform,"Pause shade",Vector2.zero,Vector2.one,new Color(.01f,.018f,.02f,.62f));
            Label(pauseShade.transform,"Paused title","JOURNEY PAUSED",38,new Vector2(.25f,.54f),new Vector2(.75f,.66f),TextAnchor.MiddleCenter,Color.white,true);
            ActionButton(pauseShade.transform,"RESUME JOURNEY",new Vector2(.40f,.36f),new Vector2(.60f,.46f),TogglePause,22);
            pauseShade.SetActive(false);
        }

        private void Update()
        {
            if(!legacyCanvas)
            {
                GameObject legacy=GameObject.Find("Driving HUD");
                if(legacy) legacyCanvas=legacy.GetComponent<Canvas>();
            }
            if(legacyCanvas && legacyCanvas.enabled) legacyCanvas.enabled=false;
            if(speedLabel&&vehicle) speedLabel.text=Mathf.RoundToInt(vehicle.SpeedKph).ToString();
            if(speedArc&&vehicle) speedArc.fillAmount=Mathf.Clamp01(vehicle.SpeedKph/55f);
            if(gearLabel&&vehicle) gearLabel.text=vehicle.SignedSpeedKph < -.5f ? "R" : "D";
            if(distanceLabel&&vehicle)
            {
                float travelledKm=vehicle.DistanceTravelledMetres/1000f;
                distanceLabel.text=travelledKm.ToString("F1")+" km  /  36.3 km";
            }
            if(routeProgress&&vehicle) routeProgress.fillAmount=Mathf.Clamp01(vehicle.DistanceTravelledMetres/36300f);
            if(fuelArc&&vehicle) fuelArc.fillAmount=vehicle.FuelPercent/100f;
            if(cameraLabel&&cameraRig) cameraLabel.text=cameraRig.CurrentViewName;
            if(Input.GetKeyDown(KeyCode.Escape)) TogglePause();
        }

        private void SetVisible(bool visible)
        {
            if(canvas) canvas.enabled=visible;
            if(!legacyCanvas)
            {
                GameObject legacy=GameObject.Find("Driving HUD");
                if(legacy) legacyCanvas=legacy.GetComponent<Canvas>();
            }
            if(legacyCanvas) legacyCanvas.enabled=false;
            if(!visible&&paused) TogglePause();
        }

        private void TogglePause()
        {
            paused=!paused;
            if(input) input.SetPaused(paused);
            if(pauseShade) pauseShade.SetActive(paused);
            if(CrazyGamesPlatform.Instance) CrazyGamesPlatform.Instance.SetGameplayActive(!paused);
        }

        private void Pedal(Transform parent,string title,Vector2 min,Vector2 max,RickshawInput.TouchControl control,bool throttle)
        {
            var go=CreateSurface(parent,title,min,max,throttle?new Color(.76f,.79f,.78f,.92f):new Color(.48f,.53f,.54f,.90f));
            go.AddComponent<DriveTouchButton>().Configure(input,control);
            var image=go.GetComponent<Image>(); image.sprite=RoundedSprite(); image.type=Image.Type.Sliced;
            Outline outline=go.AddComponent<Outline>(); outline.effectColor=new Color(.03f,.045f,.05f,.95f); outline.effectDistance=new Vector2(2,-2);
            Label(go.transform,"Pedal label",title,throttle?15:14,new Vector2(.05f,.06f),new Vector2(.95f,.94f),TextAnchor.MiddleCenter,throttle?new Color(.06f,.075f,.08f):Color.white,true);
            for(int i=0;i<4;i++) RectImage(go.transform,"Pedal grip "+i,new Vector2(.25f,.25f+i*.13f),new Vector2(.75f,.28f+i*.13f),new Color(.08f,.10f,.11f,.55f));
        }

        private void RoundHold(Transform parent,string title,string glyph,Vector2 min,Vector2 max,RickshawInput.TouchControl control,int size)
        {
            var go=CreateSurface(parent,title,min,max,new Color(.025f,.035f,.04f,.82f));
            go.GetComponent<Image>().sprite=CircleSprite();go.GetComponent<Image>().preserveAspect=true;
            go.AddComponent<DriveTouchButton>().Configure(input,control);
            Outline outline=go.AddComponent<Outline>();outline.effectColor=new Color(.68f,.72f,.71f,.7f);outline.effectDistance=new Vector2(2,-2);
            Label(go.transform,"Icon",glyph,size,new Vector2(.05f,.05f),new Vector2(.95f,.95f),TextAnchor.MiddleCenter,Color.white,true);
        }

        private void RoundAction(Transform parent,string title,string glyph,Vector2 min,Vector2 max,UnityEngine.Events.UnityAction action,int size)
        {
            var go=CreateSurface(parent,title,min,max,new Color(.025f,.035f,.04f,.82f));
            go.GetComponent<Image>().sprite=CircleSprite(); go.GetComponent<Image>().preserveAspect=true;
            Outline outline=go.AddComponent<Outline>(); outline.effectColor=new Color(.68f,.72f,.71f,.7f); outline.effectDistance=new Vector2(2,-2);
            var b=go.AddComponent<Button>(); b.targetGraphic=go.GetComponent<Image>(); b.onClick.AddListener(action);
            Label(go.transform,"Icon",glyph,size,new Vector2(.05f,.05f),new Vector2(.95f,.95f),TextAnchor.MiddleCenter,Color.white,true);
        }

        private void ActionButton(Transform parent,string title,Vector2 min,Vector2 max,UnityEngine.Events.UnityAction action,int font)
        {
            var go=CreateSurface(parent,title,min,max,new Color(.07f,.09f,.10f,.86f));
            go.GetComponent<Image>().sprite=RoundedSprite(); go.GetComponent<Image>().type=Image.Type.Sliced;
            var b=go.AddComponent<Button>();b.targetGraphic=go.GetComponent<Image>();if(action!=null)b.onClick.AddListener(action);
            Label(go.transform,"Control label",title,font,new Vector2(.04f,.04f),new Vector2(.96f,.96f),TextAnchor.MiddleCenter,Color.white,true);
        }

        private static Image Arc(Transform parent,string name,Vector2 min,Vector2 max,Color color,float fill)
        {
            var go=CreateSurface(parent,name,min,max,color);
            Image image=go.GetComponent<Image>();image.sprite=CircleSprite();image.type=Image.Type.Filled;
            image.fillMethod=Image.FillMethod.Radial360;image.fillOrigin=(int)Image.Origin360.Top;image.fillClockwise=true;image.fillAmount=fill;
            image.preserveAspect=true;return image;
        }

        private static void Circle(Transform parent,string name,Vector2 min,Vector2 max,Color color)
        {
            var go=CreateSurface(parent,name,min,max,color);go.GetComponent<Image>().sprite=CircleSprite();go.GetComponent<Image>().preserveAspect=true;
        }

        private static void Spoke(Transform parent,Vector2 min,Vector2 max,Color color,float rotation)
        {
            var go=CreateSurface(parent,"Steering wheel spoke",min,max,color);
            ((RectTransform)go.transform).localRotation=Quaternion.Euler(0,0,rotation);
        }

        private static GameObject CreateSurface(Transform parent,string name,Vector2 min,Vector2 max,Color color)
        {
            var go=new GameObject(name+" control",typeof(RectTransform),typeof(Image));
            go.transform.SetParent(parent,false);var r=(RectTransform)go.transform;
            r.anchorMin=min;r.anchorMax=max;r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero;
            var image=go.GetComponent<Image>();image.color=color;image.raycastTarget=true;return go;
        }

        private static void Pill(Transform parent,string name,Vector2 min,Vector2 max,Color color)
        {
            var go=CreateSurface(parent,name,min,max,color);go.GetComponent<Image>().sprite=RoundedSprite();go.GetComponent<Image>().type=Image.Type.Sliced;
        }

        private static Image RectImage(Transform parent,string name,Vector2 min,Vector2 max,Color color)
        {
            var go=CreateSurface(parent,name,min,max,color);
            return go.GetComponent<Image>();
        }

        private static Sprite CircleSprite()
        {
            if(circleSprite)return circleSprite;
            const int n=128;var tex=new Texture2D(n,n,TextureFormat.RGBA32,false,true);
            var pixels=new Color[n*n];
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float dx=(x+.5f-n*.5f)/(n*.5f),dy=(y+.5f-n*.5f)/(n*.5f);
                float d=Mathf.Sqrt(dx*dx+dy*dy);pixels[y*n+x]=new Color(1,1,1,Mathf.Clamp01((1-d)*n*.5f));
            }
            tex.SetPixels(pixels);tex.Apply();circleSprite=Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f),100);return circleSprite;
        }

        private static Sprite RoundedSprite()
        {
            const int n=64;var tex=new Texture2D(n,n,TextureFormat.RGBA32,false,true);
            var pixels=new Color[n*n];float radius=12f;
            for(int y=0;y<n;y++)for(int x=0;x<n;x++)
            {
                float dx=Mathf.Max(Mathf.Abs(x-31.5f)-20f,0),dy=Mathf.Max(Mathf.Abs(y-31.5f)-20f,0);
                float d=Mathf.Sqrt(dx*dx+dy*dy);pixels[y*n+x]=new Color(1,1,1,Mathf.Clamp01(radius+.5f-d));
            }
            tex.SetPixels(pixels);tex.Apply();return Sprite.Create(tex,new Rect(0,0,n,n),new Vector2(.5f,.5f),100,0,SpriteMeshType.FullRect,new Vector4(20,20,20,20));
        }

        private static Text Label(Transform parent,string name,string value,int size,Vector2 min,Vector2 max,TextAnchor alignment,Color color,bool bold=false)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Text));go.transform.SetParent(parent,false);
            var r=(RectTransform)go.transform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero;
            var t=go.GetComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.text=value;
            t.fontSize=size;t.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;t.alignment=alignment;t.color=color;
            t.raycastTarget=false;t.resizeTextForBestFit=true;t.resizeTextMinSize=9;t.resizeTextMaxSize=size;return t;
        }

        private void OnDestroy(){if(instance==this)instance=null;}
    }
}