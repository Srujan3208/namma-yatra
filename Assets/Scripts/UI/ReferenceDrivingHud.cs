using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using NammaYatra.CameraSystem;
using NammaYatra.Vehicle;
using NammaYatra.Platform;

namespace NammaYatra.UI
{
    /// <summary>Reference-led landscape driving HUD with responsive route, speed and touch controls.</summary>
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
        private Canvas prototypeCanvas;
        private Text speedLabel;
        private Text gearLabel;
        private bool paused;
        private GameObject pauseShade;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!FindFirstObjectByType<ReferenceDrivingHud>())
                new GameObject("Namma Yatra - Reference driving HUD").AddComponent<ReferenceDrivingHud>();
        }

        public static void SetDrivingMode(bool driving)
        {
            drivingMode=driving;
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
            GameObject oldHud = GameObject.Find("Driving HUD");
            prototypeCanvas = oldHud ? oldHud.GetComponent<Canvas>() : null;
            Build();
            SetVisible(drivingMode);
        }

        private void Build()
        {
            var root = new GameObject("Namma Yatra Reference Driving Interface",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 80;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = .5f;

            // Brand and route strip.
            // Floating labels replace heavy HUD panels so the real-world scene remains visible.
            Label(root.transform,"Brand","NAMMA YATRA",30,new Vector2(.035f,.915f),new Vector2(.22f,.965f),TextAnchor.MiddleLeft);
            Label(root.transform,"Brand route","SOMESHWARA  •  AGUMBE  •  SRINGERI",12,new Vector2(.035f,.89f),new Vector2(.23f,.918f),TextAnchor.MiddleLeft);

            
            Label(root.transform,"Route stops","SOMESHWARA     ➜     AGUMBE     ➜     SRINGERI",19,
                new Vector2(.35f,.925f),new Vector2(.65f,.972f),TextAnchor.MiddleCenter);
            Image routeLine=RectImage(root.transform,"Route progress line",new Vector2(.37f,.902f),new Vector2(.63f,.908f),new Color(.95f,.68f,.10f,.95f),4);
            Label(root.transform,"Route distance","WESTERN GHATS  |  KARNATAKA",11,
                new Vector2(.37f,.885f),new Vector2(.63f,.906f),TextAnchor.MiddleCenter);

            
            Label(root.transform,"World status","WESTERN GHATS  •  DRIVE SAFE",13,
                new Vector2(.78f,.915f),new Vector2(.95f,.966f),TextAnchor.MiddleCenter);
            ActionButton(root.transform,"PAUSE",new Vector2(.965f,.90f),new Vector2(.995f,.98f),TogglePause,18);

            // Left-side vehicle actions.
            ActionButton(root.transform,"HORN",new Vector2(.018f,.56f),new Vector2(.085f,.68f),null,60,RickshawInput.TouchControl.Horn);
            ActionButton(root.transform,"LIGHTS",new Vector2(.018f,.42f),new Vector2(.085f,.54f),()=>input.ToggleHeadlights(),60);
            ActionButton(root.transform,"CAMERA",new Vector2(.915f,.56f),new Vector2(.982f,.68f),()=>cameraRig.ToggleMode(),60);
            ActionButton(root.transform,"RESET",new Vector2(.915f,.41f),new Vector2(.982f,.53f),()=>input.ResetVehicle(resetPoint),42);

            // Steering wheel ring and touch sectors.
            Circle(root.transform,"Steering wheel outer",new Vector2(.035f,.06f),new Vector2(.205f,.31f),new Color(.12f,.16f,.17f,.28f));
            Circle(root.transform,"Steering wheel inner",new Vector2(.065f,.105f),new Vector2(.175f,.265f),new Color(.28f,.32f,.32f,.35f));
            Spoke(root.transform,new Vector2(.113f,.10f),new Vector2(.127f,.245f),new Color(.72f,.76f,.74f,.85f),0f);
            Spoke(root.transform,new Vector2(.067f,.145f),new Vector2(.116f,.16f),new Color(.72f,.76f,.74f,.85f),-25f);
            Spoke(root.transform,new Vector2(.124f,.145f),new Vector2(.174f,.16f),new Color(.72f,.76f,.74f,.85f),25f);
            Label(root.transform,"Steering hub","NY",20,new Vector2(.103f,.16f),new Vector2(.137f,.21f),TextAnchor.MiddleCenter);
            var steeringSurface=CreateSurface(root.transform,"Analogue steering touch area",
                new Vector2(.035f,.06f),new Vector2(.205f,.31f),new Color(1f,1f,1f,.015f),48);
            steeringSurface.AddComponent<SteeringWheelTouchControl>().Configure(input);

            // Accelerator and brake pedals.
            HeldButton(root.transform,"BRAKE",new Vector2(.80f,.075f),new Vector2(.89f,.205f),RickshawInput.TouchControl.Brake,42);
            HeldButton(root.transform,"HANDBRAKE",new Vector2(.80f,.225f),new Vector2(.89f,.305f),RickshawInput.TouchControl.Handbrake,12);
            HeldButton(root.transform,"ACCELERATE",new Vector2(.90f,.075f),new Vector2(.985f,.28f),RickshawInput.TouchControl.Accelerate,42);
            HeldButton(root.transform,"REVERSE",new Vector2(.80f,.025f),new Vector2(.89f,.07f),RickshawInput.TouchControl.Reverse,12);

            // Central instrument cluster.
            // Minimal unboxed speed readout; avoid a dark panel over the road.
            speedLabel=Label(root.transform,"Speed readout","0",42,new Vector2(.435f,.055f),new Vector2(.565f,.145f),TextAnchor.MiddleCenter);
            Label(root.transform,"Speed unit","km/h",14,new Vector2(.45f,.025f),new Vector2(.55f,.075f),TextAnchor.MiddleCenter);
            gearLabel=Label(root.transform,"Gear indicator","D",20,new Vector2(.57f,.055f),new Vector2(.60f,.13f),TextAnchor.MiddleCenter);
            Label(root.transform,"Fuel status","FUEL  ━━━━━━━━━",11,new Vector2(.405f,.025f),new Vector2(.48f,.06f),TextAnchor.MiddleLeft);

            pauseShade=CreateSurface(root.transform,"Pause shade",new Vector2(0,0),new Vector2(1,1),new Color(.025f,.04f,.045f,.55f),0);
            Label(pauseShade.transform,"Paused title","JOURNEY PAUSED",38,new Vector2(.25f,.54f),new Vector2(.75f,.66f),TextAnchor.MiddleCenter);
            ActionButton(pauseShade.transform,"RESUME",new Vector2(.40f,.36f),new Vector2(.60f,.46f),TogglePause,24);
            pauseShade.SetActive(false);
        }

        private void Update()
        {
            if (speedLabel && vehicle) speedLabel.text=Mathf.RoundToInt(vehicle.SpeedKph).ToString();
            if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
        }

        private void SetVisible(bool visible)
        {
            if (canvas) canvas.enabled=visible;
            if (prototypeCanvas) prototypeCanvas.enabled=false;
            if (!visible && paused) TogglePause();
        }

        private void TogglePause()
        {
            paused=!paused;
            if (input) input.SetPaused(paused);
            if (pauseShade) pauseShade.SetActive(paused);
            if (CrazyGamesPlatform.Instance) CrazyGamesPlatform.Instance.SetGameplayActive(!paused);
        }

        private void HeldButton(Transform parent,string title,Vector2 min,Vector2 max,RickshawInput.TouchControl control,int font)
        {
            bool steering=title.StartsWith("STEER");
            var go=CreateSurface(parent,title,min,max,steering?new Color(.01f,.015f,.02f,.035f):new Color(.42f,.48f,.48f,.22f),48);
            go.AddComponent<DriveTouchButton>().Configure(input,control);
            if(!steering) Label(go.transform,"Control label",title,font==0?15:font,new Vector2(.05f,.05f),new Vector2(.95f,.95f),TextAnchor.MiddleCenter);
        }

        private void ActionButton(Transform parent,string title,Vector2 min,Vector2 max,UnityEngine.Events.UnityAction action,int font,
            RickshawInput.TouchControl? held=null)
        {
            var go=CreateSurface(parent,title,min,max,new Color(.42f,.48f,.48f,.28f),48);
            if(held.HasValue)go.AddComponent<DriveTouchButton>().Configure(input,held.Value);
            else
            {
                var button=go.AddComponent<Button>();button.targetGraphic=go.GetComponent<Image>();
                if(action!=null)button.onClick.AddListener(action);
            }
            Label(go.transform,"Control label",title,font,new Vector2(.04f,.04f),new Vector2(.96f,.96f),TextAnchor.MiddleCenter);
        }

        private static void Circle(Transform parent,string name,Vector2 min,Vector2 max,Color color)
        {
            if(!circleSprite)
            {
                const int size=128;
                var texture=new Texture2D(size,size,TextureFormat.RGBA32,false,true);
                var pixels=new Color[size*size];
                for(int y=0;y<size;y++)for(int x=0;x<size;x++)
                {
                    float dx=(x+.5f-size*.5f)/(size*.5f),dy=(y+.5f-size*.5f)/(size*.5f);
                    float distance=Mathf.Sqrt(dx*dx+dy*dy);
                    float alpha=Mathf.Clamp01((1f-distance)*size*.5f);
                    pixels[y*size+x]=new Color(1f,1f,1f,alpha);
                }
                texture.SetPixels(pixels);texture.Apply();
                circleSprite=Sprite.Create(texture,new Rect(0,0,size,size),new Vector2(.5f,.5f),100f);
            }
            var go=CreateSurface(parent,name,min,max,color,0);
            go.GetComponent<Image>().sprite=circleSprite;
            go.GetComponent<Image>().type=Image.Type.Simple;
            go.GetComponent<Image>().preserveAspect=true;
        }

        private static void Spoke(Transform parent,Vector2 min,Vector2 max,Color color,float rotation)
        {
            var go=CreateSurface(parent,"Steering wheel spoke",min,max,color,0);
            ((RectTransform)go.transform).localRotation=Quaternion.Euler(0f,0f,rotation);
        }

        private static GameObject CreateSurface(Transform parent,string name,Vector2 min,Vector2 max,Color color,float radius)
        {
            var go=new GameObject(name+" control",typeof(RectTransform),typeof(Image));
            go.transform.SetParent(parent,false);
            var r=(RectTransform)go.transform;r.anchorMin=min;r.anchorMax=max;r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero;
            var image=go.GetComponent<Image>();image.color=color;image.raycastTarget=true;
            return go;
        }

        private static void Panel(Transform parent,string name,Vector2 min,Vector2 max,Color color,float radius)
        { CreateSurface(parent,name,min,max,color,radius); }

        private static Image RectImage(Transform parent,string name,Vector2 min,Vector2 max,Color color,float radius)
            => CreateSurface(parent,name,min,max,color,radius).GetComponent<Image>();

        private static Text Label(Transform parent,string name,string value,int size,Vector2 min,Vector2 max,TextAnchor alignment)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(Text));
            go.transform.SetParent(parent,false);
            var rect=(RectTransform)go.transform;rect.anchorMin=min;rect.anchorMax=max;rect.offsetMin=Vector2.zero;rect.offsetMax=Vector2.zero;
            var t=go.GetComponent<Text>();t.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.text=value;t.fontSize=size;t.alignment=alignment;t.color=Color.white;t.raycastTarget=false;
            t.resizeTextForBestFit=true;t.resizeTextMinSize=9;t.resizeTextMaxSize=size;
            return t;
        }

        private void OnDestroy(){if(instance==this)instance=null;}
    }
}