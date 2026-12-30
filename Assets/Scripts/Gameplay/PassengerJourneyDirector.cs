using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace NammaYatra.Gameplay
{
    /// <summary>Route-bound passenger contracts, fare, fuel use and journey HUD.</summary>
    public sealed class PassengerJourneyDirector : MonoBehaviour
    {
        [SerializeField] private float fuelCapacityLitres = 8f;
        [SerializeField] private float litresPer100Km = 3.1f;
        [SerializeField] private float pickupRadius = 13f;
        private readonly List<Vector3> route = new List<Vector3>();
        private Transform player;
        private Text hud;
        private float fuel, distanceMetres, fare, contractDistance;
        private int completedTrips, passengerCount, pickupIndex, destinationIndex;
        private bool contractActive;
        public float FuelLitres => fuel;
        public float FuelCapacityLitres => fuelCapacityLitres;
        public float WalletRupees => fare;

        public bool TryPurchaseFuel(float litres, float pricePerLitre)
        {
            if (litres <= 0f || pricePerLitre <= 0f || fuel >= fuelCapacityLitres) return false;
            float delivered = Mathf.Min(litres, fuelCapacityLitres - fuel);
            float cost = delivered * pricePerLitre;
            if (fare < cost) return false;
            fare -= cost;
            fuel += delivered;
            Debug.Log("[Namma Yatra Fuel] Purchased " + delivered.ToString("0.0") + " L for ₹" + cost.ToString("0"));
            return true;
        }
        private float idleFuelTimer;
        private Vector3 lastPosition;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!FindFirstObjectByType<PassengerJourneyDirector>())
                new GameObject("Namma Yatra - passenger journey and economy").AddComponent<PassengerJourneyDirector>();
        }

        private IEnumerator Start()
        {
            // RuntimeInitializeOnLoadMethod bootstraps are not guaranteed to run their Start
            // methods in a useful dependency order. Wait for the road and vehicle instead of
            // permanently disabling the economy system on a cold scene launch.
            GameObject vehicle = null;
            GameObject road = null;
            float timeout = 30f;
            while (timeout > 0f)
            {
                vehicle = GameObject.Find("Indian Auto Rickshaw - physics prototype");
                road = GameObject.Find("REAL ROUTE - OSM Someshwara to Agumbe to Sringeri");
                MeshFilter filter = road ? road.GetComponent<MeshFilter>() : null;
                if (vehicle && filter && filter.sharedMesh) break;
                timeout -= Time.unscaledDeltaTime;
                yield return null;
            }
            MeshFilter roadFilter = road ? road.GetComponent<MeshFilter>() : null;
            if (!vehicle || !roadFilter || !roadFilter.sharedMesh)
            {
                Debug.LogError("[Namma Yatra Mission] Timed out waiting for the real route/player; economy system cannot start.");
                enabled = false;
                yield break;
            }
            player = vehicle.transform;
            Vector3[] vertices = roadFilter.sharedMesh.vertices;
            for (int i = 1; i < vertices.Length; i += 3)
                route.Add(road.transform.TransformPoint(vertices[i]));
            if (route.Count < 20) { enabled = false; Debug.LogWarning("[Namma Yatra Mission] Route centreline unavailable."); yield break; }
            int nearest = FindNearestRouteIndex(player.position);
            pickupIndex = Mathf.Min(nearest + 5, route.Count - 2);
            destinationIndex = Mathf.Min(pickupIndex + 65, route.Count - 1);
            fuel = fuelCapacityLitres;
            lastPosition = player.position;
            CreateHud();
            Debug.Log("[Namma Yatra Mission] Route-bound passenger contract and fuel economy initialized.");
        }

        private void Update()
        {
            if (!player) return;
            var body = player.GetComponent<Rigidbody>();
            float speed = body ? body.linearVelocity.magnitude : 0f;
            float delta = Vector3.Distance(player.position, lastPosition);
            // Ignore respawns/teleports for both odometer and fuel; only physically travelled
            // distance should consume fuel.
            float travelledMetres = delta < 30f ? delta : 0f;
            distanceMetres += travelledMetres;
            lastPosition = player.position;
            fuel = Mathf.Max(0f, fuel - travelledMetres / 1000f * litresPer100Km / 100f);
            if (speed < .3f) idleFuelTimer += Time.deltaTime; else idleFuelTimer = 0f;
            if (idleFuelTimer > 60f) fuel = Mathf.Max(0f, fuel - .00018f * Time.deltaTime);

            Vector3 target = contractActive ? route[destinationIndex] : route[pickupIndex];
            if (Vector3.Distance(player.position, target) <= pickupRadius)
            {
                if (!contractActive) BeginContract();
                else CompleteContract();
            }
            if (fuel <= 0f && body)
                body.linearVelocity = Vector3.MoveTowards(body.linearVelocity, Vector3.zero, 2.8f * Time.deltaTime);
            UpdateHud(speed, target);
        }

        private int FindNearestRouteIndex(Vector3 position)
        {
            int best = 0; float distance = float.MaxValue;
            for (int i = 0; i < route.Count; i++)
            {
                float d = (route[i] - position).sqrMagnitude;
                if (d < distance) { distance = d; best = i; }
            }
            return best;
        }

        private void BeginContract()
        {
            contractActive = true;
            passengerCount = Random.Range(1, 4);
            contractDistance = Vector3.Distance(route[pickupIndex], route[destinationIndex]);
            Debug.Log("[Namma Yatra Mission] Picked up " + passengerCount + " passenger(s). Destination is ahead on the route.");
        }

        private void CompleteContract()
        {
            float earned = (28f + contractDistance / 1000f * 12f) * passengerCount;
            fare += earned; completedTrips++; contractActive = false;
            Debug.Log("[Namma Yatra Mission] Passenger drop-off complete. Fare ₹" +
                Mathf.RoundToInt(earned) + "; lifetime fare ₹" + Mathf.RoundToInt(fare));
            pickupIndex = Mathf.Min(destinationIndex + 22, route.Count - 2);
            destinationIndex = Mathf.Min(pickupIndex + Random.Range(65, 125), route.Count - 1);
            if (pickupIndex >= route.Count - 3 || destinationIndex <= pickupIndex)
                Debug.Log("[Namma Yatra Mission] Final route segment reached; no further passenger contract remains.");
        }

        private void CreateHud()
        {
            var canvasGo = new GameObject("Journey economy HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            var textGo = new GameObject("Journey details", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(canvasGo.transform, false);
            var rect = (RectTransform)textGo.transform;
            rect.anchorMin = new Vector2(0f,1f); rect.anchorMax = new Vector2(0f,1f);
            rect.pivot = new Vector2(0f,1f); rect.anchoredPosition = new Vector2(22f,-76f);
            rect.sizeDelta = new Vector2(420f,118f);
            hud = textGo.GetComponent<Text>();
            hud.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (!hud.font) hud.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hud.fontSize = 17; hud.color = Color.white; hud.alignment = TextAnchor.UpperLeft;
        }

        private void UpdateHud(float speed, Vector3 target)
        {
            if (!hud) return;
            string objective = contractActive ? "Passenger destination" : "Passenger pickup";
            hud.text = "JOURNEY  •  " + objective + "  " + Vector3.Distance(player.position,target).ToString("0") + " m" +
                "\nFuel  " + fuel.ToString("0.0") + " / " + fuelCapacityLitres.ToString("0.0") + " L" +
                "     Fare  ₹" + Mathf.RoundToInt(fare) +
                "\nDistance  " + (distanceMetres/1000f).ToString("0.00") + " km" +
                "     Trips  " + completedTrips +
                "\n" + (fuel < 1f ? "LOW FUEL — fuel system active" : "Speed  " + speed.ToString("0") + " km/h");
        }
    }
}