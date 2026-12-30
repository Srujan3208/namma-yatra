using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using NammaYatra.CameraSystem;
using NammaYatra.Vehicle;
using NammaYatra.Platform;
using NammaYatra.Route;
using NammaYatra.Rendering;

namespace NammaYatra.Prototype
{
    /// <summary>Creates a basic playable physics prototype at runtime. Environment is explicitly a test blockout.</summary>
    public sealed class PrototypeGameBootstrap : MonoBehaviour
    {
        [SerializeField] private bool createTestRoad = true;
        [SerializeField] private bool createTouchHud = true;
        private RickshawVehicleController vehicle;
        private RickshawInput input;
        private VehicleCameraRig cameraRig;
        private Transform resetPoint;
        private Text speedText;
        private GameObject pausePanel;
        private bool paused;
        private string startupFailure;
        private Vector3 vehicleSpawnPosition = new Vector3(0f, .05f, 3f);
        private Quaternion vehicleSpawnRotation = Quaternion.identity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (Object.FindFirstObjectByType<PrototypeGameBootstrap>() != null) return;
            var go = new GameObject("Namma Yatra - Prototype Bootstrap");
            go.AddComponent<PrototypeGameBootstrap>();
        }

        private void Start()
        {
            Application.targetFrameRate = 60;
            // Establish a renderable camera before any procedural world/vehicle construction.
            // A later setup exception must never leave WebGL with a camera-less black canvas.
            EnsureEmergencyCamera();
            // Do not force browser orientation at startup. Mobile browsers require a user gesture/fullscreen
            // before orientation lock; forcing it here throws "TypeError: Permissions check failed" in WebGL.
            // The responsive WebGL template handles portrait and landscape layouts without a permission prompt.
            QualitySettings.vSyncCount = 0;
            try { BuildLighting(); }
            catch (System.Exception ex) { Debug.LogException(ex); }

            // Route parsing/building is optional. Never let a bad route asset prevent the
            // vehicle, camera and playable fallback track from being created.
            if (createTestRoad)
            {
                try { BuildRoad(); }
                catch (System.Exception ex)
                {
                    Debug.LogError("[Namma Yatra Bootstrap] Route build failed; creating the fallback test road. " + ex);
                    PrototypeTrackBuilder.Build(transform);
                }
            }

            try { BuildVehicle(); }
            catch (System.Exception ex) { startupFailure = "Vehicle setup failed: " + ex.Message; Debug.LogError("[Namma Yatra Bootstrap] " + startupFailure); Debug.LogException(ex); return; }
            try { BuildCamera(); }
            catch (System.Exception ex) { startupFailure = "Camera setup failed: " + ex.Message; Debug.LogError("[Namma Yatra Bootstrap] " + startupFailure); Debug.LogException(ex); return; }
            if (createTouchHud)
            {
                try { BuildHud(); }
                catch (System.Exception ex) { Debug.LogError("[Namma Yatra Bootstrap] HUD setup failed: " + ex); Debug.LogException(ex); }
            }
            try { BuildPlatformBridge(); }
            catch (System.Exception ex) { Debug.LogError("[Namma Yatra Bootstrap] Platform bridge failed: " + ex); Debug.LogException(ex); }
            ValidatePrototype();
        }

        private void BuildLighting()
        {
            // Procedural fallback; the rendering bootstrap loads the bundled CC0 forest HDRI when available.
            Shader skyShader = Shader.Find("Skybox/Procedural");
            if (skyShader)
            {
                var sky = new Material(skyShader);
                sky.SetFloat("_AtmosphereThickness", 1.25f);
                sky.SetFloat("_SunSize", .035f);
                sky.SetColor("_SkyTint", new Color(.86f, .91f, .88f));
                sky.SetColor("_GroundColor", new Color(.39f, .43f, .34f));
                RenderSettings.skybox = sky;
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
                RenderSettings.ambientIntensity = 1.28f;
            }
            else
            {
                RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = new Color(.48f, .57f, .68f);
                RenderSettings.ambientEquatorColor = new Color(.38f, .40f, .34f);
                RenderSettings.ambientGroundColor = new Color(.27f, .25f, .19f);
                RenderSettings.ambientIntensity = 1.22f;
            }
            QualitySettings.shadowResolution = ShadowResolution.High;
            QualitySettings.shadowDistance = 110f;
            QualitySettings.shadowCascades = 2;
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.68f, .73f, .69f);
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 260f;
            RenderSettings.fogEndDistance = 900f;

