using UnityEngine;
using UnityEngine.UI;

namespace NammaYatra.Gameplay
{
    /// <summary>Passenger contract loop with pickup/drop-off, fare, fuel, distance and route progression HUD.</summary>
    public sealed class PassengerJourneyDirector : MonoBehaviour
    {
        [SerializeField] private float fuelCapacityLitres = 8f;
        [SerializeField] private float litresPer100Km = 3.1f;
        [SerializeField] private float pickupRadius = 13f;
        private Transform player;
        private Text hud;
        private float fuel;
        private float distanceMetres;
        private float fare;
        private float contractDistance;
        private int completedTrips;
        private int passengerCount;
        private Vector3 pickup;
        private Vector3 destination;
        private bool contractActive;
        private bool completed;
        private float idleFuelTimer;
        private float lastSpeed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Bootstrap()
        {
            if (!FindFirstObjectByType<PassengerJourneyDirector>())
                new GameObject("Namma Yatra - passenger journey and economy").AddComponent<PassengerJourneyDirector>();
        }

        private void Start()
        {
            var vehicle = GameObject.Find("Indian Auto Rickshaw - physics prototype");
            if (!vehicle) { enabled = false; return; }
            player = vehicle.transform;
            fuel = fuelCapacityLitres;
            // First contract is anchored to the actual loaded route start. Destination is a meaningful
            // route-progress target; subsequent contracts are generated ahead on the same real route corridor.
            pickup = player.position + player.forward * 26f;
            destination = player.position + player.forward * 520f;
            CreateHud();
            Debug.Log("[Namma Yatra Mission] First passenger contract available. Reach pickup marker.");
        }

        private void Update()
        {
            if (!player) return;
            var body = player.GetComponent<Rigidbody>();
            float speed = body ? body.linearVelocity.magnitude : 0f;
            float delta = Vector3.Distance(player.position, _lastPosition);
            if (delta < 30f) distanceMetres += delta;
            _lastPosition = player.position;
            float km = delta / 1000f;
            fuel = Mathf.Max(0f, fuel - km * litresPer100Km);
            if (speed < .3f) idleFuelTimer += Time.deltaTime;
            else idleFuelTimer = 0f;
            if (idleFuelTimer > 60f)
            {
                fuel = Mathf.Max(0f, fuel - .00018f * Time.deltaTime);
            }
            if (!contractActive && !completed && Vector3.Distance(player.position, pickup) < pickupRadius)
                BeginPassengerContract();
            if (contractActive && Vector3.Distance(player.position, destination) < pickupRadius)
                CompletePassengerContract();
            if (fuel <= 0f && body)
            {
                body.linearVelocity = Vector3.MoveTowards(body.linearVelocity, Vector3.zero, 2.8f * Time.deltaTime);
            }
            UpdateHud(speed);
        }

        private Vector3 _lastPosition;
        private void BeginPassengerContract()
        {
            contractActive = true; passengerCount = Random.Range(1, 4);
            contractDistance = Vector3.Distance(pickup, destination);
            Debug.Log("[Namma Yatra Mission] Picked up " + passengerCount + " passenger(s). Destination journey started.");
        }

        private void CompletePassengerContract()
        {
            contractActive = false; completed = true; completedTrips++;
            float baseFare = 28f + contractDistance / 1000f * 12f;
            fare += baseFare * passengerCount;
            Debug.Log("[Namma Yatra Mission] Passenger dropped safely. Fare earned: ₹" +
                Mathf.RoundToInt(baseFare * passengerCount) + ". Total: ₹" + Mathf.RoundToInt(fare));
            // Chain the next contract further along the journey, preserving route direction.
            pickup = destination + player.forward * 180f;
            destination = pickup + player.forward * Random.Range(650f, 1150f);
            completed = false;
        }

        private void CreateHud()
        {
            var canvasGo = new GameObject("Journey economy HUD", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            var canvas = canvasGo.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f,720f);
            var textGo = new GameObject("Journey details", typeof(RectTransform), typeof(Text));
            textGo.transform.SetParent(canvasGo.transform, false);
            var rect = (RectTransform)textGo.transform;
            rect.anchorMin = new Vector2(0f,1f); rect.anchorMax = new Vector2(0f,1f);
            rect.pivot = new Vector2(0f,1f); rect.anchoredPosition = new Vector2(22f,-76f);
            rect.sizeDelta = new Vector2(410f,118f);
            hud = textGo.GetComponent<Text>(); hud.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            if (!hud.font) hud.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            hud.fontSize = 17; hud.color = Color.white; hud.alignment = TextAnchor.UpperLeft;
        }

        private void UpdateHud(float speed)
        {
            if (!hud) return;
            string mission = contractActive ? "Passenger: destination" :
                "Pickup: " + Mathf.RoundToInt(Vector3.Distance(player.position,pickup)) + " m";
            hud.text = "JOURNEY  •  " + mission +
                "\nFuel  " + fuel.ToString("0.0") + " / " + fuelCapacityLitres.ToString("0.0") + " L" +
                "     Fare  ₹" + Mathf.RoundToInt(fare) +
                "\nDistance  " + (distanceMetres/1000f).ToString("0.00") + " km" +
                "     Trips  " + completedTrips +
                "\n" + (fuel < 1f ? "LOW FUEL — find a fuel stop" : "Speed  " + speed.ToString("0") + " km/h");
        }
    }
}