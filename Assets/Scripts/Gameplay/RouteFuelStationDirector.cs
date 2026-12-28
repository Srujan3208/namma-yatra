using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace NammaYatra.Gameplay
{
    /// <summary>Route-side fuel stops with proximity interaction and wallet-backed refuelling.</summary>
    public sealed class RouteFuelStationDirector : MonoBehaviour
    {
        private readonly List<Transform> stations = new List<Transform>();
        private Transform player;
        private Rigidbody playerBody;
        private PassengerJourneyDirector economy;
        private Button refuelButton;
        private Text buttonText;
        private Text prompt;
        private int activeStation = -1;
        private const float InteractionRadius = 10f;
        private const float PricePerLitre = 105f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!FindFirstObjectByType<RouteFuelStationDirector>())
                new GameObject("Namma Yatra - route fuel services").AddComponent<RouteFuelStationDirector>();
        }

        private IEnumerator Start()
        {
            float timeout = 35f;
            GameObject road = null;
            GameObject vehicle = null;
            while (timeout > 0f)
            {
                road = GameObject.Find("REAL ROUTE - OSM Someshwara to Agumbe to Sringeri");
                vehicle = GameObject.Find("Indian Auto Rickshaw - physics prototype");
                economy = FindFirstObjectByType<PassengerJourneyDirector>();
                if (road && road.GetComponent<MeshFilter>()?.sharedMesh && vehicle && economy) break;
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }

            if (!road || !vehicle || !economy)
            {
                Debug.LogWarning("[Namma Yatra Fuel] Route, vehicle or economy system unavailable.");
                yield break;
            }

            player = vehicle.transform;
            playerBody = vehicle.GetComponent<Rigidbody>();
            BuildStations(road);
            BuildInteractionHud();
        }

        private void BuildStations(GameObject road)
        {
            Vector3[] vertices = road.GetComponent<MeshFilter>().sharedMesh.vertices;
            var centreline = new List<Vector3>();
            for (int i = 1; i < vertices.Length; i += 3)
                centreline.Add(road.transform.TransformPoint(vertices[i]));

            float[] routeFractions = { .22f, .48f, .73f, .91f };
            for (int i = 0; i < routeFractions.Length; i++)
            {
                int index = Mathf.Clamp(Mathf.RoundToInt(routeFractions[i] * (centreline.Count - 1)),
                    2, centreline.Count - 3);
                Vector3 tangent = (centreline[index + 1] - centreline[index - 1]).normalized;
                Vector3 side = Vector3.Cross(Vector3.up, tangent).normalized;

                // Keep the forecourt outside the actual variable-width carriageway rather
                // than assuming every road section is exactly 4.2 metres wide.
                int vertex = index * 3;
                float halfRoadWidth = vertex + 2 < vertices.Length
                    ? Vector3.Distance(vertices[vertex], vertices[vertex + 2]) * .5f
                    : 2.1f;
                float shoulderOffset = Mathf.Max(7f, halfRoadWidth + 5f);
                Vector3 position = centreline[index] +
                    side * (i % 2 == 0 ? shoulderOffset : -shoulderOffset);

                // Fuel stations must sit on the DEM surface at their offset position;
                // reusing the road centreline elevation can leave them floating or buried
                // on the steep Western Ghats terrain.
                Terrain terrain = Terrain.activeTerrain;
                if (terrain)
                    position.y = terrain.SampleHeight(position) + terrain.transform.position.y + .12f;

                GameObject station = new GameObject("Route fuel station " + (i + 1));
                station.transform.SetParent(transform, true);
                station.transform.position = position;
                station.transform.rotation = Quaternion.LookRotation(tangent, Vector3.up);
                BuildStationVisual(station.transform, i);
                stations.Add(station.transform);
            }
            Debug.Log("[Namma Yatra Fuel] Four refuelling stops placed along the Someshwara–Agumbe–Sringeri route.");
        }

        private static void BuildStationVisual(Transform root, int index)
        {
            Color canopy = index % 2 == 0 ? new Color(.82f,.16f,.08f) : new Color(.12f,.27f,.52f);
            AddBox(root, "Fuel station forecourt", new Vector3(0f,.08f,0f),
                new Vector3(9f,.16f,8f), new Color(.28f,.29f,.27f));
            AddBox(root, "Fuel station canopy", new Vector3(0f,3.4f,1.2f),
                new Vector3(7f,.25f,4f), canopy);
            for (int side=-1;side<=1;side+=2)
                AddBox(root, "Canopy pillar", new Vector3(side*3f,1.7f,2.4f),
                    new Vector3(.18f,3.4f,.18f), new Color(.72f,.72f,.67f));
            AddBox(root, "Fuel pump", new Vector3(0f,1.05f,-1.1f),
                new Vector3(.85f,2.1f,.7f), new Color(.82f,.82f,.76f));
            AddBox(root, "Pump display", new Vector3(0f,1.45f,-.72f),
                new Vector3(.56f,.48f,.035f), new Color(.025f,.07f,.075f));
            AddBox(root, "Fuel pump hose", new Vector3(.52f,.95f,-1.1f),
                new Vector3(.06f,1.2f,.06f), new Color(.035f,.035f,.035f));
            AddBox(root, "Fuel station sign", new Vector3(0f,4.2f,3.25f),
                new Vector3(4.4f,.8f,.12f), new Color(.08f,.1f,.1f));
        }

        private static void AddBox(Transform parent, string name, Vector3 localPosition,
            Vector3 scale, Color color)
        {
            GameObject part = GameObject.CreatePrimitive(PrimitiveType.Cube);
            part.name = name;
            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localScale = scale;
            Collider collider = part.GetComponent<Collider>();
            if (collider) Object.Destroy(collider);
            Shader shader = Shader.Find("Standard");
            if (shader)
            {
                var material = new Material(shader);
                material.color = color;
                material.SetFloat("_Glossiness", .24f);
                part.GetComponent<Renderer>().sharedMaterial = material;
            }
        }

        private void BuildInteractionHud()
        {
            // GraphicRaycaster needs an EventSystem to dispatch mouse and touch input.
            if (!EventSystem.current)
            {
                GameObject eventSystemObject = new GameObject(
                    "Namma Yatra UI EventSystem",
                    typeof(EventSystem),
                    typeof(StandaloneInputModule));
                eventSystemObject.GetComponent<StandaloneInputModule>().forceModuleActive = true;
            }

            GameObject canvasObject = new GameObject("Fuel station interaction HUD",
                typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f,720f);

            GameObject label = new GameObject("Fuel station prompt", typeof(RectTransform), typeof(Text));
            label.transform.SetParent(canvas.transform, false);
            RectTransform labelRect = label.GetComponent<RectTransform>();
            labelRect.anchorMin = new Vector2(.5f,.5f);
            labelRect.anchorMax = new Vector2(.5f,.5f);
            labelRect.anchoredPosition = new Vector2(0f,-110f);
            labelRect.sizeDelta = new Vector2(460f,44f);
            prompt = label.GetComponent<Text>();
            prompt.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (!prompt.font) prompt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            prompt.fontSize = 20;
            prompt.alignment = TextAnchor.MiddleCenter;
            prompt.color = Color.white;
            prompt.text = "";

            GameObject buttonObject = new GameObject("Refuel button",
                typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(canvas.transform, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(.5f,0f);
            rect.anchorMax = new Vector2(.5f,0f);
            rect.anchoredPosition = new Vector2(0f,115f);
            rect.sizeDelta = new Vector2(230f,62f);
            Image image = buttonObject.GetComponent<Image>();
            image.color = new Color(.08f,.28f,.22f,.96f);
            refuelButton = buttonObject.GetComponent<Button>();
            refuelButton.onClick.AddListener(Refuel);
            GameObject textObject = new GameObject("Button label", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(buttonObject.transform, false);
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one;
            textRect.offsetMin = Vector2.zero; textRect.offsetMax = Vector2.zero;
            buttonText = textObject.GetComponent<Text>();
            buttonText.font = prompt.font;
            buttonText.fontSize = 19;
            buttonText.alignment = TextAnchor.MiddleCenter;
            buttonText.color = Color.white;
            buttonText.text = "REFUEL";
            refuelButton.gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!player || economy == null || stations.Count == 0) return;
            activeStation = -1;
            float nearest = InteractionRadius;
            for (int i=0;i<stations.Count;i++)
            {
                float distance = Vector3.Distance(player.position, stations[i].position);
                if (distance < nearest) { nearest = distance; activeStation = i; }
            }

            bool stopped = !playerBody || playerBody.linearVelocity.magnitude < 1.8f;
            bool inRange = activeStation >= 0;
            bool canRefuel = inRange && stopped && economy.FuelLitres < economy.FuelCapacityLitres &&
                             economy.WalletRupees >= PricePerLitre;
            if (refuelButton) refuelButton.gameObject.SetActive(inRange);
            if (prompt)
                prompt.text = !inRange ? "" : stopped
                    ? "Fuel station " + (activeStation + 1) + "  ·  ₹" + PricePerLitre.ToString("0") + "/L"
                    : "Stop near the pump to refuel";
            if (buttonText)
            {
                float available = Mathf.Min(economy.FuelCapacityLitres - economy.FuelLitres,
                    economy.WalletRupees / PricePerLitre);
                buttonText.text = canRefuel ? "REFUEL  +" + available.ToString("0.0") + " L" :
                    economy.FuelLitres >= economy.FuelCapacityLitres ? "TANK FULL" : "STOP TO REFUEL";
            }
            if (Input.GetKeyDown(KeyCode.E) && canRefuel) Refuel();
            if (refuelButton) refuelButton.interactable = canRefuel;
        }

        private void Refuel()
        {
            if (activeStation < 0 || !playerBody || playerBody.linearVelocity.magnitude >= 1.8f) return;
            float tankSpace = economy.FuelCapacityLitres - economy.FuelLitres;
            float affordableLitres = economy.WalletRupees / PricePerLitre;
            float litres = Mathf.Min(tankSpace, affordableLitres);
            if (!economy.TryPurchaseFuel(litres, PricePerLitre))
                Debug.Log("[Namma Yatra Fuel] Insufficient fare balance to purchase fuel.");
        }
    }
}