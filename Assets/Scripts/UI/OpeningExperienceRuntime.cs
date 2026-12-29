using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using NammaYatra.CameraSystem;
using NammaYatra.Platform;
using NammaYatra.Vehicle;

namespace NammaYatra.UI
{
    /// <summary>
    /// Runtime-built opening flow for the prototype scene. It deliberately presents only
    /// the single route and single vehicle that are currently implemented.
    /// </summary>
    public sealed class OpeningExperienceRuntime : MonoBehaviour
    {
        public static OpeningExperienceRuntime Instance { get; private set; }
        private bool returnToPause;
        private RickshawInput input;
        private RickshawVehicleController vehicle;
        private VehicleCameraRig cameraRig;
        private Canvas drivingCanvas;
        private Canvas menuCanvas;
        private GameObject mainPanel, routePanel, garagePanel, settingsPanel, portraitPanel;
        private Text statusText;
        private bool driving;
        private bool pendingLandscapeStart;
        private float masterVolume = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            if (FindFirstObjectByType<OpeningExperienceRuntime>()) return;
            new GameObject("Namma Yatra - Opening Experience").AddComponent<OpeningExperienceRuntime>();
        }

        private IEnumerator Start()
        {
            Instance = this;
            float timeout = 20f;
            while (timeout > 0f)
            {
                GameObject player = GameObject.Find("Indian Auto Rickshaw - physics prototype");
                GameObject hud = GameObject.Find("Driving HUD");
                if (player && hud)
                {
                    vehicle = player.GetComponent<RickshawVehicleController>();
                    input = player.GetComponent<RickshawInput>();
                    cameraRig = FindFirstObjectByType<VehicleCameraRig>();
                    drivingCanvas = hud.GetComponent<Canvas>();
                    if (vehicle && input && cameraRig && drivingCanvas) break;
                }
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            if (!vehicle || !input || !cameraRig || !drivingCanvas)
            {
                Debug.LogError("[Namma Yatra Opening] Required player, camera or driving HUD was not created.");
                yield break;
            }

            input.SetInputLocked(true);
            cameraRig.SetMenuPresentation(true);
            drivingCanvas.enabled = false;
            BuildMenu();
            ShowPanel(mainPanel);
            UpdateOrientationGate();
            Debug.Log("[Namma Yatra Opening] Main menu, route, garage, settings and landscape gate initialized.");
        }

        private void BuildMenu()
        {
            if (PlayerPrefs.HasKey("NY_Quality")) QualitySettings.SetQualityLevel(Mathf.Clamp(PlayerPrefs.GetInt("NY_Quality"), 0, QualitySettings.names.Length - 1), true);
            if (!EventSystem.current)
            {
                var es = new GameObject("Namma Yatra UI EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            var root = new GameObject("Namma Yatra Opening UI", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            menuCanvas = root.GetComponent<Canvas>();
            menuCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
            menuCanvas.sortingOrder = 100;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = .5f;

            // The real-time 3D camera remains visible behind this restrained cinematic overlay.
            var shade = Panel(root.transform, "Cinematic readability shade",
                new Color(0f, 0f, 0f, 0f), Vector2.zero, Vector2.one);
            shade.transform.SetAsFirstSibling();

            mainPanel = Panel(root.transform, "Main menu panel", new Color(.12f, .18f, .18f, .30f),
                new Vector2(.04f, .10f), new Vector2(.48f, .90f));
            Label(mainPanel.transform, "Brand", "NAMMA YATRA", 42, new Vector2(.06f, .76f), new Vector2(.88f, .13f), TextAnchor.MiddleLeft);
            Label(mainPanel.transform, "Tagline", "THE WESTERN GHATS ROAD JOURNEY", 15,
                new Vector2(.07f, .69f), new Vector2(.86f, .07f), TextAnchor.MiddleLeft);
            Label(mainPanel.transform, "Route subtitle", "SOMESHWARA  /  AGUMBE  /  SRINGERI", 17,
                new Vector2(.07f, .59f), new Vector2(.86f, .07f), TextAnchor.MiddleLeft);
            ButtonAt(mainPanel.transform, "DRIVE NOW", new Vector2(.07f, .43f), new Vector2(.86f, .12f), StartDriving);
            ButtonAt(mainPanel.transform, "ROUTE  &  MAP", new Vector2(.07f, .29f), new Vector2(.41f, .10f), () => ShowPanel(routePanel));
            ButtonAt(mainPanel.transform, "GARAGE", new Vector2(.52f, .29f), new Vector2(.41f, .10f), () => ShowPanel(garagePanel));
            ButtonAt(mainPanel.transform, "SETTINGS", new Vector2(.07f, .15f), new Vector2(.41f, .10f), () => ShowPanel(settingsPanel));
            Button continueButton = ButtonAt(mainPanel.transform, "CONTINUE (COMING SOON)", new Vector2(.52f, .15f), new Vector2(.41f, .10f), ContinueDriving);
            continueButton.interactable = false;
            Label(mainPanel.transform, "Build status", "SOMESHWARA  •  AGUMBE  •  SRINGERI",
                11, new Vector2(.07f, .04f), new Vector2(.86f, .07f), TextAnchor.MiddleLeft);

            routePanel = Panel(root.transform, "Route selection panel", new Color(.12f, .18f, .18f, .34f),
                new Vector2(.08f, .08f), new Vector2(.62f, .92f));
            Label(routePanel.transform, "Route title", "ROUTE OVERVIEW", 34, new Vector2(.06f, .78f), new Vector2(.88f, .12f), TextAnchor.MiddleLeft);
            Label(routePanel.transform, "Route map description",
                "SOMESHWARA  →  AGUMBE GHAT  →  SRINGERI\n\nOne connected route is currently available. Road widths and some roadside dimensions are estimates, not survey measurements.",
                16, new Vector2(.07f, .36f), new Vector2(.42f, .38f), TextAnchor.MiddleLeft);
            var mapObject = new GameObject("Route schematic map", typeof(RectTransform), typeof(RouteSchematicGraphic));
            mapObject.transform.SetParent(routePanel.transform, false);
            var mapRect = (RectTransform)mapObject.transform;
            mapRect.anchorMin = new Vector2(.53f, .34f);
            mapRect.anchorMax = new Vector2(.94f, .76f);
            mapRect.offsetMin = Vector2.zero;
            mapRect.offsetMax = Vector2.zero;
            Label(routePanel.transform, "Route distance", "APPROX. 36.3 KM  •  WESTERN GHATS, KARNATAKA",
                15, new Vector2(.07f, .25f), new Vector2(.86f, .08f), TextAnchor.MiddleLeft);
            ButtonAt(routePanel.transform, "USE THIS ROUTE", new Vector2(.07f, .10f), new Vector2(.48f, .11f), () => ShowPanel(mainPanel));
            ButtonAt(routePanel.transform, "BACK", new Vector2(.58f, .10f), new Vector2(.34f, .11f), () => ShowPanel(mainPanel));

            garagePanel = Panel(root.transform, "Garage panel", new Color(.025f, .055f, .065f, .92f),
                new Vector2(.08f, .08f), new Vector2(.62f, .92f));
            Label(garagePanel.transform, "Garage title", "GARAGE", 34, new Vector2(.06f, .78f), new Vector2(.88f, .12f), TextAnchor.MiddleLeft);
            Label(garagePanel.transform, "Garage vehicle", "INDIAN PASSENGER AUTO-RICKSHAW\n\nThree-wheel, rear-wheel-drive prototype. This is the only implemented player vehicle at present; additional selectable models and custom paint are not yet available.",
                20, new Vector2(.07f, .34f), new Vector2(.86f, .40f), TextAnchor.MiddleLeft);
            ButtonAt(garagePanel.transform, "SELECT THIS VEHICLE", new Vector2(.07f, .10f), new Vector2(.48f, .11f), () => ShowPanel(mainPanel));
            ButtonAt(garagePanel.transform, "BACK", new Vector2(.58f, .10f), new Vector2(.34f, .11f), () => ShowPanel(mainPanel));

            settingsPanel = Panel(root.transform, "Settings panel", new Color(.12f, .18f, .18f, .36f),
                new Vector2(.08f, .08f), new Vector2(.62f, .92f));
            Label(settingsPanel.transform, "Settings title", "SETTINGS", 34, new Vector2(.06f, .80f), new Vector2(.88f, .11f), TextAnchor.MiddleLeft);
            Label(settingsPanel.transform, "Graphics label", "GRAPHICS QUALITY", 16, new Vector2(.07f, .65f), new Vector2(.40f, .08f), TextAnchor.MiddleLeft);
            ButtonAt(settingsPanel.transform, "LOW", new Vector2(.07f, .55f), new Vector2(.25f, .09f), () => SetQuality(0));
            ButtonAt(settingsPanel.transform, "MEDIUM", new Vector2(.36f, .55f), new Vector2(.25f, .09f), () => SetQuality(1));
            ButtonAt(settingsPanel.transform, "HIGH", new Vector2(.65f, .55f), new Vector2(.25f, .09f), () => SetQuality(2));
            Label(settingsPanel.transform, "Audio label", "MASTER VOLUME", 16, new Vector2(.07f, .40f), new Vector2(.40f, .08f), TextAnchor.MiddleLeft);
            Slider volume = SliderAt(settingsPanel.transform, new Vector2(.48f, .40f), new Vector2(.43f, .07f));
            volume.value = PlayerPrefs.GetFloat("NY_MasterVolume", 1f);
            AudioListener.volume = volume.value;
            volume.onValueChanged.AddListener(v => { masterVolume = v; AudioListener.volume = v; PlayerPrefs.SetFloat("NY_MasterVolume", v); });
            Label(settingsPanel.transform, "Camera label", "CAMERA VIEW", 16, new Vector2(.07f, .27f), new Vector2(.40f, .08f), TextAnchor.MiddleLeft);
            ButtonAt(settingsPanel.transform, "CHASE / COCKPIT TOGGLE", new Vector2(.48f, .25f), new Vector2(.43f, .09f), () => cameraRig.ToggleMode());
            ButtonAt(settingsPanel.transform, "RESTORE DEFAULTS", new Vector2(.07f, .10f), new Vector2(.40f, .10f), RestoreSettings);
            ButtonAt(settingsPanel.transform, "BACK", new Vector2(.58f, .10f), new Vector2(.34f, .10f), BackFromSettings);

            portraitPanel = Panel(root.transform, "Rotate device overlay", new Color(.16f, .22f, .23f, .28f),
                Vector2.zero, Vector2.one);
            portraitPanel.GetComponent<Image>().raycastTarget = false;
            Label(portraitPanel.transform, "Rotate title", "SWITCHING TO LANDSCAPE", 34,
                new Vector2(.08f, .48f), new Vector2(.84f, .14f), TextAnchor.MiddleCenter);
            Label(portraitPanel.transform, "Rotate description", "Please allow fullscreen. If rotation is unavailable, turn your phone sideways.",
                20, new Vector2(.08f, .36f), new Vector2(.84f, .10f), TextAnchor.MiddleCenter);

            statusText = Label(root.transform, "Opening status", "SELECT YOUR JOURNEY", 13,
                new Vector2(.56f, .035f), new Vector2(.40f, .05f), TextAnchor.MiddleRight);
        }

        private void Update()
        {
            if (menuCanvas && menuCanvas.enabled && !driving)
            {
                UpdateOrientationGate();
                if (pendingLandscapeStart && Screen.width >= Screen.height)
                {
                    pendingLandscapeStart = false;
                    CompleteStartDriving();
                }
                if (Input.GetKeyDown(KeyCode.Escape) && mainPanel && !mainPanel.activeSelf) ShowPanel(mainPanel);
            }
        }

        private void UpdateOrientationGate()
        {
            bool portrait = Screen.height > Screen.width;
            if (portraitPanel) portraitPanel.SetActive(portrait);
            if (mainPanel) mainPanel.SetActive(mainPanel == ActivePanel);
            if (portrait && input) input.SetInputLocked(true);
        }

        private GameObject ActivePanel;
        private void ShowPanel(GameObject panel)
        {
            ActivePanel = panel;
            mainPanel.SetActive(panel == mainPanel);
            routePanel.SetActive(panel == routePanel);
            garagePanel.SetActive(panel == garagePanel);
            settingsPanel.SetActive(panel == settingsPanel);
            if (portraitPanel) portraitPanel.SetActive(Screen.height > Screen.width);
            if (statusText) statusText.text = panel == mainPanel ? "READY FOR THE GHATS" : panel.name.ToUpperInvariant();
        }

        private void StartDriving()
        {
            if (Screen.height > Screen.width)
            {
                pendingLandscapeStart = true;
                MobileLandscapeOrientation.RequestLandscapeFromUserGesture();
                if (statusText) statusText.text = "SWITCHING TO LANDSCAPE";
                return;
            }
            CompleteStartDriving();
        }

        private void CompleteStartDriving()
        {
            pendingLandscapeStart = false;
            driving = true;
            if (cameraRig) cameraRig.SetMenuPresentation(false);
            ReferenceDrivingHud.SetDrivingMode(true);
            if (menuCanvas) menuCanvas.enabled = false;
            if (drivingCanvas) drivingCanvas.enabled = true;
            if (input) { input.SetPaused(false); input.SetInputLocked(false); }
            if (vehicle && vehicle.Body) { vehicle.Body.linearVelocity = Vector3.zero; vehicle.Body.angularVelocity = Vector3.zero; }
            if (CrazyGamesPlatform.Instance) CrazyGamesPlatform.Instance.GameplayStart();
        }

        private void ContinueDriving() => StartDriving();

        public void ShowSettingsFromPause()
        {
            returnToPause = true;
            driving = false;
            if (input) input.SetInputLocked(true);
            if (drivingCanvas) drivingCanvas.enabled = false;
            ReferenceDrivingHud.SetDrivingMode(false);
            if (menuCanvas) menuCanvas.enabled = true;
            if (cameraRig) cameraRig.SetMenuPresentation(true);
            ShowPanel(settingsPanel);
        }

        public void ReturnToMainMenu()
        {
            driving = false;
            returnToPause = false;
            if (CrazyGamesPlatform.Instance) CrazyGamesPlatform.Instance.GameplayStop();
            if (input) { input.SetPaused(false); input.SetInputLocked(true); }
            if (drivingCanvas) drivingCanvas.enabled = false;
            ReferenceDrivingHud.SetDrivingMode(false);
            if (menuCanvas) menuCanvas.enabled = true;
            if (cameraRig) cameraRig.SetMenuPresentation(true);
            ShowPanel(mainPanel);
        }

        private void BackFromSettings()
        {
            if (!returnToPause) { ShowPanel(mainPanel); return; }
            returnToPause = false;
            if (menuCanvas) menuCanvas.enabled = false;
            if (drivingCanvas) drivingCanvas.enabled = true;
            ReferenceDrivingHud.SetDrivingMode(true);
            if (cameraRig) cameraRig.SetMenuPresentation(false);
            if (input) input.SetPaused(true);
        }

        private void RestoreSettings()
        {
            QualitySettings.SetQualityLevel(Mathf.Min(1, QualitySettings.names.Length - 1), true);
            PlayerPrefs.SetInt("NY_Quality", QualitySettings.GetQualityLevel());
            masterVolume = 1f;
            PlayerPrefs.SetFloat("NY_MasterVolume", masterVolume);
            AudioListener.volume = masterVolume;
            if (statusText) statusText.text = "DEFAULT SETTINGS RESTORED";
        }

        private void SetQuality(int index)
        {
            QualitySettings.SetQualityLevel(Mathf.Clamp(index, 0, QualitySettings.names.Length - 1), true);
            PlayerPrefs.SetInt("NY_Quality", QualitySettings.GetQualityLevel());
            if (statusText) statusText.text = "GRAPHICS: " + QualitySettings.names[QualitySettings.GetQualityLevel()].ToUpperInvariant();
        }

        private void OnDestroy() { if (Instance == this) Instance = null; }

        private static GameObject Panel(Transform parent, string name, Color color, Vector2 min, Vector2 max)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            go.GetComponent<Image>().color = color;
            return go;
        }

        private static Text Label(Transform parent, string name, string value, int size,
            Vector2 min, Vector2 max, TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            var text = go.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.text = value; text.fontSize = size; text.alignment = alignment;
            text.color = Color.white; text.raycastTarget = false; text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 10; text.resizeTextMaxSize = size;
            return text;
        }

        private static Button ButtonAt(Transform parent, string label, Vector2 min, Vector2 max, UnityEngine.Events.UnityAction action)
        {
            var go = new GameObject(label + " button", typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.color = new Color(.90f, .58f, .16f, .92f);
            var button = go.GetComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(action);
            Label(go.transform, "Button label", label, 17, Vector2.zero, Vector2.one, TextAnchor.MiddleCenter);
            return button;
        }

        private static Slider SliderAt(Transform parent, Vector2 min, Vector2 max)
        {
            var go = new GameObject("Master volume slider", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            var rect = (RectTransform)go.transform;
            rect.anchorMin = min; rect.anchorMax = max; rect.offsetMin = Vector2.zero; rect.offsetMax = Vector2.zero;
            var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
            bg.transform.SetParent(go.transform, false);
            var br = (RectTransform)bg.transform; br.anchorMin = Vector2.zero; br.anchorMax = Vector2.one; br.offsetMin = Vector2.zero; br.offsetMax = Vector2.zero;
            bg.GetComponent<Image>().color = new Color(.3f, .4f, .42f, 1f);
            var fillArea = new GameObject("Fill Area", typeof(RectTransform)); fillArea.transform.SetParent(go.transform, false);
            var fr = (RectTransform)fillArea.transform; fr.anchorMin = Vector2.zero; fr.anchorMax = Vector2.one; fr.offsetMin = new Vector2(6, 6); fr.offsetMax = new Vector2(-6, -6);
            var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image)); fill.transform.SetParent(fillArea.transform, false);
            var fillRect = (RectTransform)fill.transform; fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one; fillRect.offsetMin = Vector2.zero; fillRect.offsetMax = Vector2.zero;
            fill.GetComponent<Image>().color = new Color(.9f, .58f, .2f, 1f);
            var handle = new GameObject("Handle", typeof(RectTransform), typeof(Image)); handle.transform.SetParent(go.transform, false);
            var hr = (RectTransform)handle.transform; hr.sizeDelta = new Vector2(24, 24); handle.GetComponent<Image>().color = Color.white;
            var slider = go.GetComponent<Slider>(); slider.fillRect = fillRect; slider.handleRect = hr; slider.targetGraphic = handle.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight; slider.minValue = 0; slider.maxValue = 1; slider.value = 1;
            return slider;
        }
    }

    /// <summary>Lightweight schematic route diagram; not a navigational or survey map.</summary>
    public sealed class RouteSchematicGraphic : Graphic
    {
        private static readonly Vector2[] Route =
        {
            new Vector2(.10f,.18f), new Vector2(.24f,.28f), new Vector2(.35f,.22f),
            new Vector2(.44f,.40f), new Vector2(.55f,.48f), new Vector2(.62f,.66f),
            new Vector2(.78f,.72f), new Vector2(.91f,.86f)
        };

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect rect = rectTransform.rect;
            Vector2[] points = Route.Select(p => new Vector2(
                rect.xMin + p.x * rect.width, rect.yMin + p.y * rect.height)).ToArray();
            for (int i = 0; i < points.Length - 1; i++)
                AddSegment(vh, points[i], points[i + 1], 5f, new Color(.95f,.67f,.27f,1f));
            AddMarker(vh, points[0], 9f, new Color(.35f,.88f,.56f,1f));
            AddMarker(vh, points[4], 7f, new Color(.95f,.86f,.42f,1f));
            AddMarker(vh, points[7], 9f, new Color(.45f,.76f,1f,1f));
        }

        private static void AddSegment(VertexHelper vh, Vector2 a, Vector2 b, float width, Color color)
        {
            Vector2 d = (b-a).normalized;
            Vector2 n = new Vector2(-d.y,d.x) * width * .5f;
            int start = vh.currentVertCount;
            AddVertex(vh,a-n,color); AddVertex(vh,a+n,color);
            AddVertex(vh,b+n,color); AddVertex(vh,b-n,color);
            vh.AddTriangle(start,start+1,start+2); vh.AddTriangle(start,start+2,start+3);
        }

        private static void AddMarker(VertexHelper vh, Vector2 centre, float radius, Color color)
        {
            const int segments = 16;
            int start = vh.currentVertCount;
            AddVertex(vh,centre,color);
            for(int i=0;i<segments;i++)
            {
                float angle = i * Mathf.PI * 2f / segments;
                AddVertex(vh,centre + new Vector2(Mathf.Cos(angle),Mathf.Sin(angle))*radius,color);
            }
            for(int i=0;i<segments;i++)
                vh.AddTriangle(start,start+1+i,start+1+((i+1)%segments));
        }

        private static void AddVertex(VertexHelper vh, Vector2 position, Color color)
        {
            UIVertex vertex = UIVertex.simpleVert;
            vertex.position = position;
            vertex.color = color;
            vh.AddVert(vertex);
        }
    }

}
