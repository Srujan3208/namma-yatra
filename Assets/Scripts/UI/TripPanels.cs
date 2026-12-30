using UnityEngine;
using UnityEngine.UI;

namespace NammaYatra.UI
{
    /// <summary>Minimap, trip objectives, fare, level and fuel from the first reference picture.</summary>
    public sealed class TripPanels : MonoBehaviour
    {
        private Transform vehicle;
        private Canvas canvas;
        private RawImage map;
        private Text info;
        private Texture2D texture;
        private float metres, nextDraw;
        private Vector3 last;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Boot() => new GameObject("Trip panels").AddComponent<TripPanels>();

        private RectTransform Box(Transform parent, float x, float y, float w, float h, Color color)
        {
            var image = new GameObject("Panel", typeof(RawImage)).GetComponent<RawImage>();
            image.transform.SetParent(parent, false);
            image.color = color; image.raycastTarget = false;
            var r = image.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(x / 1672f, 1f - y / 941f);
            r.sizeDelta = new Vector2(w, h);
            return r;
        }

        private void Build()
        {
            canvas = new GameObject("Trip canvas", typeof(Canvas), typeof(CanvasScaler)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1672f, 941f);
            scaler.matchWidthOrHeight = .5f;
            var dark = new Color(.04f, .06f, .07f, .72f);
            map = Box(canvas.transform, 150, 195, 190, 150, Color.white).GetComponent<RawImage>();
            texture = new Texture2D(95, 75, TextureFormat.RGBA32, false);
            map.texture = texture;
            var panel = Box(canvas.transform, 1446, 196, 330, 150, dark);
            info = new GameObject("Text", typeof(Text)).GetComponent<Text>();
            info.transform.SetParent(panel, false);
            info.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            info.fontSize = 19; info.color = Color.white; info.alignment = TextAnchor.MiddleLeft; info.supportRichText = true;
            info.rectTransform.anchorMin = Vector2.zero; info.rectTransform.anchorMax = Vector2.one;
            info.rectTransform.offsetMin = new Vector2(14f, 0f); info.rectTransform.offsetMax = Vector2.zero;
        }

        // Heading-up map of the road mesh around the vehicle, one pixel per 3 m.
        private void DrawMap(Vector3[] points, Transform road)
        {
            var pixels = new Color32[95 * 75];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(12, 16, 18, 200);
            for (int i = 1; i < points.Length; i += 3)
            {
                Vector3 p = vehicle.InverseTransformPoint(road.TransformPoint(points[i]));
                int x = 47 + Mathf.RoundToInt(p.x / 3f), y = 25 + Mathf.RoundToInt(p.z / 3f);
                if (x < 1 || y < 1 || x > 93 || y > 73) continue;
                for (int dx = -1; dx <= 1; dx++)
                    for (int dy = -1; dy <= 1; dy++) pixels[(y + dy) * 95 + x + dx] = new Color32(235, 235, 235, 255);
            }
            for (int y = -4; y <= 4; y++)
                for (int x = -(4 - y) / 2; x <= (4 - y) / 2; x++) pixels[(25 + y) * 95 + 47 + x] = new Color32(255, 190, 25, 255);
            texture.SetPixels32(pixels);
            texture.Apply();
        }

        private void Update()
        {
            if (!vehicle)
            {
                var input = FindFirstObjectByType<NammaYatra.Vehicle.RickshawInput>();
                if (!input) return;
                vehicle = input.transform; last = vehicle.position;
                Build();
            }
            var hud = GameObject.Find("Reference HUD");
            canvas.enabled = hud && hud.GetComponent<Canvas>().enabled;
            metres += Vector3.Distance(last, vehicle.position);
            last = vehicle.position;
            if (Time.time < nextDraw) return;
            nextDraw = Time.time + .25f;
            var road = GameObject.Find("REAL ROUTE - OSM Someshwara to Agumbe to Sringeri");
            if (road) DrawMap(road.GetComponent<MeshFilter>().sharedMesh.vertices, road.transform);
            // Objectives are marked by distance driven along the trip.
            string agumbe = metres > 12000f ? "✓" : "○", temple = metres > 36000f ? "✓" : "○";
            int fare = Mathf.RoundToInt(30f + metres * .015f), level = 1 + (int)(metres / 2000f);
            int fuel = Mathf.Clamp(Mathf.RoundToInt(100f - metres / 500f), 0, 100);
            info.text = $"<b>Trip Objective</b>\n✓ Pick passenger – Someshwara\n{agumbe} Reach Agumbe\n{temple} Drop at Sringeri Temple\n<color=#ffc019>₹{fare}   ★ Lv.{level}   Fuel {fuel}%</color>";
        }
    }
}