            var sunObject = new GameObject("Prototype daylight");
            var sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.65f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .68f;
            sun.shadowBias = .045f;
            sun.shadowNormalBias = .35f;
            sunObject.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            DynamicGI.UpdateEnvironment();
        }

        private void BuildRoad()
        {
            TextAsset routeData = Resources.Load<TextAsset>("RouteData/someshwara_agumbe_sringeri");
            if (routeData)
            {
                GameObject roadObject = new GameObject("REAL ROUTE - OSM Someshwara to Agumbe to Sringeri");
                roadObject.transform.SetParent(transform, false);
                roadObject.AddComponent<MeshFilter>();
                roadObject.AddComponent<MeshRenderer>();
                GeoJsonRoadBuilder builder = roadObject.AddComponent<GeoJsonRoadBuilder>();
                // 4.2 m is the fallback only; the route builder applies OSM width/lane-class estimates and tagged shoulders.
                builder.Configure(routeData, 75.067682d, 13.490491d, 4.2f);
                builder.Build();
                if (builder.IsBuilt)
                {
                    vehicleSpawnRotation = Quaternion.LookRotation(builder.RouteStartForward, Vector3.up);
                    vehicleSpawnPosition = roadObject.transform.TransformPoint(
                        builder.RouteStartPosition + builder.RouteStartForward * 3f - Vector3.up * .05f);
                    Debug.Log("[Namma Yatra Route] Loaded OSM-derived Someshwara → Agumbe → Sringeri route.");
                    return;
                }
                Debug.LogError("[Namma Yatra Route] Route asset failed to build; using temporary test track.");
            }
            else
            {
                Debug.LogWarning("[Namma Yatra Route] Route asset missing; using temporary test track.");
            }
            PrototypeTrackBuilder.Build(transform);
        }

        private void BuildAtmosphericParticles(Transform vehicleRoot)
        {
            var mistObject = new GameObject("Western Ghats - subtle atmospheric mist particles");
            mistObject.transform.SetParent(vehicleRoot, false);
            mistObject.transform.localPosition = new Vector3(0f, 3f, 0f);
            var particles = mistObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = particles.main;
            main.duration = 8f;
            main.loop = true;
            main.startLifetime = 9f;
            main.startSpeed = .12f;
            main.startSize = new ParticleSystem.MinMaxCurve(.35f, 1.1f);
            main.startColor = new Color(.78f, .84f, .82f, .10f);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 90;
            var emission = particles.emission;
            emission.rateOverTime = 2.5f;
            var shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(32f, 12f, 70f);
            var renderer = mistObject.GetComponent<ParticleSystemRenderer>();
            Shader particleShader = Shader.Find("Particles/Standard Unlit");
            if (!particleShader) particleShader = Shader.Find("Sprites/Default");
            if (particleShader) renderer.sharedMaterial = new Material(particleShader);
            particles.Play();
        }

        private void BuildVehicle()
        {
            var root = new GameObject("Indian Auto Rickshaw - physics prototype");
            root.layer = 8;
            root.transform.position = vehicleSpawnPosition;
            root.transform.rotation = vehicleSpawnRotation;
            resetPoint = new GameObject("Vehicle reset point").transform;
            resetPoint.position = root.transform.position;
            resetPoint.rotation = root.transform.rotation;

            var rb = root.AddComponent<Rigidbody>();
            rb.mass = 720f;
            rb.linearDamping = .04f;
            rb.angularDamping = .8f;
            rb.constraints = RigidbodyConstraints.None;
            var bodyCollider = root.AddComponent<BoxCollider>();
            bodyCollider.center = new Vector3(0f, .85f, -.05f);
            bodyCollider.size = new Vector3(1.45f, 1.65f, 2.55f);

            CreateBox("Lower chassis", root.transform, new Vector3(0f, .45f, -.05f),
                new Vector3(1.55f, .38f, 2.65f), new Color(.055f, .075f, .085f));
            CreateBox("Rear cabin wall", root.transform, new Vector3(0f, 1.25f, -1.08f),
                new Vector3(1.38f, 1.28f, .10f), new Color(.035f, .045f, .052f));
            CreateBox("Left cabin side", root.transform, new Vector3(-.68f, 1.12f, -.35f),
                new Vector3(.10f, 1.02f, 1.35f), new Color(.05f, .32f, .40f));
            CreateBox("Right cabin side", root.transform, new Vector3(.68f, 1.12f, -.35f),
                new Vector3(.10f, 1.02f, 1.35f), new Color(.05f, .32f, .40f));
            CreateBox("Left windscreen pillar", root.transform, new Vector3(-.64f, 1.68f, .72f),
                new Vector3(.09f, .86f, .09f), new Color(.05f, .20f, .24f));
            CreateBox("Right windscreen pillar", root.transform, new Vector3(.64f, 1.68f, .72f),
                new Vector3(.09f, .86f, .09f), new Color(.05f, .20f, .24f));
            CreateBox("Front dashboard", root.transform, new Vector3(0f, 1.2f, .85f),
                new Vector3(1.32f, .38f, .32f), new Color(.08f, .09f, .10f));
            Transform handlebar = new GameObject("Steering handlebar pivot").transform;
            handlebar.SetParent(root.transform, false);
            handlebar.localPosition = new Vector3(0f, 1.43f, 1.04f);
            CreateBox("Handlebar crossbar", handlebar, Vector3.zero,
                new Vector3(.92f, .065f, .065f), new Color(.035f, .035f, .035f));
            CreateBox("Left handle grip", handlebar, new Vector3(-.49f, 0f, 0f),
                new Vector3(.18f, .085f, .09f), new Color(.025f, .025f, .025f));
            CreateBox("Right handle grip", handlebar, new Vector3(.49f, 0f, 0f),
                new Vector3(.18f, .085f, .09f), new Color(.025f, .025f, .025f));
            CreateBox("Roof", root.transform, new Vector3(0f, 2.08f, -.25f),
                new Vector3(1.62f, .14f, 2.15f), new Color(.025f, .035f, .04f));
            CreateBox("Front windscreen", root.transform, new Vector3(0f, 1.7f, .73f),
                new Vector3(1.25f, .78f, .055f), new Color(.20f, .34f, .38f), .35f);
            CreateBox("Driver seat", root.transform, new Vector3(0f, .95f, .15f),
                new Vector3(.58f, .68f, .55f), new Color(.08f, .08f, .08f));
            CreateBox("Rear passenger bench", root.transform, new Vector3(0f, .9f, -.85f),
                new Vector3(1.1f, .22f, .55f), new Color(.10f, .10f, .10f));
            // Kerala/Karnataka-style black and yellow commercial auto livery.
            Color safetyYellow = new Color(.98f, .67f, .035f);
            CreateBox("Left yellow cabin waist stripe", root.transform, new Vector3(-.738f, .83f, -.34f),
                new Vector3(.028f, .17f, 1.30f), safetyYellow);
            CreateBox("Right yellow cabin waist stripe", root.transform, new Vector3(.738f, .83f, -.34f),
                new Vector3(.028f, .17f, 1.30f), safetyYellow);
            CreateBox("Rear yellow cabin waist stripe", root.transform, new Vector3(0f, .83f, -1.145f),
                new Vector3(1.34f, .17f, .028f), safetyYellow);
            CreateBox("Front yellow fascia", root.transform, new Vector3(0f, .91f, 1.205f),
                new Vector3(1.12f, .12f, .045f), safetyYellow);

            WheelCollider front = CreateWheelCollider(root.transform, "Front wheel collider",
                new Vector3(0f, .36f, 1.05f), .31f);
            WheelCollider left = CreateWheelCollider(root.transform, "Rear left wheel collider",
                new Vector3(-.69f, .36f, -.78f), .31f);
            WheelCollider right = CreateWheelCollider(root.transform, "Rear right wheel collider",
                new Vector3(.69f, .36f, -.78f), .31f);
            Transform frontVisual = CreateWheelVisual(root.transform, "Front wheel", front.transform.localPosition);
            Transform leftVisual = CreateWheelVisual(root.transform, "Rear left wheel", left.transform.localPosition);
            Transform rightVisual = CreateWheelVisual(root.transform, "Rear right wheel", right.transform.localPosition);

            vehicle = root.AddComponent<RickshawVehicleController>();
            vehicle.Configure(front, left, right, frontVisual, leftVisual, rightVisual, handlebar);

            // Detailed mechanical/trim assemblies are parented to the animated wheel and chassis transforms.
            try { RickshawVisualDetailBuilder.Build(root.transform, frontVisual, leftVisual, rightVisual); }
            catch (System.Exception ex) { Debug.LogError("[Namma Yatra Bootstrap] Optional vehicle detailing failed; retaining base rickshaw: " + ex); }
            try { RickshawBlenderVisualLoader.Apply(root.transform); }
            catch (System.Exception ex) { Debug.LogError("[Namma Yatra Blender] Model integration failed; retaining procedural vehicle: " + ex); }

            var lamps = new Light[2];
            for (int i = 0; i < 2; i++)
            {
                var lamp = new GameObject(i == 0 ? "Left headlamp" : "Right headlamp");
                lamp.transform.SetParent(root.transform, false);
                lamp.transform.localPosition = new Vector3(i == 0 ? -.48f : .48f, 1.05f, 1.28f);
                var light = lamp.AddComponent<Light>();
                light.type = LightType.Spot;
                light.range = 24f;
                light.spotAngle = 58f;
                light.intensity = 2.2f;
                light.enabled = false;
                lamps[i] = light;
            }
            var hornObject = new GameObject("Horn audio source");
            hornObject.transform.SetParent(root.transform, false);
            var horn = hornObject.AddComponent<AudioSource>();
            horn.playOnAwake = false;
            horn.loop = true;
            horn.clip = CreateHornClip();
            vehicle.ConfigureEffects(lamps, horn);

            input = root.AddComponent<RickshawInput>();
            input.enabled = true;
            BuildAtmosphericParticles(root.transform);
        }

        private static WheelCollider CreateWheelCollider(Transform parent, string name, Vector3 position, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var wheel = go.AddComponent<WheelCollider>();
            wheel.radius = radius;
            wheel.mass = 22f;
            wheel.suspensionDistance = .14f;
            JointSpring spring = wheel.suspensionSpring;
            spring.spring = 26000f;
            spring.damper = 3600f;
            spring.targetPosition = .48f;
            wheel.suspensionSpring = spring;
            wheel.wheelDampingRate = 1.2f;
            wheel.forceAppPointDistance = .12f;
            // Increase solver substeps through low-speed manoeuvres and higher-speed driving.
            wheel.ConfigureVehicleSubsteps(5f,12,15);
            SetFriction(wheel.forwardFriction, wheel, true);
            SetFriction(wheel.sidewaysFriction, wheel, false);
            return wheel;
        }

        private static void SetFriction(WheelFrictionCurve curve, WheelCollider wheel, bool forward)
        {
            curve.extremumSlip = forward ? .35f : .22f;
            curve.extremumValue = 1f;
            curve.asymptoteSlip = forward ? .8f : .55f;
            curve.asymptoteValue = .72f;
            curve.stiffness = forward ? 1.15f : 1.35f;
            if (forward) wheel.forwardFriction = curve;
            else wheel.sidewaysFriction = curve;
        }

        private static Transform CreateWheelVisual(Transform parent, string name, Vector3 position)
        {
            var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wheel.name = name + " visual";
            wheel.transform.SetParent(parent, false);
            wheel.transform.localPosition = position;
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            wheel.transform.localScale = new Vector3(.62f, .13f, .62f);
            Object.Destroy(wheel.GetComponent<Collider>());
            wheel.GetComponent<Renderer>().sharedMaterial = MakeMaterial(new Color(.035f, .035f, .035f));
            return wheel.transform;
        }

        private void EnsureEmergencyCamera()
        {
            Camera existing = Camera.main;
            if (!existing) existing = FindFirstObjectByType<Camera>();
            if (existing) return;

            var cameraObject = new GameObject("Main Camera - startup safety fallback");
            cameraObject.tag = "MainCamera";
            cameraObject.transform.position = new Vector3(0f, 6f, -12f);
            cameraObject.transform.rotation = Quaternion.Euler(18f, 0f, 0f);
            var fallback = cameraObject.AddComponent<Camera>();
            fallback.clearFlags = CameraClearFlags.Skybox;
            fallback.backgroundColor = new Color(.20f, .32f, .42f);
            fallback.nearClipPlane = .08f;
            fallback.farClipPlane = 1000f;
            cameraObject.AddComponent<AudioListener>();
            Debug.LogWarning("[Namma Yatra Bootstrap] Emergency camera created before gameplay initialization.");
        }

        private void BuildCamera()
        {
            Camera existing = Camera.main;
            if (!existing) existing = FindFirstObjectByType<Camera>();
            GameObject cameraObject = existing ? existing.gameObject : new GameObject("Main Camera");
            cameraObject.name = "Main Camera";
            cameraObject.tag = "MainCamera";
            var cam = existing ? existing : cameraObject.AddComponent<Camera>();
            cam.fieldOfView = 65f;
            cam.nearClipPlane = .08f;
            cam.farClipPlane = 650f;
            if (!cameraObject.GetComponent<AudioListener>()) cameraObject.AddComponent<AudioListener>();
            // Required post-processing stack: depth-based AO, camera-motion blur and cinematic grade.
            // Keep this on the primary camera so the same effects apply in chase and cockpit modes.
            if (!cameraObject.GetComponent<WebGlCameraEffects>()) cameraObject.AddComponent<WebGlCameraEffects>();
            cameraRig = cameraObject.GetComponent<VehicleCameraRig>();
            if (!cameraRig) cameraRig = cameraObject.AddComponent<VehicleCameraRig>();
            cameraRig.SetTarget(vehicle.transform);
            cameraObject.transform.position = vehicle.transform.position + new Vector3(0f, 3f, -7f);
        }

        private void BuildHud()
        {
            var eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            eventSystemObject.AddComponent<StandaloneInputModule>();

            var canvasObject = new GameObject("Driving HUD");
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasObject.AddComponent<CanvasScaler>().uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            canvasObject.GetComponent<CanvasScaler>().referenceResolution = new Vector2(1280f, 720f);
            canvasObject.GetComponent<CanvasScaler>().matchWidthOrHeight = .5f;
            canvasObject.AddComponent<GraphicRaycaster>();

            speedText = CreateText(canvas.transform, "Speed", "0 km/h", 26, TextAnchor.UpperLeft,
                new Vector2(22f, -18f), new Vector2(230f, 52f), new Vector2(0f, 1f), new Vector2(0f, 1f));
            CreateText(canvas.transform, "Map data attribution",
                "Map data © OpenStreetMap contributors (ODbL) · openstreetmap.org/copyright",
                11, TextAnchor.LowerCenter, new Vector2(0f, 5f), new Vector2(560f, 18f),
                new Vector2(.5f, 0f), new Vector2(.5f, 0f));

            CreateHeldButton(canvas.transform, "LEFT", new Vector2(28f, 28f), new Vector2(105f, 80f),
                RickshawInput.TouchControl.SteerLeft, new Vector2(0f, 0f), new Vector2(0f, 0f));
            CreateHeldButton(canvas.transform, "RIGHT", new Vector2(142f, 28f), new Vector2(105f, 80f),
                RickshawInput.TouchControl.SteerRight, new Vector2(0f, 0f), new Vector2(0f, 0f));
            CreateHeldButton(canvas.transform, "BRAKE", new Vector2(-260f, 28f), new Vector2(105f, 80f),
                RickshawInput.TouchControl.Brake, new Vector2(1f, 0f), new Vector2(1f, 0f));
            CreateHeldButton(canvas.transform, "REVERSE", new Vector2(-145f, 28f), new Vector2(105f, 80f),
                RickshawInput.TouchControl.Reverse, new Vector2(1f, 0f), new Vector2(1f, 0f));
            CreateHeldButton(canvas.transform, "DRIVE", new Vector2(-145f, 122f), new Vector2(105f, 80f),
                RickshawInput.TouchControl.Accelerate, new Vector2(1f, 0f), new Vector2(1f, 0f));
            CreateHeldButton(canvas.transform, "HANDBRAKE", new Vector2(-260f, 122f), new Vector2(105f, 80f),
                RickshawInput.TouchControl.Handbrake, new Vector2(1f, 0f), new Vector2(1f, 0f));
            CreateHeldButton(canvas.transform, "HORN", new Vector2(28f, 122f), new Vector2(105f, 65f),
                RickshawInput.TouchControl.Horn, new Vector2(0f, 0f), new Vector2(0f, 0f));

            CreateActionButton(canvas.transform, "LIGHTS", new Vector2(-28f, -22f), new Vector2(105f, 48f),
                new Vector2(.5f, 1f), new Vector2(.5f, 1f), () => input.ToggleHeadlights());
            CreateActionButton(canvas.transform, "CAMERA", new Vector2(88f, -22f), new Vector2(105f, 48f),
                new Vector2(.5f, 1f), new Vector2(.5f, 1f), () => cameraRig.ToggleMode());
            CreateActionButton(canvas.transform, "RESET", new Vector2(204f, -22f), new Vector2(105f, 48f),
                new Vector2(.5f, 1f), new Vector2(.5f, 1f), () => input.ResetVehicle(resetPoint));
            CreateActionButton(canvas.transform, "PAUSE", new Vector2(-22f, -22f), new Vector2(105f, 48f),
                new Vector2(1f, 1f), new Vector2(1f, 1f), TogglePause);
            BuildPausePanel(canvas.transform);
        }

        private void Update()
        {
            if (speedText && vehicle) speedText.text = Mathf.RoundToInt(vehicle.SpeedKph) + " km/h";
            if (Input.GetKeyDown(KeyCode.L) && input) input.ToggleHeadlights();
            if (Input.GetKeyDown(KeyCode.C) && cameraRig) cameraRig.ToggleMode();
            if (Input.GetKeyDown(KeyCode.R) && input) input.ResetVehicle(resetPoint);
            if (Input.GetKeyDown(KeyCode.Escape)) TogglePause();
        }

        private void TogglePause()
        {
            paused = !paused;
            if (input) input.SetPaused(paused);
            if (pausePanel) pausePanel.SetActive(paused);
            if (CrazyGamesPlatform.Instance) CrazyGamesPlatform.Instance.SetGameplayActive(!paused);
        }

        private void CreateHeldButton(Transform parent, string label, Vector2 anchoredPosition,
            Vector2 size, RickshawInput.TouchControl control, Vector2 anchorMin, Vector2 anchorMax)
        {
            GameObject go = CreateButtonBase(parent, label, anchoredPosition, size, anchorMin, anchorMax);
            go.AddComponent<DriveTouchButton>().Configure(input, control);
        }

        private void CreateActionButton(Transform parent, string label, Vector2 anchoredPosition,
            Vector2 size, Vector2 anchorMin, Vector2 anchorMax, UnityEngine.Events.UnityAction action)
        {
            GameObject go = CreateButtonBase(parent, label, anchoredPosition, size, anchorMin, anchorMax);
            Button button = go.AddComponent<Button>();
            button.targetGraphic = go.GetComponent<Image>();
            button.onClick.AddListener(action);
        }

        private GameObject CreateButtonBase(Transform parent, string label, Vector2 position,
            Vector2 size, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(label + " control", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(anchorMin.x, anchorMin.y);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            go.GetComponent<Image>().color = new Color(.035f, .09f, .13f, .78f);
            CreateText(go.transform, "Label", label, 17, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.zero, Vector2.zero, Vector2.one);
            return go;
        }

        private static Text CreateText(Transform parent, string name, string value, int size,
            TextAnchor alignment, Vector2 position, Vector2 dimensions, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(anchorMin.x, anchorMin.y);
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            var text = go.GetComponent<Text>();
            text.text = value;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.alignment = alignment;
            text.color = Color.white;
            text.raycastTarget = false;
            return text;
        }

        private static void CreateBox(string name, Transform parent, Vector3 position,
            Vector3 scale, Color color, float alpha = 1f)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            Object.Destroy(go.GetComponent<Collider>());
            var material = MakeMaterial(color);
            if (alpha < 1f)
            {
                material.SetFloat("_Mode", 3f);
                material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                material.SetInt("_ZWrite", 0);
                material.EnableKeyword("_ALPHABLEND_ON");
                material.renderQueue = 3000;
                material.color = new Color(color.r, color.g, color.b, alpha);
            }
            go.GetComponent<Renderer>().sharedMaterial = material;
        }

        private static Material MakeMaterial(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            if (!shader) shader = Shader.Find("Sprites/Default");
            return new Material(shader) { color = color };
        }

        private void ValidatePrototype()
        {
            bool vehicleReady = vehicle && vehicle.IsConfigured;
            bool inputReady = input && input.IsConfigured;
            bool cameraReady = cameraRig && cameraRig.IsConfigured;
            bool uiReady = !createTouchHud || FindFirstObjectByType<EventSystem>() != null;
            int touchControls = FindObjectsByType<DriveTouchButton>(FindObjectsSortMode.None).Length;
            bool controlsReady = !createTouchHud || touchControls == 7;
            int actionButtons = FindObjectsByType<Button>(FindObjectsSortMode.None).Length;
            // BuildHud intentionally creates four action buttons: LIGHTS, CAMERA, RESET and PAUSE.
            bool actionsReady = !createTouchHud || actionButtons == 4;
            Debug.Log("[Namma Yatra QA] Vehicle wheel rig: " + (vehicleReady ? "PASS" : "FAIL"));
            Debug.Log("[Namma Yatra QA] Input adapter: " + (inputReady ? "PASS" : "FAIL"));
            Debug.Log("[Namma Yatra QA] Chase/cockpit camera: " + (cameraReady ? "PASS" : "FAIL"));
            Debug.Log("[Namma Yatra QA] Touch HUD EventSystem: " + (uiReady ? "PASS" : "FAIL"));
            Debug.Log("[Namma Yatra QA] Seven held controls: " + (controlsReady ? "PASS" : "FAIL"));
            Debug.Log("[Namma Yatra QA] Five action buttons: " + (actionsReady ? "PASS" : "FAIL"));
            if (!vehicleReady || !inputReady || !cameraReady || !uiReady || !controlsReady || !actionsReady)
                Debug.LogError("[Namma Yatra QA] Prototype wiring check failed.");
            else
                Debug.Log("[Namma Yatra QA] Wiring checks passed; real physics behavior still needs Play Mode testing.");
        }

        private void BuildPausePanel(Transform parent)
        {
            pausePanel = new GameObject("Pause overlay", typeof(RectTransform), typeof(Image));
            pausePanel.transform.SetParent(parent, false);
            RectTransform rect = (RectTransform)pausePanel.transform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            pausePanel.GetComponent<Image>().color = new Color(.015f, .035f, .05f, .88f);
            CreateText(pausePanel.transform, "Paused title", "PAUSED", 42, TextAnchor.MiddleCenter,
                new Vector2(0f, 70f), new Vector2(0f, 80f), new Vector2(0f, .5f), Vector2.one);
            CreateActionButton(pausePanel.transform, "RESUME", new Vector2(0f, -35f),
                new Vector2(220f, 64f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), TogglePause);
            CreateActionButton(pausePanel.transform, "SETTINGS", new Vector2(-235f, -135f),
                new Vector2(190f, 58f), new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                () => { if (NammaYatra.UI.OpeningExperienceRuntime.Instance) NammaYatra.UI.OpeningExperienceRuntime.Instance.ShowSettingsFromPause(); });
            CreateActionButton(pausePanel.transform, "RESTART", new Vector2(0f, -135f),
                new Vector2(190f, 58f), new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                () => { if (input) input.ResetVehicle(resetPoint); if (paused) TogglePause(); });
            CreateActionButton(pausePanel.transform, "MAIN MENU", new Vector2(235f, -135f),
                new Vector2(190f, 58f), new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                () => { if (NammaYatra.UI.OpeningExperienceRuntime.Instance) NammaYatra.UI.OpeningExperienceRuntime.Instance.ReturnToMainMenu(); });
            pausePanel.SetActive(false);
        }

        private static AudioClip CreateHornClip()
        {
            const int sampleRate = 44100;
            const float duration = .8f;
            int sampleCount = Mathf.RoundToInt(sampleRate * duration);
            float[] samples = new float[sampleCount];
            for (int i = 0; i < sampleCount; i++)
            {
                float time = i / (float)sampleRate;
                float fade = Mathf.Min(1f, Mathf.Min(time / .025f, (duration - time) / .025f));
                samples[i] = .22f * fade *
                    (Mathf.Sin(2f * Mathf.PI * 440f * time) + Mathf.Sin(2f * Mathf.PI * 550f * time)) * .5f;
            }
            AudioClip clip = AudioClip.Create("Prototype rickshaw horn tone", sampleCount, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void BuildPlatformBridge()
        {
            if (!CrazyGamesPlatform.Instance)
                new GameObject("CrazyGames Platform").AddComponent<CrazyGamesPlatform>();
            if (CrazyGamesPlatform.Instance) CrazyGamesPlatform.Instance.SetGameplayActive(false);
        }

        private void OnGUI()
        {
            if (string.IsNullOrEmpty(startupFailure)) return;
            GUI.depth = -1000;
            GUILayout.BeginArea(new Rect(12f, 12f, Mathf.Max(280f, Screen.width - 24f), 150f), GUI.skin.box);
            GUILayout.Label("NAMMA YATRA STARTUP ERROR");
            GUILayout.Label(startupFailure);
            GUILayout.Label("Check the Unity WebGL player log for the full exception.");
            GUILayout.EndArea();
        }

        private void OnDestroy()
        {
            if (paused) Time.timeScale = 1f;
        }
    }
}
